using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using ORUSCURSO.Logica;

namespace ORUSCURSO.Presentacion.AsistenteInstalacion
{
    public partial class InstalacionBd : Form
    {
        private enum Resultado
        {
            Listo,
            SinServidor,
            Detenido // Hubo un error (ya mostrado) o el usuario canceló
        }

        private const string Instalador = "SQLEXPR_x86_ENU.exe";
        private const int IntentosConexion = 20;
        private const int EsperaEntreIntentosMs = 10000;

        private readonly AES aes = new AES();
        private readonly Stopwatch reloj = new Stopwatch();
        private string nombre_del_equipo_usuario;
        private string ultimoErrorConexion = "";
        private bool cerrado;

        public InstalacionBd()
        {
            InitializeComponent();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            cerrado = true;
            base.OnFormClosed(e);
        }

        private void txtusuario_TextChanged(object sender, EventArgs e)
        {

        }

        private async void InstalacionBd_Load(object sender, EventArgs e)
        {
            centrarPaneles();
            Reemplazar();
            await BuscarServidores();
        }

        private void centrarPaneles()
        {
            Panel2.Location = new Point((Width - Panel2.Width) / 2, (Height - Panel2.Height) / 2);
            nombre_del_equipo_usuario = System.Security.Principal.WindowsIdentity.GetCurrent().Name;
        }

        private void Reemplazar()
        {
            //Solo modificar este campo
            txtCrear_procedimientos.Text = txtCrear_procedimientos.Text.Replace("ORUS369", TXTbasededatos.Text);
            //***************
            txtEliminarBase.Text = txtEliminarBase.Text.Replace("BASEADACURSO", TXTbasededatos.Text);
            txtCrearUsuarioDb.Text = txtCrearUsuarioDb.Text.Replace("ada369", txtusuario.Text);
            txtCrearUsuarioDb.Text = txtCrearUsuarioDb.Text.Replace("BASEADA", TXTbasededatos.Text);
            txtCrearUsuarioDb.Text = txtCrearUsuarioDb.Text.Replace("softwarereal", lblcontraseña.Text);
            txtArgumentosini.Text = txtArgumentosini.Text.Replace("PRUEBAFINAL22", lblnombredeservicio.Text);
        }

        // Busca primero la instancia SQLEXPRESS y después la instancia predeterminada.
        private async Task<Resultado> BuscarServidores()
        {
            btnInstalarServidor.Visible = false;
            lblbuscador_de_servidores.Text = "Buscando servidores instalados...";
            Cursor = Cursors.WaitCursor;

            Resultado resultado = await PrepararBase(@".\" + lblnombredeservicio.Text);
            if (resultado == Resultado.SinServidor)
            {
                string errorExpress = ultimoErrorConexion;
                resultado = await PrepararBase(".");
                ultimoErrorConexion = errorExpress;
            }
            if (cerrado)
            {
                return Resultado.Detenido;
            }
            if (resultado != Resultado.Listo)
            {
                MostrarInicio(resultado == Resultado.SinServidor
                    ? "No se encontró SQL Server. De click a Instalar Servidor, luego de click a SI cuando se le pida, luego presione ACEPTAR y espere por favor"
                    : "No se completó la preparación de la base de datos. De click a Instalar Servidor para volver a intentarlo.");
            }
            return resultado;
        }

        private void MostrarInicio(string mensaje)
        {
            reloj.Stop();
            timer2.Stop();
            Cursor = Cursors.Default;
            Panel4.Visible = false;
            Panel4.Dock = DockStyle.None;
            btnInstalarServidor.Visible = true;
            lblbuscador_de_servidores.Text = mensaje;
        }

        private void MostrarProgreso(string mensaje, bool mostrarTiempo)
        {
            Label1.Text = mensaje + Environment.NewLine + Environment.NewLine +
                "No Cierre esta Ventana, se cerrara Automaticamente cuando este todo Listo";
            Panel6.Visible = mostrarTiempo;
            Panel4.Visible = true;
            Panel4.Dock = DockStyle.Fill;
        }

        private void MostrarError(string mensaje)
        {
            if (!cerrado)
            {
                MessageBox.Show(this, mensaje, "Instalación", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Deja la base de datos lista en el servidor indicado. Nunca borra una base existente sin preguntar.
        private async Task<Resultado> PrepararBase(string servidor)
        {
            txtservidor.Text = servidor;
            string baseDatos = TXTbasededatos.Text;
            string cadenaMaster = "Data Source=" + servidor + ";Initial Catalog=master;Integrated Security=True;Connect Timeout=5;Pooling=False";
            string cadenaFinal = "Data Source=" + servidor + ";Initial Catalog=" + baseDatos + ";Integrated Security=True";

            try
            {
                bool existe;
                try
                {
                    existe = await Task.Run(() => ExisteBase(cadenaMaster, baseDatos));
                }
                catch (SqlException ex) when (ex.Class >= 20 || ex.Number == -2)
                {
                    // No se pudo llegar al servidor (no instalado, detenido o sin respuesta)
                    ultimoErrorConexion = ex.Message;
                    return Resultado.SinServidor;
                }
                if (cerrado)
                {
                    return Resultado.Detenido;
                }

                if (existe)
                {
                    DialogResult respuesta = MessageBox.Show(this,
                        "Ya existe la base de datos " + baseDatos + " en el servidor " + servidor + "." + Environment.NewLine + Environment.NewLine +
                        "¿Desea BORRARLA y crearla de nuevo? Se perderán todos sus datos." + Environment.NewLine + Environment.NewLine +
                        "Sí: borrar y crear una base vacía." + Environment.NewLine +
                        "No: conservar los datos y usar la base existente." + Environment.NewLine +
                        "Cancelar: no hacer nada.",
                        "Base de datos existente", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);

                    if (respuesta == DialogResult.No)
                    {
                        if (!await Task.Run(() => BaseCompleta(cadenaMaster, baseDatos)))
                        {
                            MostrarError("La base de datos " + baseDatos + " existe, pero le faltan tablas o procedimientos del sistema. No se modificó nada.");
                            return Resultado.Detenido;
                        }
                        Finalizar(cadenaFinal);
                        return Resultado.Listo;
                    }
                    if (respuesta != DialogResult.Yes)
                    {
                        return Resultado.Detenido;
                    }
                }

                MostrarProgreso("Servidor encontrado. Creando la base de datos...", false);
                string eliminar = txtEliminarBase.Text;
                // El usuario va primero porque el script de tablas ya lo utiliza
                string script = txtCrearUsuarioDb.Text + Environment.NewLine + "GO" + Environment.NewLine + txtCrear_procedimientos.Text;
                List<string> errores = await Task.Run(() =>
                {
                    if (existe)
                    {
                        Ejecutar(cadenaMaster, eliminar);
                    }
                    Ejecutar(cadenaMaster, "CREATE DATABASE [" + baseDatos + "]");
                    return EjecutarScript(cadenaMaster, script);
                });
                bool completa = await Task.Run(() => BaseCompleta(cadenaMaster, baseDatos));

                if (errores.Count > 0)
                {
                    MostrarError((completa
                            ? "La base de datos se creó, pero hubo errores en el script:"
                            : "No se pudo crear la base de datos completa:") +
                        Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, errores.Take(8)));
                }
                else if (!completa)
                {
                    MostrarError("El script terminó, pero faltan tablas o procedimientos en la base de datos.");
                }
                if (!completa)
                {
                    return Resultado.Detenido;
                }
                Finalizar(cadenaFinal);
                return Resultado.Listo;
            }
            catch (Exception ex)
            {
                MostrarError("Error al preparar la base de datos en " + servidor + ":" + Environment.NewLine + Environment.NewLine + ex.Message);
                return Resultado.Detenido;
            }
        }

        private void Finalizar(string cadenaConexion)
        {
            SavetoXML(aes.Encrypt(cadenaConexion, Desencryptacion.appPwdUnique, 256));
            if (cerrado)
            {
                return;
            }
            reloj.Stop();
            timer2.Stop();
            MessageBox.Show(this, "La base de datos está lista. Vuelva a abrir el sistema.", "Instalación", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }

        private static bool ExisteBase(string cadena, string baseDatos)
        {
            using (SqlConnection cnn = new SqlConnection(cadena))
            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @nombre", cnn))
            {
                cmd.Parameters.AddWithValue("@nombre", baseDatos);
                cnn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // validar_usuario es el último objeto que crea el script
        private static bool BaseCompleta(string cadena, string baseDatos)
        {
            using (SqlConnection cnn = new SqlConnection(cadena))
            using (SqlCommand cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(@tabla) IS NOT NULL AND OBJECT_ID(@proc) IS NOT NULL THEN 1 ELSE 0 END", cnn))
            {
                cmd.Parameters.AddWithValue("@tabla", "[" + baseDatos + "].dbo.Usuarios");
                cmd.Parameters.AddWithValue("@proc", "[" + baseDatos + "].dbo.validar_usuario");
                cnn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        private static void Ejecutar(string cadena, string sql)
        {
            using (SqlConnection cnn = new SqlConnection(cadena))
            using (SqlCommand cmd = new SqlCommand(sql, cnn))
            {
                cmd.CommandTimeout = 120;
                cnn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // Ejecuta el script lote por lote (separados por GO) y devuelve los errores encontrados.
        private static List<string> EjecutarScript(string cadena, string script)
        {
            List<string> errores = new List<string>();
            using (SqlConnection cnn = new SqlConnection(cadena))
            {
                cnn.Open();
                foreach (string lote in Regex.Split(script, @"^[ \t]*GO[ \t]*\r?$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(lote))
                    {
                        continue;
                    }
                    try
                    {
                        using (SqlCommand cmd = new SqlCommand(lote, cnn))
                        {
                            cmd.CommandTimeout = 120;
                            cmd.ExecuteNonQuery();
                        }
                    }
                    catch (SqlException ex) when (ex.Class < 20)
                    {
                        // 15023 y 15025: el usuario o el login ya existen
                        if (ex.Number != 15023 && ex.Number != 15025)
                        {
                            errores.Add("(" + ex.Number + ") " + ex.Message);
                        }
                    }
                }
            }
            return errores;
        }

        private void SavetoXML(object dbcnString)
        {
            XmlDocument doc = new XmlDocument();
            doc.Load("ConnectionString.xml");
            XmlElement root = doc.DocumentElement;
            root.Attributes[0].Value = Convert.ToString(dbcnString);
            using (XmlTextWriter writer = new XmlTextWriter("ConnectionString.xml", null))
            {
                writer.Formatting = Formatting.Indented;
                doc.Save(writer);
            }
        }

        private async void btnInstalarServidor_Click(object sender, EventArgs e)
        {
            // Puede que el servidor se haya instalado o iniciado desde la última búsqueda
            if (await BuscarServidores() != Resultado.SinServidor)
            {
                return;
            }

            string rutaInstalador = Path.Combine(Application.StartupPath, Instalador);
            if (!File.Exists(rutaInstalador))
            {
                MessageBox.Show(this,
                    "Falta el instalador de SQL Server:" + Environment.NewLine + rutaInstalador + Environment.NewLine + Environment.NewLine +
                    "Instale SQL Server Express manualmente con el nombre de instancia " + lblnombredeservicio.Text +
                    " y vuelva a dar click a Instalar Servidor. Si ya está instalado, compruebe que su servicio esté iniciado." +
                    Environment.NewLine + Environment.NewLine + "Detalle de la conexión: " + ultimoErrorConexion,
                    "Falta el instalador", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                await InstalarServidor(rutaInstalador);
            }
            catch (Exception ex)
            {
                MostrarError("No se pudo instalar SQL Server:" + Environment.NewLine + Environment.NewLine + ex.Message);
                if (!cerrado)
                {
                    MostrarInicio("La instalación falló. De click a Instalar Servidor para volver a intentarlo.");
                }
            }
        }

        private async Task InstalarServidor(string rutaInstalador)
        {
            string rutaIni = Path.Combine(Application.StartupPath, "ConfigurationFile.ini");
            File.WriteAllText(rutaIni, txtArgumentosini.Text, Encoding.Unicode);

            btnInstalarServidor.Visible = false;
            MostrarProgreso("Instalando Servidor...", true);
            reloj.Restart();
            timer2.Start();

            int codigo;
            using (Process proceso = Process.Start(new ProcessStartInfo
            {
                FileName = rutaInstalador,
                WorkingDirectory = Application.StartupPath,
                Arguments = "/ConfigurationFile=\"" + rutaIni + "\" /ACTION=Install /IACCEPTSQLSERVERLICENSETERMS /SECURITYMODE=SQL /SAPWD=" +
                    lblcontraseña.Text + " /SQLSYSADMINACCOUNTS=\"" + nombre_del_equipo_usuario + "\""
            }))
            {
                await Task.Run(() => proceso.WaitForExit());
                codigo = proceso.ExitCode;
            }
            // 3010: instalado, pero Windows necesita reiniciarse
            if (codigo != 0 && codigo != 3010)
            {
                throw new InvalidOperationException("El instalador terminó con el código " + codigo + " (0x" + codigo.ToString("X8") + ")." + Environment.NewLine +
                    @"Revise Summary.txt en C:\Program Files\Microsoft SQL Server\<versión>\Setup Bootstrap\Log.");
            }

            // El servicio puede tardar en aceptar conexiones
            for (int intento = 1; intento <= IntentosConexion && !cerrado; intento++)
            {
                MostrarProgreso("Conectando con el servidor (intento " + intento + " de " + IntentosConexion + ")...", true);
                Resultado resultado = await PrepararBase(@".\" + lblnombredeservicio.Text);
                if (cerrado || resultado == Resultado.Listo)
                {
                    return;
                }
                if (resultado == Resultado.Detenido)
                {
                    MostrarInicio("No se completó la preparación de la base de datos. De click a Instalar Servidor para volver a intentarlo.");
                    return;
                }
                await Task.Delay(EsperaEntreIntentosMs);
            }
            throw new InvalidOperationException("El instalador terminó, pero no se pudo conectar con el servidor." +
                (codigo == 3010 ? " Reinicie Windows y vuelva a intentarlo." : "") + Environment.NewLine + Environment.NewLine + ultimoErrorConexion);
        }

        private void timer2_Tick(object sender, EventArgs e)
        {
            min.Text = ((int)reloj.Elapsed.TotalMinutes).ToString("00");
            seg.Text = reloj.Elapsed.Seconds.ToString("00");
        }
    }
}

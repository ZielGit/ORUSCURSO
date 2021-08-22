using ORUSCURSO.Datos;
using ORUSCURSO.Logica;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ORUSCURSO.Presentacion
{
    public partial class MenuPrincipal : Form
    {
        public MenuPrincipal()
        {
            InitializeComponent();
        }

        public int Idusuario;
        public string LoginV;
        string Base_De_datos = "ORUS369";

        private void MenuPrincipal_Load(object sender, EventArgs e)
        {
            panelBienvenida.Dock = DockStyle.Fill;
            validarPermisos();
            lblLogin.Text = LoginV;
        }

        private void validarPermisos()
        {
            DataTable dt = new DataTable();
            Dpermisos funcion = new Dpermisos();
            Lpermisos parametros = new Lpermisos();
            parametros.IdUsuario = Idusuario;
            funcion.mostrar_Permisos(ref dt, parametros);
            btnConsultas.Enabled = false;
            btnPersonal.Enabled = false;
            btnRegistro.Enabled = false;
            btnUsuarios.Enabled = false;

            btnRestaurar.Enabled = false;
            btnRespaldos.Enabled = false;
            
            foreach (DataRow rowPermisos in dt.Rows)
            {
                string Modulo = Convert.ToString(rowPermisos["Modulo"]);
                if(Modulo== "PrePlanillas")
                {
                    btnConsultas.Enabled = true;
                }
                if (Modulo == "Usuarios")
                {
                    btnUsuarios.Enabled = true;
                    btnRegistro.Enabled = true;
                }
                if (Modulo == "Personal")
                {
                    btnPersonal.Enabled = true;
                }
                if (Modulo == "Respaldos")
                {
                    btnRespaldos.Enabled = true;
                    btnRestaurar.Enabled = true;
                }



            }
        }

        private void btnConsultas_Click(object sender, EventArgs e)
        {
            PanelPadre.Controls.Clear();
            Preplanilla control = new Preplanilla();
            control.Dock = DockStyle.Fill;
            PanelPadre.Controls.Add(control);

        }

        private void btnPersonal_Click(object sender, EventArgs e)
        {
            PanelPadre.Controls.Clear();
            Personal control = new Personal();
            control.Dock = DockStyle.Fill;
            PanelPadre.Controls.Add(control);
        }

        private void btnUsuarios_Click(object sender, EventArgs e)
        {
            PanelPadre.Controls.Clear();
            CtlUsuarios control = new CtlUsuarios();
            control.Dock = DockStyle.Fill;
            PanelPadre.Controls.Add(control);
        }

        private void btnRegistro_Click(object sender, EventArgs e)
        {
            Dispose();
            TomarAsistencias frm = new TomarAsistencias();
            frm.ShowDialog();
        }

        private async void btnRestaurar_Click(object sender, EventArgs e)
        {
            await RestaurarBd();
        }

        private async Task RestaurarBd()
        {
            dlg.InitialDirectory = "";
            dlg.Filter = "Backup " + Base_De_datos + "|*.bak";
            dlg.FileName = "";
            dlg.Title = "Cargador de Backup";
            if (dlg.ShowDialog() != DialogResult.OK)
            {
                return;
            }
            string ruta = Path.GetFullPath(dlg.FileName);
            DialogResult pregunta = MessageBox.Show("Los datos actuales se reemplazarán por los de esta copia:" + Environment.NewLine + ruta + Environment.NewLine + Environment.NewLine +
                "Antes se guardará una copia de seguridad de los datos actuales. ¿Desea continuar?",
                "Restauración de base de datos", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (pregunta != DialogResult.Yes)
            {
                return;
            }

            // Bloquea la ventana para que no se use ni se cierre a mitad de la restauración
            Enabled = false;
            UseWaitCursor = true;
            try
            {
                string copiaPrevia = await Task.Run(() => new DcopiasBd().RestaurarBd(ruta));
                MessageBox.Show("La base de datos se restauró correctamente. Vuelva a abrir el sistema." + Environment.NewLine + Environment.NewLine +
                    "Los datos anteriores quedaron guardados en:" + Environment.NewLine + copiaPrevia,
                    "Restauración de base de datos", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Dispose();
            }
            catch (Exception ex)
            {
                UseWaitCursor = false;
                Enabled = true;
                MessageBox.Show(ex.Message, "Restauración de base de datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnRespaldos_Click(object sender, EventArgs e)
        {
            PanelPadre.Controls.Clear();
            CopiasBd control = new CopiasBd();
            control.Dock = DockStyle.Fill;
            PanelPadre.Controls.Add(control);
        }
    }
}

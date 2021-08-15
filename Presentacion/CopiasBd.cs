using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using ORUSCURSO.Datos;
using System.Threading;
using System.Data.SqlClient;
using ORUSCURSO.Logica;

namespace ORUSCURSO.Presentacion
{
    public partial class CopiasBd : UserControl
    {
        public CopiasBd()
        {
            InitializeComponent();
        }

        string ruta;
        string carpetaDestino;
        string txtsoftware = "Orus369";
        string Base_De_datos = "ORUS369";
        private Thread Hilo;
        private bool acaba = false;

        private void CopiasBd_Load(object sender, EventArgs e)
        {
            mostrarRuta();
        }

        private void mostrarRuta()
        {
            DcopiasBd funcion = new DcopiasBd();
            funcion.MostrarRuta(ref ruta);
            txtRuta.Text = ruta;
        }

        private void btnGenerar_Click(object sender, EventArgs e)
        {
            GenerarCopia();
        }

        private void GenerarCopia()
        {
            if(Directory.Exists(txtRuta.Text) && Path.IsPathRooted(txtRuta.Text))
            {
                carpetaDestino = txtRuta.Text;
                acaba = false;
                Hilo = new Thread(new ThreadStart(ejecucion));
                Hilo.Start();
                timer1.Start();

            }
            else
            {
                MessageBox.Show("Selecciona una Ruta donde Guardar las Copias de Seguridad", "Seleccione Ruta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtRuta.Focus();
            }
        }

        private void ejecucion()
        {
            try
            {
                string subCarpeta = Path.Combine(carpetaDestino, "Copias_de_Seguridad_de_" + txtsoftware, "Respaldo_al_" + DateTime.Now.ToString("d_M_yyyy_H_m"));
                Directory.CreateDirectory(subCarpeta);
                CONEXIONMAESTRA.abrir();
                SqlCommand cmd = new SqlCommand("BACKUP DATABASE " + Base_De_datos + " TO DISK = @ruta", CONEXIONMAESTRA.conectar);
                cmd.Parameters.AddWithValue("@ruta", Path.Combine(subCarpeta, Base_De_datos + ".bak"));
                cmd.ExecuteNonQuery();
                acaba = true;

            }
            catch (Exception ex)
            {
                acaba = false;
                MessageBox.Show(ex.Message);

            }
        }

        private void Label2_Click(object sender, EventArgs e)
        {
            ObtenerRuta();
        }

        private void ObtenerRuta()
        {
            if (folderBrowserDialog1.ShowDialog() == DialogResult.OK)
            {
                txtRuta.Text = folderBrowserDialog1.SelectedPath;
            }
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            ObtenerRuta();
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            if(acaba==true)
            {
                timer1.Stop();
                editarRespaldos();

            }
        }

        private void editarRespaldos()
        {
            Lcopiasbd parametros = new Lcopiasbd();
            DcopiasBd funcion = new DcopiasBd();
            parametros.Ruta = txtRuta.Text;
          if(  funcion.EditarCopiasBd(parametros)==true)
            {
                MessageBox.Show("Copia de Base de datos Generada", "Generacion de Copia de Bd", MessageBoxButtons.OK, MessageBoxIcon.Information);

            }
        }
    }
}

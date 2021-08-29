using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using ORUSCURSO.Datos;
using Microsoft.Reporting.WinForms;

namespace ORUSCURSO.Presentacion
{
    public partial class Preplanilla : UserControl
    {
        public Preplanilla()
        {
            InitializeComponent();
        }

        private void Preplanilla_Load(object sender, EventArgs e)
        {
            calcular_numero_de_semana();
        }

        private void ReporteAsistencias()
        {
            DataTable dt = new DataTable();
            Dasistencias funcion = new Dasistencias();
            int semana = Convert.ToInt32(lblnumerosemana.Text);
            funcion.mostrar_asistencias_diarias(ref dt, txtdesde.Value, txthasta.Value, semana);
            if (dt.Columns.Count == 0)
            {
                return; // La consulta falló y ya se mostró el error
            }
            Reportes.ReportAsistencias.Cargar(reportViewer1.LocalReport, dt, txtdesde.Value, txthasta.Value, semana);
            reportViewer1.SetDisplayMode(DisplayMode.PrintLayout);
            reportViewer1.RefreshReport();
        }

        private void txtdesde_ValueChanged(object sender, EventArgs e)
        {
            calcular_numero_de_semana();
            ReporteAsistencias();
        }

        private  void calcular_numero_de_semana()
        {
            // Semana ISO 8601: de lunes a domingo, y pertenece al año en el que cae su jueves
            DateTime hasta = txthasta.Value.Date;
            DateTime jueves = hasta.AddDays(3 - ((int)hasta.DayOfWeek + 6) % 7);
            lblnumerosemana.Text = ((jueves.DayOfYear - 1) / 7 + 1).ToString();
        }

        private void txthasta_ValueChanged(object sender, EventArgs e)
        {
            calcular_numero_de_semana();
            ReporteAsistencias();
        }
    }
}

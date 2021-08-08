using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using ORUSCURSO.Datos;
using System.Globalization;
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
            DateTime v2 = txthasta.Value;
            lblnumerosemana.Text = CultureInfo.CurrentUICulture.Calendar.GetWeekOfYear(v2, CalendarWeekRule.FirstDay, v2.DayOfWeek).ToString();
        }

        private void txthasta_ValueChanged(object sender, EventArgs e)
        {
            calcular_numero_de_semana();
            ReporteAsistencias();
        }
    }
}

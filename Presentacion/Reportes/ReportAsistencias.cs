using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.Reporting.WinForms;
using ORUSCURSO.Logica;

namespace ORUSCURSO.Presentacion.Reportes
{
    // Carga los datos en el reporte ReportAsistencias.rdlc
    public static class ReportAsistencias
    {
        private const string Recurso = "ORUSCURSO.Presentacion.Reportes.ReportAsistencias.rdlc";

        public static void Cargar(LocalReport reporte, DataTable asistencias, DateTime desde, DateTime hasta, int semana)
        {
            reporte.ReportEmbeddedResource = Recurso;
            reporte.DisplayName = "Asistencias " + desde.ToString("yyyy-MM-dd") + " al " + hasta.ToString("yyyy-MM-dd");
            reporte.DataSources.Clear();
            reporte.DataSources.Add(new ReportDataSource("Asistencias", PrepararDatos(asistencias)));
            reporte.SetParameters(new[]
            {
                new ReportParameter("Desde", desde.ToString("dd/MM/yyyy")),
                new ReportParameter("Hasta", hasta.ToString("dd/MM/yyyy")),
                new ReportParameter("Semana", semana.ToString())
            });
        }

        // Una fila por empleado y día (con 0 horas si no asistió), más la moneda de su país.
        // Fila numera a los empleados para alternar el color de la tabla.
        private static DataTable PrepararDatos(DataTable origen)
        {
            DataTable datos = new DataTable();
            datos.Columns.Add("Fila", typeof(int));
            datos.Columns.Add("Nombres", typeof(string));
            datos.Columns.Add("Identificacion", typeof(string));
            datos.Columns.Add("Fecha", typeof(DateTime));
            datos.Columns.Add("Horas", typeof(decimal));
            datos.Columns.Add("SueldoPorHora", typeof(decimal));
            datos.Columns.Add("Simbolo", typeof(string));
            datos.Columns.Add("Moneda", typeof(string));

            // Una base que aún no se actualizó no devuelve el país
            bool tienePais = origen.Columns.Contains("Pais");
            List<DateTime> fechas = origen.AsEnumerable().Select(f => Convert.ToDateTime(f["fecha"])).Distinct().OrderBy(f => f).ToList();
            var empleados = origen.AsEnumerable()
                .GroupBy(f => f["Identificacion"].ToString())
                .Select(g => new { Filas = g.ToList(), Moneda = Moneda.DePais(tienePais ? g.First()["Pais"].ToString() : null) })
                .OrderBy(e => e.Moneda.Codigo).ThenBy(e => e.Filas[0]["Nombres"].ToString());

            int fila = 0;
            foreach (var empleado in empleados)
            {
                DataRow primero = empleado.Filas[0];
                foreach (DateTime fecha in fechas)
                {
                    decimal horas = empleado.Filas.Where(f => Convert.ToDateTime(f["fecha"]) == fecha).Sum(f => ADecimal(f["Horas"]));
                    datos.Rows.Add(fila, primero["Nombres"], primero["Identificacion"], fecha, horas,
                        ADecimal(primero["SueldoPorHora"]), empleado.Moneda.Simbolo, empleado.Moneda.Codigo);
                }
                fila++;
            }
            return datos;
        }

        private static decimal ADecimal(object valor)
        {
            return valor == DBNull.Value ? 0 : Convert.ToDecimal(valor);
        }
    }
}

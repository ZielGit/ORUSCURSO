using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ORUSCURSO.Logica
{
    public class Moneda
    {
        public string Simbolo { get; }
        public string Codigo { get; }

        private Moneda(string simbolo, string codigo)
        {
            Simbolo = simbolo;
            Codigo = codigo;
        }

        private static readonly Moneda Predeterminada = new Moneda("S/.", "PEN");

        // Países de la lista cbxPais (formulario Personal), sin tildes
        private static readonly Dictionary<string, Moneda> PorPais = new Dictionary<string, Moneda>(StringComparer.OrdinalIgnoreCase)
        {
            { "Peru", Predeterminada },
            { "Venezuela", new Moneda("Bs.", "VES") },
            { "Mexico", new Moneda("$", "MXN") },
            { "Costa Rica", new Moneda("₡", "CRC") },
            { "Guatemala", new Moneda("Q", "GTQ") },
            { "Honduras", new Moneda("L", "HNL") },
            { "Nicaragua", new Moneda("C$", "NIO") },
            { "Panama", new Moneda("B/.", "PAB") },
            { "Cuba", new Moneda("$", "CUP") },
            { "Puerto Rico", new Moneda("$", "USD") },
            { "Republica Dominicana", new Moneda("RD$", "DOP") },
            { "Argentina", new Moneda("$", "ARS") },
            { "Bolivia", new Moneda("Bs", "BOB") },
            { "Chile", new Moneda("$", "CLP") },
            { "Colombia", new Moneda("$", "COP") },
            { "Ecuador", new Moneda("$", "USD") },
            { "Uruguay", new Moneda("$U", "UYU") },
            { "España", new Moneda("€", "EUR") },
            { "Espana", new Moneda("€", "EUR") }
        };

        // Devuelve la moneda del país; si no se reconoce, usa soles (PEN).
        public static Moneda DePais(string pais)
        {
            Moneda moneda;
            return PorPais.TryGetValue(QuitarTildes((pais ?? "").Trim()), out moneda) ? moneda : Predeterminada;
        }

        private static string QuitarTildes(string texto)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in texto.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }
    }
}

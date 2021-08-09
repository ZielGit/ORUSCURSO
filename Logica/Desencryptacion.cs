using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
namespace ORUSCURSO.Logica
{
   public class Desencryptacion
    {
        static private AES aes = new AES();
        static public string CnString;
        static string dbcnString;
        static public string appPwdUnique = "Orus369.codigo369";
        private static readonly string rutaXml = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ConnectionString.xml");

        public static object checkServer()
        {
            // En el primer inicio el archivo todavía no existe: lo crea GuardarConexion
            if (!File.Exists(rutaXml))
            {
                CnString = "";
                return CnString;
            }
            XmlDocument doc = new XmlDocument();
            doc.Load(rutaXml);
            XmlElement root = doc.DocumentElement;
            dbcnString = root.Attributes[0].Value;
            CnString = (aes.Decrypt(dbcnString, appPwdUnique, int.Parse("256")));
            return CnString;
        }

        // Guarda la cadena de conexión cifrada. Crea el archivo si no existe.
        public static void GuardarConexion(string cadenaConexion)
        {
            XmlDocument doc = new XmlDocument();
            doc.AppendChild(doc.CreateXmlDeclaration("1.0", null, null));
            XmlElement root = doc.CreateElement("database");
            root.SetAttribute("DBcnString", aes.Encrypt(cadenaConexion, appPwdUnique, 256));
            doc.AppendChild(root);
            doc.Save(rutaXml);
        }
    }
}

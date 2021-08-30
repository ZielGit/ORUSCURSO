using ORUSCURSO.Logica;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ORUSCURSO.Datos
{
   	public class DcopiasBd
    {
		public bool InsertarCopiasBd()
		{
			try
			{
				CONEXIONMAESTRA.abrir();
				SqlCommand cmd = new SqlCommand("InsertarCopiasBd", CONEXIONMAESTRA.conectar);			
				cmd.ExecuteNonQuery();
				return true;
			}
			catch (Exception ex)
			{

				MessageBox.Show(ex.Message);
				return false;
			}
			finally
			{
				CONEXIONMAESTRA.cerrar();
			}
		}

		public void MostrarRuta(ref string ruta)
		{
			try
			{
				CONEXIONMAESTRA.abrir();
				SqlCommand da = new SqlCommand("select Ruta from CopiasBd", CONEXIONMAESTRA.conectar);
				ruta =Convert.ToString(da.ExecuteScalar());
				CONEXIONMAESTRA.cerrar();
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.StackTrace);
			}
		}

		public bool EditarCopiasBd(Lcopiasbd parametros)
		{
			try
			{
				CONEXIONMAESTRA.abrir();
				SqlCommand cmd = new SqlCommand("EditarCopiasBd", CONEXIONMAESTRA.conectar);
				cmd.CommandType = CommandType.StoredProcedure;
				cmd.Parameters.AddWithValue("@Ruta", parametros.Ruta);
				cmd.ExecuteNonQuery();
				return true;
			}
			catch (Exception ex)
			{

				MessageBox.Show(ex.Message);
				return false;
			}
			finally
			{
				CONEXIONMAESTRA.cerrar();
			}
		}

		// Restaura la base desde un .bak y devuelve la ruta de la copia de seguridad previa.
		// La base actual no se toca hasta validar el archivo y guardar esa copia.
		public string RestaurarBd(string ruta)
		{
			SqlConnectionStringBuilder datos = new SqlConnectionStringBuilder(CONEXIONMAESTRA.conexion);
			if (!datos.IntegratedSecurity)
			{
				throw new InvalidOperationException("La restauración solo se puede hacer en la computadora principal.");
			}
			string baseDatos = datos.InitialCatalog;
			datos.InitialCatalog = "master";
			datos.Pooling = false;
			string cadenaMaster = datos.ConnectionString;

			using (SqlConnection cnn = new SqlConnection(cadenaMaster))
			{
				cnn.Open();
				int posicion = ValidarCopia(cnn, ruta, baseDatos);
				string mover = UbicarArchivos(cnn, ruta, posicion, baseDatos);

				string copiaPrevia = baseDatos + "_antes_de_restaurar_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".bak";
				using (SqlCommand cmd = new SqlCommand("SELECT CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultBackupPath'))", cnn))
				{
					// Si el servidor no informa su carpeta, SQL Server usa la predeterminada
					copiaPrevia = System.IO.Path.Combine(Convert.ToString(cmd.ExecuteScalar()), copiaPrevia);
				}
				EjecutarConRuta(cnn, "BACKUP DATABASE [" + baseDatos + "] TO DISK = @ruta WITH INIT, CHECKSUM", copiaPrevia);
				EjecutarConRuta(cnn, "RESTORE VERIFYONLY FROM DISK = @ruta WITH CHECKSUM", copiaPrevia);

				try
				{
					SqlConnection.ClearAllPools();
					// La copia a NUL no guarda nada: lee toda la base restaurada y falla si tiene páginas dañadas.
					// VERIFYONLY no las detecta en copias hechas sin CHECKSUM
					EjecutarConRuta(cnn, "ALTER DATABASE [" + baseDatos + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
						"RESTORE DATABASE [" + baseDatos + "] FROM DISK = @ruta WITH FILE = " + posicion + ", REPLACE" + mover + "; " +
						"BACKUP DATABASE [" + baseDatos + "] TO DISK = N'NUL' WITH COPY_ONLY, CHECKSUM; " +
						"ALTER DATABASE [" + baseDatos + "] SET MULTI_USER", ruta);
				}
				catch (Exception ex)
				{
					RecuperarBase(cadenaMaster, baseDatos, copiaPrevia, ex);
					throw new InvalidOperationException("No se pudo restaurar la copia. Se conservaron los datos que tenía." +
						Environment.NewLine + Environment.NewLine + ex.Message, ex);
				}
				return copiaPrevia;
			}
		}

		// Comprueba que el archivo se pueda leer y sea de esta base. Devuelve la posición de la copia completa más reciente.
		private static int ValidarCopia(SqlConnection cnn, string ruta, string baseDatos)
		{
			int posicion = 0;
			try
			{
				using (SqlCommand cmd = new SqlCommand("RESTORE HEADERONLY FROM DISK = @ruta", cnn))
				{
					cmd.CommandTimeout = 0;
					cmd.Parameters.AddWithValue("@ruta", ruta);
					using (SqlDataReader rdr = cmd.ExecuteReader())
					{
						while (rdr.Read())
						{
							// Una copia que quedó a medias aparece sin tipo
							if (rdr["BackupType"] == DBNull.Value)
							{
								throw new InvalidOperationException("El archivo contiene una copia incompleta o dañada. No se modificó nada.");
							}
							// BackupType 1: copia completa
							if (Convert.ToInt32(rdr["BackupType"]) == 1 &&
								string.Equals(Convert.ToString(rdr["DatabaseName"]), baseDatos, StringComparison.OrdinalIgnoreCase))
							{
								posicion = Convert.ToInt32(rdr["Position"]);
							}
						}
					}
				}
				if (posicion > 0)
				{
					EjecutarConRuta(cnn, "RESTORE VERIFYONLY FROM DISK = @ruta WITH FILE = " + posicion, ruta);
				}
			}
			catch (SqlException ex)
			{
				// 3201: SQL Server no puede abrir el archivo
				string ayuda = ex.Errors.Cast<SqlError>().Any(error => error.Number == 3201)
					? "SQL Server no puede leer el archivo. Cópielo a una carpeta a la que su servicio tenga acceso, por ejemplo C:\\Respaldos."
					: "El archivo está dañado o no es una copia de seguridad válida.";
				throw new InvalidOperationException(ayuda + " No se modificó nada." +
					Environment.NewLine + Environment.NewLine + ex.Message, ex);
			}
			if (posicion == 0)
			{
				throw new InvalidOperationException("El archivo no contiene una copia completa de la base " + baseDatos + ". No se modificó nada.");
			}
			return posicion;
		}

		// Devuelve las opciones MOVE para usar las carpetas de esta computadora,
		// porque la copia guarda las rutas de la computadora donde se hizo.
		private static string UbicarArchivos(SqlConnection cnn, string ruta, int posicion, string baseDatos)
		{
			Dictionary<string, string> actuales = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			string carpeta = "";
			using (SqlCommand cmd = new SqlCommand("SELECT name, physical_name FROM sys.master_files WHERE database_id = DB_ID(@nombre) ORDER BY file_id DESC", cnn))
			{
				cmd.Parameters.AddWithValue("@nombre", baseDatos);
				using (SqlDataReader rdr = cmd.ExecuteReader())
				{
					while (rdr.Read())
					{
						actuales[rdr.GetString(0)] = rdr.GetString(1);
						// El último es el archivo principal (file_id 1)
						carpeta = System.IO.Path.GetDirectoryName(rdr.GetString(1));
					}
				}
			}

			StringBuilder mover = new StringBuilder();
			using (SqlCommand cmd = new SqlCommand("RESTORE FILELISTONLY FROM DISK = @ruta WITH FILE = " + posicion, cnn))
			{
				cmd.CommandTimeout = 0;
				cmd.Parameters.AddWithValue("@ruta", ruta);
				using (SqlDataReader rdr = cmd.ExecuteReader())
				{
					while (rdr.Read())
					{
						string nombre = Convert.ToString(rdr["LogicalName"]);
						string destino;
						if (!actuales.TryGetValue(nombre, out destino))
						{
							destino = System.IO.Path.Combine(carpeta, System.IO.Path.GetFileName(Convert.ToString(rdr["PhysicalName"])));
						}
						mover.Append(", MOVE N'" + nombre.Replace("'", "''") + "' TO N'" + destino.Replace("'", "''") + "'");
					}
				}
			}
			return mover.ToString();
		}

		// Vuelve a dejar la base como estaba después de una restauración fallida.
		private static void RecuperarBase(string cadenaMaster, string baseDatos, string copiaPrevia, Exception original)
		{
			try
			{
				using (SqlConnection cnn = new SqlConnection(cadenaMaster))
				{
					cnn.Open();
					// Aunque la base siga en línea, puede tener ya los datos del archivo que falló: siempre se vuelve a la copia previa
					SqlConnection.ClearAllPools();
					EjecutarConRuta(cnn, "IF DATABASEPROPERTYEX(N'" + baseDatos + "', 'Status') = 'ONLINE' ALTER DATABASE [" + baseDatos + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
						"RESTORE DATABASE [" + baseDatos + "] FROM DISK = @ruta WITH REPLACE", copiaPrevia);
					using (SqlCommand cmd = new SqlCommand("ALTER DATABASE [" + baseDatos + "] SET MULTI_USER", cnn))
					{
						cmd.ExecuteNonQuery();
					}
				}
			}
			catch (Exception ex)
			{
				throw new InvalidOperationException("No se pudo restaurar la copia ni recuperar la base automáticamente. " +
					"Sus datos están en esta copia de seguridad, no la borre:" + Environment.NewLine + copiaPrevia +
					Environment.NewLine + Environment.NewLine + original.Message + Environment.NewLine + Environment.NewLine + ex.Message, ex);
			}
		}

		private static void EjecutarConRuta(SqlConnection cnn, string sql, string ruta)
		{
			using (SqlCommand cmd = new SqlCommand(sql, cnn))
			{
				cmd.CommandTimeout = 0; // Una base grande puede tardar varios minutos
				cmd.Parameters.AddWithValue("@ruta", ruta);
				cmd.ExecuteNonQuery();
			}
		}
	}
}

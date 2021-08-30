# Sistema de Asistencia (Orus 369)

Aplicación de escritorio para Windows que registra la entrada y salida del personal, calcula las horas trabajadas y genera la preplanilla de pago. Está hecha en C# con Windows Forms y SQL Server.

![Reporte de asistencia con datos de ejemplo](docs/reporte-asistencias.png)

## Funcionalidades

- **Asistencias:** el empleado escribe su identificación. La primera vez se registra la entrada, con una observación opcional, y la siguiente vez la salida. Se cuentan horas completas.
- **Personal:** alta, edición, búsqueda, baja y reactivación de empleados, con su país, cargo y sueldo por hora.
- **Cargos:** se crean y editan desde el módulo de Personal.
- **Preplanilla:** reporte por rango de fechas con horas por día, total de horas y pago bruto. Se puede imprimir y exportar a PDF, Excel y Word.
- **Moneda según el país:** cada empleado se muestra en la moneda de su país (por ejemplo, `S/.` y `PEN` para Perú), con un total por moneda.
- **Usuarios y permisos:** cada usuario tiene un ícono, una contraseña numérica y acceso solo a los módulos asignados.
- **Respaldos:** copia de seguridad y restauración de la base de datos.
- **Asistente de instalación:** crea la base de datos la primera vez que se abre la aplicación.

## Tecnologías

| Área | Tecnología |
|---|---|
| Lenguaje y plataforma | C# y .NET Framework 4.8 |
| Interfaz | Windows Forms |
| Base de datos | SQL Server Express |
| Acceso a datos | ADO.NET y procedimientos almacenados |
| Reportes | RDLC con Microsoft ReportViewer 150.1652.0 |

## Requisitos

- Windows 8.1 o 10 y permisos de administrador (la aplicación los pide al abrirse).
- Visual Studio 2022 o posterior, con la carga de trabajo **Desarrollo de escritorio de .NET**.
- SQL Server Express con la instancia `SQLEXPRESS`.
- Internet la primera vez que se compila, para descargar los paquetes NuGet.
- Opcional: la extensión [Microsoft RDLC Report Designer](https://marketplace.visualstudio.com/items?itemName=ProBITools.MicrosoftRdlcReportDesignerforVisualStudio2022), para editar el reporte de forma visual.

## Instalación

### 1. Instalar SQL Server Express

Descárgalo de la [página de Microsoft](https://www.microsoft.com/es-es/sql-server/sql-server-downloads) y elige la instalación **Básica**. Comprueba que la instancia se llame `SQLEXPRESS` e instálalo con el mismo usuario de Windows que usará la aplicación.

### 2. Descargar y compilar

```bash
git clone https://github.com/ZielGit/ORUSCURSO.git
```

Abre `ORUSCURSO.sln` en Visual Studio y usa **Compilar > Recompilar solución**.

### 3. Primer inicio

1. Ejecuta la aplicación y elige **Principal**.
2. Espera el mensaje "La base de datos está lista" y vuelve a abrir la aplicación. La conexión se guarda cifrada en `ConnectionString.xml`, junto a `ORUSCURSO.exe`; el archivo se crea solo.
3. Crea el usuario principal. Su nombre es `admin` y la contraseña debe ser **solo de números** (máximo 6), porque el inicio de sesión usa un teclado numérico.

> **Atención:** si la base `ORUS369` ya existe, el asistente pregunta qué hacer. **Sí** borra todos sus datos; **No** los conserva.

## Conectar otras computadoras

La computadora **Principal** tiene la base de datos y debe estar encendida. En las demás, elige **Punto de Control** e indica la IP de la principal.

La instalación Básica de SQL Server no permite estas conexiones. En la computadora principal hay que:

1. Activar el modo de autenticación mixto (SQL Server y Windows).
2. Habilitar TCP/IP y fijar un puerto, por ejemplo el 1433.
3. Permitir ese puerto en el Firewall de Windows y reiniciar el servicio de SQL Server.

Si usas un puerto fijo, escribe la IP y el puerto separados por una coma: `192.168.1.10,1433`.

## Uso

1. Inicia sesión y registra los cargos y empleados en **Personal**.
2. Abre **Registro** para que el personal marque su entrada y salida.
3. Consulta el reporte en **Pre planilla**, eligiendo las fechas.
4. Crea copias de seguridad en **Respaldos**. El servicio de SQL Server necesita permiso de escritura en la carpeta elegida.

> **Restaurar Bd** reemplaza la base actual por la copia. Solo funciona en la computadora principal. Antes valida el archivo y guarda una copia de los datos actuales (`ORUS369_antes_de_restaurar_...bak`) en la carpeta de respaldos de SQL Server. Si algo falla, recupera esos datos. Esas copias no se borran solas.

## Estructura del proyecto

```text
ORUSCURSO/
├── Datos/                        Acceso a SQL Server
├── Logica/                       Entidades, cifrado, monedas y utilidades
├── Presentacion/                 Formularios y controles
│   ├── AsistenteInstalacion/     Instalación y conexión inicial
│   └── Reportes/                 Reporte RDLC y carga de sus datos
├── Resources/                    Imágenes e íconos
├── docs/                         Imágenes de la documentación
└── script.sql                    Script de la base de datos (referencia)
```

El asistente usa su propia copia del script, incluida en `InstalacionBd.resx`. Si cambias una tabla o un procedimiento, actualiza ambos.

## Problemas frecuentes

| Problema | Solución |
|---|---|
| "No se encontró SQL Server" | Comprueba que el servicio `SQL Server (SQLEXPRESS)` esté iniciado. |
| "Falta el instalador de SQL Server" | Instala SQL Server Express a mano y pulsa otra vez **Instalar Servidor**. |
| "SQL Server no puede leer el archivo" al restaurar | Copia el `.bak` a una carpeta a la que el servicio de SQL Server tenga acceso, por ejemplo `C:\Respaldos`. |
| El diseñador muestra controles movidos o cortados | Abre Visual Studio con escalado al 100 % y no guardes formularios con otro escalado. |

## Seguridad

Es un proyecto educativo. Antes de usarlo con datos reales, cambia las credenciales predeterminadas de la base de datos y guarda las contraseñas de los usuarios con un hash.

## Licencia

Este proyecto está bajo la Licencia MIT. Ver el archivo [LICENSE](LICENSE.md) para más detalles.

## Autor

**Frans J. Vilcahuamán Rojas**
- GitHub: [@ZielGit](https://github.com/ZielGit)
- LinkedIn: [in/frans-vilcahuaman](https://www.linkedin.com/in/frans-vilcahuaman/)

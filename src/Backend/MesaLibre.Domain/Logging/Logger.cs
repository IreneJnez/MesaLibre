// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text;

namespace MesaLibre.Domain.Logging
{
    /// <summary>
    /// Log sencillo: escribe en un archivo de texto, uno por día.
    /// Ejemplo: logs/2026-11-04.log
    /// </summary>
    public static class Logger
    {
        private static readonly string Carpeta = ObtenerCarpetaLogs();
        private static readonly object Bloqueo = new();

        public static void Info(string mensaje) => Escribir("INFO", mensaje);

        public static void Aviso(string mensaje) => Escribir("AVISO", mensaje);

        public static void Error(string mensaje, Exception? ex = null)
        {
            string texto = ex is null ? mensaje : $"{mensaje}{Environment.NewLine}{ex}";
            Escribir("ERROR", texto);
        }

        private static string ObtenerCarpetaLogs()
        {
            DirectoryInfo? carpeta = new DirectoryInfo(AppContext.BaseDirectory);

            while (carpeta is not null)
            {
                if (Directory.Exists(Path.Combine(carpeta.FullName, "data")) &&
                    Directory.Exists(Path.Combine(carpeta.FullName, "src")))
                {
                    return Path.Combine(carpeta.FullName, "log");
                }

                carpeta = carpeta.Parent;
            }

            return Path.Combine(AppContext.BaseDirectory, "log");
        }

        private static void Escribir(string nivel, string mensaje)
        {
            try
            {
                Directory.CreateDirectory(Carpeta);
                string archivo = Path.Combine(Carpeta, $"{DateTime.Now:yyyy-MM-dd}.log");
                string linea = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{nivel}] {mensaje}{Environment.NewLine}";

                lock (Bloqueo)
                {
                    File.AppendAllText(archivo, linea);
                }
            }
            catch { }
        }
    }
}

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
    /// Lo usan la API, la consola y el WPF, y todos escriben en el mismo archivo;
    /// cada línea lleva el programa que la escribió: [Api], [WPF], [Console].
    /// </summary>
    public static class Logger
    {
        private static readonly string Carpeta = ObtenerCarpetaLogs();
        private static readonly object Bloqueo = new();

        /// <summary>
        /// Programa que escribe (se saca del ejecutable: MesaLibre.WPF → "WPF").
        /// Se puede cambiar a mano si hiciera falta.
        /// </summary>
        public static string Origen { get; set; } =
            (System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "?").Replace("MesaLibre.", "");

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
                string linea = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{nivel}] [{Origen}] {mensaje}{Environment.NewLine}";

                lock (Bloqueo)
                {
                    // Otro programa (p. ej. la API) puede estar escribiendo en el mismo archivo
                    // justo en ese momento: se reintenta un par de veces antes de rendirse.
                    for (int intento = 1; ; intento++)
                    {
                        try
                        {
                            File.AppendAllText(archivo, linea);
                            break;
                        }
                        catch (IOException) when (intento < 3)
                        {
                            Thread.Sleep(20);
                        }
                    }
                }
            }
            catch { }
        }
    }
}

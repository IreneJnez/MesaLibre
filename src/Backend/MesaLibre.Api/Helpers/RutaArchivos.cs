// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

namespace MesaLibre.Api.Helpers;

public static class RutaArchivos
{
    /// <summary>
    /// Busca una ruta relativa subiendo carpeta a carpeta desde <paramref name="desde"/>.
    /// Así "data/..." se encuentra en la raíz de la solución aunque la API se ejecute
    /// desde src/Backend/MesaLibre.Api o desde bin/Debug/net10.0.
    /// </summary>
    public static string Buscar(string desde, string rutaRelativa)
    {
        if (Path.IsPathRooted(rutaRelativa) && File.Exists(rutaRelativa))
            return rutaRelativa;

        DirectoryInfo carpeta = new DirectoryInfo(desde);

        while (carpeta is not null)
        {
            string ruta = Path.Combine(carpeta.FullName, rutaRelativa);
            if (File.Exists(ruta))
                return ruta;

            carpeta = carpeta.Parent;
        }

        throw new FileNotFoundException($"No se encontró {rutaRelativa} en ninguna carpeta superior a {desde}");
    }
}


// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using MesaLibre.Cliente.Api.Modelos;

namespace MesaLibre.Console.menu
{
    /// <summary>
    /// Pide los datos de un juego campo a campo. Sirve para añadir (parte de valores vacíos)
    /// y para editar (parte de los datos actuales: Enter los conserva).
    /// Los rangos son los mismos que valida la API en JuegoGuardarDto.
    /// </summary>
    internal static class FormularioJuego
    {
        public static JuegoGuardarDto Pedir(JuegoGuardarDto actual)
        {
            JuegoGuardarDto j = new()
            {
                Nombre = Pantalla.LeerTexto("Nombre", NuloSiVacio(actual.Nombre)),
                Descripcion = Pantalla.LeerTextoOpcional("Descripción", actual.Descripcion),
                AnioPublicacion = PedirAnio(actual.AnioPublicacion)
            };

            // El máximo no puede ser menor que el mínimo: el rango del segundo depende del primero
            j.MinJugadores = Pantalla.LeerEntero("Jugadores mínimo", actual.MinJugadores, 1, 100);
            j.MaxJugadores = Pantalla.LeerEntero("Jugadores máximo", actual.MaxJugadores, j.MinJugadores, 100);
            j.MinDuracion = Pantalla.LeerEntero("Duración mínima (min)", actual.MinDuracion, 0, 10000);
            j.MaxDuracion = Pantalla.LeerEntero("Duración máxima (min)", actual.MaxDuracion, j.MinDuracion, 10000);
            j.EdadMinima = Pantalla.LeerEntero("Edad mínima", actual.EdadMinima, 0, 99);
            j.Complejidad = Pantalla.LeerDecimal("Complejidad", actual.Complejidad, 0, 5);
            j.ImagenUrl = PedirUrl(actual.ImagenUrl);

            j.Categorias = Pantalla.LeerLista("Categorías", actual.Categorias);
            j.Mecanicas = Pantalla.LeerLista("Mecánicas", actual.Mecanicas);
            j.Disenadores = Pantalla.LeerLista("Diseñadores", actual.Disenadores);

            return j;
        }

        private static int? PedirAnio(int? actual)
        {
            while (true)
            {
                int? anio = Pantalla.LeerEnteroOpcional("Año de publicación", actual);
                if (anio is null or (>= 1 and <= 2100)) return anio;
                Pantalla.Error("  El año debe estar entre 1 y 2100.");
            }
        }

        private static string? PedirUrl(string? actual)
        {
            while (true)
            {
                string? url = Pantalla.LeerTextoOpcional("URL de la imagen", actual);
                if (url is null || Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https")
                    return url;
                Pantalla.Error("  Escribe una URL completa (http://... o https://...).");
            }
        }

        private static string? NuloSiVacio(string texto) => string.IsNullOrWhiteSpace(texto) ? null : texto;
    }
}

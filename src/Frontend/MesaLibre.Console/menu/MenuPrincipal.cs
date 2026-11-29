// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Globalization;
using System.Net;
using MesaLibre.Cliente.Api;
using MesaLibre.Cliente.Api.Modelos;
using MesaLibre.Domain.Common;
using MesaLibre.Domain.Filtros;
using MesaLibre.Domain.Logging;

namespace MesaLibre.Console.menu
{
    /// <summary>
    /// Menú de la aplicación de consola. Todo pasa por la API REST (ApiCliente):
    /// la consola no toca el DataSet ni MySQL, así que funciona igual con cualquier persistencia.
    /// </summary>
    public class MenuPrincipal(ApiCliente api)
    {
        private const int TamanoPagina = 10;
        private static readonly CultureInfo Invariante = CultureInfo.InvariantCulture;

        public async Task EjecutarAsync()
        {
            while (true)
            {
                // Sin token (o caducado) solo se puede iniciar sesión, registrarse o salir
                if (!api.Autenticado)
                {
                    if (!await PantallaAccesoAsync()) break;
                    continue;
                }

                MostrarMenu();
                string opcion = Pantalla.Leer("Opción");

                if (opcion == "0")
                {
                    Pantalla.Escribir("¡Hasta pronto!");
                    break;
                }

                bool pausar = true;
                try
                {
                    pausar = await EjecutarOpcionAsync(opcion);
                }
                catch (HttpRequestException ex)
                {
                    Pantalla.Error(ex.Message);
                    if (ex.StatusCode == HttpStatusCode.Unauthorized) Pantalla.Aviso("Tendrás que volver a iniciar sesión.");
                }

                if (pausar) Pantalla.Pausa();
            }
        }

        #region Acceso (JWT)
        /// <summary>Devuelve false si el usuario quiere salir.</summary>
        private async Task<bool> PantallaAccesoAsync()
        {
            Pantalla.Titulo("MESALIBRE · Iniciar sesión");

            if (await api.ApiDisponibleAsync())
                Pantalla.Ok($"API conectada: {api.UrlBase}");
            else
                Pantalla.Error($"La API no responde en {api.UrlBase}. Arráncala antes de iniciar sesión.");

            Pantalla.Escribir();
            Pantalla.Escribir("  1. Iniciar sesión");
            Pantalla.Escribir("  2. Crear una cuenta");
            Pantalla.Escribir("  0. Salir");
            Pantalla.Escribir();

            switch (Pantalla.Leer("Opción"))
            {
                case "0":
                    Pantalla.Escribir("¡Hasta pronto!");
                    return false;
                case "1":
                    await AutenticarAsync(registro: false);
                    return true;
                case "2":
                    await AutenticarAsync(registro: true);
                    return true;
                default:
                    Pantalla.Error("Opción no válida.");
                    Pantalla.Pausa();
                    return true;
            }
        }

        private async Task AutenticarAsync(bool registro)
        {
            Pantalla.Escribir();
            if (registro) Pantalla.Info("Usuario de al menos 3 caracteres y contraseña de al menos 8.");

            string usuario = Pantalla.Leer("Usuario");
            string contrasena = Pantalla.LeerContrasena("Contraseña");

            try
            {
                TokenRespuesta token = registro
                    ? await api.RegistroAsync(usuario, contrasena)
                    : await api.LoginAsync(usuario, contrasena);

                Pantalla.Ok($"Hola, {token.NombreUsuario} ({token.Rol}). " +
                            $"Tu sesión caduca a las {token.Expira.ToLocalTime():HH:mm}.");
            }
            catch (HttpRequestException ex)
            {
                Pantalla.Error(ex.Message);
            }

            Pantalla.Pausa();
        }
        #endregion

        #region Menú
        private void MostrarMenu()
        {
            Pantalla.Titulo("MESALIBRE · Juegos de mesa");
            Pantalla.Info($"Sesión: {api.Sesion!.NombreUsuario} ({api.Sesion.Rol}) · " +
                          $"caduca a las {api.Sesion.Expira.ToLocalTime():HH:mm}");
            Pantalla.Escribir();

            Pantalla.Escribir("Elige una opción: ");
            Pantalla.Escribir("  1. Buscar juegos");
            Pantalla.Escribir("  2. Ver el detalle de un juego");
            Pantalla.Escribir("  3. Añadir un juego");
            Pantalla.Escribir("  4. Editar un juego");
            Pantalla.Escribir("  5. Eliminar un juego");
            Pantalla.Escribir("  6. Ver las categorías");
            Pantalla.Escribir("  7. Ver las mecánicas");
            Pantalla.Escribir(api.EsAdmin
                ? "  8. Importar el dataset de Kaggle (CSV)"
                : "  8. Importar el dataset de Kaggle (CSV)  [solo Admin]");
            Pantalla.Escribir("  9. Cerrar sesión");
            Pantalla.Escribir(" 10. Consultas en lenguaje natural (MCP)");
            Pantalla.Escribir("  0. Salir");
            Pantalla.Escribir();
        }

        /// <summary>Devuelve si hay que hacer pausa al terminar.</summary>
        private async Task<bool> EjecutarOpcionAsync(string opcion)
        {
            switch (opcion)
            {
                case "1": await BuscarJuegosAsync(); return false;   // tiene su propia navegación
                case "2": await VerDetalleAsync(); return true;
                case "3": await AnadirJuegoAsync(); return true;
                case "4": await EditarJuegoAsync(); return true;
                case "5": await EliminarJuegoAsync(); return true;
                case "6": await VerCatalogoAsync("Categorías", api.CategoriasAsync); return true;
                case "7": await VerCatalogoAsync("Mecánicas", api.MecanicasAsync); return true;
                case "8": await ImportarAsync(); return true;
                case "9":
                    api.CerrarSesion();
                    return false;
                case "10": await AsistenteMcpAsync(); return false;   // tiene su propio bucle de preguntas
                default:
                    Pantalla.Error("Opción no válida. Escribe un número del 0 al 10.");
                    return true;
            }
        }
        #endregion

        #region Consultar
        private async Task BuscarJuegosAsync()
        {
            Pantalla.Titulo("Buscar juegos");
            Pantalla.Info("Pulsa Enter para no filtrar por ese campo.");

            FiltroJuegos filtro = new()
            {
                Texto = NuloSiVacio(Pantalla.Leer("Texto en nombre o descripción")),
                Jugadores = Pantalla.LeerEnteroOpcional("Número de jugadores"),
                DuracionMaxima = Pantalla.LeerEnteroOpcional("Duración máxima (minutos)"),
                Categoria = NuloSiVacio(Pantalla.Leer("Categoría (nombre exacto, ver opción 6)")),
                Mecanica = NuloSiVacio(Pantalla.Leer("Mecánica (nombre exacto, ver opción 7)")),
                Orden = PedirOrden(),
                TamanoPagina = TamanoPagina
            };

            while (true)
            {
                ResultadoPaginado<JuegoDto> resultado = await api.BuscarAsync(filtro);

                Pantalla.Titulo("Resultados");
                if (resultado.Total == 0)
                {
                    Pantalla.Aviso("No hay juegos con esos filtros.");
                    Pantalla.Pausa();
                    return;
                }

                MostrarTabla(resultado.Elementos);
                Pantalla.Escribir();
                Pantalla.Info($"Página {resultado.Pagina} de {resultado.TotalPaginas} · {resultado.Total} juegos");
                Pantalla.Escribir("[S] siguiente · [A] anterior · [Id] ver detalle · [Enter] volver al menú");

                string accion = Pantalla.Leer("Acción").ToLowerInvariant();

                if (accion.Length == 0) return;

                if (accion == "s" && resultado.Pagina < resultado.TotalPaginas) filtro.Pagina++;
                else if (accion == "a" && resultado.Pagina > 1) filtro.Pagina--;
                else if (int.TryParse(accion, out int id))
                {
                    MostrarJuego(await api.ObtenerAsync(id));
                    Pantalla.Pausa();
                }
                else Pantalla.Aviso("No hay más páginas en esa dirección.");
            }
        }

        private static OrdenJuegos PedirOrden()
        {
            Pantalla.Escribir("Ordenar por: 1) Ranking  2) Valoración  3) Nombre  4) Complejidad  5) Año");
            return Pantalla.Leer("Orden [1]") switch
            {
                "2" => OrdenJuegos.Valoracion,
                "3" => OrdenJuegos.Nombre,
                "4" => OrdenJuegos.Complejidad,
                "5" => OrdenJuegos.AnioPublicacion,
                _ => OrdenJuegos.Ranking
            };
        }

        private async Task VerDetalleAsync()
        {
            Pantalla.Titulo("Detalle de un juego");
            int? id = PedirId();
            if (id is null) return;

            MostrarJuego(await api.ObtenerAsync(id.Value));
        }

        private static async Task VerCatalogoAsync(string titulo, Func<Task<List<string>>> obtener)
        {
            Pantalla.Titulo(titulo);
            List<string> nombres = await obtener();
            Pantalla.EnColumnas(nombres);
            Pantalla.Escribir();
            Pantalla.Info($"{nombres.Count} en total.");
        }
        #endregion

        #region Crear, editar, eliminar
        private async Task AnadirJuegoAsync()
        {
            Pantalla.Titulo("Añadir un juego");
            Pantalla.Info("Las categorías, mecánicas y diseñadores que no existan se crearán.");

            JuegoGuardarDto nuevo = FormularioJuego.Pedir(new JuegoGuardarDto());
            JuegoDto creado = await api.CrearAsync(nuevo);

            Pantalla.Ok($"Juego creado con Id {creado.Id}.");
            MostrarJuego(creado);
        }

        private async Task EditarJuegoAsync()
        {
            Pantalla.Titulo("Editar un juego");
            int? id = PedirId();
            if (id is null) return;

            JuegoDto actual = await api.ObtenerAsync(id.Value);
            Pantalla.Info($"Editando «{actual.Nombre}». Pulsa Enter para dejar cada dato como está.");

            JuegoGuardarDto cambios = FormularioJuego.Pedir(JuegoGuardarDto.DesdeJuego(actual));
            await api.ActualizarAsync(id.Value, cambios);

            Pantalla.Ok("Juego actualizado.");
            MostrarJuego(await api.ObtenerAsync(id.Value));
        }

        private async Task EliminarJuegoAsync()
        {
            Pantalla.Titulo("Eliminar un juego");
            int? id = PedirId();
            if (id is null) return;

            JuegoDto juego = await api.ObtenerAsync(id.Value);

            if (!Pantalla.Confirmar($"¿Seguro que quieres eliminar «{juego.Nombre}»?"))
            {
                Pantalla.Aviso("No se ha eliminado nada.");
                return;
            }

            await api.EliminarAsync(id.Value);
            Pantalla.Ok($"«{juego.Nombre}» eliminado.");
        }
        #endregion

        #region Importación
        private async Task ImportarAsync()
        {
            Pantalla.Titulo("Importar el dataset de Kaggle");

            if (!api.EsAdmin)
            {
                Pantalla.Error("Solo un usuario con rol Admin puede importar.");
                return;
            }

            Pantalla.Aviso("Se sustituirán TODOS los juegos por los del CSV (los cambios hechos a mano se pierden).");
            if (!Pantalla.Confirmar("¿Continuar?"))
            {
                Pantalla.Aviso("Importación cancelada.");
                return;
            }

            Pantalla.Info("Importando... (puede tardar unos segundos)");
            ResultadoImportacionDto r = await api.ImportarAsync();

            Pantalla.Ok($"Importación terminada en {r.Persistencia}:");
            Pantalla.Escribir($"  Juegos:       {r.Juegos}");
            Pantalla.Escribir($"  Categorías:   {r.Categorias}");
            Pantalla.Escribir($"  Mecánicas:    {r.Mecanicas}");
            Pantalla.Escribir($"  Diseñadores:  {r.Disenadores}");
            Pantalla.Escribir($"  Filas saltadas: {r.FilasSaltadas}");
            Pantalla.Escribir($"  Tiempo de lectura del CSV: {r.TiempoMs} ms");
        }
        #endregion

        #region MCP
        /// <summary>
        /// Conversación en lenguaje natural. La API enruta cada pregunta (reglas o LLM según Mcp__Enrutador)
        /// y llama a la tool del servidor MCP. Enter en blanco vuelve al menú.
        /// </summary>
        private async Task AsistenteMcpAsync()
        {
            Pantalla.Titulo("Consultas en lenguaje natural (MCP)");
            Pantalla.Info("Ejemplos: \"juegos de máximo 4 jugadores y 60 minutos\" · \"juegos entre 20 y 50 dólares\" ·");
            Pantalla.Info("          \"algo sencillo para niños de 8 años\" · \"¿qué categorías hay?\"");
            Pantalla.Info("Pulsa Enter sin escribir nada para volver al menú.");

            while (true)
            {
                Pantalla.Escribir();
                string pregunta = Pantalla.Leer("Tú");
                if (pregunta.Length == 0) return;

                Pantalla.Info("Pensando...");

                try
                {
                    RespuestaMcpDto respuesta = await api.PreguntarMcpAsync(pregunta);

                    Pantalla.Info($"Asistente [{respuesta.Origen}]:");
                    if (respuesta.EsError)
                    {
                        Pantalla.Aviso(respuesta.RespuestaLegible());
                        Logger.Aviso($"Pregunta MCP sin respuesta válida: \"{pregunta}\" → {respuesta.Respuesta}");
                    }
                    else
                    {
                        Pantalla.Escribir(respuesta.RespuestaLegible());
                        Logger.Info($"Pregunta MCP: \"{pregunta}\" → {respuesta.Origen}");
                    }
                }
                catch (HttpRequestException ex) when (ex.StatusCode != HttpStatusCode.Unauthorized)
                {
                    // El error se enseña y se puede seguir preguntando.
                    // Un 401 sí sale de aquí: EjecutarAsync lo muestra y pide iniciar sesión otra vez.
                    Logger.Error($"Ha habido un error con la pregunta MCP \"{pregunta}\"", ex);
                    Pantalla.Error(ex.Message);
                }
            }
        }
        #endregion

        #region Ayudantes
        private static int? PedirId()
        {
            int? id = Pantalla.LeerEnteroOpcional("Id del juego (Enter para volver)");
            if (id is null or < 1)
            {
                if (id is not null) Pantalla.Error("El Id debe ser mayor que 0.");
                return null;
            }
            return id;
        }

        private static void MostrarTabla(IReadOnlyList<JuegoDto> juegos)
        {
            Pantalla.Escribir($"{"Id",5}  {"Nombre",-38} {"Año",4}  {"Jug.",5}  {"Min.",7}  {"Nota",4}  {"Rank",5}");
            Pantalla.Escribir(new string('-', 80));

            foreach (JuegoDto j in juegos)
            {
                string ranking = j.RankingGeneral > 0 ? j.RankingGeneral.ToString() : "-";

                Pantalla.Escribir($"{j.Id,5}  {Pantalla.Cortar(j.Nombre, 38),-38} {j.AnioPublicacion?.ToString() ?? "-",4}  " +
                                  $"{j.Jugadores,5}  {j.Duracion,7}  {j.ValoracionMedia.ToString("0.0", Invariante),4}  {ranking,5}");
            }
        }

        private static void MostrarJuego(JuegoDto j)
        {
            Pantalla.Escribir();
            Pantalla.Ok($"{j.Nombre} ({j.AnioPublicacion?.ToString() ?? "año desconocido"})  · Id {j.Id}");
            Pantalla.Escribir(new string('-', 60));

            if (!string.IsNullOrWhiteSpace(j.Descripcion)) Pantalla.Escribir(j.Descripcion);
            Pantalla.Escribir();
            Pantalla.Escribir($"  Jugadores:    {j.Jugadores}");
            Pantalla.Escribir($"  Duración:     {j.Duracion} min");
            Pantalla.Escribir($"  Edad mínima:  {j.EdadMinima}+");
            Pantalla.Escribir($"  Complejidad:  {j.Complejidad.ToString("0.00", Invariante)} / 5");
            Pantalla.Escribir($"  Valoración:   {j.ValoracionMedia.ToString("0.00", Invariante)} ({j.NumValoraciones} votos)");
            Pantalla.Escribir($"  Ranking BGG:  {(j.RankingGeneral > 0 ? j.RankingGeneral.ToString() : "sin ranking")}");
            if (j.PrecioAmazon is decimal precio)
                Pantalla.Escribir($"  Amazon:       {precio.ToString("0.00", Invariante)} $");
            Pantalla.Escribir($"  Categorías:   {Lista(j.Categorias)}");
            Pantalla.Escribir($"  Mecánicas:    {Lista(j.Mecanicas)}");
            Pantalla.Escribir($"  Diseñadores:  {Lista(j.Disenadores)}");
            if (!string.IsNullOrWhiteSpace(j.Url)) Pantalla.Escribir($"  BGG:          {j.Url}");
        }

        private static string Lista(List<string> valores) => valores.Count == 0 ? "-" : string.Join(", ", valores);

        private static string? NuloSiVacio(string texto) => texto.Length == 0 ? null : texto;
        #endregion
    }
}

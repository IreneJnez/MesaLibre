// ------------------------------------------------------------
// Proyecto: MesaLibre
// Autora: Irene Jiménez Rubio - 2026
// ------------------------------------------------------------

using MesaLibre.Data.DataSets;
using MesaLibre.Data.Import;
using MesaLibre.Domain.Common;
using MesaLibre.Domain.Entidades;
using MesaLibre.Domain.Filtros;
using MesaLibre.Console.menu;



string rutaCsv = BuscarArchivo(Path.Combine("data", "boardgame-geek-dataset_organized.csv"));
DataSetJuegoRepository repo = new DataSetJuegoRepository();

await repo.ImportarAsync(new CsvJuegoImporter().Importar(rutaCsv));
Console.WriteLine($"Juegos en memoria: {await repo.ContarAsync()}");

FiltroJuegos filtro = new FiltroJuegos { Jugadores = 5, DuracionMaxima = 120, Orden = OrdenJuegos.Valoracion, TamanoPagina = 5 };
ResultadoPaginado<Juego> pagina = await repo.BuscarAsync(filtro);

Console.WriteLine($"Para 5 jugadores en menos de 2 h: {pagina.Total} juegos. Los 5 mejor valorados:");
foreach (Juego j in pagina.Elementos)
    Console.WriteLine($"  {j.Nombre} ({j.ValoracionMedia:0.00}) - {string.Join(", ", j.Categorias.Select(c => c.Nombre))}");
await new MenuPrincipal().EjecutarAsync();
// Sube carpeta a carpeta desde el ejecutable hasta encontrar el archivo
static string BuscarArchivo(string rutaRelativa)
{
    DirectoryInfo carpeta = new DirectoryInfo(AppContext.BaseDirectory);

    while (carpeta is not null)
    {
        string ruta = Path.Combine(carpeta.FullName, rutaRelativa);
        if (File.Exists(ruta))
            return ruta;

        carpeta = carpeta.Parent;
    }

    throw new FileNotFoundException($"No se encontró {rutaRelativa} en ninguna carpeta superior");

}



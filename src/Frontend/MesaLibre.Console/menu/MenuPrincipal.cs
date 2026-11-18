// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autora: Irene Jiménez Rubio - 2026
// // ------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using static System.Net.Mime.MediaTypeNames;

namespace MesaLibre.Console.menu
{
    public class MenuPrincipal
    {
        public async Task EjecutarAsync() {
            bool salir = false;
            while (!salir) {
                await MostrarMenu();
                string? opcion = System.Console.ReadLine();
                if (opcion == "0")
                {
                    System.Console.WriteLine("¡Hasta pronto!");
                    break;
                }
                    await EjecutarOpcionAsync(opcion);
                    

            }
            //await MostrarMenu();
        }
        private async Task MostrarMenu() {
            Pantalla.Titulo("MESALIBRE · Juegos de mesa");
            //await MostrarEstadoApiAsync();

            Pantalla.Escribir("Elige una opción: ");
            Pantalla.Escribir("  1. Buscar juegos");
            Pantalla.Escribir("  2. Ver el detalle de un juego");
            Pantalla.Escribir("  3. Añadir un juego");
            Pantalla.Escribir("  4. Editar un juego");
            Pantalla.Escribir("  5. Eliminar un juego");
            Pantalla.Escribir("  6. Ver las categorías");
            Pantalla.Escribir("  7. Ver las mecánicas");
            Pantalla.Escribir("  8. Volver a importar el CSV");
            Pantalla.Escribir("  0. Salir");
            Pantalla.Escribir();
        }

        private Task EjecutarOpcionAsync(string opcion)
        {
            return opcion switch
            {
                "1" => BuscarJuegosAsync(),
                "2" => VerDetalleAsync(),
                "3" => AnadirJuegoAsync(),
                "4" => EditarJuegoAsync(),
                "5" => EliminarJuegoAsync(),
                "6" => VerCatalogoAsync(),
                "7" => VerCatalogoAsync(),
                "8" => ReimportarAsync(),
                _ => OpcionNoValida()
            };
        }

        private static Task OpcionNoValida()
        {
            Pantalla.Error("Opción no válida. Escribe un número del 0 al 8.");
            return Task.CompletedTask;
        }
        private static Task BuscarJuegosAsync() { return Task.CompletedTask;
        }
        private static Task VerDetalleAsync() { return Task.CompletedTask;
        }
        private static Task AnadirJuegoAsync() { return Task.CompletedTask;
        }
        private static Task EditarJuegoAsync() { return Task.CompletedTask;
        }
        private static Task EliminarJuegoAsync() { return Task.CompletedTask;
        }
        private static Task VerCatalogoAsync() { return Task.CompletedTask; }
        private static Task ReimportarAsync() { return Task.CompletedTask; }

    }
}

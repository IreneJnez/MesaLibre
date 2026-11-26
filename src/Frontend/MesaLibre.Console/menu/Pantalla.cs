// // ------------------------------------------------------------
// // Proyecto: MesaLibre
// // Autores: Irene Jiménez Rubio y Francisco Javier Carrillo Carrillo - 2026
// // ------------------------------------------------------------

using System.Globalization;
using System.Text;

namespace MesaLibre.Console.menu
{
    /// <summary>
    /// Todo lo que escribe o lee del terminal está aquí, para que el menú quede limpio.
    /// OJO: el espacio de nombres del proyecto se llama MesaLibre.Console, así que dentro de él
    /// "Console" apunta al espacio de nombres y no a la clase. Por eso se escribe System.Console.
    /// </summary>
    internal static class Pantalla
    {
        private static readonly CultureInfo Invariante = CultureInfo.InvariantCulture;

        public static void Iniciar()
        {
            System.Console.OutputEncoding = Encoding.UTF8;   // para las tildes y la ñ
            System.Console.InputEncoding = Encoding.UTF8;
        }

        // -------------- Salida ---------------------------------------------
        public static void Limpiar()
        {
            try { System.Console.Clear(); }
            catch (IOException) { /* salida redirigida: no se puede limpiar */ }
        }

        public static void Titulo(string texto)
        {
            Limpiar();
            string linea = new string('=', Math.Max(texto.Length + 4, 40));
            System.Console.WriteLine(linea);
            System.Console.WriteLine($"  {texto}");
            System.Console.WriteLine(linea);
            System.Console.WriteLine();
        }

        public static void Escribir(string texto = "") => System.Console.WriteLine(texto);

        public static void Info(string texto) => Color(ConsoleColor.Cyan, texto);

        public static void Ok(string texto) => Color(ConsoleColor.Green, texto);

        public static void Aviso(string texto) => Color(ConsoleColor.Yellow, texto);

        public static void Error(string texto) => Color(ConsoleColor.Red, texto);

        private static void Color(ConsoleColor color, string texto)
        {
            ConsoleColor anterior = System.Console.ForegroundColor;
            System.Console.ForegroundColor = color;
            System.Console.WriteLine(texto);
            System.Console.ForegroundColor = anterior;
        }

        public static void Pausa()
        {
            System.Console.WriteLine();
            System.Console.Write("Pulsa Enter para continuar...");
            LeerLinea();
        }

        /// <summary>Recorta un texto largo para que quepa en una columna.</summary>
        public static string Cortar(string? texto, int ancho)
        {
            texto ??= string.Empty;
            return texto.Length <= ancho ? texto : texto[..(ancho - 1)] + "…";
        }

        /// <summary>Escribe una lista de nombres en columnas (para categorías y mecánicas).</summary>
        public static void EnColumnas(IReadOnlyList<string> nombres, int columnas = 3, int ancho = 28)
        {
            for (int i = 0; i < nombres.Count; i += columnas)
            {
                StringBuilder linea = new();
                for (int c = 0; c < columnas && i + c < nombres.Count; c++)
                    linea.Append(Cortar(nombres[i + c], ancho - 1).PadRight(ancho));
                System.Console.WriteLine(linea.ToString().TrimEnd());
            }
        }

        // -------------- Entrada --------------------------------------------
        /// <summary>Lee una línea. Devuelve "" si el usuario solo pulsa Enter.</summary>
        public static string Leer(string pregunta)
        {
            System.Console.Write($"{pregunta}: ");
            return LeerLinea().Trim();
        }

        /// <summary>
        /// ReadLine devuelve null cuando la entrada se cierra (Ctrl+Z, o entrada redirigida que se acaba).
        /// Sin esto, los menús se quedarían en un bucle infinito leyendo líneas vacías.
        /// </summary>
        private static string LeerLinea()
        {
            string? linea = System.Console.ReadLine();
            if (linea is null)
            {
                System.Console.WriteLine();
                System.Console.WriteLine("Entrada cerrada. ¡Hasta pronto!");
                Environment.Exit(0);
            }
            return linea;
        }

        /// <summary>Texto obligatorio. Si hay valor actual, Enter lo conserva.</summary>
        public static string LeerTexto(string pregunta, string? actual = null)
        {
            while (true)
            {
                string texto = Leer(ConActual(pregunta, actual));
                if (texto.Length > 0) return texto;
                if (!string.IsNullOrEmpty(actual)) return actual;
                Error("  Este dato es obligatorio.");
            }
        }

        /// <summary>Texto opcional. Enter lo deja como estaba (o vacío); "-" lo borra.</summary>
        public static string? LeerTextoOpcional(string pregunta, string? actual = null)
        {
            string aviso = string.IsNullOrEmpty(actual) ? pregunta : $"{ConActual(pregunta, actual)} (- para borrar)";
            string texto = Leer(aviso);

            if (texto == "-") return null;
            if (texto.Length == 0) return string.IsNullOrEmpty(actual) ? null : actual;
            return texto;
        }

        /// <summary>Número entero opcional. Enter lo deja como estaba; "-" lo borra.</summary>
        public static int? LeerEnteroOpcional(string pregunta, int? actual = null)
        {
            while (true)
            {
                string texto = Leer(actual.HasValue ? $"{ConActual(pregunta, actual.Value.ToString())} (- para borrar)" : pregunta);

                if (texto == "-") return null;
                if (texto.Length == 0) return actual;
                if (int.TryParse(texto, NumberStyles.Integer, Invariante, out int valor)) return valor;
                Error("  Escribe un número entero.");
            }
        }

        /// <summary>Número entero obligatorio dentro de un rango. Enter conserva el valor actual.</summary>
        public static int LeerEntero(string pregunta, int actual, int minimo, int maximo)
        {
            // Si el valor actual cae fuera del rango (p. ej. el mínimo subió), se ajusta
            actual = Math.Clamp(actual, minimo, maximo);

            while (true)
            {
                string texto = Leer($"{ConActual(pregunta, actual.ToString())} ({minimo}-{maximo})");

                if (texto.Length == 0) return actual;
                if (int.TryParse(texto, NumberStyles.Integer, Invariante, out int valor) && valor >= minimo && valor <= maximo)
                    return valor;
                Error($"  Escribe un número entero entre {minimo} y {maximo}.");
            }
        }

        /// <summary>Número decimal dentro de un rango (acepta coma o punto). Enter conserva el valor actual.</summary>
        public static double LeerDecimal(string pregunta, double actual, double minimo, double maximo)
        {
            while (true)
            {
                string texto = Leer($"{ConActual(pregunta, actual.ToString("0.##", Invariante))} ({minimo}-{maximo})");

                if (texto.Length == 0) return actual;
                if (double.TryParse(texto.Replace(',', '.'), NumberStyles.Float, Invariante, out double valor) &&
                    valor >= minimo && valor <= maximo)
                    return valor;
                Error($"  Escribe un número entre {minimo} y {maximo}.");
            }
        }

        /// <summary>Lista separada por comas. Enter conserva la actual; "-" la vacía.</summary>
        public static List<string> LeerLista(string pregunta, IReadOnlyList<string>? actual = null)
        {
            actual ??= new List<string>();
            string texto = Leer(actual.Count == 0 ? $"{pregunta} (separadas por comas)" : $"{pregunta} [{Cortar(string.Join(", ", actual), 60)}] (- para vaciar)");

            if (texto == "-") return new List<string>();
            if (texto.Length == 0) return actual.ToList();

            return texto.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
        }

        /// <summary>Lee una contraseña mostrando * en vez de los caracteres.</summary>
        public static string LeerContrasena(string pregunta)
        {
            System.Console.Write($"{pregunta}: ");

            // Si la entrada está redirigida (no es un teclado), ReadKey no funciona
            if (System.Console.IsInputRedirected)
                return LeerLinea();

            StringBuilder contrasena = new();
            while (true)
            {
                ConsoleKeyInfo tecla = System.Console.ReadKey(intercept: true);

                if (tecla.Key == ConsoleKey.Enter)
                {
                    System.Console.WriteLine();
                    return contrasena.ToString();
                }

                if (tecla.Key == ConsoleKey.Backspace)
                {
                    if (contrasena.Length > 0)
                    {
                        contrasena.Length--;
                        System.Console.Write("\b \b");
                    }
                }
                else if (!char.IsControl(tecla.KeyChar))
                {
                    contrasena.Append(tecla.KeyChar);
                    System.Console.Write('*');
                }
            }
        }

        public static bool Confirmar(string pregunta)
        {
            string texto = Leer($"{pregunta} (s/n)").ToLowerInvariant();
            return texto is "s" or "si" or "sí" or "y" or "yes";
        }

        private static string ConActual(string pregunta, string? actual) =>
            string.IsNullOrEmpty(actual) ? pregunta : $"{pregunta} [{actual}]";
    }
}
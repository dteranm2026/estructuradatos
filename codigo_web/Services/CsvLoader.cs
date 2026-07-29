using System.Globalization;
using BankQueueSimuladorBlazor.Models;

namespace BankQueueSimuladorBlazor.Services;

public static class CsvLoader
{
    /// <summary>
    /// Carga clientes desde un CSV con formato:
    ///   DNI,Edad,Categoria,HoraLlegada
    /// Ejemplo:
    ///   45678912,72,Preferente,08:05:23
    ///
    /// NOTA DE DISEÑO: la lista devuelta es solo un "buffer" temporal de
    /// carga cronológica (staging area), NO es una de las 3 colas de
    /// atención del banco. Las colas de atención (Preferente / Prioritaria
    /// / General) usan siempre ColaSimplementeEnlazada, tal como exige
    /// el requerimiento de estructuras de datos "desde cero".
    /// Aquí usamos List&lt;T&gt; únicamente porque es una carga masiva de
    /// archivo (I/O), no forma parte de la lógica de colas del banco.
    /// </summary>
    public static List<Cliente> Cargar(string rutaArchivo)
    {
        if (!File.Exists(rutaArchivo))
            throw new FileNotFoundException($"No se encontró el archivo CSV: {rutaArchivo}");

        var clientes = new List<Cliente>();
        var lineas = File.ReadAllLines(rutaArchivo);

        for (int i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i].Trim();
            if (string.IsNullOrWhiteSpace(linea)) continue;
            if (i == 0 && linea.StartsWith("DNI", StringComparison.OrdinalIgnoreCase)) continue; // cabecera

            var campos = linea.Split(',');
            if (campos.Length < 4) continue;

            try
            {
                var dni = campos[0].Trim();
                var edad = int.Parse(campos[1].Trim(), CultureInfo.InvariantCulture);
                var categoria = Enum.Parse<Categoria>(campos[2].Trim(), ignoreCase: true);
                var horaLlegada = ParsearHora(campos[3].Trim());

                clientes.Add(new Cliente
                {
                    DNI = dni,
                    Edad = edad,
                    Categoria = categoria,
                    HoraLlegada = horaLlegada
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[CSV] Línea {i + 1} inválida, se omite: {ex.Message}");
            }
        }

        // Orden cronológico de llegada: imprescindible para simular el reloj.
        clientes.Sort((a, b) => a.HoraLlegada.CompareTo(b.HoraLlegada));
        return clientes;
    }

    private static DateTime ParsearHora(string texto)
    {
        // Soporta "HH:mm:ss" puro o una fecha/hora completa (ISO, etc.).
        if (DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fechaCompleta))
            return fechaCompleta;

        if (TimeSpan.TryParse(texto, CultureInfo.InvariantCulture, out var horaSolamente))
            return DateTime.Today.Add(horaSolamente);

        throw new FormatException($"Formato de hora no reconocido: '{texto}'");
    }

    /// <summary>
    /// Genera un CSV de demostración/pruebas de carga (soporta miles de filas).
    /// </summary>
    public static void GenerarCsvDemo(string ruta, int cantidad, Random rng)
    {
        var directorio = Path.GetDirectoryName(ruta);
        if (!string.IsNullOrEmpty(directorio)) Directory.CreateDirectory(directorio);

        using var writer = new StreamWriter(ruta, append: false);
        writer.WriteLine("DNI,Edad,Categoria,HoraLlegada");

        var hora = DateTime.Today.AddHours(8); // apertura del banco: 08:00:00
        for (int i = 0; i < cantidad; i++)
        {
            hora = hora.AddSeconds(rng.Next(1, 6)); // llegadas cada 1-5s en promedio
            var edad = rng.Next(16, 90);

            Categoria categoria = edad >= 60
                ? Categoria.Preferente
                : rng.NextDouble() < 0.15
                    ? Categoria.Prioritaria
                    : Categoria.General;

            var dni = rng.Next(10_000_000, 99_999_999).ToString(CultureInfo.InvariantCulture);
            writer.WriteLine($"{dni},{edad},{categoria},{hora:HH:mm:ss}");
        }
    }
}

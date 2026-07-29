using BankQueueSimuladorBlazor.Models;

namespace BankQueueSimuladorBlazor.Services;

/// <summary>
/// EXTENSIÓN OPCIONAL: Análisis de sensibilidad.
///
/// Ejecuta la simulación en modo "headless" (sin dashboard, a máxima
/// velocidad) variando parámetros configurables — el ratio de equidad X:1
/// y la cantidad de cajas — y compara las métricas resultantes (TME por
/// categoría, clientes atendidos) para cada combinación.
///
/// Útil para responder preguntas como: "¿Qué pasa con el TME de la Cola
/// General si en vez de 2:1 usamos 4:1?" o "¿Vale la pena abrir una 4ta caja?"
/// </summary>
public static class AnalisisSensibilidad
{
    public record Resultado(
        int RatioX,
        int NumCajas,
        TimeSpan TmePreferente,
        TimeSpan TmePrioritaria,
        TimeSpan TmeGeneral,
        int ClientesAtendidos,
        TimeSpan DuracionSimulada);

    /// <summary>
    /// Corre una simulación completa (hasta que se atienda a todos los
    /// clientes del CSV) por cada combinación de (ratio, numCajas).
    /// </summary>
    public static List<Resultado> Ejecutar(
        string rutaCsv,
        IEnumerable<int> ratios,
        IEnumerable<int> cantidadesCajas,
        int? semilla = null,
        Action<string>? progreso = null)
    {
        var resultados = new List<Resultado>();

        foreach (var numCajas in cantidadesCajas)
        {
            foreach (var ratio in ratios)
            {
                progreso?.Invoke($"Simulando: {ratio}:1 con {numCajas} caja(s)...");

                var engine = new SimulationEngine(
                    rutaCsv,
                    numCajasTotal: numCajas,
                    cajasActivasIniciales: numCajas,
                    ratioEquidad: ratio,
                    semillaRng: semilla);

                // Avanzamos a "máxima velocidad" (30s simulados por paso) hasta
                // que la simulación termine. Límite de seguridad para evitar
                // bucles infinitos ante datos corruptos.
                const int pasosMaximos = 200_000;
                int pasos = 0;
                while (!engine.Finalizado && pasos < pasosMaximos)
                {
                    engine.Tick(TimeSpan.FromSeconds(30));
                    pasos++;
                }

                resultados.Add(new Resultado(
                    ratio,
                    numCajas,
                    engine.Estadisticas[Categoria.Preferente].TME,
                    engine.Estadisticas[Categoria.Prioritaria].TME,
                    engine.Estadisticas[Categoria.General].TME,
                    engine.TotalClientesAtendidos,
                    engine.TiempoTranscurrido));
            }
        }

        return resultados;
    }

    /// <summary>Exporta los resultados del análisis a un CSV para graficar/comparar externamente.</summary>
    public static void ExportarCsv(IEnumerable<Resultado> resultados, string rutaSalida)
    {
        var directorio = Path.GetDirectoryName(rutaSalida);
        if (!string.IsNullOrEmpty(directorio)) Directory.CreateDirectory(directorio);

        using var writer = new StreamWriter(rutaSalida, append: false);
        writer.WriteLine("RatioX,NumCajas,TME_Preferente_seg,TME_Prioritaria_seg,TME_General_seg,ClientesAtendidos,DuracionSimuladaMin");

        foreach (var r in resultados)
        {
            writer.WriteLine(string.Join(",",
                r.RatioX,
                r.NumCajas,
                r.TmePreferente.TotalSeconds.ToString("F1"),
                r.TmePrioritaria.TotalSeconds.ToString("F1"),
                r.TmeGeneral.TotalSeconds.ToString("F1"),
                r.ClientesAtendidos,
                r.DuracionSimulada.TotalMinutes.ToString("F1")));
        }
    }
}

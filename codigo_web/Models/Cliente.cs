namespace BankQueueSimuladorBlazor.Models;

/// <summary>
/// Representa a un cliente del banco. Es el "Valor" que viajará dentro
/// de cada Nodo de nuestras colas simplemente enlazadas.
/// </summary>
public class Cliente
{
    public string DNI { get; init; } = string.Empty;
    public int Edad { get; init; }
    public Categoria Categoria { get; init; }

    /// <summary>Hora programada de llegada (leída del CSV).</summary>
    public DateTime HoraLlegada { get; init; }

    /// <summary>Momento real (reloj de simulación) en que ingresó a su cola de atención.</summary>
    public DateTime? HoraIngresoCola { get; set; }

    /// <summary>Momento en que una caja comenzó a atenderlo.</summary>
    public DateTime? HoraInicioAtencion { get; set; }

    /// <summary>
    /// Tiempo de espera "en vivo": si aún no lo atienden, se calcula contra
    /// el reloj actual de la simulación; si ya lo atendieron, queda fijo.
    /// O(1): solo resta dos DateTime, sin recorrer ninguna estructura.
    /// </summary>
    public TimeSpan TiempoEspera(DateTime ahora)
    {
        if (HoraIngresoCola is null) return TimeSpan.Zero;
        var referencia = HoraInicioAtencion ?? ahora;
        var espera = referencia - HoraIngresoCola.Value;
        return espera < TimeSpan.Zero ? TimeSpan.Zero : espera;
    }

    public override string ToString() => $"{DNI} ({Edad}a) [{Categoria}]";
}

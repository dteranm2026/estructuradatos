namespace BankQueueSimuladorBlazor.Models;

public enum EstadoCaja
{
    Disponible,
    Atendiendo,
    FueraDeServicio
}

/// <summary>
/// Representa una caja/ventanilla física de atención del banco.
/// </summary>
public class Caja
{
    public int Id { get; }
    public EstadoCaja Estado { get; set; } = EstadoCaja.Disponible;
    public Cliente? ClienteActual { get; private set; }
    public TimeSpan TiempoRestante { get; private set; }
    public TimeSpan DuracionAtencionOriginal { get; private set; }

    // --- Métricas de utilización ---
    public TimeSpan TiempoActivoAcumulado { get; private set; } = TimeSpan.Zero;
    public int ClientesAtendidos { get; private set; }

    public Caja(int id) => Id = id;

    /// <summary>Avanza el reloj interno de la caja "delta" tiempo simulado.</summary>
    public Cliente? Tick(TimeSpan delta)
    {
        if (Estado != EstadoCaja.Atendiendo || ClienteActual is null)
            return null;

        TiempoActivoAcumulado += delta;
        TiempoRestante -= delta;

        if (TiempoRestante > TimeSpan.Zero)
            return null;

        // Atención finalizada en este tick.
        var clienteFinalizado = ClienteActual;
        ClienteActual = null;
        Estado = EstadoCaja.Disponible;
        TiempoRestante = TimeSpan.Zero;
        ClientesAtendidos++;
        return clienteFinalizado;
    }

    public void AsignarCliente(Cliente cliente, TimeSpan duracionAtencion, DateTime ahora)
    {
        ClienteActual = cliente;
        cliente.HoraInicioAtencion = ahora;
        DuracionAtencionOriginal = duracionAtencion;
        TiempoRestante = duracionAtencion;
        Estado = EstadoCaja.Atendiendo;
    }

    /// <summary>
    /// Saca de servicio la caja. Si estaba atendiendo a alguien, ese cliente
    /// se "libera" (se devuelve) para que el motor de simulación decida
    /// reinsertarlo en su cola de origen. Así no se pierde a nadie ante un fallo.
    /// </summary>
    public Cliente? SacarDeServicio()
    {
        Cliente? liberado = null;
        if (Estado == EstadoCaja.Atendiendo && ClienteActual is not null)
        {
            liberado = ClienteActual;
            liberado.HoraInicioAtencion = null; // vuelve a estar "esperando"
            ClienteActual = null;
        }

        Estado = EstadoCaja.FueraDeServicio;
        TiempoRestante = TimeSpan.Zero;
        return liberado;
    }

    public void PonerEnServicio()
    {
        if (Estado == EstadoCaja.FueraDeServicio)
            Estado = EstadoCaja.Disponible;
    }

    public double PorcentajeUtilizacion(TimeSpan tiempoTotalSimulacion)
    {
        if (tiempoTotalSimulacion <= TimeSpan.Zero) return 0;
        var pct = TiempoActivoAcumulado.TotalSeconds / tiempoTotalSimulacion.TotalSeconds * 100.0;
        return Math.Clamp(pct, 0, 100);
    }

    /// <summary>
    /// Porcentaje de la atención actual ya transcurrido (0-100), usado para
    /// pintar la barra de progreso de la caja en el dashboard.
    /// </summary>
    public double PorcentajeProgresoAtencion()
    {
        if (Estado != EstadoCaja.Atendiendo || DuracionAtencionOriginal <= TimeSpan.Zero)
            return 0;

        var transcurrido = DuracionAtencionOriginal - TiempoRestante;
        var pct = transcurrido.TotalSeconds / DuracionAtencionOriginal.TotalSeconds * 100.0;
        return Math.Clamp(pct, 0, 100);
    }
}

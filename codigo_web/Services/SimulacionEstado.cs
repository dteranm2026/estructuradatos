using BankQueueSimuladorBlazor.DataStructures;
using BankQueueSimuladorBlazor.Models;

namespace BankQueueSimuladorBlazor.Services;

/// <summary>
/// Servicio "Scoped" (uno por sesión/circuito de Blazor) que posee la
/// instancia ACTUAL del motor de simulación. Existe para que el Dashboard
/// y la pestaña de Reportería vean siempre la misma simulación en vivo,
/// en lugar de que cada página cree su propio motor por separado.
///
/// El temporizador que avanza la simulación vive aquí (no en cada página),
/// así sigue corriendo aunque el usuario esté navegando por Reportería.
/// </summary>
public class SimulacionEstado : IDisposable
{
    public SimulationEngine? Engine { get; private set; }
    public bool Pausado { get; private set; }
    public TimeSpan VelocidadTick { get; private set; } = TimeSpan.FromSeconds(5);
    public bool ModoDinamico { get; private set; }
    public string? MensajeError { get; private set; }
    public string RutaCsvActual { get; private set; } = "";
    public List<string> Alertas { get; } = new();

    /// <summary>Se dispara cada vez que el estado cambia, para que las páginas suscritas se re-rendericen.</summary>
    public event Action? OnCambio;

    private System.Timers.Timer? _timer;

    public void Iniciar(string rutaCsv, bool modoDinamico)
    {
        MensajeError = null;
        RutaCsvActual = rutaCsv;
        ModoDinamico = modoDinamico;

        try
        {
            Engine = modoDinamico
                ? new SimulationEngine(rutaCsv, numCajasTotal: 5, cajasActivasIniciales: 2, ratioEquidad: 2, semillaRng: 7)
                : new SimulationEngine(rutaCsv, numCajasTotal: 3, cajasActivasIniciales: 3, ratioEquidad: 2, semillaRng: 7);

            Engine.AsignacionDinamicaActiva = modoDinamico;
            Pausado = false;
            ActualizarAlertas();
        }
        catch (Exception ex)
        {
            MensajeError = $"No se pudo cargar el CSV: {ex.Message}";
            Engine = null;
        }

        _timer ??= CrearTimer();
        Notificar();
    }

    private System.Timers.Timer CrearTimer()
    {
        var t = new System.Timers.Timer(400);
        t.Elapsed += (_, _) =>
        {
            if (Engine is null || Pausado) return;
            Engine.Tick(VelocidadTick);
            ActualizarAlertas();
            Notificar();
        };
        t.AutoReset = true;
        t.Start();
        return t;
    }

    public void TogglePausa()
    {
        Pausado = !Pausado;
        Notificar();
    }

    public void Paso(TimeSpan delta)
    {
        Engine?.Tick(delta);
        ActualizarAlertas();
        Notificar();
    }

    public void InyectarRafaga()
    {
        Engine?.InyectarRafaga(Categoria.Preferente, 15);
        Notificar();
    }

    public void CambiarVelocidad(TimeSpan velocidad)
    {
        VelocidadTick = velocidad;
        Notificar();
    }

    public void ToggleCaja(int idCaja)
    {
        Engine?.ToggleFueraDeServicio(idCaja);
        Notificar();
    }

    private void ActualizarAlertas()
    {
        Alertas.Clear();
        if (Engine is null) return;

        void Revisar(string nombre, ColaSimplementeEnlazada<Cliente> cola)
        {
            if (cola.Cantidad >= 15)
                Alertas.Add($"La cola {nombre} tiene {cola.Cantidad} clientes esperando.");

            var maxEspera = TimeSpan.Zero;
            foreach (var c in cola)
            {
                var espera = c.TiempoEspera(Engine.Reloj);
                if (espera > maxEspera) maxEspera = espera;
            }

            if (maxEspera >= TimeSpan.FromMinutes(5))
                Alertas.Add($"Un cliente de {nombre} lleva esperando {FormatoTiempo(maxEspera)}.");
        }

        Revisar("Preferente", Engine.ColaPreferente);
        Revisar("Prioritaria", Engine.ColaPrioritaria);
        Revisar("General", Engine.ColaGeneral);

        var cajasFuera = Engine.Cajas.Count(c => c.Estado == EstadoCaja.FueraDeServicio);
        if (cajasFuera > 0 && !ModoDinamico)
            Alertas.Add($"{cajasFuera} caja(s) fuera de servicio: capacidad reducida.");
    }

    private static string FormatoTiempo(TimeSpan t) =>
        t.TotalHours >= 1 ? t.ToString(@"hh\:mm\:ss") : t.ToString(@"mm\:ss");

    private void Notificar() => OnCambio?.Invoke();

    public void Dispose()
    {
        _timer?.Stop();
        _timer?.Dispose();
    }
}

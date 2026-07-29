using BankQueueSimuladorBlazor.DataStructures;
using BankQueueSimuladorBlazor.Models;

namespace BankQueueSimuladorBlazor.Services;

/// <summary>
/// Acumulador simple de estadísticas de espera por categoría.
/// Se actualiza en O(1) cada vez que un cliente COMIENZA a ser atendido
/// (momento en el que su tiempo de espera queda definitivamente fijado).
/// </summary>
public class EstadisticaCategoria
{
    public int ClientesAtendidos { get; private set; }
    public TimeSpan SumaEsperas { get; private set; } = TimeSpan.Zero;
    public TimeSpan EsperaMaxima { get; private set; } = TimeSpan.Zero;

    public TimeSpan TME => ClientesAtendidos == 0
        ? TimeSpan.Zero
        : TimeSpan.FromSeconds(SumaEsperas.TotalSeconds / ClientesAtendidos);

    public void Registrar(TimeSpan espera)
    {
        ClientesAtendidos++;
        SumaEsperas += espera;
        if (espera > EsperaMaxima) EsperaMaxima = espera;
    }
}

/// <summary>
/// Motor central de la simulación. Orquesta:
///  - El reloj de simulación.
///  - El ingreso cronológico de clientes desde el buffer del CSV hacia
///    sus respectivas colas (ColaSimplementeEnlazada).
///  - La asignación de clientes a cajas libres vía EquidadDispatcher.
///  - Las métricas en vivo (TME por categoría, utilización de cajas).
/// </summary>
public class SimulationEngine
{
    // --- Las 3 colas oficiales del banco (estructuras "desde cero") ---
    public ColaSimplementeEnlazada<Cliente> ColaPreferente { get; } = new();
    public ColaSimplementeEnlazada<Cliente> ColaPrioritaria { get; } = new();
    public ColaSimplementeEnlazada<Cliente> ColaGeneral { get; } = new();

    public List<Caja> Cajas { get; }
    public EquidadDispatcher Dispatcher { get; }

    public DateTime Reloj { get; private set; }
    public DateTime HoraApertura { get; }
    public TimeSpan TiempoTranscurrido => Reloj - HoraApertura;

    public Dictionary<Categoria, EstadisticaCategoria> Estadisticas { get; } = new()
    {
        [Categoria.Preferente] = new EstadisticaCategoria(),
        [Categoria.Prioritaria] = new EstadisticaCategoria(),
        [Categoria.General] = new EstadisticaCategoria(),
    };

    public int TotalClientesCargados { get; private set; }
    public int TotalClientesAtendidos { get; private set; }

    // ── Historial de TME para graficar su evolución en el dashboard ──
    // Es un buffer de tamaño fijo SOLO para visualización (no es una de
    // las 3 colas de atención del banco), por eso usamos List<double>.
    private const int CapacidadHistorial = 40;
    private readonly List<double> _historialPreferente = new();
    private readonly List<double> _historialPrioritaria = new();
    private readonly List<double> _historialGeneral = new();

    public IReadOnlyList<double> HistorialTmePreferente => _historialPreferente;
    public IReadOnlyList<double> HistorialTmePrioritaria => _historialPrioritaria;
    public IReadOnlyList<double> HistorialTmeGeneral => _historialGeneral;

    /// <summary>Buffer temporal de llegada cronológica (staging). No es una cola de atención.</summary>
    private readonly List<Cliente> _pendientesPorLlegar;
    private int _punteroSiguienteLlegada; // índice del próximo cliente a ingresar (avance O(1) amortizado)

    private readonly Random _rng;
    public TimeSpan DuracionAtencionMin { get; set; } = TimeSpan.FromSeconds(20);
    public TimeSpan DuracionAtencionMax { get; set; } = TimeSpan.FromSeconds(90);

    // ── EXTENSIÓN OPCIONAL: Asignación dinámica de cajas según demanda por franja ──
    // La idea: no todas las cajas arrancan activas. Cada "franja" de tiempo
    // (por defecto cada 5 min simulados) se revisa la carga (clientes
    // esperando por caja activa) y se decide activar una caja de reserva o
    // desactivar una que esté ociosa. Nunca se interrumpe una atención en
    // curso: solo se desactivan cajas en estado Disponible.
    public bool AsignacionDinamicaActiva { get; set; } = false;
    public TimeSpan IntervaloFranja { get; set; } = TimeSpan.FromMinutes(5);
    public double UmbralActivacionPorCaja { get; set; } = 8.0;   // clientes esperando por caja activa
    public int MinimoCajasActivas { get; set; } = 1;
    private DateTime _ultimaRevisionFranja;

    public SimulationEngine(
        string rutaCsv,
        int numCajasTotal = 3,
        int? cajasActivasIniciales = null,
        int ratioEquidad = 2,
        int? semillaRng = null)
    {
        _pendientesPorLlegar = CsvLoader.Cargar(rutaCsv);
        TotalClientesCargados = _pendientesPorLlegar.Count;

        HoraApertura = _pendientesPorLlegar.Count > 0
            ? _pendientesPorLlegar[0].HoraLlegada
            : DateTime.Today.AddHours(8);

        Reloj = HoraApertura;
        _ultimaRevisionFranja = Reloj;

        int cajasActivas = Math.Clamp(cajasActivasIniciales ?? numCajasTotal, 1, numCajasTotal);

        Cajas = Enumerable.Range(1, numCajasTotal).Select(id => new Caja(id)).ToList();
        // Las cajas que exceden el número de "activas iniciales" arrancan
        // como reserva (Fuera de Servicio) hasta que la demanda las active.
        for (int i = cajasActivas; i < Cajas.Count; i++)
            Cajas[i].SacarDeServicio();

        Dispatcher = new EquidadDispatcher(ratioEquidad);
        _rng = semillaRng.HasValue ? new Random(semillaRng.Value) : new Random();
    }

    public bool QuedanLlegadasPendientes => _punteroSiguienteLlegada < _pendientesPorLlegar.Count;
    public bool TodasLasColasVacias => ColaPreferente.EstaVacia && ColaPrioritaria.EstaVacia && ColaGeneral.EstaVacia;
    public bool Finalizado => !QuedanLlegadasPendientes && TodasLasColasVacias
                               && Cajas.All(c => c.Estado != EstadoCaja.Atendiendo);

    /// <summary>
    /// Avanza la simulación "delta" tiempo simulado (p.ej. 1 segundo o 1 minuto).
    /// Orden de operaciones en cada tick:
    ///   1) Avanzar el reloj.
    ///   2) Ingresar a las colas los clientes cuya HoraLlegada ya se cumplió.
    ///   3) Avanzar el trabajo de las cajas ocupadas (pueden liberarse).
    ///   4) Asignar clientes de las colas a las cajas que quedaron libres.
    /// </summary>
    public void Tick(TimeSpan delta)
    {
        Reloj += delta;

        ProcesarLlegadas();
        ProcesarCajasOcupadas(delta);
        AsignarCajasLibres();
        RevisarDemandaDinamica();
        RegistrarHistorial();
    }

    /// <summary>
    /// EXTENSIÓN OPCIONAL: cada "franja" de tiempo evalúa la carga del banco
    /// (clientes esperando / cajas activas) y activa o desactiva cajas de
    /// reserva en consecuencia. Complejidad O(numCajas), trivial frente al
    /// tamaño de las colas.
    /// </summary>
    private void RevisarDemandaDinamica()
    {
        if (!AsignacionDinamicaActiva) return;
        if (Reloj - _ultimaRevisionFranja < IntervaloFranja) return;
        _ultimaRevisionFranja = Reloj;

        int totalEsperando = ColaPreferente.Cantidad + ColaPrioritaria.Cantidad + ColaGeneral.Cantidad;
        int cajasActivas = Cajas.Count(c => c.Estado != EstadoCaja.FueraDeServicio);
        if (cajasActivas == 0) cajasActivas = 1;

        double cargaPorCaja = (double)totalEsperando / cajasActivas;

        if (cargaPorCaja > UmbralActivacionPorCaja)
        {
            // Demanda alta: activamos una caja de reserva, si queda alguna.
            var reserva = Cajas.FirstOrDefault(c => c.Estado == EstadoCaja.FueraDeServicio);
            reserva?.PonerEnServicio();
        }
        else if (cargaPorCaja < UmbralActivacionPorCaja / 2.0 && cajasActivas > MinimoCajasActivas)
        {
            // Demanda baja: liberamos una caja Disponible (nunca una que esté Atendiendo).
            var candidata = Cajas.FirstOrDefault(c => c.Estado == EstadoCaja.Disponible);
            candidata?.SacarDeServicio();
        }
    }

    /// <summary>Guarda una muestra del TME actual de cada categoría (para el sparkline de la UI).</summary>
    private void RegistrarHistorial()
    {
        void Push(List<double> lista, double valor)
        {
            lista.Add(valor);
            if (lista.Count > CapacidadHistorial)
                lista.RemoveAt(0);
        }

        Push(_historialPreferente, Estadisticas[Categoria.Preferente].TME.TotalSeconds);
        Push(_historialPrioritaria, Estadisticas[Categoria.Prioritaria].TME.TotalSeconds);
        Push(_historialGeneral, Estadisticas[Categoria.General].TME.TotalSeconds);
    }

    /// <summary>
    /// Mueve del buffer temporal a la cola correspondiente todo cliente cuya
    /// hora de llegada ya fue alcanzada por el reloj de simulación.
    /// Amortizado O(1) por cliente (el puntero solo avanza hacia adelante).
    /// </summary>
    private void ProcesarLlegadas()
    {
        while (_punteroSiguienteLlegada < _pendientesPorLlegar.Count &&
               _pendientesPorLlegar[_punteroSiguienteLlegada].HoraLlegada <= Reloj)
        {
            var cliente = _pendientesPorLlegar[_punteroSiguienteLlegada];
            cliente.HoraIngresoCola = cliente.HoraLlegada; // entra a la cola exactamente cuando llega
            EnqueueSegunCategoria(cliente);
            _punteroSiguienteLlegada++;
        }
    }

    private void EnqueueSegunCategoria(Cliente cliente)
    {
        switch (cliente.Categoria)
        {
            case Categoria.Preferente: ColaPreferente.Enqueue(cliente); break;
            case Categoria.Prioritaria: ColaPrioritaria.Enqueue(cliente); break;
            default: ColaGeneral.Enqueue(cliente); break;
        }
    }

    private void ProcesarCajasOcupadas(TimeSpan delta)
    {
        foreach (var caja in Cajas)
        {
            var finalizado = caja.Tick(delta);
            if (finalizado is not null)
            {
                TotalClientesAtendidos++;
                // La estadística ya fue registrada al INICIO de la atención
                // (ver AsignarCajasLibres), porque ahí es cuando el tiempo
                // de espera del cliente queda fijo.
            }
        }
    }

    private void AsignarCajasLibres()
    {
        foreach (var caja in Cajas.Where(c => c.Estado == EstadoCaja.Disponible))
        {
            var resultado = Dispatcher.SiguienteCliente(ColaPreferente, ColaPrioritaria, ColaGeneral);
            if (resultado is null) break; // no hay más clientes esperando en ninguna cola

            var (cliente, origen) = resultado.Value;
            var espera = cliente.TiempoEspera(Reloj);
            Estadisticas[origen].Registrar(espera);

            var duracion = DuracionAleatoriaAtencion();
            caja.AsignarCliente(cliente, duracion, Reloj);
        }
    }

    private TimeSpan DuracionAleatoriaAtencion()
    {
        var segundos = _rng.Next((int)DuracionAtencionMin.TotalSeconds, (int)DuracionAtencionMax.TotalSeconds + 1);
        return TimeSpan.FromSeconds(segundos);
    }

    // ─────────────────────────────────────────────────────────────
    // FUNCIONES DE PRUEBA / CONTROL (requerimiento #5)
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Escenario de saturación: inyecta inmediatamente una ráfaga de clientes
    /// de una categoría dada, directamente en su cola (sin pasar por el CSV),
    /// para verificar en vivo cómo actúa la regla de equidad X:1.
    /// </summary>
    public void InyectarRafaga(Categoria categoria, int cantidad)
    {
        for (int i = 0; i < cantidad; i++)
        {
            var dniFicticio = $"RAF-{_rng.Next(1000, 9999)}-{i}";
            var edad = categoria == Categoria.Preferente ? _rng.Next(60, 95) : _rng.Next(18, 59);

            var cliente = new Cliente
            {
                DNI = dniFicticio,
                Edad = edad,
                Categoria = categoria,
                HoraLlegada = Reloj,
                HoraIngresoCola = Reloj
            };

            EnqueueSegunCategoria(cliente);
            TotalClientesCargados++;
        }
    }

    /// <summary>Pone/quita de servicio una caja (Fallo de Caja del requerimiento #5).</summary>
    public void ToggleFueraDeServicio(int idCaja)
    {
        var caja = Cajas.FirstOrDefault(c => c.Id == idCaja);
        if (caja is null) return;

        if (caja.Estado == EstadoCaja.FueraDeServicio)
        {
            caja.PonerEnServicio();
        }
        else
        {
            var clienteLiberado = caja.SacarDeServicio();
            if (clienteLiberado is not null)
            {
                // Redistribuimos el flujo: el cliente vuelve a su cola de origen.
                // (Simplificación pedagógica: reingresa al final de su cola;
                //  en un sistema productivo podría requerir prioridad de reingreso).
                EnqueueSegunCategoria(clienteLiberado);
            }
        }
    }
}

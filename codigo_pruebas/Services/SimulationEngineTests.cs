using BankQueueSimuladorBlazor.Models;
using BankQueueSimuladorBlazor.Services;
using Xunit;

namespace BankQueue.Tests.Services;

/// <summary>
/// Pruebas de integración del motor de simulación. Automatizan los mismos
/// tres escenarios mínimos definidos para las pruebas manuales (saturación
/// de Preferentes, operación normal, y fallo de caja), más casos puntuales
/// de asignación de cajas y finalización.
/// </summary>
public class SimulationEngineTests : IDisposable
{
    private readonly List<string> _archivosTemporales = new();

    private string CrearArchivoTemporal(string contenido)
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"bankqueue_engine_test_{Guid.NewGuid():N}.csv");
        File.WriteAllText(ruta, contenido);
        _archivosTemporales.Add(ruta);
        return ruta;
    }

    [Fact]
    public void Constructor_CargaTodosLosClientesDelCsv()
    {
        var ruta = CrearArchivoTemporal(
            "DNI,Edad,Categoria,HoraLlegada\n" +
            "1,70,Preferente,08:00:00\n" +
            "2,30,General,08:00:05\n" +
            "3,25,Prioritaria,08:00:10\n");

        var engine = new SimulationEngine(ruta, numCajasTotal: 3, cajasActivasIniciales: 3);

        Assert.Equal(3, engine.TotalClientesCargados);
    }

    [Fact]
    public void Tick_ClientesLlegan_SeEncolanRespetandoPrioridadDeDespacho()
    {
        var ruta = CrearArchivoTemporal(
            "DNI,Edad,Categoria,HoraLlegada\n" +
            "1,70,Preferente,08:00:00\n" +
            "2,71,Preferente,08:00:00\n" +
            "3,25,General,08:00:00\n");

        var engine = new SimulationEngine(ruta, numCajasTotal: 1, cajasActivasIniciales: 1, ratioEquidad: 2, semillaRng: 1);
        engine.DuracionAtencionMin = engine.DuracionAtencionMax = TimeSpan.FromMinutes(10);

        engine.Tick(TimeSpan.FromSeconds(1));

        // La única caja toma a un Preferente (prioridad); el resto espera.
        Assert.Equal(1, engine.ColaPreferente.Cantidad);
        Assert.Equal(1, engine.ColaGeneral.Cantidad);
        Assert.Equal(EstadoCaja.Atendiendo, engine.Cajas[0].Estado);
        Assert.Equal(Categoria.Preferente, engine.Cajas[0].ClienteActual!.Categoria);
    }

    [Fact]
    public void Tick_AtencionCompleta_LiberaLaCajaYTomaAlSiguienteCliente()
    {
        var ruta = CrearArchivoTemporal(
            "DNI,Edad,Categoria,HoraLlegada\n" +
            "1,30,General,08:00:00\n" +
            "2,31,General,08:00:01\n");

        var engine = new SimulationEngine(ruta, numCajasTotal: 1, cajasActivasIniciales: 1, semillaRng: 1);
        engine.DuracionAtencionMin = engine.DuracionAtencionMax = TimeSpan.FromSeconds(30);

        engine.Tick(TimeSpan.FromSeconds(1));  // toma al cliente 1
        engine.Tick(TimeSpan.FromSeconds(30)); // termina y toma al cliente 2

        Assert.Equal(1, engine.TotalClientesAtendidos);
        Assert.Equal("2", engine.Cajas[0].ClienteActual!.DNI);
    }

    /// <summary>
    /// ESCENARIO MÍNIMO 1 (automatizado): saturación de Preferentes.
    /// Con ratio 2:1, tras 2 despachos consecutivos de alta prioridad,
    /// el 3er despacho debe ser forzosamente hacia General.
    /// </summary>
    [Fact]
    public void Tick_SaturacionDePreferentes_ReglaDeEquidadEvitaInanicionDeGeneral()
    {
        var lineas = new List<string> { "DNI,Edad,Categoria,HoraLlegada" };
        for (int i = 0; i < 10; i++)
            lineas.Add($"PF{i},70,Preferente,08:00:00");
        lineas.Add("G1,30,General,08:00:00");

        var ruta = CrearArchivoTemporal(string.Join("\n", lineas));

        var engine = new SimulationEngine(ruta, numCajasTotal: 1, cajasActivasIniciales: 1, ratioEquidad: 2, semillaRng: 1);
        engine.DuracionAtencionMin = engine.DuracionAtencionMax = TimeSpan.FromSeconds(10);

        engine.Tick(TimeSpan.FromSeconds(1)); // llegan todos; la caja toma al primer Preferente

        var origenAtendidos = new List<Categoria>();
        for (int i = 0; i < 3; i++)
        {
            origenAtendidos.Add(engine.Cajas[0].ClienteActual!.Categoria);
            engine.Tick(TimeSpan.FromSeconds(10)); // completa la atención (y toma al siguiente)
        }

        Assert.Equal(new[] { Categoria.Preferente, Categoria.Preferente, Categoria.General }, origenAtendidos);
    }

    /// <summary>ESCENARIO MÍNIMO 2 (automatizado): sin Preferentes, operación normal.</summary>
    [Fact]
    public void Tick_SinPreferentes_AtiendePrioritariaYGeneralSinForzarEquidad()
    {
        var ruta = CrearArchivoTemporal(
            "DNI,Edad,Categoria,HoraLlegada\n" +
            "1,30,Prioritaria,08:00:00\n" +
            "2,25,General,08:00:00\n");

        var engine = new SimulationEngine(ruta, numCajasTotal: 2, cajasActivasIniciales: 2, ratioEquidad: 2, semillaRng: 1);
        engine.DuracionAtencionMin = engine.DuracionAtencionMax = TimeSpan.FromSeconds(30);

        engine.Tick(TimeSpan.FromSeconds(1));

        Assert.True(engine.ColaPreferente.EstaVacia);
        Assert.True(engine.ColaPrioritaria.EstaVacia); // tomada por una de las 2 cajas
        Assert.True(engine.ColaGeneral.EstaVacia);      // tomada por la otra caja
        Assert.Equal(0, engine.Dispatcher.ConsecutivasAltaPrioridad);
    }

    /// <summary>ESCENARIO MÍNIMO 3 (automatizado): fallo de caja redistribuye al cliente.</summary>
    [Fact]
    public void ToggleFueraDeServicio_ConClienteEnAtencion_LoRedistribuyeASuColaDeOrigen()
    {
        var ruta = CrearArchivoTemporal(
            "DNI,Edad,Categoria,HoraLlegada\n" +
            "1,70,Preferente,08:00:00\n");

        var engine = new SimulationEngine(ruta, numCajasTotal: 1, cajasActivasIniciales: 1, semillaRng: 1);
        engine.DuracionAtencionMin = engine.DuracionAtencionMax = TimeSpan.FromSeconds(60);
        engine.Tick(TimeSpan.FromSeconds(1));

        Assert.Equal(EstadoCaja.Atendiendo, engine.Cajas[0].Estado);

        engine.ToggleFueraDeServicio(1);

        Assert.Equal(EstadoCaja.FueraDeServicio, engine.Cajas[0].Estado);
        Assert.Equal(1, engine.ColaPreferente.Cantidad);
        Assert.Equal("1", engine.ColaPreferente.Peek().DNI);
        Assert.Null(engine.Cajas[0].ClienteActual);
    }

    [Fact]
    public void ToggleFueraDeServicio_LlamadoDeNuevo_ReactivaLaCaja()
    {
        var ruta = CrearArchivoTemporal("DNI,Edad,Categoria,HoraLlegada\n1,30,General,08:00:00\n");
        var engine = new SimulationEngine(ruta, numCajasTotal: 1, cajasActivasIniciales: 1);

        engine.ToggleFueraDeServicio(1);
        engine.ToggleFueraDeServicio(1);

        Assert.Equal(EstadoCaja.Disponible, engine.Cajas[0].Estado);
    }

    [Fact]
    public void ToggleFueraDeServicio_IdInexistente_NoLanzaExcepcion()
    {
        var ruta = CrearArchivoTemporal("DNI,Edad,Categoria,HoraLlegada\n1,30,General,08:00:00\n");
        var engine = new SimulationEngine(ruta, numCajasTotal: 1, cajasActivasIniciales: 1);

        var excepcion = Record.Exception(() => engine.ToggleFueraDeServicio(999));

        Assert.Null(excepcion);
    }

    [Fact]
    public void InyectarRafaga_AgregaClientesInmediatamenteSinEsperarElCsv()
    {
        var ruta = CrearArchivoTemporal("DNI,Edad,Categoria,HoraLlegada\n1,30,General,08:00:00\n");
        var engine = new SimulationEngine(ruta, numCajasTotal: 1, cajasActivasIniciales: 1);

        engine.InyectarRafaga(Categoria.Preferente, 15);

        Assert.Equal(15, engine.ColaPreferente.Cantidad);
        Assert.Equal(16, engine.TotalClientesCargados); // 1 del CSV + 15 inyectados
    }

    [Fact]
    public void Finalizado_CuandoTodosLosClientesFueronAtendidos_EsVerdadero()
    {
        var ruta = CrearArchivoTemporal("DNI,Edad,Categoria,HoraLlegada\n1,30,General,08:00:00\n");
        var engine = new SimulationEngine(ruta, numCajasTotal: 1, cajasActivasIniciales: 1);
        engine.DuracionAtencionMin = engine.DuracionAtencionMax = TimeSpan.FromSeconds(10);

        Assert.False(engine.Finalizado);

        engine.Tick(TimeSpan.FromSeconds(1));
        Assert.False(engine.Finalizado); // todavía atendiendo

        engine.Tick(TimeSpan.FromSeconds(10));
        Assert.True(engine.Finalizado);
    }

    [Fact]
    public void Constructor_CajasActivasIniciales_LasSobrantesArrancanComoReserva()
    {
        var ruta = CrearArchivoTemporal("DNI,Edad,Categoria,HoraLlegada\n1,30,General,08:00:00\n");

        var engine = new SimulationEngine(ruta, numCajasTotal: 5, cajasActivasIniciales: 2, ratioEquidad: 2);

        Assert.Equal(5, engine.Cajas.Count);
        Assert.Equal(2, engine.Cajas.Count(c => c.Estado != EstadoCaja.FueraDeServicio));
        Assert.Equal(3, engine.Cajas.Count(c => c.Estado == EstadoCaja.FueraDeServicio));
    }

    [Fact]
    public void Estadisticas_TrasAtenderUnCliente_RegistraElTiempoDeEspera()
    {
        var ruta = CrearArchivoTemporal("DNI,Edad,Categoria,HoraLlegada\n1,30,General,08:00:00\n");
        var engine = new SimulationEngine(ruta, numCajasTotal: 1, cajasActivasIniciales: 1);
        engine.DuracionAtencionMin = engine.DuracionAtencionMax = TimeSpan.FromSeconds(5);

        engine.Tick(TimeSpan.FromSeconds(1)); // el cliente entra y es tomado de inmediato (espera ~0)

        var stats = engine.Estadisticas[Categoria.General];
        Assert.Equal(1, stats.ClientesAtendidos);
        Assert.True(stats.TME >= TimeSpan.Zero);
    }

    public void Dispose()
    {
        foreach (var ruta in _archivosTemporales)
        {
            if (File.Exists(ruta)) File.Delete(ruta);
        }
    }
}

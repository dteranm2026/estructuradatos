using BankQueueSimuladorBlazor.DataStructures;
using BankQueueSimuladorBlazor.Models;
using BankQueueSimuladorBlazor.Services;
using Xunit;

namespace BankQueue.Tests.Services;

public class EquidadDispatcherTests
{
    private static Cliente NuevoCliente(string dni, Categoria categoria) => new()
    {
        DNI = dni,
        Edad = categoria == Categoria.Preferente ? 70 : 30,
        Categoria = categoria,
        HoraLlegada = DateTime.Today,
        HoraIngresoCola = DateTime.Today
    };

    [Fact]
    public void Constructor_RatioMenorAUno_LanzaExcepcion()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new EquidadDispatcher(0));
    }

    [Fact]
    public void SiguienteCliente_TresColasVacias_RetornaNull()
    {
        var dispatcher = new EquidadDispatcher(2);
        var preferente = new ColaSimplementeEnlazada<Cliente>();
        var prioritaria = new ColaSimplementeEnlazada<Cliente>();
        var general = new ColaSimplementeEnlazada<Cliente>();

        var resultado = dispatcher.SiguienteCliente(preferente, prioritaria, general);

        Assert.Null(resultado);
    }

    [Fact]
    public void SiguienteCliente_SoloGeneralTieneClientes_AtiendeGeneral()
    {
        var dispatcher = new EquidadDispatcher(2);
        var preferente = new ColaSimplementeEnlazada<Cliente>();
        var prioritaria = new ColaSimplementeEnlazada<Cliente>();
        var general = new ColaSimplementeEnlazada<Cliente>();
        general.Enqueue(NuevoCliente("G1", Categoria.General));

        var resultado = dispatcher.SiguienteCliente(preferente, prioritaria, general);

        Assert.NotNull(resultado);
        Assert.Equal(Categoria.General, resultado!.Value.Origen);
        Assert.Equal("G1", resultado.Value.Cliente.DNI);
    }

    [Fact]
    public void SiguienteCliente_PreferenteYGeneral_PrefierePreferenteAntesDeAgotarRatio()
    {
        var dispatcher = new EquidadDispatcher(ratioX: 2);
        var preferente = new ColaSimplementeEnlazada<Cliente>();
        var prioritaria = new ColaSimplementeEnlazada<Cliente>();
        var general = new ColaSimplementeEnlazada<Cliente>();
        preferente.Enqueue(NuevoCliente("P1", Categoria.Preferente));
        general.Enqueue(NuevoCliente("G1", Categoria.General));

        var resultado = dispatcher.SiguienteCliente(preferente, prioritaria, general);

        Assert.Equal(Categoria.Preferente, resultado!.Value.Origen);
    }

    [Fact]
    public void SiguienteCliente_PreferenteAntesQuePrioritaria()
    {
        var dispatcher = new EquidadDispatcher(ratioX: 5);
        var preferente = new ColaSimplementeEnlazada<Cliente>();
        var prioritaria = new ColaSimplementeEnlazada<Cliente>();
        var general = new ColaSimplementeEnlazada<Cliente>();
        prioritaria.Enqueue(NuevoCliente("PR1", Categoria.Prioritaria));
        preferente.Enqueue(NuevoCliente("PF1", Categoria.Preferente));

        var resultado = dispatcher.SiguienteCliente(preferente, prioritaria, general);

        Assert.Equal(Categoria.Preferente, resultado!.Value.Origen);
    }

    /// <summary>
    /// PRUEBA CLAVE: verifica la regla de equidad X:1 (por defecto 2:1).
    /// Con la cola Preferente saturada y General con clientes esperando,
    /// tras atender 2 clientes seguidos de alta prioridad, el 3er despacho
    /// DEBE ser forzosamente hacia General, y el contador de racha se reinicia.
    /// </summary>
    [Fact]
    public void SiguienteCliente_RatioDosAUno_FuerzaGeneralAlTercerDespacho()
    {
        var dispatcher = new EquidadDispatcher(ratioX: 2);
        var preferente = new ColaSimplementeEnlazada<Cliente>();
        var prioritaria = new ColaSimplementeEnlazada<Cliente>();
        var general = new ColaSimplementeEnlazada<Cliente>();

        // Saturamos Preferente con muchos clientes, y dejamos 1 en General.
        for (int i = 0; i < 5; i++)
            preferente.Enqueue(NuevoCliente($"PF{i}", Categoria.Preferente));
        general.Enqueue(NuevoCliente("G1", Categoria.General));

        var despacho1 = dispatcher.SiguienteCliente(preferente, prioritaria, general)!.Value;
        var despacho2 = dispatcher.SiguienteCliente(preferente, prioritaria, general)!.Value;
        var despacho3 = dispatcher.SiguienteCliente(preferente, prioritaria, general)!.Value;

        Assert.Equal(Categoria.Preferente, despacho1.Origen);
        Assert.Equal(Categoria.Preferente, despacho2.Origen);
        Assert.Equal(Categoria.General, despacho3.Origen);   // <- la regla de equidad se activó
        Assert.Equal("G1", despacho3.Cliente.DNI);
        Assert.Equal(0, dispatcher.ConsecutivasAltaPrioridad); // el contador se reinicia tras atender General
    }

    [Fact]
    public void SiguienteCliente_RatioAlcanzadoPeroGeneralVacia_SigueAtendiendoAltaPrioridad()
    {
        var dispatcher = new EquidadDispatcher(ratioX: 1);
        var preferente = new ColaSimplementeEnlazada<Cliente>();
        var prioritaria = new ColaSimplementeEnlazada<Cliente>();
        var general = new ColaSimplementeEnlazada<Cliente>(); // General SIEMPRE vacía en esta prueba

        preferente.Enqueue(NuevoCliente("PF1", Categoria.Preferente));
        preferente.Enqueue(NuevoCliente("PF2", Categoria.Preferente));

        var despacho1 = dispatcher.SiguienteCliente(preferente, prioritaria, general)!.Value;
        var despacho2 = dispatcher.SiguienteCliente(preferente, prioritaria, general)!.Value;

        // Como General nunca tiene clientes, la regla de equidad NO puede
        // forzar nada: no hay inanición posible de una cola vacía.
        Assert.Equal(Categoria.Preferente, despacho1.Origen);
        Assert.Equal(Categoria.Preferente, despacho2.Origen);
    }

    [Fact]
    public void ProximoForzadoAGeneral_ReflejaElEstadoDelContador()
    {
        var dispatcher = new EquidadDispatcher(ratioX: 1);
        var preferente = new ColaSimplementeEnlazada<Cliente>();
        var prioritaria = new ColaSimplementeEnlazada<Cliente>();
        var general = new ColaSimplementeEnlazada<Cliente>();
        preferente.Enqueue(NuevoCliente("PF1", Categoria.Preferente));

        Assert.False(dispatcher.ProximoForzadoAGeneral);

        dispatcher.SiguienteCliente(preferente, prioritaria, general);

        Assert.True(dispatcher.ProximoForzadoAGeneral);
    }

    [Fact]
    public void Reiniciar_PoneElContadorEnCero()
    {
        var dispatcher = new EquidadDispatcher(ratioX: 3);
        var preferente = new ColaSimplementeEnlazada<Cliente>();
        var prioritaria = new ColaSimplementeEnlazada<Cliente>();
        var general = new ColaSimplementeEnlazada<Cliente>();
        preferente.Enqueue(NuevoCliente("PF1", Categoria.Preferente));
        dispatcher.SiguienteCliente(preferente, prioritaria, general);

        dispatcher.Reiniciar();

        Assert.Equal(0, dispatcher.ConsecutivasAltaPrioridad);
    }
}

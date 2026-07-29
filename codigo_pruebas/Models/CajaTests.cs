using BankQueueSimuladorBlazor.Models;
using Xunit;

namespace BankQueue.Tests.Models;

public class CajaTests
{
    private static Cliente NuevoCliente(string dni = "123") => new()
    {
        DNI = dni,
        Edad = 40,
        Categoria = Categoria.General,
        HoraLlegada = DateTime.Today,
        HoraIngresoCola = DateTime.Today
    };

    [Fact]
    public void CajaNueva_EstaDisponible()
    {
        var caja = new Caja(1);

        Assert.Equal(EstadoCaja.Disponible, caja.Estado);
        Assert.Null(caja.ClienteActual);
    }

    [Fact]
    public void AsignarCliente_CambiaEstadoAAtendiendo()
    {
        var caja = new Caja(1);
        var cliente = NuevoCliente();
        var ahora = DateTime.Today.AddHours(8);

        caja.AsignarCliente(cliente, TimeSpan.FromSeconds(30), ahora);

        Assert.Equal(EstadoCaja.Atendiendo, caja.Estado);
        Assert.Equal(cliente, caja.ClienteActual);
        Assert.Equal(ahora, cliente.HoraInicioAtencion);
    }

    [Fact]
    public void Tick_AntesDeCompletarDuracion_NoLiberaLaCaja()
    {
        var caja = new Caja(1);
        caja.AsignarCliente(NuevoCliente(), TimeSpan.FromSeconds(30), DateTime.Today);

        var resultado = caja.Tick(TimeSpan.FromSeconds(10));

        Assert.Null(resultado); // aún no termina
        Assert.Equal(EstadoCaja.Atendiendo, caja.Estado);
    }

    [Fact]
    public void Tick_AlCompletarDuracion_LiberaLaCajaYRetornaElCliente()
    {
        var caja = new Caja(1);
        var cliente = NuevoCliente("999");
        caja.AsignarCliente(cliente, TimeSpan.FromSeconds(30), DateTime.Today);

        caja.Tick(TimeSpan.FromSeconds(20));
        var finalizado = caja.Tick(TimeSpan.FromSeconds(15)); // supera los 30s totales

        Assert.NotNull(finalizado);
        Assert.Equal("999", finalizado!.DNI);
        Assert.Equal(EstadoCaja.Disponible, caja.Estado);
        Assert.Null(caja.ClienteActual);
        Assert.Equal(1, caja.ClientesAtendidos);
    }

    [Fact]
    public void Tick_CajaDisponible_NoHaceNadaYRetornaNull()
    {
        var caja = new Caja(1);

        var resultado = caja.Tick(TimeSpan.FromSeconds(10));

        Assert.Null(resultado);
    }

    [Fact]
    public void PorcentajeProgresoAtencion_ACeroSegundos_EsCero()
    {
        var caja = new Caja(1);
        caja.AsignarCliente(NuevoCliente(), TimeSpan.FromSeconds(40), DateTime.Today);

        Assert.Equal(0, caja.PorcentajeProgresoAtencion());
    }

    [Fact]
    public void PorcentajeProgresoAtencion_AMitadDeCamino_EsCincuentaPorciento()
    {
        var caja = new Caja(1);
        caja.AsignarCliente(NuevoCliente(), TimeSpan.FromSeconds(40), DateTime.Today);

        caja.Tick(TimeSpan.FromSeconds(20));

        Assert.Equal(50.0, caja.PorcentajeProgresoAtencion(), precision: 3);
    }

    [Fact]
    public void PorcentajeProgresoAtencion_CajaDisponible_EsCero()
    {
        var caja = new Caja(1);

        Assert.Equal(0, caja.PorcentajeProgresoAtencion());
    }

    [Fact]
    public void SacarDeServicio_ConClienteEnAtencion_LiberaAlClienteYLoRetorna()
    {
        var caja = new Caja(1);
        var cliente = NuevoCliente("777");
        caja.AsignarCliente(cliente, TimeSpan.FromSeconds(30), DateTime.Today);

        var liberado = caja.SacarDeServicio();

        Assert.NotNull(liberado);
        Assert.Equal("777", liberado!.DNI);
        Assert.Null(liberado.HoraInicioAtencion); // vuelve a estar "esperando"
        Assert.Equal(EstadoCaja.FueraDeServicio, caja.Estado);
        Assert.Null(caja.ClienteActual);
    }

    [Fact]
    public void SacarDeServicio_SinClienteEnAtencion_NoLiberaANadie()
    {
        var caja = new Caja(1); // Disponible, sin cliente

        var liberado = caja.SacarDeServicio();

        Assert.Null(liberado);
        Assert.Equal(EstadoCaja.FueraDeServicio, caja.Estado);
    }

    [Fact]
    public void PonerEnServicio_DesdeFueraDeServicio_VuelveADisponible()
    {
        var caja = new Caja(1);
        caja.SacarDeServicio();

        caja.PonerEnServicio();

        Assert.Equal(EstadoCaja.Disponible, caja.Estado);
    }

    [Fact]
    public void PorcentajeUtilizacion_SinTiempoTranscurrido_EsCero()
    {
        var caja = new Caja(1);

        Assert.Equal(0, caja.PorcentajeUtilizacion(TimeSpan.Zero));
    }

    [Fact]
    public void PorcentajeUtilizacion_CalculaProporcionCorrecta()
    {
        var caja = new Caja(1);
        caja.AsignarCliente(NuevoCliente(), TimeSpan.FromSeconds(30), DateTime.Today);
        caja.Tick(TimeSpan.FromSeconds(30)); // completa la atención -> 30s activos

        var pct = caja.PorcentajeUtilizacion(TimeSpan.FromSeconds(60));

        Assert.Equal(50.0, pct, precision: 3);
    }
}

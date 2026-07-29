using BankQueueSimuladorBlazor.Models;
using Xunit;

namespace BankQueue.Tests.Models;

public class ClienteTests
{
    [Fact]
    public void TiempoEspera_SinHoraIngresoCola_RetornaCero()
    {
        var cliente = new Cliente { DNI = "1", Categoria = Categoria.General, HoraLlegada = DateTime.Today };

        var espera = cliente.TiempoEspera(DateTime.Today.AddMinutes(10));

        Assert.Equal(TimeSpan.Zero, espera);
    }

    [Fact]
    public void TiempoEspera_SinAtencionIniciada_CrecEnVivoContraElReloj()
    {
        var ingreso = DateTime.Today.AddHours(8);
        var cliente = new Cliente { DNI = "1", Categoria = Categoria.General, HoraLlegada = ingreso, HoraIngresoCola = ingreso };

        var espera = cliente.TiempoEspera(ingreso.AddMinutes(7));

        Assert.Equal(TimeSpan.FromMinutes(7), espera);
    }

    [Fact]
    public void TiempoEspera_ConAtencionIniciada_QuedaFijaAunqueElRelojSigaAvanzando()
    {
        var ingreso = DateTime.Today.AddHours(8);
        var inicioAtencion = ingreso.AddMinutes(5);
        var cliente = new Cliente
        {
            DNI = "1",
            Categoria = Categoria.General,
            HoraLlegada = ingreso,
            HoraIngresoCola = ingreso,
            HoraInicioAtencion = inicioAtencion
        };

        var esperaEnElMomento = cliente.TiempoEspera(inicioAtencion);
        var esperaMuchoDespues = cliente.TiempoEspera(inicioAtencion.AddHours(2));

        Assert.Equal(TimeSpan.FromMinutes(5), esperaEnElMomento);
        Assert.Equal(TimeSpan.FromMinutes(5), esperaMuchoDespues); // no debe seguir creciendo
    }
}

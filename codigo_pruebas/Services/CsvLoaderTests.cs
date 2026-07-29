using BankQueueSimuladorBlazor.Models;
using BankQueueSimuladorBlazor.Services;
using Xunit;

namespace BankQueue.Tests.Services;

public class CsvLoaderTests : IDisposable
{
    private readonly List<string> _archivosTemporales = new();

    private string CrearArchivoTemporal(string contenido)
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"bankqueue_test_{Guid.NewGuid():N}.csv");
        File.WriteAllText(ruta, contenido);
        _archivosTemporales.Add(ruta);
        return ruta;
    }

    [Fact]
    public void Cargar_ArchivoValido_ParseaTodasLasFilas()
    {
        var ruta = CrearArchivoTemporal(
            "DNI,Edad,Categoria,HoraLlegada\n" +
            "12345678,72,Preferente,08:05:23\n" +
            "87654321,29,General,08:05:26\n" +
            "11223344,35,Prioritaria,08:06:00\n");

        var clientes = CsvLoader.Cargar(ruta);

        Assert.Equal(3, clientes.Count);
    }

    [Fact]
    public void Cargar_ParseaCamposCorrectamente()
    {
        var ruta = CrearArchivoTemporal(
            "DNI,Edad,Categoria,HoraLlegada\n" +
            "12345678,72,Preferente,08:05:23\n");

        var clientes = CsvLoader.Cargar(ruta);
        var cliente = clientes[0];

        Assert.Equal("12345678", cliente.DNI);
        Assert.Equal(72, cliente.Edad);
        Assert.Equal(Categoria.Preferente, cliente.Categoria);
        Assert.Equal(new TimeOnly(8, 5, 23), TimeOnly.FromDateTime(cliente.HoraLlegada));
    }

    [Fact]
    public void Cargar_OrdenaCronologicamentePorHoraLlegada()
    {
        var ruta = CrearArchivoTemporal(
            "DNI,Edad,Categoria,HoraLlegada\n" +
            "3,50,General,09:00:00\n" +
            "1,50,General,08:00:00\n" +
            "2,50,General,08:30:00\n");

        var clientes = CsvLoader.Cargar(ruta);

        Assert.Equal("1", clientes[0].DNI);
        Assert.Equal("2", clientes[1].DNI);
        Assert.Equal("3", clientes[2].DNI);
    }

    [Fact]
    public void Cargar_LineasInvalidas_SeOmitenSinDetenerLaCarga()
    {
        var ruta = CrearArchivoTemporal(
            "DNI,Edad,Categoria,HoraLlegada\n" +
            "1,30,General,08:00:00\n" +
            "linea,con,muy,pocos\n" +               // formato incompleto (aunque tiene 4 campos, "con" no es un int válido)
            "2,edad_invalida,General,08:01:00\n" +   // Edad no numérica
            "3,40,CategoriaQueNoExiste,08:02:00\n" + // categoría inválida
            "4,45,General,08:03:00\n");

        var clientes = CsvLoader.Cargar(ruta);

        // Solo las filas 1 y 4 son válidas; las demás se descartan con un aviso en consola.
        Assert.Equal(2, clientes.Count);
        Assert.Contains(clientes, c => c.DNI == "1");
        Assert.Contains(clientes, c => c.DNI == "4");
    }

    [Fact]
    public void Cargar_OmiteLaFilaDeCabecera()
    {
        var ruta = CrearArchivoTemporal(
            "DNI,Edad,Categoria,HoraLlegada\n" +
            "1,30,General,08:00:00\n");

        var clientes = CsvLoader.Cargar(ruta);

        Assert.Single(clientes);
        Assert.Equal("1", clientes[0].DNI);
    }

    [Fact]
    public void Cargar_ArchivoInexistente_LanzaFileNotFoundException()
    {
        var rutaInexistente = Path.Combine(Path.GetTempPath(), $"no_existe_{Guid.NewGuid():N}.csv");

        Assert.Throws<FileNotFoundException>(() => CsvLoader.Cargar(rutaInexistente));
    }

    [Fact]
    public void Cargar_IgnoraLineasVacias()
    {
        var ruta = CrearArchivoTemporal(
            "DNI,Edad,Categoria,HoraLlegada\n" +
            "1,30,General,08:00:00\n" +
            "\n" +
            "\n" +
            "2,31,General,08:01:00\n");

        var clientes = CsvLoader.Cargar(ruta);

        Assert.Equal(2, clientes.Count);
    }

    [Fact]
    public void GenerarCsvDemo_CreaLaCantidadDeFilasSolicitada()
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"demo_test_{Guid.NewGuid():N}.csv");
        _archivosTemporales.Add(ruta);

        CsvLoader.GenerarCsvDemo(ruta, 50, new Random(1));
        var clientes = CsvLoader.Cargar(ruta);

        Assert.Equal(50, clientes.Count);
    }

    public void Dispose()
    {
        foreach (var ruta in _archivosTemporales)
        {
            if (File.Exists(ruta)) File.Delete(ruta);
        }
    }
}

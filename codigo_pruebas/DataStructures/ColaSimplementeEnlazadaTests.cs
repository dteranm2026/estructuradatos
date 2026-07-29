using BankQueueSimuladorBlazor.DataStructures;
using Xunit;

namespace BankQueue.Tests.DataStructures;

/// <summary>
/// Pruebas de la cola simplemente enlazada implementada "desde cero".
/// Cubren: orden FIFO, comportamiento en vacío, y que Enqueue/Dequeue
/// mantengan correctamente las referencias Inicio/Fin (verificado
/// indirectamente a través del comportamiento observable).
/// </summary>
public class ColaSimplementeEnlazadaTests
{
    [Fact]
    public void ColaNueva_EstaVacia()
    {
        var cola = new ColaSimplementeEnlazada<int>();

        Assert.True(cola.EstaVacia);
        Assert.Equal(0, cola.Cantidad);
    }

    [Fact]
    public void Enqueue_UnElemento_DejaDeEstarVacia()
    {
        var cola = new ColaSimplementeEnlazada<string>();

        cola.Enqueue("A");

        Assert.False(cola.EstaVacia);
        Assert.Equal(1, cola.Cantidad);
    }

    [Fact]
    public void Enqueue_VariosElementos_ActualizaCantidadCorrectamente()
    {
        var cola = new ColaSimplementeEnlazada<int>();

        cola.Enqueue(1);
        cola.Enqueue(2);
        cola.Enqueue(3);

        Assert.Equal(3, cola.Cantidad);
    }

    [Fact]
    public void Dequeue_RespetaOrdenFIFO()
    {
        var cola = new ColaSimplementeEnlazada<string>();
        cola.Enqueue("primero");
        cola.Enqueue("segundo");
        cola.Enqueue("tercero");

        Assert.Equal("primero", cola.Dequeue());
        Assert.Equal("segundo", cola.Dequeue());
        Assert.Equal("tercero", cola.Dequeue());
    }

    [Fact]
    public void Dequeue_DisminuyeCantidad()
    {
        var cola = new ColaSimplementeEnlazada<int>();
        cola.Enqueue(10);
        cola.Enqueue(20);

        cola.Dequeue();

        Assert.Equal(1, cola.Cantidad);
    }

    [Fact]
    public void Dequeue_UltimoElemento_DejaColaVacia()
    {
        var cola = new ColaSimplementeEnlazada<int>();
        cola.Enqueue(42);

        cola.Dequeue();

        Assert.True(cola.EstaVacia);
        Assert.Equal(0, cola.Cantidad);
    }

    [Fact]
    public void Dequeue_ColaVacia_LanzaInvalidOperationException()
    {
        var cola = new ColaSimplementeEnlazada<int>();

        Assert.Throws<InvalidOperationException>(() => cola.Dequeue());
    }

    [Fact]
    public void Peek_ColaVacia_LanzaInvalidOperationException()
    {
        var cola = new ColaSimplementeEnlazada<int>();

        Assert.Throws<InvalidOperationException>(() => cola.Peek());
    }

    [Fact]
    public void Peek_NoRemueveElemento()
    {
        var cola = new ColaSimplementeEnlazada<string>();
        cola.Enqueue("X");
        cola.Enqueue("Y");

        var primero = cola.Peek();

        Assert.Equal("X", primero);
        Assert.Equal(2, cola.Cantidad); // Peek no debe alterar la cola
    }

    [Fact]
    public void EnqueueTrasVaciarLaCola_FuncionaCorrectamente()
    {
        // Verifica que tras vaciar la cola (Inicio y Fin en null),
        // un nuevo Enqueue reconstituya Inicio/Fin correctamente.
        var cola = new ColaSimplementeEnlazada<int>();
        cola.Enqueue(1);
        cola.Dequeue(); // cola queda vacía

        cola.Enqueue(2);
        cola.Enqueue(3);

        Assert.Equal(2, cola.Cantidad);
        Assert.Equal(2, cola.Dequeue());
        Assert.Equal(3, cola.Dequeue());
    }

    [Fact]
    public void GetEnumerator_RecorreEnOrdenDeInsercion()
    {
        var cola = new ColaSimplementeEnlazada<int>();
        cola.Enqueue(1);
        cola.Enqueue(2);
        cola.Enqueue(3);

        var valores = cola.ToList();

        Assert.Equal(new List<int> { 1, 2, 3 }, valores);
    }

    [Fact]
    public void GetEnumerator_NoAlteraLaCola()
    {
        var cola = new ColaSimplementeEnlazada<int>();
        cola.Enqueue(1);
        cola.Enqueue(2);

        _ = cola.ToList(); // recorrer no debe consumir la cola

        Assert.Equal(2, cola.Cantidad);
        Assert.Equal(1, cola.Peek());
    }

    [Fact]
    public void EnqueueDequeueIntercalados_MantienenOrdenFIFO()
    {
        var cola = new ColaSimplementeEnlazada<int>();

        cola.Enqueue(1);
        cola.Enqueue(2);
        Assert.Equal(1, cola.Dequeue());

        cola.Enqueue(3);
        Assert.Equal(2, cola.Dequeue());
        Assert.Equal(3, cola.Dequeue());
        Assert.True(cola.EstaVacia);
    }
}

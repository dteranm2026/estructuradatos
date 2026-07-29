namespace BankQueueSimuladorBlazor.DataStructures;

/// <summary>
/// Nodo genérico de una lista/cola simplemente enlazada.
/// Cada nodo conoce ÚNICAMENTE a su sucesor (enlace simple, no doble),
/// lo cual basta para una cola FIFO porque siempre recorremos en un
/// único sentido: de Inicio hacia Fin.
/// </summary>
public class Nodo<T>
{
    public T Valor { get; }
    public Nodo<T>? Siguiente { get; set; }

    public Nodo(T valor)
    {
        Valor = valor;
        Siguiente = null;
    }
}

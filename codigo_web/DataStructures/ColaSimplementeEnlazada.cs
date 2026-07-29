using System.Collections;

namespace BankQueueSimuladorBlazor.DataStructures;

/// <summary>
/// Cola FIFO (First In, First Out) implementada desde cero mediante una
/// lista simplemente enlazada. NO utiliza Queue&lt;T&gt;, List&lt;T&gt; ni ninguna
/// colección nativa de .NET para su almacenamiento interno.
///
/// ─────────────────────────────────────────────────────────────────────
/// ANÁLISIS DE COSTE COMPUTACIONAL (Big-O)
/// ─────────────────────────────────────────────────────────────────────
/// Enqueue -> O(1):
///   Insertamos SIEMPRE al final. Como mantenemos una referencia directa
///   al nodo "Fin" (Tail), no necesitamos recorrer la cola para llegar
///   al último elemento; simplemente enlazamos y movemos el puntero.
///   Si NO mantuviéramos "_fin", tendríamos que recorrer desde "_inicio"
///   hasta el último nodo cada vez -> Enqueue degradaría a O(n).
///
/// Dequeue -> O(1):
///   Extraemos SIEMPRE del principio. Como mantenemos una referencia
///   directa al nodo "Inicio" (Head), el acceso y la desconexión del
///   primer nodo son inmediatos, sin recorrer la estructura.
///
/// Peek -> O(1): lectura directa de "_inicio.Valor".
///
/// GetEnumerator (recorrido completo) -> O(n):
///   Se usa EXCLUSIVAMENTE para pintar la pantalla (consola o UI web).
///   Nunca se usa dentro de la lógica de negocio (Enqueue/Dequeue),
///   por lo que la complejidad algorítmica del despachador del banco
///   permanece O(1) por operación.
/// ─────────────────────────────────────────────────────────────────────
/// </summary>
public class ColaSimplementeEnlazada<T> : IEnumerable<T>
{
    private Nodo<T>? _inicio; // Head: referencia al primer nodo (próximo a salir)
    private Nodo<T>? _fin;    // Tail: referencia al último nodo (último en llegar)

    /// <summary>Cantidad de elementos actualmente en la cola. Se mantiene en O(1).</summary>
    public int Cantidad { get; private set; }

    public bool EstaVacia => _inicio is null;

    /// <summary>Inserta un elemento al final de la cola. Complejidad: O(1).</summary>
    public void Enqueue(T valor)
    {
        var nuevoNodo = new Nodo<T>(valor);

        if (EstaVacia)
        {
            // Caso especial: cola vacía -> el nuevo nodo es Inicio y Fin a la vez.
            _inicio = nuevoNodo;
            _fin = nuevoNodo;
        }
        else
        {
            // Caso general: enlazamos el "Fin" actual con el nuevo nodo,
            // y movemos el puntero "Fin". Sin recorrer nada.
            _fin!.Siguiente = nuevoNodo;
            _fin = nuevoNodo;
        }

        Cantidad++;
    }

    /// <summary>Extrae y devuelve el primer elemento de la cola. Complejidad: O(1).</summary>
    public T Dequeue()
    {
        if (EstaVacia)
            throw new InvalidOperationException("No se puede desencolar: la cola está vacía.");

        var nodoSaliente = _inicio!;
        _inicio = _inicio.Siguiente;

        // Si tras extraer el nodo la cola quedó vacía, "_fin" también
        // debe limpiarse; de lo contrario quedaría apuntando a un nodo huérfano.
        if (_inicio is null)
            _fin = null;

        Cantidad--;
        return nodoSaliente.Valor;
    }

    /// <summary>Devuelve (sin extraer) el primer elemento. Complejidad: O(1).</summary>
    public T Peek()
    {
        if (EstaVacia)
            throw new InvalidOperationException("No se puede consultar: la cola está vacía.");
        return _inicio!.Valor;
    }

    /// <summary>
    /// Recorrido de solo-lectura, pensado para la UI (listar clientes en pantalla).
    /// Complejidad O(n) — se documenta explícitamente para no confundirlo
    /// con las operaciones de negocio O(1) de arriba.
    /// </summary>
    public IEnumerator<T> GetEnumerator()
    {
        var actual = _inicio;
        while (actual is not null)
        {
            yield return actual.Valor;
            actual = actual.Siguiente;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

using BankQueueSimuladorBlazor.DataStructures;
using BankQueueSimuladorBlazor.Models;

namespace BankQueueSimuladorBlazor.Services;

/// <summary>
/// Encapsula la política de equidad configurable "X:1" contra la inanición
/// (starvation) de la Cola General.
///
/// REGLA DE NEGOCIO:
/// Tras despachar X clientes CONSECUTIVOS provenientes de las colas de alta
/// prioridad (Preferente + Prioritaria, combinadas), el siguiente despacho
/// se FUERZA hacia la Cola General, siempre que esta no esté vacía.
///
/// Esto es, conceptualmente, un "round robin ponderado": garantiza que,
/// incluso en un escenario de saturación de clientes preferentes, la cola
/// general reciba atención periódica en lugar de quedar indefinidamente
/// bloqueada (inanición). El contador se resetea cada vez que se atiende
/// a alguien de la cola general (ya sea forzado o porque las colas de
/// alta prioridad estaban vacías).
///
/// Complejidad de SiguienteCliente: O(1). Solo hace comparaciones sobre
/// contadores/booleanos y un único Dequeue (O(1) en nuestra cola enlazada).
/// </summary>
public class EquidadDispatcher
{
    public int RatioX { get; }
    private int _consecutivasAltaPrioridad;

    public EquidadDispatcher(int ratioX = 2)
    {
        if (ratioX < 1)
            throw new ArgumentOutOfRangeException(nameof(ratioX), "El ratio de equidad debe ser >= 1.");
        RatioX = ratioX;
    }

    /// <summary>Clientes de alta prioridad atendidos consecutivamente desde el último "General".</summary>
    public int ConsecutivasAltaPrioridad => _consecutivasAltaPrioridad;

    /// <summary>Indica si el PRÓXIMO despacho será forzado hacia la Cola General.</summary>
    public bool ProximoForzadoAGeneral => _consecutivasAltaPrioridad >= RatioX;

    public void Reiniciar() => _consecutivasAltaPrioridad = 0;

    /// <summary>
    /// Selecciona el siguiente cliente a atender siguiendo la política de equidad.
    /// Devuelve null si las 3 colas están vacías.
    /// </summary>
    public (Cliente Cliente, Categoria Origen)? SiguienteCliente(
        ColaSimplementeEnlazada<Cliente> colaPreferente,
        ColaSimplementeEnlazada<Cliente> colaPrioritaria,
        ColaSimplementeEnlazada<Cliente> colaGeneral)
    {
        bool hayAltaPrioridad = !colaPreferente.EstaVacia || !colaPrioritaria.EstaVacia;
        bool hayGeneral = !colaGeneral.EstaVacia;

        // 1) Ratio alcanzado -> forzamos General si tiene clientes esperando.
        if (_consecutivasAltaPrioridad >= RatioX && hayGeneral)
        {
            _consecutivasAltaPrioridad = 0;
            return (colaGeneral.Dequeue(), Categoria.General);
        }

        // 2) Si no hay nadie de alta prioridad, atendemos General (si existe).
        if (!hayAltaPrioridad)
        {
            if (!hayGeneral) return null; // las 3 colas están vacías
            _consecutivasAltaPrioridad = 0;
            return (colaGeneral.Dequeue(), Categoria.General);
        }

        // 3) Atendemos alta prioridad: Preferente antes que Prioritaria.
        //    (Regla de negocio simple y ajustable a futuro).
        Cliente clienteAlta;
        Categoria origenAlta;
        if (!colaPreferente.EstaVacia)
        {
            clienteAlta = colaPreferente.Dequeue();
            origenAlta = Categoria.Preferente;
        }
        else
        {
            clienteAlta = colaPrioritaria.Dequeue();
            origenAlta = Categoria.Prioritaria;
        }

        _consecutivasAltaPrioridad++;
        return (clienteAlta, origenAlta);
    }
}

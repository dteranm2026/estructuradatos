namespace BankQueueSimuladorBlazor.Models;

/// <summary>
/// Categorías de atención del banco.
/// El orden numérico NO implica prioridad automática en el código;
/// la prioridad real la decide el EquidadDispatcher (Services/EquidadDispatcher.cs).
/// </summary>
public enum Categoria
{
    General = 0,
    Prioritaria = 1, // Embarazadas / Personas con discapacidad
    Preferente = 2   // Personas mayores de 60 años
}

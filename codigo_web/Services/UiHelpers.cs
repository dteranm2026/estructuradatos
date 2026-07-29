using BankQueueSimuladorBlazor.Models;

namespace BankQueueSimuladorBlazor.Services;

/// <summary>Iconos y colores compartidos entre páginas para representar categorías y estados.</summary>
public static class UiHelpers
{
    public static string Icono(Categoria c) => c switch
    {
        Categoria.Preferente => "👴",
        Categoria.Prioritaria => "🤰",
        _ => "👤"
    };

    public static string Color(Categoria c) => c switch
    {
        Categoria.Preferente => "#d4af37",
        Categoria.Prioritaria => "#4aa3df",
        _ => "#9aa0a6"
    };

    public static string IconoEstado(EstadoCaja e) => e switch
    {
        EstadoCaja.Atendiendo => "🟢",
        EstadoCaja.Disponible => "🔵",
        EstadoCaja.FueraDeServicio => "🔴",
        _ => "❔"
    };

    public static string FormatoTiempo(TimeSpan t) =>
        t.TotalHours >= 1 ? t.ToString(@"hh\:mm\:ss") : t.ToString(@"mm\:ss");
}

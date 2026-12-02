using Gestor_de_tracks_movil.Helpers;

namespace Gestor_de_tracks_movil.ViewModels;

/// <summary>Casilla de filtro por género con el total de pistas de toda la biblioteca.</summary>
public sealed class FiltroGenero(string nombre, string clave, int cantidad, bool seleccionado) : ObservableObject
{
    private bool seleccionado = seleccionado;

    public string Nombre { get; } = nombre;
    public string Clave { get; } = clave;
    public int Cantidad { get; } = cantidad;
    public string Descripcion => $"{Nombre}, {Cantidad} pistas{(Seleccionado ? ", marcado" : string.Empty)}";

    public bool Seleccionado
    {
        get => seleccionado;
        set
        {
            if (SetProperty(ref seleccionado, value)) OnPropertyChanged(nameof(Descripcion));
        }
    }
}

/// <summary>Estrella del selector de calificación del formulario.</summary>
public sealed class OpcionCalificacion(int valor) : ObservableObject
{
    private bool activa;

    public int Valor { get; } = valor;
    public string Descripcion => $"Calificar con {Valor} de 5";

    public bool Activa
    {
        get => activa;
        set => SetProperty(ref activa, value);
    }
}

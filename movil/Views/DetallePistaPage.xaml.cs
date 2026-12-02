using Gestor_de_tracks_movil.Models;

namespace Gestor_de_tracks_movil.Views;

/// <summary>Detalle de una pista (modalDetalle del escritorio).</summary>
public partial class DetallePistaPage : ContentPage
{
    public DetallePistaPage(Pista pista)
    {
        InitializeComponent();
        BindingContext = pista;
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        if (Navigation.ModalStack.LastOrDefault() == this) await Navigation.PopModalAsync();
    }
}

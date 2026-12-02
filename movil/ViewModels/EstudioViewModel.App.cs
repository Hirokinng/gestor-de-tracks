using Gestor_de_tracks_movil.Services;

namespace Gestor_de_tracks_movil.ViewModels;

public sealed partial class EstudioViewModel
{
    /// <summary>Constructor usado por MainPage.xaml: biblioteca local y diálogos de la app.</summary>
    public EstudioViewModel() : this(ServiciosApp.Biblioteca, ServiciosApp.Ui)
    {
    }
}

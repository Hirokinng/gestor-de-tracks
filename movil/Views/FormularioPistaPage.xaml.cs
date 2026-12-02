using Gestor_de_tracks_movil.ViewModels;

namespace Gestor_de_tracks_movil.Views;

/// <summary>Formulario de Nueva Pista / Editar Pista.</summary>
public partial class FormularioPistaPage : ContentPage
{
    private readonly FormularioPistaViewModel formulario;

    public FormularioPistaPage(FormularioPistaViewModel formulario)
    {
        InitializeComponent();
        BindingContext = this.formulario = formulario;
    }

    // Mientras se guarda, Atrás no cierra el formulario.
    protected override bool OnBackButtonPressed() => formulario.Guardando || base.OnBackButtonPressed();
}

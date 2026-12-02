using System.ComponentModel;
using Gestor_de_tracks_movil.ViewModels;

namespace Gestor_de_tracks_movil;

public partial class MainPage : ContentPage
{
    private bool arrastrando;
    private bool sincronizando;
    private Window? ventana;

    public MainPage()
    {
        InitializeComponent();
        // El reproductor XAML ya existe: se entrega esa misma instancia al ViewModel.
        ViewModel.SetMediaElement(MediaPlayer);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private async void OnLoaded(object? sender, EventArgs e)
    {
        ViewModel.SetMediaElement(MediaPlayer);
        ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ventana = Window;
        if (ventana is not null)
        {
            ventana.Stopped -= OnWindowStopped;
            ventana.Stopped += OnWindowStopped;
        }
        // Abre la biblioteca local la primera vez que se muestra la página.
        await ViewModel.IniciarAsync();
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        if (ventana is not null) ventana.Stopped -= OnWindowStopped;
        ventana = null;
        ViewModel.DetachMediaElement();
    }

    // Al salir al segundo plano se pausa; no se reproduce en segundo plano.
    private void OnWindowStopped(object? sender, EventArgs e) => ViewModel.PausarReproduccion();

    private void OnSeekStarted(object? sender, EventArgs e) => arrastrando = true;

    private async void OnSeekCompleted(object? sender, EventArgs e)
    {
        var segundos = SeekSlider.Value;
        arrastrando = false;
        await ViewModel.AvanzarAsync(segundos);
    }

    private async void OnSeekValueChanged(object? sender, ValueChangedEventArgs e)
    {
        // Teclado y lectores de pantalla pueden cambiar el valor sin arrastrar.
        if (!arrastrando && !sincronizando && ViewModel is not null &&
            Math.Abs(e.NewValue - ViewModel.PosicionSegundos) > 0.75)
            await ViewModel.AvanzarAsync(e.NewValue);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(EstudioViewModel.PosicionSegundos) || arrastrando) return;
        sincronizando = true;
        SeekSlider.Value = ViewModel.PosicionSegundos;
        sincronizando = false;
    }
}

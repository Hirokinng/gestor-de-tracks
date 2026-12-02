using Gestor_de_tracks_movil.Models;
using Gestor_de_tracks_movil.ViewModels;
using Gestor_de_tracks_movil.Views;

namespace Gestor_de_tracks_movil.Services;

/// <summary>Instancias compartidas de la app: biblioteca en la carpeta de datos y servicio de interfaz.</summary>
public static class ServiciosApp
{
    private static Biblioteca? biblioteca;
    public static Biblioteca Biblioteca => biblioteca ??= new Biblioteca(FileSystem.Current.AppDataDirectory);
    public static IServicioUi Ui { get; } = new ServicioUi();
}

/// <summary>Formulario y detalle como páginas modales; confirmaciones con los diálogos nativos.</summary>
public sealed class ServicioUi : IServicioUi
{
    private static readonly FilePickerFileType TiposAudio = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        [DevicePlatform.Android] = new[] { "audio/*" },
        [DevicePlatform.iOS] = new[] { "public.audio" },
        [DevicePlatform.MacCatalyst] = new[] { "public.audio" },
        [DevicePlatform.WinUI] = new[] { ".mp3", ".wav", ".m4a", ".aac", ".ogg", ".flac", ".wma" },
    });

    private static Page PaginaRaiz => Application.Current?.MainPage ?? throw new InvalidOperationException("La ventana principal no está disponible.");
    private static INavigation Navegacion => PaginaRaiz.Navigation;
    private static Page PaginaVisible => Navegacion.ModalStack.LastOrDefault() ?? PaginaRaiz;

    public Task MostrarFormularioAsync(FormularioPistaViewModel formulario) => Navegacion.PushModalAsync(new FormularioPistaPage(formulario));

    public async Task CerrarFormularioAsync()
    {
        if (Navegacion.ModalStack.LastOrDefault() is FormularioPistaPage) await Navegacion.PopModalAsync();
    }

    public Task MostrarDetalleAsync(Pista pista) => Navegacion.PushModalAsync(new DetallePistaPage(pista));

    public Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar, string cancelar) =>
        PaginaVisible.DisplayAlert(titulo, mensaje, aceptar, cancelar);

    public Task AvisarAsync(string titulo, string mensaje) => PaginaVisible.DisplayAlert(titulo, mensaje, "Aceptar");

    public async Task<AudioElegido?> ElegirAudioAsync()
    {
        // El selector del sistema entrega solo el archivo elegido; no hace falta acceso general al almacenamiento.
        var resultado = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Elige un archivo de audio", FileTypes = TiposAudio });
        return resultado is null ? null : new AudioElegido(resultado.FileName, () => resultado.OpenReadAsync());
    }
}

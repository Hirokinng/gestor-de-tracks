using Gestor_de_tracks_movil.Models;
using Gestor_de_tracks_movil.ViewModels;

namespace Gestor_de_tracks_movil.Services;

/// <summary>
/// Diálogos y navegación que necesitan los ViewModels (los StudioModal del escritorio).
/// La app usa páginas modales de MAUI; las pruebas usan un doble sin interfaz.
/// </summary>
public interface IServicioUi
{
    Task MostrarFormularioAsync(FormularioPistaViewModel formulario);
    Task CerrarFormularioAsync();
    Task MostrarDetalleAsync(Pista pista);
    Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar, string cancelar);
    Task AvisarAsync(string titulo, string mensaje);
    Task<AudioElegido?> ElegirAudioAsync();
}

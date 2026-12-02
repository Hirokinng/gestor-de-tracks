using Gestor_de_tracks_movil.Helpers;
using SQLite;

namespace Gestor_de_tracks_movil.Models;

/// <summary>
/// Pista (sesión) de la biblioteca. Mismas columnas que la tabla pistas del programa de escritorio:
/// _id, titulo, artista, genero, fase, calificacion, comentario, archivoAudio y nombreAudio.
/// </summary>
[Table("pistas")]
public sealed class Pista : ObservableObject
{
    /// <summary>Las copias de audio se guardan como /uploads/&lt;archivo&gt;, igual que en escritorio.</summary>
    public const string PrefijoUploads = "/uploads/";

    [PrimaryKey, Column("_id")]
    public string Id { get; set; } = string.Empty;
    [Column("titulo"), NotNull]
    public string Titulo { get; set; } = string.Empty;
    [Column("artista"), NotNull]
    public string Artista { get; set; } = string.Empty;
    [Column("genero"), NotNull]
    public string Genero { get; set; } = string.Empty;
    [Column("fase"), NotNull]
    public string Fase { get; set; } = ReglasPista.FaseInicial;
    [Column("calificacion")]
    public int Calificacion { get; set; }
    [Column("comentario"), NotNull]
    public string Comentario { get; set; } = string.Empty;
    [Column("archivoAudio")]
    public string? ArchivoAudio { get; set; }
    [Column("nombreAudio")]
    public string? NombreAudio { get; set; }

    [Ignore] public bool TieneAudio => ArchivoAudio is { Length: > 9 } ruta && ruta.StartsWith(PrefijoUploads, StringComparison.Ordinal);
    [Ignore] public string? NombreArchivo => TieneAudio ? ArchivoAudio![PrefijoUploads.Length..] : null;
    [Ignore] public string GeneroTexto => string.IsNullOrWhiteSpace(Genero) ? "Sin género" : Genero;
    [Ignore] private int CalificacionValida => Math.Clamp(Calificacion, 0, 5);
    [Ignore] public string Estrellas => new string('★', CalificacionValida) + new string('☆', 5 - CalificacionValida);
    [Ignore] public string CalificacionTexto => $"{CalificacionValida}/5";
    [Ignore] public string CalificacionDescripcion => $"Calificación: {CalificacionValida} de 5";
    [Ignore] public bool TieneComentario => !string.IsNullOrWhiteSpace(Comentario);
    [Ignore] public string ComentarioTexto => TieneComentario ? Comentario : "Sin comentario.";
    [Ignore] public string AudioTexto => TieneAudio ? NombreAudio ?? "Audio adjunto" : "Sin audio adjunto";

    // Estado del reproductor para el botón de la tarjeta (no se guarda).
    private bool esActual;
    private bool estaReproduciendo;

    [Ignore]
    public bool EsActual
    {
        get => esActual;
        set => SetProperty(ref esActual, value);
    }

    [Ignore]
    public bool EstaReproduciendo
    {
        get => estaReproduciendo;
        set
        {
            if (!SetProperty(ref estaReproduciendo, value)) return;
            OnPropertyChanged(nameof(BotonAudioTexto));
            OnPropertyChanged(nameof(BotonAudioDescripcion));
        }
    }

    [Ignore] public string BotonAudioTexto => EstaReproduciendo ? "Ⅱ  Pausar" : "▶  Reproducir";
    [Ignore] public string BotonAudioDescripcion => $"{(EstaReproduciendo ? "Pausar" : "Reproducir")} {Titulo}";
}

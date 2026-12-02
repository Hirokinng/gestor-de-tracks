using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Gestor_de_tracks_movil.Models;

/// <summary>Campos que envía el formulario al guardar (titulo, artista, genero, fase, calificacion, comentario).</summary>
public sealed record PistaEntrada(string? Titulo, string? Artista, string? Genero, string? Fase, int? Calificacion, string? Comentario);

public sealed class ErrorValidacion(string mensaje) : Exception(mensaje);

/// <summary>
/// Reglas del programa de escritorio (models/Pista.js y storage.js): fases, validación,
/// título a partir del audio y normalización de géneros.
/// </summary>
public static partial class ReglasPista
{
    public const string FaseInicial = "Composición";
    public const string SinTitulo = "Sin título";
    // Arreglo: el Picker de MAUI necesita una lista IList.
    public static readonly IReadOnlyList<string> Fases = new[] { "Composición", "Grabación", "Mezcla", "Masterización", "Finalizado" };
    private static readonly CultureInfo Espanol = CultureInfo.GetCultureInfo("es-ES");

    /// <summary>
    /// Equivale a validarPista. Título opcional: si queda vacío se usa el nombre original del audio
    /// (nuevo o guardado), luego el título anterior y por último «Sin título».
    /// </summary>
    public static Pista Validar(PistaEntrada datos, Pista? anterior, string? nombreAudio)
    {
        var pista = new Pista
        {
            Id = anterior?.Id ?? string.Empty,
            ArchivoAudio = anterior?.ArchivoAudio,
            NombreAudio = nombreAudio ?? anterior?.NombreAudio,
        };
        var titulo = (datos.Titulo ?? anterior?.Titulo ?? string.Empty).Trim();
        pista.Titulo = titulo.Length > 0 ? titulo
            : !string.IsNullOrWhiteSpace(pista.NombreAudio) ? pista.NombreAudio!
            : !string.IsNullOrWhiteSpace(anterior?.Titulo) ? anterior!.Titulo
            : SinTitulo;

        var artista = datos.Artista ?? anterior?.Artista;
        if (string.IsNullOrWhiteSpace(artista)) throw new ErrorValidacion("El artista es obligatorio.");
        pista.Artista = artista.Trim();

        var genero = datos.Genero ?? anterior?.Genero;
        if (string.IsNullOrWhiteSpace(genero)) throw new ErrorValidacion("El género es obligatorio.");
        pista.Genero = NormalizarGenero(genero);

        pista.Fase = datos.Fase ?? anterior?.Fase ?? FaseInicial;
        if (!Fases.Contains(pista.Fase)) throw new ErrorValidacion("Selecciona una fase válida.");

        var calificacion = datos.Calificacion ?? anterior?.Calificacion;
        if (calificacion is null or < 1 or > 5) throw new ErrorValidacion("La calificación debe ser un número entero entre 1 y 5.");
        pista.Calificacion = calificacion.Value;

        pista.Comentario = (datos.Comentario ?? anterior?.Comentario ?? string.Empty).Trim();
        return pista;
    }

    /// <summary>NFC y espacios simples; conserva mayúsculas para mostrar.</summary>
    public static string NormalizarGenero(string? nombre) =>
        Espacios().Replace((nombre ?? string.Empty).Normalize(NormalizationForm.FormC).Trim(), " ");

    /// <summary>Clave para comparar géneros sin distinguir mayúsculas (claveGenero en escritorio).</summary>
    public static string ClaveGenero(string? nombre) => NormalizarGenero(nombre).ToLower(Espanol);

    /// <summary>Búsqueda por título o artista combinada con cualquiera de los géneros marcados.</summary>
    public static bool Coincide(Pista pista, string busqueda, IReadOnlyCollection<string> clavesGenero)
    {
        var texto = busqueda.Trim();
        return (clavesGenero.Count == 0 || clavesGenero.Contains(ClaveGenero(pista.Genero))) &&
               (Espanol.CompareInfo.IndexOf(pista.Titulo, texto, CompareOptions.IgnoreCase) >= 0 ||
                Espanol.CompareInfo.IndexOf(pista.Artista, texto, CompareOptions.IgnoreCase) >= 0);
    }

    public static int CompararNombres(string a, string b) => string.Compare(a, b, Espanol, CompareOptions.IgnoreCase);

    /// <summary>Nombre original del archivo: sin ruta ni caracteres de control.</summary>
    public static string LimpiarNombreArchivo(string? nombre)
    {
        var limpio = (nombre ?? string.Empty).Replace('\\', '/').Split('/').Last();
        limpio = new string(limpio.Where(c => !char.IsControl(c)).ToArray()).Normalize(NormalizationForm.FormC).Trim();
        return limpio.Length > 0 ? limpio : "Audio";
    }

    /// <summary>Extensión segura para la copia interna, como en server.js.</summary>
    public static string ExtensionSegura(string nombre)
    {
        var extension = Path.GetExtension(nombre).ToLowerInvariant();
        return Extension().IsMatch(extension) ? extension : string.Empty;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacios();
    [GeneratedRegex(@"^\.[a-z0-9]{1,10}$")]
    private static partial Regex Extension();
}

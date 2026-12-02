using System.Collections.ObjectModel;
using System.Windows.Input;
using Gestor_de_tracks_movil.Helpers;
using Gestor_de_tracks_movil.Models;
using Gestor_de_tracks_movil.Services;

namespace Gestor_de_tracks_movil.ViewModels;

/// <summary>
/// Formulario de Nueva Pista / Editar Pista (modalFormulario del escritorio): validación propia,
/// sugerencias de género, archivo de audio y bloqueo mientras se guarda.
/// </summary>
public sealed class FormularioPistaViewModel : ObservableObject
{
    private const string AyudaGeneroInicial = "Escribe un género nuevo o elige uno de tu biblioteca.";
    private readonly Biblioteca biblioteca;
    private readonly IServicioUi ui;
    private readonly IReadOnlyList<string> generos;
    private readonly Func<Pista, Task> alGuardar;
    private readonly Action<string>? liberarAudio;
    private readonly Pista? edicion;
    private string titulo = string.Empty;
    private string artista = string.Empty;
    private string genero = string.Empty;
    private string fase = ReglasPista.FaseInicial;
    private int calificacion;
    private string comentario = string.Empty;
    private AudioElegido? audioElegido;
    private string errorArtista = string.Empty;
    private string errorGenero = string.Empty;
    private string errorCalificacion = string.Empty;
    private string errorFormulario = string.Empty;
    private string ayudaGenero = AyudaGeneroInicial;
    private bool guardando;

    public FormularioPistaViewModel(Biblioteca biblioteca, IServicioUi ui, IReadOnlyList<string> generos, Pista? edicion,
        Func<Pista, Task> alGuardar, Action<string>? liberarAudio = null)
    {
        this.biblioteca = biblioteca;
        this.ui = ui;
        this.generos = generos;
        this.edicion = edicion;
        this.alGuardar = alGuardar;
        this.liberarAudio = liberarAudio;
        for (var valor = 1; valor <= 5; valor++) OpcionesCalificacion.Add(new OpcionCalificacion(valor));
        if (edicion is not null)
        {
            titulo = edicion.Titulo;
            artista = edicion.Artista;
            genero = edicion.Genero;
            fase = ReglasPista.Fases.Contains(edicion.Fase) ? edicion.Fase : ReglasPista.FaseInicial;
            comentario = edicion.Comentario;
            Calificar(edicion.Calificacion);
        }
        ActualizarSugerencias();

        GuardarCommand = new Command(async () => await GuardarAsync());
        CancelarCommand = new Command(async () => { if (!Guardando) await ui.CerrarFormularioAsync(); });
        CalificarCommand = new Command<OpcionCalificacion>(opcion => { if (opcion is not null && !Guardando) Calificar(opcion.Valor); });
        ElegirGeneroCommand = new Command<string>(nombre => { if (!string.IsNullOrEmpty(nombre) && !Guardando) Genero = nombre; });
        ElegirAudioCommand = new Command(async () => await ElegirAudioAsync());
        QuitarAudioCommand = new Command(() => { if (!Guardando) AudioElegido = null; });
    }

    public bool EsEdicion => edicion is not null;
    public string TituloPagina => EsEdicion ? "Editar Pista" : "Nueva Pista";
    public IReadOnlyList<string> Fases => ReglasPista.Fases;
    public ObservableCollection<string> SugerenciasGenero { get; } = new();
    public ObservableCollection<OpcionCalificacion> OpcionesCalificacion { get; } = new();

    public string Titulo { get => titulo; set => SetProperty(ref titulo, value ?? string.Empty); }
    public string Artista { get => artista; set { if (SetProperty(ref artista, value ?? string.Empty)) ErrorArtista = string.Empty; } }
    public string Genero
    {
        get => genero;
        set
        {
            if (!SetProperty(ref genero, value ?? string.Empty)) return;
            ErrorGenero = string.Empty;
            ActualizarSugerencias();
        }
    }
    public string Fase { get => fase; set => SetProperty(ref fase, value ?? ReglasPista.FaseInicial); }
    public int Calificacion { get => calificacion; private set { if (SetProperty(ref calificacion, value)) OnPropertyChanged(nameof(CalificacionTexto)); } }
    public string CalificacionTexto => Calificacion == 0 ? "Sin calificar" : $"{Calificacion} de 5";
    public string Comentario { get => comentario; set => SetProperty(ref comentario, value ?? string.Empty); }

    public AudioElegido? AudioElegido
    {
        get => audioElegido;
        private set
        {
            if (!SetProperty(ref audioElegido, value)) return;
            foreach (var nombre in new[] { nameof(AudioTexto), nameof(HayAudioElegido), nameof(ElegirAudioTexto), nameof(TituloMarcador) }) OnPropertyChanged(nombre);
        }
    }
    public bool HayAudioElegido => AudioElegido is not null;
    public string AudioTexto => AudioElegido is not null ? $"Nuevo: {ReglasPista.LimpiarNombreArchivo(AudioElegido.NombreArchivo)}"
        : edicion?.TieneAudio == true ? $"Actual: {edicion.AudioTexto}" : "Ningún archivo seleccionado";
    public string ElegirAudioTexto => AudioElegido is not null || edicion?.TieneAudio == true ? "Reemplazar audio" : "Elegir audio";
    public string TituloMarcador => AudioElegido is not null ? ReglasPista.LimpiarNombreArchivo(AudioElegido.NombreArchivo)
        : edicion?.NombreAudio ?? "Usar el nombre del archivo de audio";

    public string ErrorArtista { get => errorArtista; private set { if (SetProperty(ref errorArtista, value)) OnPropertyChanged(nameof(HayErrorArtista)); } }
    public string ErrorGenero { get => errorGenero; private set { if (SetProperty(ref errorGenero, value)) OnPropertyChanged(nameof(HayErrorGenero)); } }
    public string ErrorCalificacion { get => errorCalificacion; private set { if (SetProperty(ref errorCalificacion, value)) OnPropertyChanged(nameof(HayErrorCalificacion)); } }
    public string ErrorFormulario { get => errorFormulario; private set { if (SetProperty(ref errorFormulario, value)) OnPropertyChanged(nameof(HayErrorFormulario)); } }
    public bool HayErrorArtista => ErrorArtista.Length > 0;
    public bool HayErrorGenero => ErrorGenero.Length > 0;
    public bool HayErrorCalificacion => ErrorCalificacion.Length > 0;
    public bool HayErrorFormulario => ErrorFormulario.Length > 0;
    public string AyudaGenero { get => ayudaGenero; private set => SetProperty(ref ayudaGenero, value); }
    public bool HaySugerencias => SugerenciasGenero.Count > 0;

    public bool Guardando
    {
        get => guardando;
        private set
        {
            if (!SetProperty(ref guardando, value)) return;
            OnPropertyChanged(nameof(Disponible));
            OnPropertyChanged(nameof(GuardarTexto));
        }
    }
    public bool Disponible => !Guardando;
    public string GuardarTexto => Guardando ? "Guardando…" : "Guardar";

    public ICommand GuardarCommand { get; }
    public ICommand CancelarCommand { get; }
    public ICommand CalificarCommand { get; }
    public ICommand ElegirGeneroCommand { get; }
    public ICommand ElegirAudioCommand { get; }
    public ICommand QuitarAudioCommand { get; }

    public void Calificar(int valor)
    {
        Calificacion = Math.Clamp(valor, 0, 5);
        foreach (var opcion in OpcionesCalificacion) opcion.Activa = opcion.Valor <= Calificacion;
        ErrorCalificacion = string.Empty;
    }

    private void ActualizarSugerencias()
    {
        var clave = ReglasPista.ClaveGenero(Genero);
        SugerenciasGenero.Clear();
        foreach (var nombre in generos.Where(nombre => ReglasPista.ClaveGenero(nombre).Contains(clave) && ReglasPista.ClaveGenero(nombre) != clave))
            SugerenciasGenero.Add(nombre);
        OnPropertyChanged(nameof(HaySugerencias));
        AyudaGenero = clave.Length > 0 && !generos.Any(nombre => ReglasPista.ClaveGenero(nombre) == clave)
            ? "Este género se añadirá a tu biblioteca al guardar la pista."
            : AyudaGeneroInicial;
    }

    private async Task ElegirAudioAsync()
    {
        if (Guardando) return;
        try
        {
            var audio = await ui.ElegirAudioAsync();
            if (audio is not null) AudioElegido = audio;
        }
        catch (Exception ex)
        {
            ErrorFormulario = "No se pudo abrir el selector de archivos. Inténtalo de nuevo.";
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    /// <summary>Artista y género obligatorios sin espacios vacíos y calificación entera entre 1 y 5.</summary>
    public bool Validar()
    {
        ErrorFormulario = string.Empty;
        ErrorArtista = string.IsNullOrWhiteSpace(Artista) ? "Completa este campo." : string.Empty;
        ErrorGenero = string.IsNullOrWhiteSpace(Genero) ? "Completa este campo." : string.Empty;
        ErrorCalificacion = Calificacion is < 1 or > 5 ? "Elige una calificación del 1 al 5." : string.Empty;
        return !HayErrorArtista && !HayErrorGenero && !HayErrorCalificacion;
    }

    /// <summary>Cierra el formulario solo si la biblioteca guardó la pista; un error lo deja abierto.</summary>
    public async Task<bool> GuardarAsync()
    {
        if (Guardando || !Validar()) return false;
        var datos = new PistaEntrada(Titulo.Trim(), Artista.Trim(), Genero.Trim(), Fase, Calificacion, Comentario.Trim());
        Guardando = true;
        Pista? guardada = null;
        try
        {
            if (edicion is null) guardada = await biblioteca.CrearAsync(datos, AudioElegido);
            else
            {
                // Detiene el audio en reproducción antes de reemplazar su copia.
                if (AudioElegido is not null) liberarAudio?.Invoke(edicion.Id);
                guardada = await biblioteca.ActualizarAsync(edicion.Id, datos, AudioElegido);
                if (guardada is null) ErrorFormulario = "No se pudo guardar. La pista ya no existe. Actualiza el catálogo.";
            }
        }
        catch (ErrorValidacion ex)
        {
            ErrorFormulario = $"No se pudo guardar. {ex.Message}";
        }
        catch (Exception ex)
        {
            ErrorFormulario = "No se pudo guardar o leer la biblioteca local. Revisa el espacio disponible e inténtalo de nuevo.";
            System.Diagnostics.Debug.WriteLine(ex);
        }
        finally
        {
            Guardando = false;
        }
        if (guardada is null) return false;
        await ui.CerrarFormularioAsync();
        await alGuardar(guardada);
        return true;
    }
}

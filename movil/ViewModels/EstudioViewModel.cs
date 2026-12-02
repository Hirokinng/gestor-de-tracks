using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Core.Primitives;
using CommunityToolkit.Maui.Views;
using Gestor_de_tracks_movil.Helpers;
using Gestor_de_tracks_movil.Models;
using Gestor_de_tracks_movil.Services;

namespace Gestor_de_tracks_movil.ViewModels;

/// <summary>
/// Pantalla principal (appEstudio.js): catálogo con búsqueda, filtros de género y CRUD, y el
/// reproductor (reproductor.js). En móvil hay un único reproductor para la pista elegida.
/// </summary>
public sealed partial class EstudioViewModel : ObservableObject
{
    private readonly Biblioteca biblioteca;
    private readonly IServicioUi ui;
    private readonly HashSet<string> generosSeleccionados = new();
    private List<string> generosBiblioteca = new();
    private MediaElement? media;
    private bool iniciado;
    private bool cargando;
    private bool cargaFallida;
    private string estadoCatalogo = "Cargando pistas…";
    private string busqueda = string.Empty;
    private Pista? pistaActual;
    private bool reproducirAlAbrir;
    private bool abriendo;
    private bool fallo;
    private bool terminada;
    private bool estaReproduciendo;
    private string estadoAudio = string.Empty;
    private string errorAudio = string.Empty;
    private double posicionSegundos;
    private double duracionSegundos;
    private double volumen = 1;
    private bool silenciado;

    public EstudioViewModel(Biblioteca biblioteca, IServicioUi ui)
    {
        this.biblioteca = biblioteca;
        this.ui = ui;
        RecargarCommand = new Command(async () => await CargarAsync());
        NuevaPistaCommand = new Command(async () => await AbrirFormularioAsync(null));
        EditarPistaCommand = new Command<Pista>(async pista => { if (pista is not null) await AbrirFormularioAsync(pista); });
        EliminarPistaCommand = new Command<Pista>(async pista => { if (pista is not null) await EliminarAsync(pista); });
        VerDetalleCommand = new Command<Pista>(async pista => { if (pista is not null) await ui.MostrarDetalleAsync(pista); });
        AlternarGeneroCommand = new Command<FiltroGenero>(AlternarGenero);
        LimpiarGenerosCommand = new Command(LimpiarGeneros);
        LimpiarBusquedaCommand = new Command(() => Busqueda = string.Empty);
        ReproducirPistaCommand = new Command<Pista>(async pista => await ReproducirPistaAsync(pista));
        ReproducirPausarCommand = new Command(async () => await ReproducirPistaAsync(pistaActual));
        SilenciarCommand = new Command(() => Silenciado = !Silenciado);
        ReintentarAudioCommand = new Command(() => { if (pistaActual is not null) Cargar(pistaActual); });
        EditarPistaActualCommand = new Command(async () => { if (pistaActual is not null) await AbrirFormularioAsync(pistaActual); });
        CerrarReproductorCommand = new Command(LiberarActual);
    }

    // ── Catálogo ────────────────────────────────────────────────────────────
    public ObservableCollection<Pista> Pistas { get; } = new();
    public ObservableCollection<Pista> PistasFiltradas { get; } = new();
    public ObservableCollection<FiltroGenero> FiltrosGenero { get; } = new();
    public IReadOnlyList<string> GenerosBiblioteca => generosBiblioteca;
    public int TotalPistas => Pistas.Count;
    public string EstadoCatalogo { get => estadoCatalogo; private set => SetProperty(ref estadoCatalogo, value); }
    public bool Cargando { get => cargando; private set => SetProperty(ref cargando, value); }
    public bool CargaFallida { get => cargaFallida; private set => SetProperty(ref cargaFallida, value); }
    public bool HayFiltrosGenero => FiltrosGenero.Count > 0;
    public bool HayGenerosSeleccionados => generosSeleccionados.Count > 0;
    public bool HayBusqueda => Busqueda.Length > 0;
    public string MensajeVacio => CargaFallida ? "No se pudieron cargar las pistas."
        : HayBusqueda || HayGenerosSeleccionados ? "No hay pistas que coincidan. Prueba otra búsqueda o limpia los filtros de género."
        : "El rack está vacío. Inicia una nueva sesión para comenzar.";
    public string Busqueda
    {
        get => busqueda;
        set
        {
            if (!SetProperty(ref busqueda, value ?? string.Empty)) return;
            OnPropertyChanged(nameof(HayBusqueda));
            FiltrarPistas();
        }
    }

    // ── Reproductor ─────────────────────────────────────────────────────────
    public Pista? PistaActual => pistaActual;
    public bool HayPistaActual => pistaActual is not null;
    public string TituloActual => pistaActual?.Titulo ?? string.Empty;
    public string ArtistaActual => pistaActual is null ? string.Empty : $"{pistaActual.Artista} · {pistaActual.Fase}";
    public bool EstaReproduciendo
    {
        get => estaReproduciendo;
        private set
        {
            if (pistaActual is not null) pistaActual.EstaReproduciendo = value;
            if (!SetProperty(ref estaReproduciendo, value)) return;
            OnPropertyChanged(nameof(IconoReproducir));
            OnPropertyChanged(nameof(DescripcionReproducir));
        }
    }
    public string IconoReproducir => EstaReproduciendo ? "Ⅱ" : "▶";
    public string DescripcionReproducir => $"{(EstaReproduciendo ? "Pausar" : "Reproducir")} {TituloActual}";
    public bool Abriendo { get => abriendo; private set { if (SetProperty(ref abriendo, value)) OnPropertyChanged(nameof(PuedeAvanzar)); } }
    public string EstadoAudio { get => estadoAudio; private set => SetProperty(ref estadoAudio, value); }
    public string ErrorAudio { get => errorAudio; private set { if (SetProperty(ref errorAudio, value)) OnPropertyChanged(nameof(HayErrorAudio)); } }
    public bool HayErrorAudio => ErrorAudio.Length > 0;
    public double PosicionSegundos { get => posicionSegundos; private set { if (SetProperty(ref posicionSegundos, value)) OnPropertyChanged(nameof(PosicionTexto)); } }
    public double DuracionSegundos
    {
        get => duracionSegundos;
        private set
        {
            if (!SetProperty(ref duracionSegundos, value)) return;
            OnPropertyChanged(nameof(DuracionTexto));
            OnPropertyChanged(nameof(AvanceMaximo));
            OnPropertyChanged(nameof(PuedeAvanzar));
        }
    }
    public string PosicionTexto => Tiempo(PosicionSegundos);
    /// <summary>Duración desconocida («—:—») hasta cargar los metadatos, como en escritorio.</summary>
    public string DuracionTexto => DuracionSegundos > 0 ? Tiempo(DuracionSegundos) : "—:—";
    public double AvanceMaximo => Math.Max(1, DuracionSegundos);
    public bool PuedeAvanzar => DuracionSegundos > 0 && !Abriendo && !fallo;

    public double Volumen
    {
        get => volumen;
        set
        {
            if (!double.IsFinite(value) || !SetProperty(ref volumen, Math.Clamp(value, 0, 1))) return;
            if (media is not null) media.Volume = volumen;
            OnPropertyChanged(nameof(VolumenTexto));
            // Mover el volumen vuelve a activar el sonido, como en el reproductor de escritorio.
            Silenciado = false;
        }
    }
    public string VolumenTexto => $"{Math.Round(Volumen * 100):0}%";
    public bool Silenciado
    {
        get => silenciado;
        set
        {
            if (!SetProperty(ref silenciado, value)) return;
            if (media is not null) media.ShouldMute = value;
            OnPropertyChanged(nameof(SilenciarTexto));
        }
    }
    public string SilenciarTexto => Silenciado ? "Activar sonido" : "Silenciar";

    public ICommand RecargarCommand { get; }
    public ICommand NuevaPistaCommand { get; }
    public ICommand EditarPistaCommand { get; }
    public ICommand EliminarPistaCommand { get; }
    public ICommand VerDetalleCommand { get; }
    public ICommand AlternarGeneroCommand { get; }
    public ICommand LimpiarGenerosCommand { get; }
    public ICommand LimpiarBusquedaCommand { get; }
    public ICommand ReproducirPistaCommand { get; }
    public ICommand ReproducirPausarCommand { get; }
    public ICommand SilenciarCommand { get; }
    public ICommand ReintentarAudioCommand { get; }
    public ICommand EditarPistaActualCommand { get; }
    public ICommand CerrarReproductorCommand { get; }

    // ── Carga del catálogo ──────────────────────────────────────────────────
    public async Task IniciarAsync()
    {
        if (iniciado) return;
        iniciado = true;
        await CargarAsync();
    }

    public async Task CargarAsync()
    {
        Cargando = true;
        CargaFallida = false;
        EstadoCatalogo = "Cargando pistas…";
        try
        {
            var (pistas, generos) = await Task.Run(() => (biblioteca.Listar(), biblioteca.ListarGeneros()));
            AplicarBiblioteca(pistas, generos);
        }
        catch (Exception ex)
        {
            CargaFallida = true;
            EstadoCatalogo = "No se pudieron cargar las pistas. Pulsa Reintentar.";
            OnPropertyChanged(nameof(MensajeVacio));
            System.Diagnostics.Debug.WriteLine(ex);
        }
        finally
        {
            Cargando = false;
        }
    }

    /// <summary>Sustituye el catálogo conservando búsqueda, filtros y la pista del reproductor.</summary>
    public void AplicarBiblioteca(IReadOnlyList<Pista> pistas, IReadOnlyList<string> generos)
    {
        var actual = pistaActual;
        Pistas.Clear();
        foreach (var pista in pistas) Pistas.Add(pista);
        generosBiblioteca = generos.ToList();
        OnPropertyChanged(nameof(GenerosBiblioteca));
        OnPropertyChanged(nameof(TotalPistas));

        if (actual is not null)
        {
            var nueva = Pistas.FirstOrDefault(pista => pista.Id == actual.Id);
            if (nueva is null || nueva.ArchivoAudio != actual.ArchivoAudio) LiberarActual();
            else
            {
                pistaActual = nueva;
                nueva.EsActual = true;
                nueva.EstaReproduciendo = EstaReproduciendo;
                NotificarPistaActual();
            }
        }
        RenderizarGeneros();
        FiltrarPistas();
    }

    private void RenderizarGeneros()
    {
        var unicos = new Dictionary<string, string>();
        foreach (var nombre in generosBiblioteca.Concat(Pistas.Select(pista => pista.Genero)))
        {
            var clave = ReglasPista.ClaveGenero(nombre);
            if (clave.Length > 0) unicos.TryAdd(clave, nombre);
        }
        generosSeleccionados.IntersectWith(unicos.Keys);
        FiltrosGenero.Clear();
        foreach (var (clave, nombre) in unicos.OrderBy(par => par.Value, Comparer<string>.Create(ReglasPista.CompararNombres)))
            FiltrosGenero.Add(new FiltroGenero(nombre, clave, Pistas.Count(pista => ReglasPista.ClaveGenero(pista.Genero) == clave), generosSeleccionados.Contains(clave)));
        OnPropertyChanged(nameof(HayFiltrosGenero));
        OnPropertyChanged(nameof(HayGenerosSeleccionados));
    }

    private void AlternarGenero(FiltroGenero? filtro)
    {
        if (filtro is null) return;
        filtro.Seleccionado = !filtro.Seleccionado;
        if (filtro.Seleccionado) generosSeleccionados.Add(filtro.Clave);
        else generosSeleccionados.Remove(filtro.Clave);
        OnPropertyChanged(nameof(HayGenerosSeleccionados));
        FiltrarPistas();
    }

    private void LimpiarGeneros()
    {
        generosSeleccionados.Clear();
        foreach (var filtro in FiltrosGenero) filtro.Seleccionado = false;
        OnPropertyChanged(nameof(HayGenerosSeleccionados));
        FiltrarPistas();
    }

    private void FiltrarPistas()
    {
        var coincidencias = Pistas.Where(pista => ReglasPista.Coincide(pista, Busqueda, generosSeleccionados)).ToList();
        PistasFiltradas.Clear();
        foreach (var pista in coincidencias) PistasFiltradas.Add(pista);
        if (!CargaFallida) EstadoCatalogo = $"{PistasFiltradas.Count} de {Pistas.Count} pistas";
        OnPropertyChanged(nameof(MensajeVacio));
    }

    // ── CRUD ────────────────────────────────────────────────────────────────
    private async Task AbrirFormularioAsync(Pista? pista)
    {
        var formulario = new FormularioPistaViewModel(biblioteca, ui, generosBiblioteca, pista, async _ => await CargarAsync(), LiberarAudio);
        await ui.MostrarFormularioAsync(formulario);
    }

    private async Task EliminarAsync(Pista pista)
    {
        var confirmado = await ui.ConfirmarAsync("¿Eliminar esta pista?", $"{pista.Titulo}\n\nEsta acción no se puede deshacer.", "Sí, eliminar", "Cancelar");
        if (!confirmado) return;
        try
        {
            LiberarAudio(pista.Id);
            if (biblioteca.Eliminar(pista.Id) is null) await ui.AvisarAsync("No se pudo eliminar", "La pista ya no existe. Actualiza el catálogo.");
        }
        catch (Exception ex)
        {
            await ui.AvisarAsync("No se pudo eliminar", "No se pudo eliminar la pista. Inténtalo de nuevo.");
            System.Diagnostics.Debug.WriteLine(ex);
            return;
        }
        await CargarAsync();
    }

    /// <summary>Detiene el audio de una pista antes de borrar o reemplazar su archivo.</summary>
    private void LiberarAudio(string idPista)
    {
        if (pistaActual?.Id == idPista) LiberarActual();
    }

    // ── Reproductor (MediaElement) ──────────────────────────────────────────
    public void SetMediaElement(MediaElement elemento)
    {
        if (ReferenceEquals(media, elemento)) return;
        DetachMediaElement();
        media = elemento;
        media.Volume = Volumen;
        media.ShouldMute = Silenciado;
        media.MediaOpened += OnMediaOpened;
        media.MediaEnded += OnMediaEnded;
        media.MediaFailed += OnMediaFailed;
        media.StateChanged += OnStateChanged;
        media.PositionChanged += OnPositionChanged;
    }

    public void DetachMediaElement()
    {
        if (media is null) return;
        PausarReproduccion();
        media.MediaOpened -= OnMediaOpened;
        media.MediaEnded -= OnMediaEnded;
        media.MediaFailed -= OnMediaFailed;
        media.StateChanged -= OnStateChanged;
        media.PositionChanged -= OnPositionChanged;
        media = null;
    }

    /// <summary>Botón de la tarjeta o del reproductor: alterna la pista elegida; otra pista sustituye a la anterior.</summary>
    public async Task ReproducirPistaAsync(Pista? pista)
    {
        if (pista is null || !pista.TieneAudio || media is null) return;
        if (pista != pistaActual || fallo)
        {
            Cargar(pista);
            return;
        }
        if (Abriendo) { reproducirAlAbrir = !reproducirAlAbrir; return; }
        if (EstaReproduciendo) { PausarReproduccion(); return; }
        if (terminada)
        {
            // Como un elemento audio terminado: volver a reproducir empieza desde el principio.
            terminada = false;
            try { await media.SeekTo(TimeSpan.Zero); } catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        }
        media.Play();
    }

    /// <summary>Carga el audio solo al pedir reproducción y lo inicia después de MediaOpened.</summary>
    private void Cargar(Pista pista)
    {
        if (media is null) return;
        var ruta = biblioteca.RutaAudio(pista);
        if (ruta is null) return;
        reproducirAlAbrir = false;
        media.Stop();
        if (pistaActual is not null && pistaActual != pista)
        {
            pistaActual.EstaReproduciendo = false;
            pistaActual.EsActual = false;
        }
        pistaActual = pista;
        pista.EsActual = true;
        fallo = false;
        terminada = false;
        EstaReproduciendo = false;
        ErrorAudio = string.Empty;
        DuracionSegundos = 0;
        PosicionSegundos = 0;
        Abriendo = true;
        EstadoAudio = "Cargando audio…";
        NotificarPistaActual();
        reproducirAlAbrir = true;
        media.MetadataTitle = pista.Titulo;
        media.MetadataArtist = pista.Artista;
        media.Source = MediaSource.FromFile(ruta);
    }

    /// <summary>Cierra el reproductor y suelta el archivo (al eliminar, reemplazar o cerrar).</summary>
    private void LiberarActual()
    {
        reproducirAlAbrir = false;
        var anterior = pistaActual;
        pistaActual = null;
        if (anterior is not null)
        {
            anterior.EstaReproduciendo = false;
            anterior.EsActual = false;
        }
        if (media is not null)
        {
            media.Stop();
            media.Source = null;
        }
        fallo = false;
        terminada = false;
        EstaReproduciendo = false;
        Abriendo = false;
        DuracionSegundos = 0;
        PosicionSegundos = 0;
        ErrorAudio = string.Empty;
        EstadoAudio = string.Empty;
        NotificarPistaActual();
    }

    private void NotificarPistaActual()
    {
        foreach (var nombre in new[] { nameof(PistaActual), nameof(HayPistaActual), nameof(TituloActual), nameof(ArtistaActual), nameof(DescripcionReproducir) })
            OnPropertyChanged(nombre);
    }

    public void PausarReproduccion()
    {
        reproducirAlAbrir = false;
        if (EstaReproduciendo) media?.Pause();
        EstaReproduciendo = false;
    }

    private void OnMediaOpened(object? sender, EventArgs e)
    {
        if (media is null || pistaActual is null) return;
        Abriendo = false;
        DuracionSegundos = Math.Max(0, media.Duration.TotalSeconds);
        if (reproducirAlAbrir) { reproducirAlAbrir = false; media.Play(); }
        else EstadoAudio = "En pausa";
    }

    private void OnMediaEnded(object? sender, EventArgs e)
    {
        terminada = true;
        EstaReproduciendo = false;
        PosicionSegundos = DuracionSegundos;
        EstadoAudio = "Finalizada";
    }

    private void OnMediaFailed(object? sender, MediaFailedEventArgs e)
    {
        if (pistaActual is null) return;
        fallo = true;
        reproducirAlAbrir = false;
        Abriendo = false;
        EstaReproduciendo = false;
        DuracionSegundos = 0;
        EstadoAudio = "Error";
        ErrorAudio = "No se pudo reproducir el audio. Comprueba el archivo o reemplázalo al editar la pista.";
        OnPropertyChanged(nameof(PuedeAvanzar));
        System.Diagnostics.Debug.WriteLine($"MediaFailed: {e.ErrorMessage}");
    }

    private void OnStateChanged(object? sender, MediaStateChangedEventArgs e)
    {
        if (media is null || fallo || pistaActual is null) return;
        EstaReproduciendo = media.CurrentState == MediaElementState.Playing;
        if (EstaReproduciendo) terminada = false;
        EstadoAudio = media.CurrentState switch
        {
            MediaElementState.Playing => "Reproduciendo",
            MediaElementState.Paused => "En pausa",
            MediaElementState.Opening or MediaElementState.Buffering => "Cargando audio…",
            MediaElementState.Stopped => terminada ? "Finalizada" : "En pausa",
            _ => EstadoAudio
        };
    }

    private void OnPositionChanged(object? sender, MediaPositionChangedEventArgs e)
    {
        if (media is null || Abriendo || fallo || pistaActual is null) return;
        DuracionSegundos = Math.Max(0, media.Duration.TotalSeconds);
        PosicionSegundos = Math.Clamp(e.Position.TotalSeconds, 0, DuracionSegundos);
    }

    public async Task AvanzarAsync(double segundos)
    {
        if (media is null || !PuedeAvanzar || !double.IsFinite(segundos)) return;
        terminada = false;
        try { await media.SeekTo(TimeSpan.FromSeconds(Math.Clamp(segundos, 0, DuracionSegundos))); }
        catch (Exception ex)
        {
            ErrorAudio = "No se pudo cambiar la posición del audio. Inténtalo de nuevo.";
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    private static string Tiempo(double segundos) => $"{(int)segundos / 60}:{(int)segundos % 60:00}";
}

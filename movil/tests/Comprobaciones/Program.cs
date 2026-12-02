using System.Text;
using CommunityToolkit.Maui.Views;
using Gestor_de_tracks_movil.Models;
using Gestor_de_tracks_movil.Services;
using Gestor_de_tracks_movil.ViewModels;
using SQLite;

// Comprobaciones de lógica sin dispositivo: SQLite real en carpetas temporales, formulario,
// catálogo y reproductor con un doble del contrato MediaElement 4.1.2.
int aprobadas = 0;
void Comprobar(bool condicion, string nombre)
{
    if (!condicion) throw new Exception("FALLO: " + nombre);
    Console.WriteLine($"OK  {nombre}");
    aprobadas++;
}

var temporal = Path.Combine(Path.GetTempPath(), "gestor-tracks-" + Guid.NewGuid().ToString("N"));
var ui = new UiDoble();
try
{
    // ── Reglas (models/Pista.js) ───────────────────────────────────────────
    var basica = new PistaEntrada("", "Hiro", "  Lo-fi   Beats ", "Mezcla", 4, "  nota  ");
    var validada = ReglasPista.Validar(basica, null, "toma final.wav");
    Comprobar(validada.Titulo == "toma final.wav", "Título vacío usa el nombre completo del audio");
    Comprobar(ReglasPista.Validar(basica, null, null).Titulo == ReglasPista.SinTitulo, "Sin título ni audio se guarda como «Sin título»");
    var antigua = new Pista { Id = "1", Titulo = "Título antiguo", Artista = "A", Genero = "G", Fase = "Mezcla", Calificacion = 3 };
    Comprobar(ReglasPista.Validar(basica, antigua, null).Titulo == "Título antiguo", "Pista antigua sin nombre de audio conserva su título");
    Comprobar(validada.Genero == "Lo-fi Beats" && validada.Comentario == "nota", "Género y comentario normalizados");
    foreach (var (datos, nombre) in new[]
    {
        (basica with { Artista = "  " }, "Artista obligatorio"),
        (basica with { Genero = "" }, "Género obligatorio"),
        (basica with { Fase = "Ensayo" }, "Fase válida obligatoria"),
        (basica with { Calificacion = 0 }, "Calificación mínima 1"),
        (basica with { Calificacion = 6 }, "Calificación máxima 5"),
    })
    {
        var rechazada = false;
        try { ReglasPista.Validar(datos, null, null); } catch (ErrorValidacion) { rechazada = true; }
        Comprobar(rechazada, nombre);
    }
    Comprobar(ReglasPista.ClaveGenero("ROCK  Alternativo") == ReglasPista.ClaveGenero("rock alternativo"), "Clave de género ignora mayúsculas y espacios");
    Comprobar(ReglasPista.ExtensionSegura("x.MP3") == ".mp3" && ReglasPista.ExtensionSegura("x.mp3;rm") == "", "Extensión de la copia saneada");
    Comprobar(ReglasPista.LimpiarNombreArchivo("C:\\musica\\demo.mp3") == "demo.mp3", "Nombre original sin ruta");

    // ── Compatibilidad con una biblioteca creada por el escritorio (storage.js) ──
    var dirEscritorio = Path.Combine(temporal, "escritorio");
    Directory.CreateDirectory(Path.Combine(dirEscritorio, "uploads"));
    File.WriteAllText(Path.Combine(dirEscritorio, "uploads", "abc.mp3"), "audio");
    using (var sqlite = new SQLiteConnection(Path.Combine(dirEscritorio, "pistas.sqlite")))
    {
        sqlite.Execute(@"CREATE TABLE pistas (_id TEXT PRIMARY KEY, titulo TEXT NOT NULL, artista TEXT NOT NULL, genero TEXT NOT NULL,
            fase TEXT NOT NULL CHECK (fase IN ('Composición', 'Grabación', 'Mezcla', 'Masterización', 'Finalizado')),
            calificacion INTEGER NOT NULL CHECK (calificacion BETWEEN 1 AND 5), comentario TEXT NOT NULL DEFAULT '', archivoAudio TEXT, nombreAudio TEXT)");
        sqlite.Execute("CREATE TABLE generos (clave TEXT PRIMARY KEY, nombre TEXT NOT NULL)");
        sqlite.Execute("INSERT INTO pistas VALUES ('d1', 'Demo vieja', 'Banda', 'Jazz', 'Grabación', 2, '', NULL, NULL)");
        sqlite.Execute("INSERT INTO pistas VALUES ('d2', 'Demo nueva', 'Banda', 'Rock', 'Mezcla', 5, 'ok', '/uploads/abc.mp3', 'toma.mp3')");
    }
    using (var deEscritorio = new Biblioteca(dirEscritorio))
    {
        var lista = deEscritorio.Listar();
        Comprobar(lista.Count == 2 && lista[0].Id == "d2" && lista[0].TieneAudio && File.Exists(deEscritorio.RutaAudio(lista[0])),
            "Lee una biblioteca del escritorio (mismo esquema, más recientes primero)");
        Comprobar(deEscritorio.ListarGeneros().SequenceEqual(new[] { "Jazz", "Rock" }), "Importa los géneros de las pistas existentes");
    }

    // ── Biblioteca nueva ───────────────────────────────────────────────────
    var dir = Path.Combine(temporal, "movil");
    var biblioteca = new Biblioteca(dir);
    Comprobar(biblioteca.Listar().Count == 0 && biblioteca.ListarGeneros().Count == 0, "Una instalación nueva empieza con la biblioteca vacía");
    var creada = await biblioteca.CrearAsync(new PistaEntrada("", "Banda", "rock", "Grabación", 5, ""), Audio("Mi Toma.mp3", "uno"));
    var rutaCreada = biblioteca.RutaAudio(creada)!;
    Comprobar(creada.Titulo == "Mi Toma.mp3" && creada.ArchivoAudio!.StartsWith("/uploads/") && creada.ArchivoAudio.EndsWith(".mp3") && File.Exists(rutaCreada),
        "Crear copia el audio a uploads/ con identificador propio");
    var otra = await biblioteca.CrearAsync(new PistaEntrada("Otra", "Banda", "  ROCK ", "Mezcla", 3, ""), null);
    Comprobar(biblioteca.Listar()[0].Id == otra.Id, "El catálogo muestra primero la pista más reciente");
    Comprobar(otra.Genero == "rock" && biblioteca.ListarGeneros().Count == 1, "Un género existente se reutiliza");
    var editada = await biblioteca.ActualizarAsync(creada.Id, new PistaEntrada("", "Banda", "rock", "Masterización", 5, "listo"), null);
    Comprobar(editada!.Titulo == "Mi Toma.mp3" && editada.Fase == "Masterización" && editada.ArchivoAudio == creada.ArchivoAudio, "Editar sin audio conserva el archivo");
    var reemplazada = await biblioteca.ActualizarAsync(creada.Id, new PistaEntrada("Título propio", "Banda", "rock", "Finalizado", 5, ""), Audio("nueva.wav", "dos"));
    Comprobar(reemplazada!.Titulo == "Título propio" && reemplazada.NombreAudio == "nueva.wav" && !File.Exists(rutaCreada) && File.Exists(biblioteca.RutaAudio(reemplazada)!),
        "Reemplazar audio elimina solo la copia anterior");
    var archivosAntes = Directory.GetFiles(biblioteca.DirectorioUploads).Length;
    var rechazo = false;
    try { await biblioteca.CrearAsync(new PistaEntrada("x", "", "rock", "Mezcla", 3, ""), Audio("x.mp3", "x")); } catch (ErrorValidacion) { rechazo = true; }
    Comprobar(rechazo && Directory.GetFiles(biblioteca.DirectorioUploads).Length == archivosAntes, "Una validación fallida no deja audios huérfanos");
    Comprobar(await biblioteca.ActualizarAsync("no-existe", basica, null) is null && biblioteca.Eliminar("no-existe") is null, "Editar o eliminar una pista inexistente devuelve null");
    var rutaReemplazada = biblioteca.RutaAudio(reemplazada)!;
    biblioteca.Eliminar(reemplazada.Id);
    Comprobar(!File.Exists(rutaReemplazada) && biblioteca.Obtener(reemplazada.Id) is null, "Eliminar borra la pista y su copia de audio");
    await biblioteca.CrearAsync(new PistaEntrada("Bolero", "Trío", "Bolero", "Composición", 4, ""), Audio("bolero.mp3", "tres"));
    biblioteca.Dispose();
    biblioteca = new Biblioteca(dir);
    Comprobar(biblioteca.Listar().Count == 2 && biblioteca.ListarGeneros().SequenceEqual(new[] { "Bolero", "rock" }), "Los datos persisten tras reabrir la biblioteca");
    biblioteca.Eliminar(biblioteca.Listar().First(p => p.Titulo == "Bolero").Id);
    Comprobar(biblioteca.ListarGeneros().Contains("Bolero"), "El género persiste aunque ya no tenga pistas");

    // ── Catálogo y formulario (appEstudio.js) ──────────────────────────────
    var vm = new EstudioViewModel(biblioteca, ui);
    var media = new MediaElement();
    await vm.ReproducirPistaAsync(otra);
    Comprobar(vm.PistaActual is null, "El control desconectado no causa NullReferenceException");
    vm.SetMediaElement(media);
    vm.SetMediaElement(media);
    Comprobar(media.Volume == 1 && !media.ShouldMute, "Volumen inicial al 100% aplicado al control");
    await vm.IniciarAsync();
    Comprobar(vm.TotalPistas == 1 && vm.EstadoCatalogo == "1 de 1 pistas" && vm.FiltrosGenero.Count == 2, "Carga inicial del catálogo, contador y géneros");

    vm.NuevaPistaCommand.Execute(null);
    var formulario = ui.UltimoFormulario!;
    Comprobar(!formulario.EsEdicion && formulario.TituloPagina == "Nueva Pista" && formulario.Fase == "Composición", "Nueva sesión abre el formulario vacío");
    Comprobar(!await formulario.GuardarAsync() && formulario.HayErrorArtista && formulario.HayErrorGenero && formulario.HayErrorCalificacion && !ui.FormularioCerrado,
        "La validación marca los campos obligatorios y deja el formulario abierto");
    formulario.Artista = "Dúo Sur";
    formulario.Genero = "bo";
    Comprobar(formulario.SugerenciasGenero.Contains("Bolero"), "Sugerencias de género al escribir");
    formulario.ElegirGeneroCommand.Execute("Bolero");
    Comprobar(formulario.Genero == "Bolero" && !formulario.AyudaGenero.Contains("añadirá"), "Elegir una sugerencia completa el género");
    formulario.Genero = "Cumbia";
    Comprobar(formulario.AyudaGenero.Contains("se añadirá"), "Un género nuevo se anuncia antes de guardar");
    formulario.CalificarCommand.Execute(formulario.OpcionesCalificacion[3]);
    Comprobar(formulario.Calificacion == 4 && formulario.OpcionesCalificacion.Count(o => o.Activa) == 4, "Calificación con estrellas");
    ui.SiguienteAudio = Audio("cumbia.mp3", "cuatro");
    formulario.ElegirAudioCommand.Execute(null);
    await Task.Delay(50);
    Comprobar(formulario.HayAudioElegido && formulario.AudioTexto == "Nuevo: cumbia.mp3" && formulario.TituloMarcador == "cumbia.mp3", "El selector muestra el archivo elegido");
    Comprobar(await formulario.GuardarAsync() && ui.FormularioCerrado, "Guardar cierra el formulario tras guardar");
    Comprobar(vm.TotalPistas == 2 && vm.Pistas[0].Titulo == "cumbia.mp3" && vm.FiltrosGenero.Any(g => g.Nombre == "Cumbia"), "El catálogo y los géneros se recargan al guardar");

    vm.Busqueda = "CUMBIA";
    Comprobar(vm.PistasFiltradas.Count == 1 && vm.EstadoCatalogo == "1 de 2 pistas" && vm.TotalPistas == 2, "La búsqueda filtra sin cambiar el total");
    vm.Busqueda = "trío";
    Comprobar(vm.PistasFiltradas.Count == 0, "Busca por título o artista");
    vm.Busqueda = "dúo";
    Comprobar(vm.PistasFiltradas.Count == 1, "Busca por artista");
    vm.Busqueda = "";
    var filtroRock = vm.FiltrosGenero.First(g => g.Nombre == "rock");
    var filtroCumbia = vm.FiltrosGenero.First(g => g.Nombre == "Cumbia");
    Comprobar(filtroRock.Cantidad == 1 && vm.FiltrosGenero.First(g => g.Nombre == "Bolero").Cantidad == 0, "Los filtros muestran el total por género");
    vm.AlternarGeneroCommand.Execute(filtroRock);
    Comprobar(vm.PistasFiltradas.Count == 1 && vm.HayGenerosSeleccionados, "Filtrar por un género");
    vm.AlternarGeneroCommand.Execute(filtroCumbia);
    Comprobar(vm.PistasFiltradas.Count == 2, "Varios géneros incluyen las pistas de cualquiera de ellos");
    vm.Busqueda = "zzz";
    Comprobar(vm.PistasFiltradas.Count == 0 && vm.MensajeVacio.Contains("limpia los filtros"), "Sin coincidencias invita a limpiar los filtros");
    vm.Busqueda = "";
    await vm.CargarAsync();
    Comprobar(vm.HayGenerosSeleccionados && vm.PistasFiltradas.Count == 2, "Recargar conserva los filtros activos");
    vm.LimpiarGenerosCommand.Execute(null);
    Comprobar(!vm.HayGenerosSeleccionados && vm.FiltrosGenero.All(f => !f.Seleccionado), "Limpiar restablece los géneros");

    var objetivo = vm.Pistas.First(p => p.Titulo == "Otra");
    vm.EditarPistaCommand.Execute(objetivo);
    formulario = ui.UltimoFormulario!;
    Comprobar(formulario.EsEdicion && formulario.TituloPagina == "Editar Pista" && formulario.Artista == "Banda" && formulario.Calificacion == 3 && formulario.Fase == "Mezcla",
        "Editar carga los datos de la pista");
    formulario.Comentario = "Revisar voces";
    formulario.Fase = "Finalizado";
    Comprobar(await formulario.GuardarAsync() && vm.Pistas.First(p => p.Id == objetivo.Id).Fase == "Finalizado", "Editar guarda los cambios");
    vm.VerDetalleCommand.Execute(vm.Pistas.First(p => p.Id == objetivo.Id));
    Comprobar(ui.UltimoDetalle?.ComentarioTexto == "Revisar voces", "Ver detalles abre la pista elegida");

    // ── Reproductor (reproductor.js) ───────────────────────────────────────
    var sinAudio = vm.Pistas.First(p => p.Titulo == "Otra");
    var conAudio = vm.Pistas.First(p => p.Titulo == "cumbia.mp3");
    await vm.ReproducirPistaAsync(sinAudio);
    Comprobar(!vm.HayPistaActual && media.Source is null, "Una pista sin audio no se reproduce");
    Comprobar(vm.DuracionTexto == "—:—" && !vm.PuedeAvanzar, "Duración desconocida y avance deshabilitado antes de cargar");
    vm.ReproducirPistaCommand.Execute(conAudio);
    await Task.Delay(20);
    Comprobar(vm.HayPistaActual && vm.Abriendo && media.PlayCalls == 0 && media.Source!.Resource.StartsWith("file:") && conAudio.EsActual,
        "El audio se carga al pedir reproducción y espera a MediaOpened");
    media.Open();
    Comprobar(vm.EstaReproduciendo && conAudio.EstaReproduciendo && conAudio.BotonAudioTexto.Contains("Pausar") && vm.IconoReproducir == "Ⅱ" && media.PlayCalls == 1,
        "MediaOpened reproduce una vez; tarjeta y reproductor muestran Pausar");
    Comprobar(vm.PuedeAvanzar && vm.DuracionTexto == "0:30", "Avance habilitado con la duración cargada");
    media.Tick(12);
    vm.ReproducirPistaCommand.Execute(conAudio);
    await Task.Delay(20);
    Comprobar(!vm.EstaReproduciendo && !conAudio.EstaReproduciendo && vm.PosicionSegundos == 12 && vm.EstadoAudio == "En pausa", "El botón de la tarjeta pausa y conserva la posición");
    vm.ReproducirPausarCommand.Execute(null);
    await Task.Delay(20);
    Comprobar(vm.EstaReproduciendo, "El botón del reproductor reanuda");
    await vm.AvanzarAsync(100);
    Comprobar(media.LastSeek.TotalSeconds == 30, "El avance no rebasa la duración");
    vm.Volumen = 2;
    Comprobar(vm.Volumen == 1 && media.Volume == 1, "Volumen limitado al rango del motor");
    vm.Volumen = 0.4;
    vm.SilenciarCommand.Execute(null);
    Comprobar(media.ShouldMute && media.Volume == 0.4 && vm.SilenciarTexto == "Activar sonido", "Silenciar no pierde el volumen");
    vm.Volumen = 0.6;
    Comprobar(!media.ShouldMute && media.Volume == 0.6, "Mover el volumen vuelve a activar el sonido");
    media.End();
    Comprobar(!vm.EstaReproduciendo && vm.EstadoAudio == "Finalizada" && vm.HayPistaActual, "Al terminar se detiene sin pasar a otra pista");
    var busquedas = media.SeekCalls;
    vm.ReproducirPausarCommand.Execute(null);
    await Task.Delay(20);
    Comprobar(media.SeekCalls == busquedas + 1 && media.LastSeek == TimeSpan.Zero && vm.EstaReproduciendo, "Reproducir una pista terminada empieza desde el principio");
    vm.Busqueda = "zzz";
    Comprobar(vm.PistasFiltradas.Count == 0 && vm.EstaReproduciendo, "Filtrar no interrumpe el reproductor");
    vm.Busqueda = "";
    media.Fail();
    Comprobar(vm.HayErrorAudio && vm.ErrorAudio.Contains("reemplázalo") && !vm.EstaReproduciendo && !vm.PuedeAvanzar, "Un error muestra el mensaje y desactiva el avance");
    vm.ReintentarAudioCommand.Execute(null);
    Comprobar(!vm.HayErrorAudio && vm.Abriendo, "Reintentar vuelve a abrir el audio");
    vm.EditarPistaActualCommand.Execute(null);
    Comprobar(ui.UltimoFormulario!.EsEdicion && ui.UltimoFormulario.ElegirAudioTexto == "Reemplazar audio", "Desde el error se puede reemplazar el audio al editar");
    media.Open();

    // Reemplazar el audio de la pista que suena la detiene antes de borrar la copia.
    formulario = ui.UltimoFormulario;
    ui.SiguienteAudio = Audio("cumbia-v2.mp3", "cinco");
    formulario.ElegirAudioCommand.Execute(null);
    await Task.Delay(20);
    var rutaAnterior = biblioteca.RutaAudio(conAudio)!;
    Comprobar(await formulario.GuardarAsync() && !vm.HayPistaActual && !File.Exists(rutaAnterior), "Reemplazar el audio en reproducción cierra el reproductor y borra la copia anterior");

    // Otra pista sustituye a la anterior en el único reproductor.
    var segunda = await biblioteca.CrearAsync(new PistaEntrada("Segunda", "B", "rock", "Mezcla", 2, ""), Audio("dos.mp3", "seis"));
    await vm.CargarAsync();
    var primera = vm.Pistas.First(p => p.Titulo == "cumbia.mp3");
    segunda = vm.Pistas.First(p => p.Id == segunda.Id);
    vm.ReproducirPistaCommand.Execute(primera);
    media.Open();
    vm.ReproducirPistaCommand.Execute(segunda);
    await Task.Delay(20);
    Comprobar(vm.PistaActual == segunda && !primera.EsActual && !primera.EstaReproduciendo && segunda.EsActual, "Iniciar otra pista detiene la anterior");
    media.Open();
    vm.CerrarReproductorCommand.Execute(null);
    Comprobar(!vm.HayPistaActual && !segunda.EsActual && media.Source is null, "Cerrar el reproductor detiene y suelta el audio");

    // Eliminar exige confirmación y detiene la pista que suena.
    vm.ReproducirPistaCommand.Execute(segunda);
    media.Open();
    var rutaSegunda = biblioteca.RutaAudio(segunda)!;
    ui.ResultadoConfirmacion = false;
    vm.EliminarPistaCommand.Execute(segunda);
    await Task.Delay(50);
    Comprobar(vm.Pistas.Any(p => p.Id == segunda.Id) && vm.PistaActual == segunda && ui.UltimaConfirmacion!.Contains("Segunda"), "Cancelar la confirmación no elimina");
    ui.ResultadoConfirmacion = true;
    vm.EliminarPistaCommand.Execute(segunda);
    await Task.Delay(100);
    Comprobar(vm.Pistas.All(p => p.Id != segunda.Id) && !vm.HayPistaActual && !File.Exists(rutaSegunda), "Eliminar quita la pista en reproducción y su audio");

    vm.PausarReproduccion();
    vm.DetachMediaElement();
    vm.SetMediaElement(media);
    vm.ReproducirPistaCommand.Execute(vm.Pistas.First(p => p.TieneAudio));
    var llamadas = media.PlayCalls;
    media.Open();
    Comprobar(media.PlayCalls == llamadas + 1, "Reconectar conserva una sola suscripción");
    biblioteca.Dispose();
    Console.WriteLine($"{aprobadas} comprobaciones correctas. El audio nativo, el selector de archivos y el XAML se validan en el dispositivo.");
}
finally
{
    try { Directory.Delete(temporal, true); } catch { }
}

static AudioElegido Audio(string nombre, string contenido) =>
    new(nombre, () => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(contenido))));

sealed class UiDoble : IServicioUi
{
    public FormularioPistaViewModel? UltimoFormulario;
    public Pista? UltimoDetalle;
    public string? UltimaConfirmacion;
    public bool FormularioCerrado;
    public bool ResultadoConfirmacion = true;
    public AudioElegido? SiguienteAudio;

    public Task MostrarFormularioAsync(FormularioPistaViewModel formulario) { UltimoFormulario = formulario; FormularioCerrado = false; return Task.CompletedTask; }
    public Task CerrarFormularioAsync() { FormularioCerrado = true; return Task.CompletedTask; }
    public Task MostrarDetalleAsync(Pista pista) { UltimoDetalle = pista; return Task.CompletedTask; }
    public Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar, string cancelar) { UltimaConfirmacion = mensaje; return Task.FromResult(ResultadoConfirmacion); }
    public Task AvisarAsync(string titulo, string mensaje) => Task.CompletedTask;
    public Task<AudioElegido?> ElegirAudioAsync() => Task.FromResult(SiguienteAudio);
}

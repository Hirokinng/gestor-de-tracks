using Gestor_de_tracks_movil.Models;
using SQLite;

namespace Gestor_de_tracks_movil.Services;

/// <summary>Audio elegido con el selector de archivos. Se copia a la biblioteca solo al guardar.</summary>
public sealed record AudioElegido(string NombreArchivo, Func<Task<Stream>> AbrirAsync);

/// <summary>
/// Biblioteca local: pistas.sqlite y copias de audio en uploads/, dentro de la carpeta de datos
/// de la app. Equivale a storage.js y a las rutas /api/pistas del escritorio, con el mismo esquema.
/// </summary>
public sealed class Biblioteca : IDisposable
{
    [Table("generos")]
    private sealed class RegistroGenero
    {
        [PrimaryKey, Column("clave")] public string Clave { get; set; } = string.Empty;
        [Column("nombre"), NotNull] public string Nombre { get; set; } = string.Empty;
    }

    private readonly object candado = new();
    private SQLiteConnection? db;

    public Biblioteca(string directorioDatos)
    {
        DirectorioDatos = directorioDatos;
        DirectorioUploads = Path.Combine(directorioDatos, "uploads");
    }

    public string DirectorioDatos { get; }
    public string DirectorioUploads { get; }

    private SQLiteConnection Db
    {
        get
        {
            lock (candado)
            {
                if (db is not null) return db;
                Directory.CreateDirectory(DirectorioUploads);
                var conexion = new SQLiteConnection(Path.Combine(DirectorioDatos, "pistas.sqlite"));
                conexion.CreateTable<Pista>();
                conexion.CreateTable<RegistroGenero>();
                // Importa al catálogo los géneros de pistas existentes sin reescribirlas.
                conexion.RunInTransaction(() =>
                {
                    foreach (var genero in conexion.QueryScalars<string>("SELECT DISTINCT genero FROM pistas ORDER BY rowid"))
                        RegistrarGenero(conexion, genero);
                });
                return db = conexion;
            }
        }
    }

    /// <summary>Pistas de la biblioteca, las más recientes primero.</summary>
    public List<Pista> Listar() => Db.Query<Pista>("SELECT * FROM pistas ORDER BY rowid DESC");

    public Pista? Obtener(string id) => Db.Find<Pista>(id);

    /// <summary>Géneros registrados, aunque ya no tengan pistas, en orden alfabético.</summary>
    public List<string> ListarGeneros()
    {
        var nombres = Db.Table<RegistroGenero>().ToList().Select(g => g.Nombre).ToList();
        nombres.Sort(ReglasPista.CompararNombres);
        return nombres;
    }

    /// <summary>Ruta completa de la copia de audio de una pista, o null si no tiene.</summary>
    public string? RutaAudio(Pista pista) =>
        pista.NombreArchivo is { } nombre && Path.GetFileName(nombre) == nombre ? Path.Combine(DirectorioUploads, nombre) : null;

    public async Task<Pista> CrearAsync(PistaEntrada datos, AudioElegido? audio)
    {
        var pista = ReglasPista.Validar(datos, null, audio is null ? null : ReglasPista.LimpiarNombreArchivo(audio.NombreArchivo));
        var copia = audio is null ? null : await CopiarAudioAsync(audio);
        try
        {
            pista.Id = Guid.NewGuid().ToString();
            pista.ArchivoAudio = copia is null ? null : Pista.PrefijoUploads + copia;
            var conexion = Db;
            conexion.RunInTransaction(() =>
            {
                pista.Genero = RegistrarGenero(conexion, pista.Genero);
                conexion.Insert(pista);
            });
            return pista;
        }
        catch
        {
            QuitarArchivo(copia);
            throw;
        }
    }

    /// <summary>Actualiza una pista; null si ya no existe. Un audio nuevo reemplaza la copia anterior.</summary>
    public async Task<Pista?> ActualizarAsync(string id, PistaEntrada datos, AudioElegido? audio)
    {
        var anterior = Obtener(id);
        if (anterior is null) return null;
        var pista = ReglasPista.Validar(datos, anterior, audio is null ? null : ReglasPista.LimpiarNombreArchivo(audio.NombreArchivo));
        var copia = audio is null ? null : await CopiarAudioAsync(audio);
        try
        {
            if (copia is not null) pista.ArchivoAudio = Pista.PrefijoUploads + copia;
            var conexion = Db;
            var filas = 0;
            conexion.RunInTransaction(() =>
            {
                pista.Genero = RegistrarGenero(conexion, pista.Genero);
                filas = conexion.Update(pista);
            });
            if (filas == 0)
            {
                QuitarArchivo(copia);
                return null;
            }
        }
        catch
        {
            QuitarArchivo(copia);
            throw;
        }
        if (copia is not null && anterior.ArchivoAudio != pista.ArchivoAudio) QuitarArchivo(anterior.NombreArchivo);
        return pista;
    }

    /// <summary>Elimina una pista y su copia de audio; null si ya no existía.</summary>
    public Pista? Eliminar(string id)
    {
        var pista = Obtener(id);
        if (pista is null) return null;
        Db.Delete<Pista>(id);
        QuitarArchivo(pista.NombreArchivo);
        return pista;
    }

    private static string RegistrarGenero(SQLiteConnection conexion, string nombre)
    {
        nombre = ReglasPista.NormalizarGenero(nombre);
        var clave = ReglasPista.ClaveGenero(nombre);
        var existente = conexion.Find<RegistroGenero>(clave);
        if (existente is not null) return existente.Nombre;
        conexion.Insert(new RegistroGenero { Clave = clave, Nombre = nombre });
        return nombre;
    }

    private async Task<string> CopiarAudioAsync(AudioElegido audio)
    {
        Directory.CreateDirectory(DirectorioUploads);
        var nombre = Guid.NewGuid() + ReglasPista.ExtensionSegura(ReglasPista.LimpiarNombreArchivo(audio.NombreArchivo));
        try
        {
            await using var origen = await audio.AbrirAsync();
            await using var destino = File.Create(Path.Combine(DirectorioUploads, nombre));
            await origen.CopyToAsync(destino);
            return nombre;
        }
        catch
        {
            QuitarArchivo(nombre);
            throw;
        }
    }

    private void QuitarArchivo(string? nombre)
    {
        // Nunca toca rutas fuera de uploads/.
        if (string.IsNullOrEmpty(nombre) || Path.GetFileName(nombre) != nombre) return;
        try { File.Delete(Path.Combine(DirectorioUploads, nombre)); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"No se pudo limpiar un audio de la biblioteca: {ex.Message}"); }
    }

    public void Dispose()
    {
        lock (candado)
        {
            db?.Close();
            db = null;
        }
    }
}

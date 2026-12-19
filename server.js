const path = require('node:path');
const fs = require('node:fs');
const { randomUUID } = require('node:crypto');
const express = require('express');
const multer = require('multer');
const { abrirBiblioteca, directorioDatos } = require('./storage');

const EXTENSIONES_AUDIO = new Set(['.mp3', '.wav', '.wave', '.flac', '.ogg', '.oga', '.opus', '.m4a', '.aac', '.aiff', '.aif', '.wma', '.webm', '.weba', '.mp4']);
const MIMES_GENERICOS = new Set(['', 'application/octet-stream', 'application/ogg', 'video/ogg', 'video/webm', 'video/mp4']);
const HOSTS_LOCALES = new Set(['127.0.0.1', 'localhost']);
const CSP = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; media-src 'self' blob:; connect-src 'self'; object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";
class ErrorHttp extends Error {
    constructor(status, message) { super(message); this.status = status; }
}
function limiteAudio() {
    const mb = Number(process.env.GESTOR_MAX_AUDIO_MB);
    return (Number.isFinite(mb) && mb > 0 ? mb : 200) * 1024 * 1024;
}
function esAudioPermitido(file) {
    const mime = String(file.mimetype || '').toLowerCase().split(';')[0].trim();
    return EXTENSIONES_AUDIO.has(path.extname(file.originalname || '').toLowerCase()) && (mime.startsWith('audio/') || MIMES_GENERICOS.has(mime));
}
// Solo atiende solicitudes dirigidas al servidor local (frena DNS rebinding y llamadas desde otros sitios).
function soloLocal(req, _res, next) {
    const puerto = String(req.socket.localPort);
    const valido = (host) => {
        try { const url = new URL('http://' + host); return HOSTS_LOCALES.has(url.hostname) && (url.port || '80') === puerto; }
        catch { return false; }
    };
    if (!valido(req.headers.host || '')) return next(new ErrorHttp(403, 'Solicitud no permitida.'));
    const origen = req.headers.origin;
    if (origen !== undefined && !(origen.startsWith('http://') && valido(origen.slice(7)))) return next(new ErrorHttp(403, 'Solicitud no permitida.'));
    if (req.headers['sec-fetch-site'] === 'cross-site') return next(new ErrorHttp(403, 'Solicitud no permitida.'));
    next();
}
function cabecerasSeguras(req, res, next) {
    res.set({
        'Content-Security-Policy': CSP,
        'X-Content-Type-Options': 'nosniff',
        'X-Frame-Options': 'DENY',
        'Referrer-Policy': 'no-referrer',
        'Cross-Origin-Resource-Policy': 'same-origin',
        'Cross-Origin-Opener-Policy': 'same-origin',
        'Permissions-Policy': 'camera=(), microphone=(), geolocation=(), payment=(), usb=()'
    });
    if (req.path.startsWith('/api/')) res.set('Cache-Control', 'no-store');
    next();
}

function crearApp({ dataDir = directorioDatos() } = {}) {
    const biblioteca = abrirBiblioteca(dataDir);
    const app = express();
    app.disable('x-powered-by');
    app.use(soloLocal, cabecerasSeguras);
    app.locals.biblioteca = biblioteca;
    const upload = multer({ storage: multer.diskStorage({
        destination: biblioteca.uploadsDir,
        filename: (_req, file, callback) => {
            const extension = path.extname(file.originalname).toLowerCase();
            callback(null, randomUUID() + (/^\.[a-z0-9]{1,10}$/.test(extension) ? extension : ''));
        }
    }),
    limits: { fileSize: limiteAudio(), files: 1, fields: 20, fieldSize: 64 * 1024, parts: 25 },
    fileFilter: (_req, file, callback) => {
        if (file.fieldname !== 'archivoAudio' || !esAudioPermitido(file)) return callback(new ErrorHttp(415, 'Selecciona un archivo de audio válido (MP3, WAV, FLAC, OGG, M4A, AAC u OPUS).'));
        callback(null, true);
    } });
    function nombreOriginal(file) {
        if (!file) return undefined;
        let nombre = file.originalname;
        // Busboy interpreta por defecto el nombre multipart como Latin-1; los navegadores lo envían en UTF-8.
        if (Array.from(nombre).every(letra => letra.codePointAt(0) <= 255)) {
            try { nombre = new TextDecoder('utf-8', { fatal: true }).decode(Buffer.from(nombre, 'latin1')); }
            catch { /* Conserva nombres enviados explícitamente en Latin-1. */ }
        }
        return path.posix.basename(nombre.replaceAll('\\', '/')).replace(/[\u0000-\u001f\u007f]/g, '').normalize('NFC').trim() || 'Audio';
    }
    function quitarArchivo(ruta) {
        if (!ruta || !ruta.startsWith('/uploads/')) return;
        const nombre = ruta.slice('/uploads/'.length);
        if (!nombre || path.basename(nombre) !== nombre || nombre.includes('\\') || nombre.startsWith('.')) return;
        const destino = path.resolve(biblioteca.uploadsDir, nombre);
        if (path.dirname(destino) !== path.resolve(biblioteca.uploadsDir)) return;
        try { fs.unlinkSync(destino); }
        catch (error) { if (error.code !== 'ENOENT') console.error('No se pudo limpiar un audio de la biblioteca:', error.message); }
    }
    app.use(express.json({ limit: '100kb' }));
    app.use(express.urlencoded({ extended: false, limit: '100kb' }));
    // Nunca se sirven los audios del proyecto ni los de otro dispositivo.
    app.use('/uploads', (_req, res, next) => { res.set('Content-Security-Policy', "default-src 'none'; sandbox"); next(); },
        express.static(biblioteca.uploadsDir, { fallthrough: false, dotfiles: 'ignore', index: false, redirect: false }));
    app.get('/estudio.html', (_req, res) => res.redirect(302, '/'));
    app.use(express.static(path.join(__dirname, 'public'), { dotfiles: 'ignore' }));
    app.get('/api/generos', (_req, res, next) => {
        try { res.json(biblioteca.listarGeneros()); }
        catch (error) { next(error); }
    });
    app.get('/api/pistas', (req, res, next) => {
        try { res.json(biblioteca.listar(typeof req.query.fase === 'string' ? req.query.fase : undefined)); }
        catch (error) { next(error); }
    });
    app.post('/api/pistas', upload.single('archivoAudio'), (req, res, next) => {
        const ruta = req.file ? '/uploads/' + req.file.filename : null;
        try { res.status(201).json(biblioteca.crear(req.body, ruta, nombreOriginal(req.file))); }
        catch (error) { quitarArchivo(ruta); next(error); }
    });
    app.put('/api/pistas/:id', upload.single('archivoAudio'), (req, res, next) => {
        const ruta = req.file ? '/uploads/' + req.file.filename : undefined;
        try {
            const anterior = biblioteca.obtener(req.params.id);
            const pista = biblioteca.actualizar(req.params.id, req.body, ruta, nombreOriginal(req.file));
            if (!pista) {
                quitarArchivo(ruta);
                return res.status(404).json({ error: 'La pista ya no existe. Actualiza el catálogo.' });
            }
            if (ruta && anterior.archivoAudio !== ruta) quitarArchivo(anterior.archivoAudio);
            res.json(pista);
        } catch (error) { quitarArchivo(ruta); next(error); }
    });
    app.delete('/api/pistas/:id', (req, res, next) => {
        try {
            const pista = biblioteca.eliminar(req.params.id);
            if (!pista) return res.status(404).json({ error: 'La pista ya no existe. Actualiza el catálogo.' });
            quitarArchivo(pista.archivoAudio);
            res.json({ mensaje: 'Pista eliminada del sistema' });
        } catch (error) { next(error); }
    });
    app.use((error, _req, res, _next) => {
        let status = error instanceof multer.MulterError ? 400 : Number.isInteger(error.status) && error.status >= 400 && error.status < 600 ? error.status : 500;
        let mensaje = error.message;
        if (error.code === 'LIMIT_FILE_SIZE') { status = 413; mensaje = `El audio supera el tamaño máximo de ${Math.round(limiteAudio() / 1024 / 1024)} MB.`; }
        else if (status === 413) mensaje = 'La solicitud es demasiado grande.';
        else if (error instanceof multer.MulterError) mensaje = 'El formulario enviado no es válido.';
        else if (status === 404) mensaje = 'No se encontró el recurso solicitado.';
        else if (status < 500 && !(error instanceof ErrorHttp) && !(error.name === 'ErrorValidacion')) mensaje = 'La solicitud no es válida.';
        if (status >= 500) console.error('Error en la biblioteca local:', error.message);
        res.status(status).json({ error: status >= 500 ? 'No se pudo guardar o leer la biblioteca local. Revisa el espacio y los permisos de la carpeta de datos.' : mensaje });
    });
    return app;
}
function iniciarServidor({ port = 0, ...opciones } = {}) {
    const app = crearApp(opciones);
    const server = app.listen(port, '127.0.0.1');
    server.once('close', () => app.locals.biblioteca.cerrar());
    server.once('error', () => app.locals.biblioteca.cerrar());
    return server;
}
if (require.main === module) {
    const server = iniciarServidor({ port: Number(process.env.PORT || 3000) });
    server.once('listening', () => console.log(`AppStudio local: http://127.0.0.1:${server.address().port}`));
    server.once('error', error => { console.error('No se pudo iniciar AppStudio:', error.message); process.exitCode = 1; });
}
module.exports = { crearApp, iniciarServidor };

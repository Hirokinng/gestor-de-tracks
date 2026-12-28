const assert = require('node:assert/strict');
const fs = require('node:fs');
const http = require('node:http');
const path = require('node:path');
process.env.GESTOR_MAX_AUDIO_MB = '1';
const { iniciarServidor } = require('../server');
fs.mkdirSync(path.join(__dirname, '../.tmp-ui'), { recursive: true });
const raiz = fs.mkdtempSync(path.join(__dirname, '../.tmp-ui/seg-'));
const datos = { titulo: 'T', artista: 'A', genero: 'Rock', fase: 'Mezcla', calificacion: 3 };
function pedir(puerto, ruta, { host, origin, method = 'GET', headers = {} } = {}) {
    return new Promise((resolve, reject) => {
        const h = { ...headers };
        if (host) h.Host = host;
        if (origin) h.Origin = origin;
        const req = http.request({ host: '127.0.0.1', port: puerto, path: ruta, method, headers: h }, res => {
            let cuerpo = '';
            res.on('data', d => cuerpo += d);
            res.on('end', () => resolve({ status: res.statusCode, headers: res.headers, cuerpo }));
        });
        req.on('error', reject);
        req.end();
    });
}
function form(campos, audio, nombre, tipo) {
    const f = new FormData();
    for (const [k, v] of Object.entries(campos)) f.append(k, v);
    if (audio) f.append('archivoAudio', new Blob([audio], { type: tipo }), nombre);
    return f;
}
(async () => {
    const server = iniciarServidor({ dataDir: raiz });
    await new Promise(r => server.once('listening', r));
    try {
        const puerto = server.address().port, base = `http://127.0.0.1:${puerto}`;
        assert.equal(server.address().address, '127.0.0.1');
        // Host y Origin
        assert.equal((await pedir(puerto, '/api/pistas')).status, 200);
        assert.equal((await pedir(puerto, '/api/pistas', { host: `localhost:${puerto}` })).status, 200);
        assert.equal((await pedir(puerto, '/api/pistas', { host: `malo.example:${puerto}` })).status, 403);
        assert.equal((await pedir(puerto, '/api/pistas', { host: '127.0.0.1:1' })).status, 403);
        assert.equal((await pedir(puerto, '/api/pistas', { origin: 'https://malo.example' })).status, 403);
        assert.equal((await pedir(puerto, '/api/pistas', { origin: 'null' })).status, 403);
        assert.equal((await pedir(puerto, '/api/pistas', { origin: base })).status, 200);
        assert.equal((await pedir(puerto, '/api/pistas', { method: 'DELETE', origin: 'https://malo.example' })).status, 403);
        console.log('OK solo se aceptan solicitudes locales (Host y Origin)');
        // Cabeceras
        const raizHtml = await pedir(puerto, '/');
        assert.equal(raizHtml.status, 200);
        assert.match(raizHtml.headers['content-security-policy'], /script-src 'self'/);
        assert.equal(raizHtml.headers['x-content-type-options'], 'nosniff');
        assert.equal(raizHtml.headers['x-frame-options'], 'DENY');
        assert.equal(raizHtml.headers['x-powered-by'], undefined);
        assert.doesNotMatch(raizHtml.cuerpo, /<script(?![^>]*\bsrc=)/i);
        assert.doesNotMatch(raizHtml.cuerpo, /\son(click|input|change|submit)=/i);
        console.log('OK cabeceras de seguridad y HTML sin código en línea');
        // Subidas
        let r = await fetch(base + '/api/pistas', { method: 'POST', body: form(datos, Buffer.from('<script>1</script>'), 'x.html', 'text/html') });
        assert.equal(r.status, 415);
        r = await fetch(base + '/api/pistas', { method: 'POST', body: form(datos, Buffer.from('x'), 'x.exe', 'audio/wav') });
        assert.equal(r.status, 415);
        r = await fetch(base + '/api/pistas', { method: 'POST', body: form(datos, Buffer.from('x'), 'x.wav', 'text/html') });
        assert.equal(r.status, 415);
        r = await fetch(base + '/api/pistas', { method: 'POST', body: form(datos, Buffer.alloc(2 * 1024 * 1024), 'grande.wav', 'audio/wav') });
        assert.equal(r.status, 413);
        r = await fetch(base + '/api/pistas', { method: 'POST', body: form(datos, Buffer.from('RIFF'), '../../evil.wav', 'audio/wav') });
        assert.equal(r.status, 201);
        const pista = await r.json();
        assert.match(pista.archivoAudio, /^\/uploads\/[0-9a-f-]{36}\.wav$/);
        assert.equal(pista.nombreAudio, 'evil.wav');
        assert.deepEqual(fs.readdirSync(path.join(raiz, 'uploads')).length, 1);
        const audio = await pedir(puerto, pista.archivoAudio);
        assert.equal(audio.status, 200);
        assert.equal(audio.headers['x-content-type-options'], 'nosniff');
        console.log('OK subidas restringidas a audio, con tamaño máximo y nombres generados');
        // Recorrido de rutas
        for (const ruta of ['/uploads/..%2fpistas.sqlite', '/uploads/%2e%2e/pistas.sqlite', '/uploads/../pistas.sqlite', '/..%2fserver.js']) {
            const x = await pedir(puerto, ruta);
            assert.ok(x.status >= 400 && !x.cuerpo.includes('SQLite format') && !x.cuerpo.includes('crearApp'), ruta);
        }
        console.log('OK sin recorrido de rutas');
        // Validación y errores sin fuga
        r = await fetch(base + '/api/pistas', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: '{malo' });
        assert.equal(r.status, 400);
        let cuerpo = await r.text();
        assert.ok(!/SyntaxError|node_modules|\bat /.test(cuerpo), cuerpo);
        r = await fetch(base + '/api/pistas', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ ...datos, comentario: 'x'.repeat(200 * 1024) }) });
        assert.equal(r.status, 413);
        r = await fetch(base + '/api/pistas', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ ...datos, titulo: 'x'.repeat(201) }) });
        assert.equal(r.status, 400);
        r = await fetch(base + '/api/pistas', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ ...datos, comentario: 'x'.repeat(5001) }) });
        assert.equal(r.status, 400);
        console.log('OK validación de tamaño y errores sin detalles internos');
    } finally {
        await new Promise(r => server.close(r));
    }
})().catch(e => { console.error(e); process.exit(1); });

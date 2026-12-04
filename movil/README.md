# Gestor de Tracks móvil

**Tu biblioteca de sesiones, de la composición al máster, en el teléfono.**

Adaptación a móvil (.NET MAUI, MVVM) de [Gestor de Tracks](https://github.com/Hirokinng/gestor-de-tracks), la aplicación de escritorio para Windows. Organiza pistas, escucha tus audios y sigue el avance de cada proyecto musical. Funciona sin conexión y guarda la biblioteca en el teléfono.

## Funciones

- **Catálogo de sesiones:** crea, consulta, edita y elimina pistas con título, artista y género.
- **Seguimiento de producción:** Composición → Grabación → Mezcla → Masterización → Finalizado.
- **Audios por pista:** adjunta un archivo del teléfono, reprodúcelo desde el catálogo y reemplázalo al editar.
- **Título opcional:** si lo dejas vacío se usa el nombre completo del audio; sin título ni audio, «Sin título».
- **Búsqueda rápida:** filtra por título o artista y consulta el total de pistas en rack.
- **Géneros de tu biblioteca:** elige una sugerencia o escribe un género nuevo; filtra por uno o varios géneros.
- **Reproductor integrado:** reproducción, pausa, avance, tiempos, volumen, silencio y aviso de error con reintento.
- **Valoración y notas:** calificaciones de 1 a 5 y comentarios para cada sesión.
- **Biblioteca local:** SQLite y copias de audio en la carpeta privada de la app.
- **Interfaz en español:** tema oscuro, acentos naranja y la marca /// AUDIO WORKSPACE.

## Uso

- Pulsa **+ NUEVA SESIÓN**, completa artista, género, fase y calificación y, si quieres, elige un audio. Guardar cierra el formulario solo cuando la pista quedó guardada.
- En cada tarjeta: **▶ Reproducir / Ⅱ Pausar**, **Ver detalles**, **Editar** y **Eliminar** (pide confirmación; no se puede deshacer).
- La pista que suena aparece en el reproductor inferior, con avance, volumen y **Silenciar**. **✕** lo cierra.
- Toca los géneros para filtrar; se combinan con la búsqueda. **Limpiar** los restablece.

## De escritorio a móvil

| Escritorio | Móvil |
|---|---|
| Cuadrícula de tarjetas | Lista vertical de tarjetas con el mismo contenido y acciones |
| Barra lateral de géneros con casillas | Panel de géneros con chips marcables y contador |
| Diálogos (Nueva/Editar Pista, Detalle) | Páginas modales; la eliminación usa el diálogo nativo |
| Un reproductor dentro de cada tarjeta | Botón Reproducir/Pausar en cada tarjeta y un único reproductor fijo abajo con los mismos controles |
| Calificación con campo numérico 1–5 | Cinco estrellas táctiles |
| Sugerencias de género con flechas y Enter | Sugerencias como chips bajo el campo |
| `%LOCALAPPDATA%\EstudioHiro` | Carpeta de datos de la app (`FileSystem.AppDataDirectory`) |

Diferencias deliberadas: filtrar o guardar no detiene el audio (el reproductor es independiente de la lista), al pasar la app a segundo plano se pausa, y la biblioteca del teléfono es independiente de la del escritorio. La base de datos usa el **mismo esquema** que el escritorio (`pistas.sqlite` con las tablas `pistas` y `generos`, audios en `uploads/`). Por eso la app puede abrir una biblioteca copiada del escritorio, pero no incluye una función para importarla.

## Descargar el APK

[**Descargar Gestor de Tracks móvil 1.0.0 para Android (.apk)**](https://github.com/Hirokinng/gestor-de-tracks/releases/download/movil-v1.0.0/Gestor.de.Tracks-1.0.0.apk). Los pasos de instalación están en el [README principal](../README.md#versión-móvil-android).

## Generar y publicar el APK

El flujo [`.github/workflows/android.yml`](../.github/workflows/android.yml) sigue estos pasos:

1. Instala la carga de trabajo `maui-android`.
2. Ejecuta las comprobaciones de lógica.
3. Compila el APK en Release.
4. Lo instala y abre en un emulador Android 14 para confirmar que arranca sin cerrarse.

En cada push a `mejora/app-movil` que toque `movil/**`, el APK queda como artefacto del run. Para publicar una versión:

1. Sube `ApplicationDisplayVersion` y `ApplicationVersion` en `Gestor de tracks movil.csproj`.
2. Actualiza el enlace de descarga de este README y del principal.
3. Haz push a `mejora/app-movil`, o sube la etiqueta `movil-vX.Y.Z`. Si esa versión todavía no tiene release, el flujo la crea con su etiqueta, el APK y su `SHA256SUMS` como versión de pruebas, y solo después de que pase la prueba en el emulador.

**Firma.** Sin secretos configurados, el APK se firma con una clave de depuración, distinta en cada compilación. Para que las actualizaciones se instalen encima de la versión anterior, crea un almacén de claves propio una sola vez:

```bash
keytool -genkeypair -v -keystore gestor.keystore -alias gestor -keyalg RSA -keysize 2048 -validity 10000
```

Guárdalo fuera del repositorio. Después añade estos secretos en **Settings → Secrets and variables → Actions**:

- `ANDROID_KEYSTORE_BASE64`: el archivo en base64.
- `ANDROID_KEYSTORE_PASSWORD`.
- `ANDROID_KEY_ALIAS`.
- `ANDROID_KEY_PASSWORD`.

A partir de ahí, todas las versiones se firman con esa clave.

## Abrir y ejecutar

1. Abre `Gestor de tracks movil.sln` en Visual Studio 2022 con la carga de trabajo de .NET MAUI. `global.json` selecciona el SDK 9.0.318, que compila los destinos .NET 8 del proyecto.
2. Restaura NuGet: `CommunityToolkit.Maui` 9.1.1, `CommunityToolkit.Maui.MediaElement` 4.1.2, `sqlite-net-pcl` 1.9.172 y `SQLitePCLRaw.bundle_green` 2.1.10.
3. Selecciona un teléfono o emulador Android y ejecuta con F5.

Desde una terminal:

```powershell
dotnet restore 'Gestor de tracks movil.csproj'
dotnet build 'Gestor de tracks movil.csproj' -f net8.0-android
dotnet run --project tests/Comprobaciones
```

### Permisos en Android

- El selector de archivos del sistema entrega solo el audio elegido. `READ_EXTERNAL_STORAGE` se declara únicamente hasta Android 12, porque ahí lo exige el selector de MAUI.
- MediaElement 4.1.2 usa un servicio multimedia, por eso el manifiesto declara ese servicio, `FOREGROUND_SERVICE`, `FOREGROUND_SERVICE_MEDIA_PLAYBACK` y `POST_NOTIFICATIONS`.

## Estructura

```text
Gestor de tracks movil/
├── Models/Pista.cs                 # Pista (mismas columnas que la tabla pistas del escritorio)
├── Models/ReglasPista.cs           # Fases, validación y géneros (models/Pista.js)
├── Services/Biblioteca.cs          # SQLite, géneros y copias de audio (storage.js + /api/pistas)
├── Services/ServicioUi.cs          # Páginas modales, confirmaciones y selector de audio
├── ViewModels/EstudioViewModel.cs  # Catálogo, búsqueda, filtros, CRUD y reproductor (appEstudio.js + reproductor.js)
├── ViewModels/FormularioPistaViewModel.cs  # Nueva/Editar Pista con validación
├── MainPage.xaml                   # Catálogo y reproductor
├── Views/                          # Formulario y detalle
├── Resources/Styles/               # Colores y estilos (DESIGN.md)
└── tests/Comprobaciones/           # Pruebas de lógica con SQLite real y un doble de MediaElement
```

## Verificación

- Android y Windows compilan sin errores ni advertencias de código.
- `tests/Comprobaciones`: 72 comprobaciones correctas (reglas, compatibilidad con una base del escritorio, CRUD, archivos, formulario, filtros y reproductor).
- Pendiente de probar en un dispositivo: el sonido real, el selector de archivos y la apariencia. Las pruebas usan dobles de MediaElement y de los diálogos.

Documentación: [Identidad visual](DESIGN.md) · [Contrato de interacción](UX-CONTRACT.md)

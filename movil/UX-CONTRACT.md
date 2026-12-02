# Contrato de interacción

Identidad en [DESIGN.md](DESIGN.md). Adaptación móvil del contrato de [Gestor de Tracks](https://github.com/Hirokinng/gestor-de-tracks/blob/main/UX-CONTRACT.md).

| Capability | Canonical owner | Source of truth | Allowed variants | Verification |
|---|---|---|---|---|
| CRUD | EstudioViewModel y FormularioPistaViewModel | Biblioteca (pistas.sqlite) | Lista, detalle, crear, editar y eliminar | tests/Comprobaciones con SQLite real |
| Form | FormularioPistaViewModel.Validar y ReglasPista.Validar | Reglas de models/Pista.js | Crear y editar | tests/Comprobaciones |
| Combobox | Entry de género con chips de sugerencia en FormularioPistaPage | Tabla generos de Biblioteca | Escritura libre o sugerencia | tests/Comprobaciones |
| Select/Listbox | Picker nativo de fase | ReglasPista.Fases | Menú del sistema operativo | Compilación XAML; validación táctil pendiente |
| Scrollbar | CollectionView del catálogo y ScrollView de formulario y detalle | DESIGN.md | Barra nativa | Revisión estructural |
| Audio | EstudioViewModel y un único MediaElement | Estado nativo de MediaElement y la copia en uploads/ | Reproducción, pausa, avance, volumen, silencio y error | tests/Comprobaciones; audio nativo pendiente |

- Persistencia exclusivamente local: `pistas.sqlite` (tablas `pistas` y `generos`, mismo esquema que el escritorio) y `uploads/` en la carpeta de datos de la app. Una instalación nueva empieza vacía. Sin red, login ni sincronización.
- Crear y editar cierran el formulario solo tras guardar correctamente y recargan el catálogo conservando búsqueda y filtros. Un error deja el formulario abierto con su mensaje. Mientras se guarda, campos y botones se desactivan y Atrás no cierra.
- Búsqueda local y transitoria por título o artista. El contador «X de Y pistas» y la métrica Pistas en rack no cambian el total al filtrar.
- Filtros de género locales y transitorios, combinados con la búsqueda. Varios géneros incluyen las pistas de cualquiera de ellos; los contadores son totales de toda la biblioteca. Sin coincidencias se invita a limpiar los filtros.
- Un género por pista, con escritura libre y sugerencias. NFC, espacios y mayúsculas se normalizan para reutilizar el nombre existente. Los géneros nuevos se registran solo al guardar y persisten aunque ya no tengan pistas.
- Validación propia: artista y género obligatorios sin espacios vacíos, calificación entera entre 1 y 5, fase de la lista. Título opcional: vacío usa el nombre original completo del audio; en una sesión nueva sin audio, «Sin título»; al editar sin audio nuevo, el nombre guardado o, en pistas antiguas sin ese dato, el título anterior.
- El audio elegido se copia a `uploads/` con identificador propio al guardar; el nombre original se guarda aparte. Reemplazar o eliminar borra solo la copia gestionada. Si la operación falla, no quedan copias huérfanas.
- Eliminar exige confirmación con el nombre de la pista; Cancelar no cambia nada. Si la pista suena, el audio se detiene antes de borrar su archivo.
- El audio no se carga hasta pedir reproducción; la duración es «—:—» y el avance está deshabilitado hasta conocerla. Iniciar otra pista sustituye a la anterior. El botón de la tarjeta y el del reproductor muestran el estado real (StateChanged). Al terminar, la pista queda en «Finalizada» y volver a reproducirla empieza desde el principio.
- Volumen inicial 100%. Silenciar no pierde el volumen; mover el volumen vuelve a activar el sonido.
- Un error de audio muestra «No se pudo reproducir el audio. Comprueba el archivo o reemplázalo al editar la pista.», con Reintentar y Reemplazar audio.
- Al pasar la app a segundo plano se pausa; al volver no se reanuda sola. Filtrar o recargar el catálogo no detiene el reproductor.
- Interfaz en español y tema oscuro fijo. Controles con descripciones accesibles y objetivos táctiles mínimos de 44.
- Las pruebas sin dispositivo usan dobles de MediaElement 4.1.2 y de los diálogos; no prueban decodificación, selector de archivos ni renderizado nativos.

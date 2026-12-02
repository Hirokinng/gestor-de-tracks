---
version: alpha
name: Gestor de Tracks móvil
description: Biblioteca de sesiones de audio local con la identidad de rack del programa de escritorio.
colors:
  primary: "#FF4500"
  background: "#121212"
  surface: "#1E1E1E"
  navigation: "#0A0A0A"
  border: "#333333"
  text: "#FFFFFF"
  muted: "#ADB5BD"
  focus: "#FFB38F"
  selected: "#2B211C"
  error: "#FFB4AB"
typography:
  sans:
    fontFamily: OpenSansRegular
  heading:
    fontFamily: OpenSansSemibold
rounded:
  DEFAULT: "6px"
  button: "4px"
spacing:
  page: "20px"
  panel: "16px"
components:
  button:
    minHeight: "44px"
  panel:
    borderWidth: "1px"
---

# Gestor de Tracks móvil

## Overview

Aplicación de producto, en español, para gestionar y escuchar sesiones musicales desde el teléfono. Es la adaptación móvil de [Gestor de Tracks](https://github.com/Hirokinng/gestor-de-tracks); referencias: DESIGN.md, public/index.html, estudio-base.css, reproductor.js y el icono SVG del repositorio.

La firma es la barra negra «/// AUDIO WORKSPACE» con línea naranja, conservada del escritorio. La métrica «Pistas en rack», las tarjetas con fase, género, estrellas y acciones, y el botón naranja «+ NUEVA SESIÓN» vienen del catálogo de escritorio; la cuadrícula se adapta a una lista táctil y el reproductor queda fijo abajo. No introducir una portada comercial, fondos claros, acentos morados, arte de álbum inventado ni un visualizador que simule reaccionar al audio.

Mercado no delimitado; idioma español solicitado por el usuario. Lectura local y uso con una mano. Sin animaciones ornamentales. No requiere servicios externos. Los audios se eligen con el selector del sistema y se copian a la carpeta de la app.

## Colors

Modelo B: Resources/Styles/Colors.xaml es la fuente canónica en ejecución; este documento refleja sus valores. Mapping: primary → Accent; focus → AccentText; background → Background; surface → Surface; navigation → Navigation; border → BorderColor; text → Text; muted → Muted; selected → SelectedSurface; error → ErrorText. MainPage y Styles consumen StaticResource; sin duplicación por pantalla.

Tema oscuro fijo para conservar el escritorio. El naranja fuerte identifica acciones, con texto negro en el botón principal; el naranja claro identifica texto secundario interactivo y foco. La selección añade borde y la palabra Seleccionada, no depende únicamente del color.

## Typography

Open Sans local conserva la legibilidad del MAUI existente sin descargas. Títulos de 24, cabecera de 20, filas de 16, cuerpo de 14 y ayudas de 12 unidades independientes del dispositivo. Botones en OpenSansSemibold. Nombres largos pueden ocupar varias líneas; el tamaño de fuente sigue las preferencias del sistema.

## Layout

Margen de 20, panel de 16, separación de 8–16. Ancho máximo 760. Cabecera de marca estable y una CollectionView como propietario del desplazamiento, con métrica, géneros y búsqueda dentro de Header. El reproductor ocupa una franja fija inferior que solo aparece cuando hay una pista elegida. No colocar la colección dentro de ScrollView. En teléfonos cortos y horizontal se puede desplazar todo el contenido. Las filas no tienen altura fija.

## Elevation & Depth

Paneles planos diferenciados por tono y borde. Eliminar sombras del catálogo de escritorio es una adaptación deliberada a móvil; la jerarquía conserva la cabecera negra y el borde naranja. No añadir capas decorativas.

## Shapes

Paneles de radio 6 y botones de radio 4, como el escritorio. Controles nativos de MAUI; el sistema operativo posee la geometría del menú de géneros y las barras de desplazamiento.

## Components

Styles.xaml posee ControlButton, PrimaryButton, QuietButton, Panel y Caption. Botones con estado normal, hover, pressed, foco con borde claro y disabled con opacidad. Objetivo mínimo de 44 × 44. Cada tarjeta tiene un botón con contorno «▶ Reproducir / Ⅱ Pausar» que sigue el estado nativo; la tarjeta activa lleva borde naranja. El reproductor inferior repite los controles de reproductor.js (botón circular naranja, avance, tiempos, Silenciar y volumen). Los errores permanecen en el reproductor y ofrecen Reintentar y Reemplazar audio. OutlineButton y DangerButton reproducen los botones btn-outline-light y btn-outline-danger del escritorio. La carga usa ActivityIndicator, sin esqueletos.

La búsqueda local usa SearchBar nativo; los géneros se filtran con chips (borde naranja y ✓ al seleccionar). CollectionView tiene EmptyView. Formulario y detalle son páginas modales con cabecera negra; la fase usa Picker nativo y la calificación cinco estrellas táctiles. Eliminar usa el diálogo nativo de confirmación y un botón con contorno rojo claro (DangerButton). El control MediaElement no se oculta con IsVisible=False para que conserve su handler.

## Iconography

El icono de tres faders procede de public/icon.svg del repositorio proporcionado. Se adaptó a AppIcon, Splash y studio_mark.svg. Los controles de reproducción usan glifos simples y etiquetas de accesibilidad; no requieren fuentes de iconos remotas.

## Motion

Sin animaciones propias. Solo indicador nativo de apertura y avance real de reproducción.

## Do's and Don'ts

Mantener nombres, artista y metadatos visibles. No cambiar el estado de reproducción de forma optimista: esperar StateChanged. La biblioteca persiste en el teléfono; no prometer sincronización con el escritorio. No presentar verificaciones estáticas como pruebas visuales o de reproducción nativa.

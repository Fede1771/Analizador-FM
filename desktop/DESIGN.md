---
name: FM Hub
description: Interfaz WPF oscura para revisar y preparar packs de Football Manager.
colors:
  primary: "#55DEAD"
  primary-text: "#79E4BB"
  on-primary: "#0A2B20"
  background: "#0D131C"
  surface: "#15202D"
  table: "#101A26"
  input: "#111B27"
  control: "#1B2735"
  border: "#405469"
  text: "#E6EDF3"
  muted: "#A6B6C6"
  selected: "#193B33"
  warning: "#F0C77E"
typography:
  title:
    fontFamily: Segoe UI
    fontSize: 18px
    fontWeight: 600
  body:
    fontFamily: Segoe UI
    fontSize: 13px
  label:
    fontFamily: Segoe UI
    fontSize: 12px
  data:
    fontFamily: Consolas
    fontSize: 12px
rounded:
  control: 6px
  surface: 8px
spacing:
  small: 8px
  medium: 16px
  large: 24px
components:
  button-primary:
    backgroundColor: "{colors.primary}"
    textColor: "{colors.on-primary}"
    rounded: "{rounded.control}"
    padding: 12px 22px
  button-secondary:
    backgroundColor: "{colors.control}"
    textColor: "{colors.text}"
    rounded: "{rounded.control}"
    padding: 9px 14px
---

# Design System: FM Hub

## Overview

Continuidad del diseño existente: una mesa de trabajo para revisar imágenes y
datos. Superficies azul oscuro, texto claro, acento verde y densidad contenida.
La identidad se expresa en los detalles; la tarea y las convenciones de Windows
organizan la interfaz.

Fuente de verdad: `src/Themes/StudioTheme.xaml`. Las unidades `px` de los tokens
portables representan unidades independientes de dispositivo (DIP) de WPF, no
píxeles físicos. El diseño no es una página web.

## Colors

El acento identifica la acción principal, la selección y el foco. Los colores
neutros separan ventana, tabla, panel y controles. `Muted` también debe ser
legible: se usa en ayudas, placeholders y metadatos.

El estado pendiente y los problemas usan `WarningBrush` junto con texto
explícito. Guardado y ausencia de cambios se expresan con texto y acento verde.
No se comunica un estado únicamente por color.

## Typography

Segoe UI para la interfaz, Consolas para IDs y rutas técnicas. Título de producto
con `FontHeading`, cuerpo con `FontBody`, ayudas y metadatos con `FontCaption`.
El estado vacío usa `FontEmptyHeading`. La tipografía de controles no escala con
el ancho de ventana; WPF aplica el DPI del sistema.

## Layout

Ventana inicial de 1220 × 860 DIP, mínimo de 720 × 540. Margen principal de
24 DIP horizontal y 18 vertical. La tabla ocupa el espacio flexible y conserva
virtualización por filas/columnas y reciclado.

Con ancho menor a 1080 o alto menor a 720 DIP, el panel lateral pasa al
desplegable «Vista previa de la selección» bajo la tabla. La imagen y los
metadatos se disponen en dos columnas al abrirlo. Al recuperar espacio vuelve
al lateral, conservando la misma selección y controles.

Reglas y filtros pueden envolver su contenido. Los textos de ayuda y estados
permiten saltos de línea. El pie con Generar y el estado de guardado queda fijo.
En ventanas pequeñas el cuerpo puede desplazarse verticalmente para acceder a
opciones y vista previa. Su altura está acotada para conservar la virtualización
de la tabla. Cancelar queda fuera de la superficie que se deshabilita al operar.

## Elevation & Depth

Separación tonal y bordes discretos. Sin sombras decorativas ni efectos de
entrada. Menús y tooltips usan recursos del mismo tema.

## Shapes

Superficies de radio `SurfaceRadius`, controles de radio reducido y filas
rectangulares. La selección no cambia la geometría de la tabla.

## Components

- **Botones:** generar es la acción principal; elegir carpeta y aplicar son
  secundarios. Hover y foco se distinguen por borde. El motivo de bloqueo de
  Generar aparece en texto y tooltip, incluso con el control deshabilitado.
- **Reglas:** seleccionar no aplica. La ayuda describe que aplicar modifica
  todo el pack y generar guarda. El tooltip de aplicar explicita el alcance.
- **Tabla:** encabezado Incluir, IDs editables, estados escritos y borde de
  foco en la celda. F2 edita el ID; Espacio alterna inclusión y Ctrl+V pega IDs.
- **Filtros:** botones con estado activo visual y accesible. No modifican la
  inclusión de filas ni el alcance de guardado.
- **Estados vacíos:** inicio con elegir carpeta, carpeta sin imágenes con
  orientación y búsqueda sin coincidencias con recuperación al pack completo.
- **Guardado:** cuenta incremental de imágenes pendientes respecto del último
  XML importado o guardado, más cambios de la opción de conservación de mapeos.
  Deshacer una edición vuelve al estado limpio. Guardar limpia el indicador;
  cancelar conserva las ediciones pendientes.
- **Teclado:** Ctrl+O elige carpeta, Ctrl+F busca, Ctrl+S genera cuando se puede
  y Esc solicita cancelar una operación. La edición normal conserva sus teclas.

## Do's and Don'ts

- Usar recursos semánticos del tema en XAML y C#.
- Verificar el foco real, el tamaño mínimo, el retorno entre diseños y textos largos.
- Inspeccionar renders de diferentes escalas; distinguirlos del DPI real de Windows.
- Conservar la respuesta del dispatcher con packs grandes.
- Evitar colores nuevos aislados, cambios de familia tipográfica y animación ornamental.
- No interpretar el detector web de Impeccable como auditoría de WPF.

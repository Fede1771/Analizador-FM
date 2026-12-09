# FM Hub

<!-- impeccable:product-schema 1 -->

## Platform

windows-wpf

Extensión local: Impeccable enumera web, iOS, Android y adaptive; WPF requiere la adaptación de AGENTS.md. No tratar este producto como web ni como aplicación móvil.

## Stack

Herramienta portable para Windows x64, desarrollada en C# / WPF / .NET 10.
Genera `config.xml` para asociar imágenes locales con IDs de Football Manager.
El módulo Config FM mantiene la interfaz nativa de Windows. La suite FM Hub
agrega una sección Analizador FM alojada en WebView2 con su servicio Python local.
Ambos módulos se alternan en una sola ventana conservando el estado de cada uno.

## Purpose

Personas que mantienen packs de caras, escudos y camisetas para Football
Manager. Necesitan cargar una carpeta, revisar IDs y problemas, y guardar un
config válido conservando las imágenes y un respaldo del XML anterior.

El flujo principal es: elegir carpeta → revisar → generar config.xml.
Elegir una regla prepara una acción; aplicarla modifica las filas en memoria;
generar publica el XML. La aplicación muestra estas diferencias explícitamente.

## Capabilities & Constraints

- Recupera reglas e IDs de asociaciones reconocidas y propone IDs a partir del
  nombre cuando hay un único grupo numérico. No reconoce personas en fotos
  ni consulta la base de datos del juego.
- Trabaja con PNG, JPG, JPEG y WebP locales. La detección de una extensión no
  certifica su compatibilidad ni su decodificación en Football Manager.
- Mantiene un índice global, procesa tandas de hasta 100.000 imágenes y muestra
  hasta 250 filas por página. Se han ensayado 600.000 registros sintéticos.
- Búsqueda y filtros abarcan el pack completo; generación incluye todas las
  imágenes incluidas. Selección y pegado se limitan a la página actual.
- El guardado verifica cambios externos, escribe secuencialmente, reemplaza el
  XML de forma atómica y crea un respaldo del anterior si existía.
- Cancelar antes del reemplazo conserva el config anterior y las ediciones
  pendientes. Elegir una regla o filtrar no modifica el XML.
- Se omiten iconfaces para FM26. Escudos, camisetas y formatos distintos de PNG
  mantienen las limitaciones de validación declaradas en README.

## Operating Context

Español rioplatense, instrucciones concretas y nombres de acción claros.
Se conserva el diseño oscuro con acento verde ya existente. La tabla y la
corrección de datos tienen prioridad sobre efectos visuales.

La ventana usa unidades independientes de dispositivo de WPF. En espacios
pequeños la vista previa pasa a un desplegable bajo la tabla. El foco de teclado
y los nombres accesibles deben permitir completar el flujo sin depender del mouse.

La integración de Impeccable es una herramienta de desarrollo. No agrega Node,
el motor de Impeccable ni conexión a Internet como requisito del portable.
Su detector y su edición en navegador son web; no validan esta interfaz WPF.
La suite distribuye WebView2 para el Analizador, sin cambiar el motor nativo de gráficos.

## Criterios de éxito

El usuario identifica la regla elegida, los cambios pendientes y el resultado
guardado; recupera una búsqueda sin resultados; puede acceder a generar y
cancelar en tamaños admitidos; el trabajo con packs grandes sigue respondiendo.

Este contexto se deriva del README, el código y el alcance aprobado de la
integración. No supone investigación de usuarios ni compatibilidad nueva con
versiones del juego.

## Positioning

Generación local y portable de asociaciones para packs de Football Manager,
con edición de IDs, validación global de duplicados y respaldo del XML anterior.
No requiere un servicio en línea ni modifica las imágenes originales.

## Evidence on Hand

Código C#/XAML en `src/`, seis imágenes e IDs sintéticos en `examples/`, historial
de validación en `docs/VALIDACION.md` e informes reproducibles de esta integración
en `docs/validation-0.4.0/`. Las comprobaciones históricas en el juego son muestras;
no acreditan compatibilidad nueva ni una revisión completa de todos los packs.

## Product Principles

- Conservar las imágenes y proteger el XML anterior durante el guardado.
- Hacer explícitas las diferencias entre seleccionar, aplicar y generar.
- Mantener la respuesta de la ventana con packs grandes.
- Ofrecer recuperación clara para estados vacíos y errores.

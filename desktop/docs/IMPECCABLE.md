# Impeccable en FM Graphics Studio 0.4.0

Integración y validación del 07/11/2026.

## Alcance

Impeccable está integrado como herramienta de desarrollo del repositorio. La
interfaz sigue siendo WPF/XAML: no se incorporó un frontend web ni un runtime
nuevo al portable. Se conservaron la identidad oscura, el acento verde y el
procesamiento del pack.

- Skill oficial sin modificaciones: `.agents/skills/impeccable/`.
- Origen: https://github.com/pbakaus/impeccable.
- Revisión: `687bc381bc9091bf252c0a05303640561014a425`.
- Skill 4.8.0 y motor 0.1.18; procedencia en `.impeccable/integration.json`.
- Inventario SHA-256 de la skill: `.impeccable/vendor-manifest.json`.
- Licencia y avisos originales: `docs/Legal/IMPECCABLE-LICENSE.txt` y
  `docs/Legal/IMPECCABLE-NOTICE.md`.

`design.ps1` carga el contexto, configura la caché del motor bajo `build/` y
establece `DO_NOT_TRACK=1` en esa invocación. El contexto se comprobó en la nueva
ubicación del proyecto. `.impeccable/config.json` también desactiva telemetría.

## Adaptación a WPF

El upstream enumera plataformas web, iOS, Android y adaptive. WPF no tiene un
detector equivalente ni una plataforma oficial en ese esquema: `windows-wpf` es
una extensión documental local. `AGENTS.md` impide interpretar las directivas web
del motor como cobertura de XAML. Se usan sus criterios de diseño y las pruebas
nativas del proyecto. No se instaló hook web ni modo live de navegador.

Los contextos `PRODUCT.md`, `DESIGN.md`, el sidecar `.impeccable/design.json` y el
brief de la ventana registran decisiones existentes y el alcance aprobado. El
sidecar referencia componentes nativos; no inventa previsualizaciones HTML.
El ajuste `buildPath` queda sin fijar: las pantallas de aplicación se implementan
en código y no se eligió un flujo de imágenes para futuras páginas de marketing.

## Cambios entregados

- Pinceles, tamaños tipográficos y estilos reutilizables en `StudioTheme.xaml`.
- Distinción entre regla elegida, aplicación en memoria y generación del XML.
- Conteo incremental de cambios frente al XML importado o guardado. Revertir un
  ID o una regla vuelve al estado limpio; se siguen exclusiones y opciones.
- Estados diferenciados para inicio, carpeta vacía y búsqueda sin coincidencias.
- Foco de celdas, encabezado Incluir, nombres accesibles y atajos Ctrl+O, Ctrl+F,
  F2, Ctrl+S y Esc. F2 mueve el foco al editor y selecciona el ID.
- Vista previa inferior desplegable en modo compacto. El cuerpo puede desplazarse
  mientras Generar y el estado de guardado permanecen fijos.
- Validación explícita de las cinco DLL nativas en el script de publicación.

## Validación reproducible

```powershell
./build.ps1 -RunTests -RunPerformanceTests -OutputDirectory build/portable-0.4.0
```

| Comprobación | Resultado |
| --- | --- |
| Motor e índice de cambios pendientes | 33/33 aprobadas |
| Controles, contraste, estados y layouts WPF | 16/16 aprobadas |
| Escenario de interfaz de 600.000 filas | 5.33 s, hasta 250 filas visibles |
| Mayor pausa medida del dispatcher | 64.95 ms |
| Regeneraciones de XML existente de 600.001 asociaciones | 1.05 s y 0.93 s |
| Respaldo exacto y metadatos preservados | Aprobado en ambas regeneraciones |
| Uniones NTFS y ciclos | Aprobados con fixtures temporales |
| Ventana nativa con copia de ejemplos | Apertura, búsqueda, foco, F2, edición, Tab y Ctrl+S comprobados |

Los tiempos pertenecen a esta PC. Las entradas de directorio grandes son
sintéticas: no miden la enumeración de 600.000 imágenes físicas. El ensayo WPF
no equivale a una nueva prueba en Football Manager. No se modificaron packs
personales ni la caché real del juego.

Se renderizaron 1220 × 860, 800 × 680 y 720 × 540 DIP, retorno a ancho grande,
vista previa compacta abierta, opciones y renders de 125/150/200 %. Estos últimos
son capturas WPF en tamaños lógicos y densidades de rasterizado controladas;
queda pendiente comprobar esos tres escalados configurados realmente en Windows.

La validación de ventanas pequeñas comprueba que el botón Generar permanezca
dentro de la ventana y que la tabla tenga una altura útil. Las opciones y la
vista previa pueden requerir desplazar el cuerpo; el pie no se desplaza.

## Evidencia

Informes completos en `docs/validation-0.4.0/`; el manifiesto incluye los SHA-256
del ejecutable y sus cinco DLL. La captura principal usa una copia de `examples/`
y su carga verifica el hash del XML antes y después.

![Ventana con ejemplos sintéticos](images/interfaz-0.4.0.png)

![Ventana mínima con pie fijo](images/interfaz-0.4.0-minima.png)

![Vista previa compacta con el cuerpo desplazado](images/interfaz-0.4.0-previa.png)

![Búsqueda sin coincidencias y recuperación](images/interfaz-0.4.0-sin-resultados.png)

## Mantenimiento

La skill se versiona con el proyecto para que otro checkout reciba las mismas
instrucciones. Para actualizarla, revisar una nueva revisión oficial, reemplazar
solo la copia del upstream, conservar sus avisos, actualizar procedencia e
inventario SHA-256 y repetir contexto y pruebas. El motor y las capturas
transitorias permanecen ignorados.

No se creó un release 0.4.0 en esta tarea. El código y la documentación distinguen
esa versión del release 0.3.0 ya publicado.

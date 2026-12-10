# Rendimiento de FM Hub 1.5.0

Mediciones locales con datos sintéticos en Windows x64, .NET 10.0.16 y ocho
procesadores lógicos; el benchmark Python usó 3.14.10. Los resultados describen
estos escenarios y esta PC. No miden la extracción de una partida real ni el
arranque completo y no son una garantía de tiempos en otros equipos.

## Caché de imágenes: comparación con 1.4.0

Se añadió primero el mismo harness diagnóstico a la implementación de 1.4.0 y
se guardó la medición antes de sustituirla. Cada ejecución crea 513 PNG locales
de 200 × 200 BGRA32. En cada una de tres rondas limpia la caché, carga 512 vistas
previas distintas, repite 96 lecturas de las últimas 32 y pide simultáneamente
32 veces la imagen restante. Las imágenes se crean antes de cronometrar.
«Frío» significa caché de la aplicación vacía; no se vacía la caché de disco de
Windows. Se conserva el mismo límite de dos decodificadores concurrentes.

| Indicador | 1.4.0 | 1.5.0 |
| --- | ---: | ---: |
| Entradas retenidas después de 512 vistas previas | 512 | 209 |
| Píxeles decodificados retenidos | 78,125 MiB | 31,891 MiB |
| Mediana para 512 cargas con caché vacía | 383,57 ms | 474,07 ms |
| Mediana para 96 aciertos | 0,14 ms | 9,32 ms |
| Instancias distintas devueltas en la ráfaga de 32 | 2 | 1 |

La mejora es **59,18 % menos memoria de píxeles retenida** y una carga compartida
por imagen, resolución y versión del archivo. El presupuesto es **32 MiB** y
hay un límite adicional de 2.048 entradas; una LRU descarta las menos utilizadas.
No se afirma que la caché use siempre los 32 MiB ni que el proceso completo
use esa cantidad. Las imágenes todavía referenciadas por controles, las cargas
en curso, los objetos administrados y el motor del Analizador quedan fuera de
ese presupuesto.

La validación de tamaño/fecha del archivo y el trabajo asíncrono añaden costo:
los aciertos ahora comprueban metadatos fuera del hilo de UI. La mediana de
9,32 ms para 96 aciertos equivale a unos 0,097 ms por lectura en este ensayo.
No se observó una aceleración en las cargas frías; no se presenta como tal.
La comprobación detecta cambios de tamaño o fecha, no cambios de contenido que
preserven ambos metadatos. No se hace hashing del archivo en cada lectura.

La nueva caché también impide repoblar una generación limpiada, cancela trabajo
compartido sólo cuando deja de tener lectores, vuelve a intentar decodificaciones
fallidas y acota el lado mayor de las vistas previas. Once pruebas cubren estos
casos, reemplazo/eliminación de archivos, cancelación, proporciones y originales
pequeños sin ampliación.

Datos completos: [1.4.0](performance-1.5.0/cache-1.4.0.json) y
[1.5.0](performance-1.5.0/cache-1.5.0.json). Los tiempos varían entre rondas;
las asignaciones acumuladas de memoria tampoco equivalen a memoria retenida.

## Analizador: dónde se consume el tiempo

El script hace un calentamiento y siete muestras por operación usando la
fixture sintética de fútbol con cuatro recambios para una rotación factible.

| Operación | Mediana |
| --- | ---: |
| Análisis con estilo de posesión | 300,48 ms |
| Rotación de tres partidos, máximo dos titularidades | 862,61 ms |
| Plan conjunto de incorporaciones | 39,77 ms |
| Serializar y volver a leer el dataset JSON | 3,96 ms |

El perfil de cuatro ciclos con [Pyinstrument](https://github.com/joerick/pyinstrument)
duró 5,680 s: 3,676 s pasaron por `plan_matches`, de los que 3,402 s fueron
`CpSolver.solve`. El perfil es una muestra, no un benchmark comparativo del
solver. El JSON representa poco costo en este escenario; cambiar su biblioteca
no está justificado por esta medición. Las fórmulas y restricciones se conservan.
Datos: [analyzer.json](performance-1.5.0/analyzer.json).

## Packs grandes y respuesta de WPF

La prueba de 600.000 registros verifica seis tandas, duplicados entre tandas,
regeneración repetida y respaldo exacto del XML anterior. En esta ejecución el
escaneo/validación tomó 4,53 s; las dos regeneraciones tomaron 2,37 y 2,32 s.
El pico de working set del proceso de prueba fue 1.173,48 MiB: incluye los
datos y las verificaciones del harness, no sólo la caché de imágenes.

La carga WPF de 600.000 registros mostró 250 filas visibles, tardó 11,36 s y
registró 333 pulsos del dispatcher con un intervalo máximo observado de 113 ms.
Es una comprobación de respuesta del hilo UI durante la carga sintética; no una
medición de FPS ni una comparación de velocidad con 1.4.0.
Informes: [motor/XML](performance-1.5.0/xml-600000.json) y
[carga WPF](performance-1.5.0/wpf-600000.json).

## Reproducir

Desde la raíz del repositorio, con las dependencias de README instaladas:

```powershell
.\desktop\build.ps1 -RunTests -RunPerformanceTests -OutputDirectory build/portable-1.5.0
.\.venv\Scripts\python.exe -m pip install -r scripts/requirements-dev-windows.txt
.\.venv\Scripts\python.exe -B tools/profile_analyzer.py --profile --output build/performance/analyzer
```

Los flags individuales de `FMHub.exe` son `--cache-self-test <directorio>`,
`--cache-benchmark <directorio>` y `--performance-test <directorio>`. Por ser una
aplicación WinExe, usá `Start-Process -Wait -PassThru` si necesitás esperar su
salida desde PowerShell. Los archivos de prueba y perfiles quedan en el
directorio indicado, nunca en packs personales.

La CI conserva los informes como artefactos y verifica los SVG/recursos XAML
generados. Node, el profiler y las herramientas de diseño son de desarrollo.
El MSI contiene los recursos Fluent locales y su licencia; excluye Pyinstrument.

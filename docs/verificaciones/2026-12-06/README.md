# Verificación de Touchline 1.2.0

Fecha: 6 de diciembre de 2026.

## Alcance

Comparación de jugadores con puestos y roles comunes, escenarios por carrera, evolución de atributos, cobertura contractual, procedencia de ojeo, lectura y escritura atómica de planificación, refinamientos de interfaz y compilación del paquete Windows.

## Resultados

| Comprobación | Resultado |
| --- | --- |
| Python `unittest discover -s tests` | 127 pruebas aprobadas |
| Node `--test tests/frontend.test.mjs` | 15 pruebas aprobadas |
| Navegador `node tests/browser.test.mjs` | 35 recorridos aprobados |
| Capturas `node tools/take_final_screenshots.mjs` | 16 imágenes generadas con datos sintéticos |
| PyInstaller y WiX | MSI 1.2.0 generado; 309 archivos incluidos |
| `tools/smoke_packaged.py dist/Touchline/Touchline.exe` | Restauración, análisis, once, comparación, escenarios, historial, contratos, recursos web y cierre aprobados |
| `tools/verify_msi.ps1` | Versión, UpgradeCode, accesos directos y archivos comprobados |
| `git -c core.whitespace=-blank-at-eof diff --cached --check` | Sin errores de espacios; se conserva la separación final de los bloques CSS extraídos |

El navegador verifica escritorio, 760 px y 420 px, foco y teclado, instrucciones, conservación de preferencias, comparación en ambas fases, escenarios tras recarga, carga y recuperación de configuración, renombrado, evolución entre guardados y aislamiento entre carreras. Los conflictos HTTP 409 de solicitudes a instantáneas reemplazadas se distinguen de errores de ejecución; los endpoints se prueban también para rechazar datos o carreras anteriores.

Las pruebas Python incluyen persistencia tras reinicio, retención de 120 observaciones, conservación de archivos de planificación dañados, instrucciones inválidas, caché de ojeo separada por carrera e invalidación del bundle al cambiar el ojeo. Los fallos de copia y extracción impresos por algunos casos son simulaciones esperadas de las pruebas de recuperación.

## Paquete

- Archivo: `dist/Touchline-Analizador-FM26.msi`.
- Versión: `1.2.0`.
- UpgradeCode conservado: `{4E565251-5443-4C4E-8765-202610260001}`.
- SHA-256: `cb56f79768054657e6f055be3c9e249fae3dc53a125b98eda9c7ce96228defb0`.
- Checksum reproducible: `dist/SHA256SUMS.txt`.

El ejecutable compilado se verificó en modo de servicio sin ventana y con almacenamiento temporal. Todos los archivos HTML, CSS y JavaScript servidos por el ejecutable se compararon por SHA-256 con el código fuente.

Posteriormente se instaló el MSI para el usuario y se confirmó la versión registrada 1.2.0. Se respaldaron y verificaron por SHA-256 los datos locales antes de instalar; después de la instalación se comprobó que los archivos originales estaban intactos. Se abrió la aplicación nativa con una partida existente, sin error de restauración, y se probaron las pantallas de comparación y evolución. Las partidas, preferencias y configuración de sincronización conservaron su integridad tras el primer inicio. El respaldo y los detalles personales de esta comprobación permanecen locales y no forman parte del repositorio.

## Evidencia visual y límites

Las [capturas actuales](../../capturas-finales/README.md) usan datos sintéticos. Se revisaron visualmente la cancha, la comparación, los escenarios y la evolución, incluyendo la ventana de 420 px. La compatibilidad del lector `.fm` conserva los límites existentes; no se cambia la fórmula numérica ni se afirma reproducir el motor de partidos.

El historial anterior de versiones con otro formato se conserva. Las observaciones compatibles de esta versión comienzan al abrir o importar un guardado, y no se inventan datos anteriores.

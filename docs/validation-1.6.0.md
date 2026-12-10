# Validación de FMHub 1.6.0

Las comprobaciones locales usan snapshots y packs sintéticos en carpetas de
prueba aisladas. No se generan XML en packs personales ni se importan partidas
personales como fixtures.

| Cobertura | Resultado |
| --- | --- |
| Python, servidor y optimizadores | 169 pruebas correctas |
| JavaScript | 15 pruebas correctas |
| Playwright escritorio/móvil | 28 recorridos correctos |
| Recorrido extendido de navegador | 35 comprobaciones, cero errores de runtime |
| Motor nativo | 33 pruebas correctas |
| WPF | 16 pruebas correctas |
| Caché de imágenes existente | 11 pruebas correctas |
| Suite desde el contenido extraído del MSI | 7 pruebas correctas |
| XML grande | 600.000 registros, seis tandas y respaldos exactos |
| Motor Python empaquetado | Análisis, comparación, planes, mercado, recursos locales y cierre correctos |
| MSI x64 | ProductVersion 1.6.0 y coincidencia de hashes de todos los archivos extraídos |

La caché de planificación tiene pruebas de reutilización, claves completas,
orden de objetos, resultados independientes por lector, ocho lectores y un solo
cálculo, errores compartidos sin retención, reemplazo del snapshot con los mismos
IDs, limpieza generacional, LRU, presupuestos de memoria y concurrencia, resultados
demasiado grandes y rechazo de números no finitos. El transporte prueba la
invalidación, el estado disponible durante cálculos y el rechazo de resultados
y errores de una partida anterior.

Los estados UNKNOWN, INFEASIBLE, MODEL_INVALID y FEASIBLE se fuerzan de manera
determinista en ambos optimizadores. También se valida el límite de 1 a 30 segundos.
La interfaz simula una respuesta de timeout y reintenta con el backend real:
conserva fijos y presupuesto, envía 30 segundos y elimina el botón al resolver.
Se comprueba que errores definitivos y el límite de 30 segundos no ofrezcan
otra extensión, y que el error reciba foco y quede visible después de calcular.
Se retrasa una auditoría de fondo y se comprueba que el foco se conserve cuando
su respuesta vuelve a dibujar la pantalla.

La suite comprueba además que el título sea **FMHub**, que Config FM funcione sin
el Analizador, que ambas secciones conserven su estado, que la búsqueda no recorte
el XML generado, que quepan en la ventana compacta y que la recuperación y el
cierre detengan los procesos propios.

La extracción administrativa no instala la app. Los renders con escalado y las
pruebas sintéticas no acreditan todas las configuraciones de Windows ni nueva
compatibilidad dentro de Football Manager.

Informes: [motor](validation-1.6.0/native-tests.json),
[WPF](validation-1.6.0/wpf-tests.json),
[caché de imágenes](validation-1.6.0/image-cache-tests.json) y
[suite](validation-1.6.0/suite-tests.json).
Las [mediciones de planificación](performance-1.6.0.md) incluyen todos los tiempos
y distinguen el cálculo inicial de la recuperación desde caché.

Captura móvil con timeout simulado y reintento disponible:

![Reintento de planificación](validation-1.6.0/planning-timeout-mobile.png)

SHA-256 del MSI local verificado:

```text
9940705d0cfc710a59818cb96de044e6b7fb08a983ff7996a3e1225e10d9f068  FMHub-Setup.msi
```

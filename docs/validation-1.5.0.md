# Validación de FM Hub 1.5.0

Se usaron partidas y packs sintéticos en directorios de prueba aislados.

| Cobertura | Resultado local |
| --- | --- |
| Python, motor y servidor | 154 pruebas correctas |
| Módulos JavaScript | 15 pruebas correctas |
| Playwright escritorio/móvil | 18 recorridos de fútbol y 4 de Fluent/concurrencia correctos |
| Navegador, recorrido extendido | 35 comprobaciones, cero errores de runtime |
| Generador nativo | 33 pruebas correctas |
| Controles y flujo WPF | 16 pruebas correctas |
| Caché de imágenes | 11 pruebas correctas |
| Suite extraída del MSI | 7 pruebas correctas |
| Pack grande | 600.000 registros; seis tandas; respaldos exactos |
| Motor empaquetado | Restauración, análisis, escenarios, CP-SAT, mercado y cierre correctos |
| Recursos distribuidos | Hashes de web/SVG/licencias verificados contra el proyecto |
| MSI x64 | ProductVersion 1.5.0; todos los archivos extraídos coinciden con el payload final |

La extracción administrativa del MSI no instala ni actualiza la copia habitual
del usuario. Sobre su ejecutable se verificó independencia de Config FM, estado
de ambos módulos al alternar, XML completo con búsqueda activa, ventana compacta,
recuperación tras fallo del Analizador y cierre coordinado de procesos.

Se comprobó además la ventana real de Windows con miniaturas y vista previa,
los nombres accesibles, y el cambio de sección con Ctrl+1/Ctrl+2. Las capturas WPF
incluyen tamaño mínimo y escalados de render 125/150/200 %; no sustituyen una
sesión real con cada escalado del sistema. No se ensayaron partidas personales,
todos los equipos Windows ni compatibilidad adicional dentro de Football Manager.

Los once casos de caché incluyen presupuesto LRU, reemplazo y eliminación del
archivo, reintento de lectura fallida, lectores compartidos, cancelación,
limpieza generacional, reemplazo repetido del último lector, proporciones verticales y tamaños de miniatura/vista previa.
La regresión táctica retrasa una revisión y carga otra para comprobar que la
solicitud anterior no bloquee ni sobrescriba el resultado más reciente.

El smoke test verifica también los alias históricos de iconos: `/favicon.ico`
y `/app_icon.ico` sirven el icono de FM Hub. Los SVG usan el tipo MIME adecuado,
y el servidor mantiene la contención de rutas dentro de `web/`.

Informes: [motor](validation-1.5.0/native-tests.json),
[WPF](validation-1.5.0/wpf-tests.json), [caché](validation-1.5.0/cache-tests.json)
y [suite desde MSI](validation-1.5.0/suite-tests.json).
Los [datos de rendimiento](performance-1.5.0.md) distinguen memoria retenida,
asignaciones acumuladas, tiempo de carga y CPU del Analizador.

![Config FM compacto](validation-1.5.0/config-compact.png)

![Analizador con Fluent Icons](validation-1.5.0/analyzer-desktop.png)

SHA-256 del MSI local verificado:

```text
3c528aafe4b835eb26f7547bf7e9716746e6a1065b7c0e414de953e59072c889  FMHub-Setup.msi
```

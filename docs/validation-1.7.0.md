# Validación de FMHub 1.7.0

Comprobación local en Windows x64, 10 de diciembre de 2026. Python 3.14 local;
GitHub Actions vuelve a construir y verificar el commit con Python 3.12.
Los paquetes no se consideran binariamente reproducibles entre esos entornos.

## Pruebas

| Comprobación | Resultado |
|---|---|
| Python | 193 pruebas: importación, cachés, optimizadores, similitud, CSV, cuerpo técnico, captura aislada, filtros en vivo, modelos e imágenes |
| Frontend | 15 pruebas |
| Playwright | 34 casos en escritorio y móvil; los seis casos de scouting se repitieron tras ajustar foco y filtros durante una captura |
| Navegador extendido | 35 comprobaciones, cero errores |
| Motor nativo | 38 pruebas, incluyendo conflictos, XML anidado, cambios externos, cancelación y conservación de originales |
| Controles WPF | 16 pruebas |
| Caché de imágenes | 11 escenarios |
| Rendimiento XML | 600.000 registros sintéticos |
| Suite empaquetada | 10 comprobaciones de ambas secciones y de las ventanas de gráficos (incluyendo retratos en lote) |
| Worker gráfico empaquetado | 4 comprobaciones: transparencia y PNG, OCR de ID conocido, rostro no reconocido y preservación del original |
| MSI | Extracción administrativa, versión 1.7.0.0 y coincidencia SHA-256 de sus 2465 archivos con el payload publicado |
| Lector sin FM | El ejecutable extraído devuelve código 2 y un aviso de partida no cargada; no deja procesos activos |

La prueba de cuerpo técnico incluye presupuesto salarial, funciones sin cubrir,
personas únicas, cobertura insuficiente y pesos personalizados. La búsqueda de
similares se comprueba junto con filtros y vistas guardadas. El HTTP rechaza
orígenes externos y consultas de empleados de una carrera anterior.

Los casos de interfaz de lectura en vivo usan una captura sintética. Se verifican
el estado asíncrono, filtros aplicados explícitamente y conservación del foco y
del borrador mientras llega una actualización. No sustituyen una captura real
contra cada build de FM. La comprobación local encontró el juego cerrado.

La extracción del MSI no instala la aplicación; la instalación en la PC se
comprueba por separado después de publicar. Todas las pruebas de archivos usan
packs, imágenes y datos sintéticos, sin tocar partidas ni packs personales.

## Alcance y límites

No se verificó una captura positiva con Football Manager cargado en esta PC ni
se certifican todos los offsets del lector contra todas las actualizaciones del
juego. La declaración de compatibilidad procede del lector fijado en
[upstream-1.7.0.json](upstream-1.7.0.json); los builds no verificados se rechazan.
No se trasladan sus cifras de velocidad a FMHub.

Las pruebas de imagen usan objetos y capturas sintéticas. Comprueban inferencia,
formato, transparencia, OCR conocido y rechazo de rostro ausente; no prueban
precisión universal en fotografías reales. Los resultados requieren revisión.
Tampoco certifican que cada pack generado se vea correctamente en todas las
ediciones de FM. Los renders compactos no acreditan todos los escalados de Windows.

## Evidencia

- [Motor nativo](validation-1.7.0/native-tests.json), [WPF](validation-1.7.0/wpf-tests.json), [caché](validation-1.7.0/image-cache-tests.json).
- [Suite](validation-1.7.0/suite-tests.json), [worker gráfico](validation-1.7.0/graphics-smoke.json), [MSI](validation-1.7.0/msi-verification.json), [XML grande](validation-1.7.0/performance-results.json).
- [Similitud](validation-1.7.0/similarity-desktop.png), [empleados](validation-1.7.0/staff-mobile.png), [captura sintética](validation-1.7.0/live-mobile.png).

![Preparador nativo de retratos](validation-1.7.0/portrait-tool.png)

![Comparación nativa de packs](validation-1.7.0/merge-tool.png)

MSI local verificado: 249.17 MiB.

```text
5fea1f5129c47732d82ac9dc27d98698e530194d903355f40827feb023ec3012  FMHub-Setup.msi
```

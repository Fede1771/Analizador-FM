# Touchline · Football Manager 27

**Tu partida, tu club, tus decisiones.** Touchline es una app de escritorio para Windows que lee tu guardado de FM, revisa el once con y sin pelota y te ayuda a preparar partidos, seguir el rendimiento y evaluar refuerzos. El análisis se realiza en tu PC.

[![Descargar Touchline para Windows](https://img.shields.io/badge/Windows-Descargar_MSI-2ea44f?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/Fede1771/Analizador-FM/releases/latest/download/Touchline-Analizador-FM27.msi)

[Descargar instalador](https://github.com/Fede1771/Analizador-FM/releases/latest/download/Touchline-Analizador-FM27.msi) · [Novedades de 1.3.2](docs/releases/1.3.2.md) · [Todas las versiones](https://github.com/Fede1771/Analizador-FM/releases) · [Reportar un problema](https://github.com/Fede1771/Analizador-FM/issues)

## Empezar en cinco pasos

1. **Descargá e instalá el MSI.** Si ya usás Touchline, cerralo antes de actualizar. Se instala para tu usuario; no necesitás instalar Python.
2. **Abrí Touchline** desde el Escritorio o el Menú Inicio.
3. **Importá tu partida `.fm`** o arrastrala a la ventana. También podés configurar la sincronización automática.
4. **Revisá Mi táctica:** cargá la copia guardada que usás en FM y comprobá los titulares, puestos, roles e instrucciones.
5. **Prepará el próximo partido** o explorá propuestas, rendimiento, contratos y mercado.

Las actualizaciones conservan las partidas importadas, las configuraciones, los escenarios y el historial. Touchline trabaja sobre copias y no escribe cambios en tu archivo FM original.

## Qué podés hacer

| Sección | Para qué sirve |
| --- | --- |
| **Centro del club** | Ver la agenda, el rendimiento reciente y las decisiones del plantel. |
| **Próximo partido** | Preparar hasta tres onces considerando disponibilidad, condición, ritmo, fijos, descansos, importancia y titularidades juveniles. |
| **Rendimiento** | Consultar resultados, xG e informes del equipo y jugadores; filtrar partidos y comparar períodos antes y después de un cambio registrado. |
| **Mi táctica** | Revisar tu once, sus roles e instrucciones con posesión y sin posesión, y la cobertura por zonas. |
| **Propuestas** | Comparar las tres estructuras de mayor encaje entre diez formaciones y simular alternativas. |
| **Comparar jugadores** | Evaluar dos jugadores en los mismos puestos, roles y estilo. |
| **Escenarios** | Guardar, comparar y recuperar planes de la misma carrera. |
| **Evolución** | Observar cambios de atributos y familiaridad entre guardados. |
| **Plantilla, inferiores y cedidos** | Revisar cobertura, sobrepoblación, promociones y alternativas de regreso. |
| **Contratos** | Detectar vencimientos y distinguir contratos evaluados de los que no tienen datos suficientes. |
| **Ojeo y mercado** | Filtrar perfiles, guardar vistas y evaluar hasta tres incorporaciones juntas con límites de fichajes, gasto y salario. |
| **Guía para FM** | Consultar ajustes y marcar los que aplicaste mientras jugás. |

Las tablas avanzadas permiten filtrar por columna, ordenar, mover u ocultar columnas y exportar CSV. Los gráficos interactivos muestran evolución, atributos del rol, xG y salario frente a encaje.

## Novedades de 1.3.2: los colores de tu club

La apariencia cambia al cargar otro equipo. Se utilizan referencias locales y, cuando hace falta, una búsqueda de colores en Internet. La identificación considera el ID, el nombre completo y el nombre corto del guardado; así se reconoce, por ejemplo, **Racing Club de Avellaneda** aunque una fuente lo llame **Racing Club**.

| Chelsea | Racing Club de Avellaneda |
| --- | --- |
| ![Touchline con la paleta de Chelsea](docs/capturas-colores/chelsea.png) | ![Touchline con la paleta de Racing](docs/capturas-colores/racing.png) |

*Demostraciones de la interfaz con datos ficticios. No contienen partidas personales.*

Desde **Colores del club**, al pie del menú lateral, podés:

- Usar **Automática según el club**, elegir dos colores o volver a **Touchline clásico**.
- Activar o desactivar **Buscar colores reales en Internet** y consultar la fuente del resultado.
- Conservar tu elección por equipo al reiniciar o importar otra partida del mismo club.

Los colores encontrados se guardan localmente para reutilizarlos sin conexión. Si una fuente no dispone de datos inequívocos o falla la consulta, se indica en la app y se usa una **paleta provisional estable por club**, identificada como tal. La búsqueda no garantiza colores reales para todos los clubes, equipos creados o bases modificadas.

El fondo sigue siendo oscuro y los acentos se ajustan para mantener el contraste. Las alertas y los indicadores de estado conservan sus colores.

## Cargar y sincronizar partidas

La carpeta propuesta en una instalación nueva es:

```text
Documentos\Sports Interactive\Football Manager 27\games
```

Desde **Sincronización** podés cambiarla, elegir un archivo específico, pausar el monitoreo o solicitar una lectura. Si ya tenías otra carpeta configurada, se conserva. Cuando usás varias carreras, fijá el archivo que querés monitorear para evitar cargar otro guardado.

Al terminar de guardar en FM, el análisis se actualiza en segundo plano. Si una importación falla, sigue disponible el último análisis válido. **Actualizar lectura** permite obtener los datos nuevos desde una copia conservada, sin volver a guardar en FM ni eliminar las importaciones previas durante esa actualización.

## Cómo interpretar el análisis

El **encaje de 0 a 100** es un índice propio de Touchline basado en atributos visibles, familiaridad y estilo. El once combina un 80 % de encaje con posesión y un 20 % sin posesión. No es una probabilidad de victoria ni una puntuación oficial del motor de FM.

- El plan de partidos usa el estado físico del guardado; no predice recuperación ni probabilidades de lesión. Confirmá sanciones, inscripción y disponibilidad en el juego.
- Los informes de rendimiento muestran su cobertura. Un dato ausente no se convierte en cero; comparar antes y después de un cambio no demuestra causalidad.
- El mercado utiliza una selección acotada de perfiles y valores de referencia. Elegibilidad, precio negociado, comisiones y voluntad de fichar se comprueban en FM.
- La cobertura táctica es una estimación estática por zonas. No reproduce al rival, el balón ni los movimientos de una jugada. Los cambios de táctica se aplican dentro de FM; no se exportan archivos tácticos `.fmf`.

Podés consultar la fórmula en **Cómo se calcula**, los [detalles de las funciones](docs/releases/1.3.0.md) y la [explicación de táctica y cobertura](docs/tactica-actual-y-zonas.md).

## Privacidad, compatibilidad y respaldo

| Tema | Comportamiento |
| --- | --- |
| **Partidas y análisis** | Se procesan localmente. No se envían partidas, planteles, datos del manager ni rutas a servicios externos. |
| **Consulta de colores** | Es opcional y consulta el nombre público del club en ESPN y TheSportsDB. Se puede desactivar; los resultados guardados siguen disponibles. |
| **Formato** | Archivos `.fm` de hasta 400 MB, con un único club gestionado. La lectura utiliza fmsave 0.18.0; la compatibilidad depende del build del guardado. |
| **Datos instalados** | Se conservan en `%LOCALAPPDATA%\Touchline\data`, separados de los archivos del programa. |
| **Datos desde el código fuente** | Se utiliza `data/` en el proyecto. Partidas, perfiles WebView y configuraciones personales están excluidos de Git. |
| **Evidencias del catálogo** | Las referencias y capturas históricas mantienen su edición de origen. Consultá [FM27 y procedencia del catálogo](docs/fm27.md). |

Para respaldar la instalación, cerrá Touchline y copiá la carpeta completa de datos a otra ubicación. Para desarrollo también se incluye una [herramienta de respaldo con verificación SHA-256](tools/README.md).

## Resolver problemas habituales

| Situación | Qué revisar |
| --- | --- |
| No aparece mi partida | Comprobá la carpeta de sincronización o elegí el `.fm` con **Importar partida**. |
| Se carga otra carrera | Seleccioná un archivo específico en **Sincronización**. |
| Faltan calendario, informes o la lectura táctica | Pulsá **Actualizar lectura**. Si no existe una copia local, importá nuevamente el guardado. |
| Faltan titulares o hay varias tácticas | Elegí la copia guardada correcta, revisá los puestos vacíos y volvé a guardar en FM si cambiaste el once. |
| No se completa un plan de partidos | Revisá posibles contradicciones entre fijos, descansos, excluidos, disponibles y máximo de titularidades. |
| Los colores no coinciden | Abrí **Colores del club**, elegí **Automática según el club** y revisá la fuente. Podés volver a buscar o personalizar la paleta. |
| No hay conexión o no se encontró el equipo | Se conservan los colores consultados anteriormente; si no los hay, la app identifica la paleta como provisional. |

Para [reportar un problema](https://github.com/Fede1771/Analizador-FM/issues), indicá las versiones de Touchline y FM, el paso que falla y el mensaje recibido. No adjuntes partidas personales a una incidencia pública.

## Desarrollo

Requiere Python 3.12 o superior. Node.js se utiliza para los recursos web y las pruebas; no es necesario para usar la aplicación instalada.

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r scripts/requirements-lock-windows.txt
npm ci --ignore-scripts
npm run vendor
.\.venv\Scripts\python.exe -B app_desktop.py
```

### Verificaciones

```powershell
.\.venv\Scripts\python.exe -B -m unittest discover -s tests -p "test_*.py"
npm run test:frontend
npx playwright install chromium
npm run test:ui
node tests/browser.test.mjs
```

Las pruebas utilizan datos sintéticos. Las comprobaciones que requieren guardados locales se omiten cuando no están disponibles. Se pueden configurar `PYTHON_BIN` y `CHROME_BIN`; el [workflow de GitHub Actions](.github/workflows/ci.yml) ejecuta las pruebas y genera el instalador.

### Generar el MSI

Requiere PyInstaller, WiX 4.0.6 y la extensión `WixToolset.UI.wixext` correspondiente. Las bibliotecas web se incluyen localmente, sin CDN.

```powershell
.\.venv\Scripts\python.exe -B tools/build_installer.py --version 1.3.2
.\.venv\Scripts\python.exe -B tools/smoke_packaged.py dist/Touchline/Touchline.exe
```

El resultado es `dist/Touchline-Analizador-FM27.msi`. Consultá las [herramientas de compilación y verificación](tools/README.md) y los [componentes externos](docs/third-party.md).

## Más documentación

- [Novedades de 1.3.2](docs/releases/1.3.2.md) y [1.3.1](docs/releases/1.3.1.md).
- [Funciones de 1.3.0](docs/releases/1.3.0.md), [1.2.0](docs/releases/1.2.0.md) y [versiones anteriores](https://github.com/Fede1771/Analizador-FM/releases).
- [Arquitectura](docs/arquitectura.md), [scripts](scripts/README.md) e [índice de documentación](docs/README.md).
- [Galería histórica de capturas](docs/capturas-finales/README.md).

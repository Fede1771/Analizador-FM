# Touchline · Analizador para Football Manager 27

Leé tu partida, revisá tu esquema con y sin pelota y compará alternativas para tu plantel. **Touchline** es una aplicación de escritorio para Windows que procesa los archivos `.fm` en tu PC.

[![Descargar para Windows](https://img.shields.io/badge/Windows-Descargar_MSI-2ea44f?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/Fede1771/Analizador-FM/releases/latest/download/Touchline-Analizador-FM27.msi)

[Descargar instalador](https://github.com/Fede1771/Analizador-FM/releases/latest/download/Touchline-Analizador-FM27.msi) · [Versiones y novedades](https://github.com/Fede1771/Analizador-FM/releases) · [Documentación](docs/README.md) · [Reportar un problema](https://github.com/Fede1771/Analizador-FM/issues)

![Mi táctica: visualización del once y revisión en Touchline](docs/capturas-finales/02-mi-tactica-desktop.png)

## Empezar a usar Touchline

1. **Descargá el MSI** desde el botón de arriba. Si ya usás Touchline, cerralo antes de instalar la actualización.
2. **Ejecutá el instalador.** Se instala para tu usuario; no necesitás instalar Python ni las dependencias de desarrollo.
3. **Abrí Touchline** desde el Escritorio o el Menú Inicio.
4. **Cargá tu partida.** Usá **Importar partida**, arrastrá un archivo `.fm` o configurá la sincronización automática.
5. **Entrá en Mi táctica** y pulsá **Cargar táctica de la partida**. Revisá el once y los datos cargados antes de confirmar el análisis.

### Qué cambió en la versión 1.3.0

- **Próximo partido:** calendario, disponibilidad y planificación conjunta de hasta tres onces, con fijos, descansos y cupo sub-21.
- **Rendimiento del equipo y jugadores:** resultados e informes reales, cobertura de xG y comparación antes/después de cambios registrados en FM.
- **Mercado con presupuesto:** perfiles del guardado, filtros y vistas guardadas, hasta tres refuerzos optimizados juntos con límites de gasto y salario.
- **Tablas y gráficos interactivos:** columnas y filtros con Tabulator; xG, radar, evolución y salarios con ECharts, incluidos localmente.
- **Lectura y pruebas:** fmsave 0.18.0, optimización con OR-Tools y Playwright para escritorio/móvil, con CI y generación del MSI.

Consultá las [notas y limitaciones de 1.3.0](docs/releases/1.3.0.md). Se conservan partidas, preferencias, escenarios e historial. **Actualizar lectura** obtiene los datos nuevos desde una copia y conserva las importaciones anteriores.

La revisión [1.3.1](docs/releases/1.3.1.md) respeta el estilo elegido al planificar con los roles de Mi táctica, conservando su borrador original.

### Versión anterior: 1.2.0

- **Comparar jugadores:** mismos puestos, roles y estilo; diferencias en ambas fases, encaje combinado, familiaridad y atributos.
- **Escenarios guardados:** hasta 20 por carrera, comparación con la partida actual, carga y recuperación de la configuración anterior.
- **Evolución:** gráfico de atributos y comparación entre hasta 120 guardados de una carrera, sin mezclar puntuaciones de motores distintos.
- **Datos más claros:** contratos sin datos identificados, recomendaciones sin edades ni puntajes inventados y ojeo separado por carrera con origen y fecha.
- **Interfaz refinada:** cancha ajustada al alto disponible, checklist completo, edición desde la ficha y errores persistentes.

Consultá las [notas de 1.2.0](docs/releases/1.2.0.md) y las [capturas actuales](docs/capturas-finales/README.md). La actualización conserva los datos locales y agrega las observaciones de evolución compatibles a partir de esta versión.

### Versión anterior: 1.1.1

**Base 1.0.5 con el menú nuevo aprobado:** las nueve secciones se agrupan en Juego, Plantel, Gestión y Ayuda, con presentación compacta, iconos y selección visible. El menú conserva el colapsado de escritorio y su preferencia guardada; en ventanas angostas se abre como panel lateral, con cierre por Escape y navegación por teclado.

Esta versión recupera las funciones, pantallas y cálculos de 1.0.5. No incluye Análisis del plantel, historial de evolución, comparación directa ni importación CSV/HTML de 1.1.0. Los datos existentes se conservan; el historial generado por 1.1.0 permanece almacenado, aunque esta versión no lo muestra.

La numeración 1.1.1 permite actualizar instalaciones de 1.1.0 mediante el MSI. Se mantiene el directorio de datos y el identificador de actualización del instalador. Consultá las [notas de 1.1.1](docs/releases/1.1.1.md) y las [capturas actuales](docs/capturas-finales/README.md).

### Mejoras conservadas de la versión 1.0.5

Touchline 1.0.5 incorpora un menú lateral colapsable con iconos para maximizar el área de trabajo táctico y refuerza la lectura en partidas avanzadas o con bloques múltiples de FM26:

- **Menú lateral colapsable con iconos vectoriales:** cada una de las 9 secciones cuenta con un icono SVG representativo. El nuevo botón de alternancia en la cabecera (y el atajo `Ctrl+B` / `Cmd+B`) permite colapsar el menú lateral de 224 px a 66 px, liberando **158 px** de ancho útil en pantalla para analizar el campo, las tarjetas y las tablas con máxima holgura.
- **Persistencia de preferencia de menú:** el estado expandido o colapsado se guarda automáticamente en `localStorage` y se recuerda entre sesiones. En modo compacto, cada icono muestra el nombre de la sección en tooltip al pasar el cursor.
- **Resolución de partidas con bloques tácticos múltiples:** en partidas de FM26 donde coinciden copias internas de la táctica (como ocurre en clubes como Chelsea o guardados con instantáneas del motor de partidos), el lector ahora acota la búsqueda estructural a los bloques activos de cabecera y recupera los identificadores de equipo sin descartarlos, eliminando la advertencia `tactics_team_blocks_match_club=0` y cargando el esquema y los 11 titulares al 100%.
- **Filtrado de avisos de depuración ajenos:** se omiten los mensajes técnicos que remitían a URLs de issues externas cuando los datos del guardado ya se descifraron de forma limpia y transparente.
- **Rendimiento y exactitud matemática preservados:** se mantienen las mejoras de velocidad de la 1.0.4 (asignación por programación dinámica con máscaras de bits ~3,7x más rápida, inicios instantáneos con caché atómica `analysis_bundle.json`) con estricta paridad numérica.

Consultá las [notas de la versión 1.0.5](docs/releases/1.0.5.md) y [1.0.4](docs/releases/1.0.4.md) para más detalles.

## Qué podés hacer

| Sección | Para qué sirve |
| --- | --- |
| **Centro del club** | Consultar un resumen del plantel y del análisis de la partida cargada. |
| **Mi táctica** | Cargar el esquema, la selección guardada, los roles y las instrucciones de ambas fases, y revisar el once. |
| **Propuestas** | Comparar las tres estructuras de mayor encaje entre diez formaciones y simular alternativas. |
| **Comparar jugadores** | Contrastar dos jugadores en los mismos roles y puestos de ambas fases. |
| **Escenarios** | Guardar, comparar y recuperar configuraciones de la carrera. |
| **Evolución** | Consultar cambios observados en atributos y familiaridad entre guardados. |
| **Plantilla e inferiores** | Revisar cobertura por puesto, sobrepoblación y posibles promociones de juveniles. |
| **Cedidos** | Consultar jugadores a préstamo y comparar alternativas de regreso cuando hay datos disponibles. |
| **Contratos** | Detectar vencimientos y priorizar decisiones de renovación o venta. |
| **Ojeo** | Filtrar y comparar objetivos cuando la importación dispone de datos de ojeo. |
| **Guía para FM** | Tener a mano las indicaciones y los ajustes del análisis mientras jugás. |

## Cargar y sincronizar tu partida

Touchline monitorea por defecto la carpeta habitual de partidas:

```text
Documentos\Sports Interactive\Football Manager 27\games
```

Desde el control de sincronización de la barra superior podés cambiar la carpeta, pausar el monitoreo o solicitar una sincronización. El botón muestra el estado actual, por ejemplo **Monitoreando guardados** o **Sincronización pausada**.

Si usás varias carreras, elegí un archivo específico para evitar que se cargue otra partida al detectar el último guardado modificado. También podés seleccionar una carpeta en otro disco.

![Configuración de la carpeta de partidas y la sincronización](docs/capturas-finales/11-cambiar-ruta-partidas.png)

El análisis se actualiza en segundo plano cuando se detecta un guardado terminado. Si una importación falla, se conserva el último análisis disponible.

## Revisar tu táctica

1. Abrí **Mi táctica → Cargar táctica de la partida**.
2. Si aparecen varias **copias guardadas**, elegí la que usás en FM.
3. Alterná entre **Con posesión (CP)** y **Sin posesión (SP)** para ver el esquema de cada fase. Podés tocar un puesto de la cancha para editarlo.
4. Cotejá los jugadores, posiciones, roles e instrucciones cargados desde tu partida. Podés modificar o confirmar manualmente cualquier orden antes de ejecutar la revisión.
5. Confirmá el once y pulsá **Revisar mi táctica** para obtener el índice de encaje, las observaciones y el mapa de cobertura por zonas.

La revisión conserva los jugadores y roles que confirmaste. Las alternativas de rol o de suplente se presentan como sugerencias separadas.

### Qué recupera el lector y qué queda pendiente

| Dato | Comportamiento actual |
| --- | --- |
| Posiciones, costados y permutación entre fases | Se leen de las máscaras de posición (`PositionMask`) y del índice de destino sin posesión (`out_of_possession_position_index`) del guardado. |
| Jugadores del once | Se recupera la selección guardada del equipo (`selectors[:11]`), conservando los puestos vacíos en su posición. |
| Roles de ambas fases | Se decodifica el rol activo real desde el pie de cada `_SlotBlock` filtrando los bits de tarea (`DUTY_MASK = 0x06E00000`). Si un código fuese desconocido o incompatible con el puesto, queda pendiente sin inventar un reemplazo. |
| Instrucciones individuales y colectivas | Se decodifican las 15 órdenes individuales por puesto desde la máscara `pi_mask` de la entrada activa de `TacticSettingUnit` (`FM.UI.PlayerInstruction`) y los 28 ejes colectivos desde el vector de bits `team_instruction_06..17` (`FM.UI.TacticTeamInstructions`). Si una orden `marking_target_oop` es `Mark Specific` o `Mark Position`, el rival o puesto concreto debe indicarse en el editor. |
| Táctica activa | Si hay una sola copia del grupo, se selecciona automáticamente. Si hay varias copias guardadas, podés elegir cualquiera en el selector **Copia guardada**. |
| Origen del valor vs. disponibilidad del control | La interfaz distingue el **origen del valor** (`📥 Leído del guardado`, `🔒 Definido por el rol`, `✍️ Confirmado manualmente`) de la **disponibilidad del control según la evidencia** (`🔒 Bloqueado comprobado`, `⚙️ Editable comprobado`, `❓ Disponibilidad no verificada`). |

La selección del archivo refleja el momento en que guardaste. Si cambiaste el once dentro de FM, guardá nuevamente para que Touchline pueda actualizarlo.

## Comparar propuestas para tu plantel

En **Propuestas**, el motor evalúa diez formaciones y muestra las tres con mayor índice de encaje. Podés elegir otra estructura, cambiar el estilo de referencia o ajustar las instrucciones para comparar resultados.

Cada propuesta incluye un once, alternativas de banco y observaciones sobre necesidades del plantel. Los estilos disponibles son posesión, presión alta, transiciones y juego por bandas.

![Comparación de formaciones y once propuesto](docs/capturas-finales/03-propuestas-desktop.png)

### Cómo interpretar los resultados

El **encaje de 0 a 100** es un índice propio de Touchline que combina atributos, familiaridad posicional y estilo. No representa un porcentaje de victorias ni una calificación oficial de FM. El once pondera un 80 % de encaje con posesión y un 20 % sin posesión.

El mapa de cobertura es una estimación estática de apoyos por zonas. No reproduce el motor de partidos ni incorpora por sí solo al rival, el balón o la evolución de una jugada. Contrastá las recomendaciones con lo que observás en el juego.

Podés consultar la fórmula desde **Cómo se calcula** o leer la [explicación de táctica actual y cobertura](docs/tactica-actual-y-zonas.md).

## Consultar la guía mientras jugás

El botón **Guía para FM** abre una vista compacta para consultar los ajustes del análisis y llevar un registro de los que aplicaste. Los cambios tácticos se realizan dentro de Football Manager.

![Guía compacta para consultar ajustes durante el juego](docs/capturas-finales/04-guia-fm-mini-hud.png)

<details>
<summary>Ver capturas de plantilla y ojeo</summary>

### Plantilla y cobertura

![Plantilla y recomendaciones de sobrepoblación](docs/capturas-finales/08-plantilla-sobrepoblacion.png)

### Ojeo

![Objetivos de ojeo y filtros de búsqueda](docs/capturas-finales/07-ojeo-masculino.png)

Las capturas son ejemplos de la interfaz. Los jugadores, las alertas y las opciones disponibles dependen de los datos de tu importación. Podés ver más ejemplos en la [galería de capturas](docs/capturas-finales/README.md).

</details>

## Compatibilidad y datos locales

- **Plataforma:** aplicación de escritorio para Windows.
- **Partidas:** archivos `.fm` de hasta 400 MB, compatibles con fmsave 0.18.0, que incluye lectura de FM27 y conserva compatibilidad con FM26. La importación actual requiere un único club gestionado.
- **Lectura táctica 1.0.5:** verificada con FM26 26.3.2 y copias de partidas reales de Chelsea, Liverpool, Brighton y Manchester United. La compatibilidad con otros formatos o actualizaciones del juego depende del lector.
- **Procesamiento local:** las partidas se leen y analizan en tu PC; no se suben a servidores externos para realizar el análisis.
- **Archivos originales:** Touchline trabaja sobre copias locales y conserva importaciones para poder restaurar el análisis. No escribe cambios en tu partida original.

En la versión instalada, los datos y registros se guardan en `%LOCALAPPDATA%\Touchline\data`. Al ejecutar desde el código fuente, se usa la carpeta `data/` del proyecto. Esos archivos personales están excluidos del repositorio.

## Resolver problemas habituales

| Situación | Qué revisar |
| --- | --- |
| No aparece mi partida | Comprobá la carpeta configurada o usá **Importar partida** para elegir el `.fm` directamente. |
| Se carga otra carrera | Fijá el archivo que querés monitorear en la configuración de sincronización. |
| Una importación anterior no muestra el esquema | Actualizá a 1.1.1 y pulsá **Cargar táctica de la partida**. Si ya no existe su copia local `.fm`, importá nuevamente el archivo. |
| Faltan titulares | Revisá si había puestos vacíos en la selección guardada de FM y guardá de nuevo después de completar el once. |
| Marcaje a jugador o puesto específico | Cuando el guardado activa `Mark Specific` o `Mark Position`, indicá el nombre del jugador o el puesto rival en el subcontrol del editor. |
| La partida resulta incompatible | Consultá el mensaje de error y el registro de extracción; el último análisis válido se conserva. |

Para [reportar un problema](https://github.com/Fede1771/Analizador-FM/issues), indicá la versión de Touchline y de FM, el paso que falla y el mensaje recibido. Una captura y el registro correspondiente de `data/logs/` o de la carpeta de importación ayudan a reproducirlo; no hace falta publicar tu partida completa.

## Ejecutar desde el código fuente

Esta sección es para desarrollo. Para usar Touchline normalmente, descargá el MSI.

Requisitos: **Python 3.12 o superior** en Windows. Desde la raíz del repositorio, en PowerShell:

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r scripts/requirements-lock-windows.txt
.\.venv\Scripts\python.exe -B app_desktop.py
```

### Verificaciones

```powershell
.\.venv\Scripts\python.exe -B -m unittest discover -s tests -v
node --test tests/frontend.test.mjs
npm ci --ignore-scripts
npx playwright install chromium
npm run test:ui
node tests/browser.test.mjs
```

Las pruebas del frontend requieren Node.js; las pruebas de navegador también requieren Chrome o Edge. Se pueden configurar las rutas con `PYTHON_BIN` y `CHROME_BIN` para estas últimas.

### Generar el instalador

La compilación requiere PyInstaller, WiX y la extensión `WixToolset.UI.wixext`. El MSI 1.3.1 se verifica con WiX 7.0.0. Las dependencias web se fijan en `package-lock.json` y se incluyen con `npm run vendor`.

```powershell
.\.venv\Scripts\python.exe -B tools/build_installer.py --version 1.3.1
```

El resultado se guarda en `dist/Touchline-Analizador-FM27.msi`. Consultá las [herramientas de compilación y verificación](tools/README.md) para configurar `WIX_EXE` e inspeccionar el instalador.

## Documentación del proyecto

- [Arquitectura](docs/arquitectura.md).
- [Lectura táctica, instrucciones y cobertura por zonas](docs/tactica-actual-y-zonas.md).
- [FM27 y procedencia del catálogo](docs/fm27.md).
- [Notas de la versión 1.2.0](docs/releases/1.2.0.md).
- [Notas de la versión 1.1.1](docs/releases/1.1.1.md), [1.0.5](docs/releases/1.0.5.md), [1.0.4](docs/releases/1.0.4.md), [1.0.3](docs/releases/1.0.3.md), [1.0.2](docs/releases/1.0.2.md) y [1.0.1](docs/releases/1.0.1.md).
- [Scripts disponibles](scripts/README.md) y [herramientas auxiliares](tools/README.md).
- [Índice completo de documentación](docs/README.md).

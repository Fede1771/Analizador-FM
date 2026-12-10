<p align="center"><img src="web/fmhub.png" alt="Icono de FM Hub" width="96"></p>

# FM Hub

**Analizá tu club y prepará sus gráficos desde una sola app.** FM Hub reúne
Analizador FM y Config FM en una ventana para Windows, con dos secciones
independientes y un único instalador.

[![Descargar para Windows x64](https://img.shields.io/badge/Windows_x64-Descargar_MSI-2ea44f?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/Fede1771/FM-Hub/releases/latest)

[Descargar desde el último release](https://github.com/Fede1771/FM-Hub/releases/latest)
· [Novedades de 1.7.0](docs/releases/1.7.0.md)
· [Reportar un problema](https://github.com/Fede1771/FM-Hub/issues)

## Dos herramientas, una ventana

| Sección | Qué podés hacer |
| --- | --- |
| **Analizador FM** | Importar tu partida, revisar plantel y táctica, preparar partidos, comparar jugadores, seguir rendimiento y evaluar incorporaciones. |
| **Config FM** | Cargar un pack de caras, escudos o camisetas, revisar imágenes e IDs y generar `config.xml` con validación y respaldo. |

Cambiá de sección con los botones superiores o con **Ctrl+1 / Ctrl+2**. Cada una
conserva su trabajo al pasar a la otra: partida y navegación en el Analizador;
pack, búsqueda, selección y ediciones en Config FM. **Config FM no necesita una
partida cargada**. El motor del Analizador se inicia al abrir su sección.

## Instalar y empezar

1. Descargá **`FMHub-Setup.msi`** desde el último release.
2. Cerrá la versión anterior si está abierta y ejecutá el instalador.
3. Abrí **FM Hub** desde el Escritorio o el Menú Inicio.
4. Elegí **Analizador FM** para importar una partida `.fm`, o **Config FM** para
   abrir una carpeta de imágenes y preparar sus asociaciones.

El instalador es para **Windows x64** e incluye Python y .NET. También incluye
el instalador oficial de Microsoft Edge WebView2: si ese componente falta en la
PC, su instalación necesita Internet. El procesamiento de partidas y packs se
realiza localmente.

FM Hub es el nuevo nombre de la suite basada en Touchline. La actualización usa
la identidad del instalador anterior y **conserva sus datos** en
`%LOCALAPPDATA%\Touchline\data`. Esa ruta mantiene el nombre anterior por
compatibilidad; no hace falta mover las partidas ni las preferencias.

## Analizador FM

- **Club y próximo partido:** agenda, disponibilidad, descansos, fijos y propuestas de once.
- **Mi táctica y propuestas:** puestos, roles, instrucciones con y sin posesión,
  cobertura por zonas y comparación de diez formaciones.
- **Rendimiento y evolución:** resultados, xG, informes e historial de atributos entre guardados.
- **Plantel y contratos:** plantilla, inferiores, cedidos, cobertura y vencimientos.
- **Comparación, escenarios y mercado:** comparación de jugadores, planes guardados
  y evaluación conjunta de incorporaciones con límites de gasto y salario.
- **Tablas y gráficos:** filtros, columnas configurables, exportación y visualización local.

Podés importar una partida manualmente o configurar su sincronización automática.
La lectura se hace sobre copias: **no modifica el archivo `.fm` original**.
Si una importación falla, conserva el último análisis válido.

El encaje de 0 a 100 es un índice propio basado en atributos visibles, familiaridad
y estilo; no representa probabilidades de victoria ni valores oficiales del motor
del juego. La cobertura táctica es estática y no se exportan tácticas `.fmf`.
Consultá [la documentación de táctica](docs/tactica-actual-y-zonas.md),
[las funciones del Analizador](docs/releases/1.3.0.md) y
[FM27 y la procedencia del catálogo](docs/fm27.md).

## Config FM

El flujo es **elegir carpeta → revisar imágenes e IDs → generar `config.xml`**.

- Reglas para caras, escudos y camisetas, con vista previa y edición de IDs.
- Búsqueda y validación global, páginas de 250 imágenes y procesamiento por tandas.
- Generación de todas las imágenes incluidas, aunque una búsqueda o filtro las oculte.
- Guardado atómico, comprobación de cambios externos y respaldo del XML anterior.
- Las imágenes originales se conservan. Los IDs numéricos no se contrastan contra
  la base de datos de Football Manager.

**Ctrl+O** elige carpeta, **Ctrl+F** busca, **F2** edita un ID y **Ctrl+S** genera
cuando la validación lo permite. Al cerrar FM Hub, se pide confirmación si hay
cambios pendientes o una operación en curso en Config FM.

La integración conserva las reglas y limitaciones originales del configurador
para FM26: caras normales sin iconfaces, y validaciones pendientes de escudos,
camisetas y formatos distintos de PNG dentro del juego. Reunir las apps no
certifica compatibilidad adicional con otras ediciones.
La [documentación original de Config FM](desktop/README-CONFIG-ORIGINAL.md)
detalla las reglas y evidencias históricas.

## Scouting y gráficos nuevos en 1.7.0

### Jugadores similares y vistas guardadas

En **Ojeo**, elegí un jugador de tu plantel en **Similar a**. Podés comparar
**Nivel de atributos**, que conserva sus valores, o **Perfil relativo / estilo**,
que compara la distribución después de restar la media de cada jugador.
La similitud usa atributos visibles, separa arqueros y jugadores de campo y
requiere al menos 80 % de atributos comparables. No usa CA, PA ni personalidad.
Los filtros de edad, puesto, salario y valor/presupuesto máximo siguen aplicándose. La referencia y el modo
se conservan al guardar una vista del mercado, junto con filtros y columnas.

### Cuerpo técnico

La sección **Cuerpo técnico** compara empleados para **17 funciones**. Elegí
**CSV importado** o una **Captura del juego abierto** y aplicá una función.
La plantilla CSV descargable especifica las columnas; admite nombres españoles
de atributos, separador coma o punto y coma, hasta 500 empleados y 50.000
caracteres. Los atributos van de 1 a 20; dejá vacíos los desconocidos. Los salarios
son numéricos, sin separadores de miles y con punto decimal. Importar reemplaza
el CSV anterior de esa carrera; un archivo inválido conserva el anterior.

Podés personalizar los pesos entre 0 y 10 para la consulta actual. El índice
orientativo requiere al menos 80 % del peso conocido; los atributos ausentes no
se convierten en cero. **Proponer un cuerpo técnico** asigna hasta ocho funciones
sin repetir personas y con un presupuesto salarial conjunto opcional, usando
los perfiles predefinidos y hasta 200 candidatos por función. Los puestos que
no puede cubrir se muestran explícitamente. No verifica plazas, interés,
permisos ni negociaciones, y no reproduce las estrellas de entrenamiento de FM.

El lector actual de archivos `.fm` no conoce todos los atributos valorados de
empleados: no se inventan puntuaciones a partir de sus preferencias tácticas.
El CSV se guarda por carrera; sin partida cargada usa un archivo local separado.

### Lectura en vivo

Abrí FM26 o FM27, cargá una partida y usá **Lectura en vivo → Capturar juego
abierto**. También se puede entrar desde **Leer el juego abierto** en la bienvenida.
Elegí base masculina, femenina o ambas. El lector incluido lee la memoria del
proceso de Windows; no escribe en el juego ni instala mods. La captura puede
cancelarse y tiene un máximo de tres minutos. Cerrar FMHub termina su lector.

La captura tiene filtros de nombre/club, puesto, edad, salario y valor máximo, con
posibilidad de guardar y reutilizar combinaciones de filtros entre capturas. Se mantiene
**separada de la partida `.fm` importada**: no sustituye su táctica, calendario,
mercado ni carrera. Muestra origen, versión, fecha y moneda (GBP). Las fechas
inferidas se indican como estimadas. También alimenta el origen en vivo del
cuerpo técnico. No se usa información oculta en los índices de FMHub.

Depende del build compatible con el lector; los builds no verificados se
rechazan y conservan la captura anterior. Se acepta un único proceso de FM y una
captura a la vez. Se retienen hasta 50.000 jugadores ordenados por suma de atributos
visibles y 50.000 empleados, y se muestran hasta 100 jugadores por consulta o 500
empleados. No representa toda la base ni el conocimiento real de tus ojeadores.
Los volcados mayores de 300 MiB se rechazan; los datos brutos y el diagnóstico del
lector se descartan al terminar. La captura útil queda en memoria hasta cerrar.
Estos límites no describen el consumo total de RAM durante la lectura.

### Preparar retratos

En **Config FM → Herramientas → Preparar retrato**, elegí una foto local de hasta
30 MiB y 24 megapíxeles. Podés detectar un único rostro con YuNet o encuadrar
manualmente con controles de posición y acercamiento. **Quitar fondo** usa U2NetP
local; no envía fotos a servicios externos. La salida es un PNG de 512 × 512.
La ampliación por interpolación no recupera detalle perdido de una foto pequeña.

**Leer IDs de una captura** utiliza OCR local y ofrece sugerencias. No identifica
personas: revisá el número en FM y confirmalo antes de guardar. Si la detección
encuentra varios rostros o ninguno, elegí otra foto o usá el encuadre manual.
Revisá siempre el recorte y la transparencia en la vista previa. Guardar crea un
pack nuevo con el retrato y su `config.xml`; conserva la foto y los packs anteriores.
También podés usar **Config FM → Herramientas → Preparar retratos en lote…** para procesar
hasta 100 fotos locales juntas (con detección facial opcional, encuadre centrado alternativo y
remoción de fondo local), revisar las vistas previas y confirmar los IDs antes de exportar el pack.

### Combinar packs

En **Config FM → Herramientas → Combinar dos packs**, elegí A, B y la regla para
imágenes sin asociación XML. Se recuperan las asociaciones reconocidas del
`config.xml` más cercano a cada imagen, incluso en subcarpetas. Se omiten imágenes
sin ID válido, se informa su cantidad y se rechazan duplicados internos ambiguos.

Cuando ambos packs asignan una imagen al mismo destino, elegí **Usar pack B** para
cambiar la selección predeterminada A; al seleccionar una fila podés comparar sus
vistas previas. Exportar crea una carpeta nueva con imágenes copiadas y XML.
No cambia los originales ni las ediciones del pack abierto. Si un XML o la fecha
o tamaño de una imagen de origen cambió desde la comparación, pedirá comparar
de nuevo. Si se cancela o falla, no publica el pack final; conserva los archivos
parciales en la carpeta temporal indicada para permitir su revisión.

OCR y modelos de imagen vienen incluidos y se cargan al usarlos, en un proceso
separado. El MSI es mayor que en 1.6.0. Config FM conserva su funcionamiento
independiente: estas herramientas no necesitan iniciar el servidor del Analizador.

Los repositorios y sus aportes se detallan en [procedencia de 1.7.0](docs/upstream-1.7.0.json)
y en [avisos de terceros](docs/third-party.md). La compatibilidad adicional dentro del
juego necesita comprobarse con cada edición y pack; generar XML no la certifica.

## Planificación más rápida y mensajes claros en 1.6.0

La barra de título de la ventana ahora muestra sólo **FMHub**.

Los planes de partidos y de incorporaciones reutilizan resultados cuando la
partida y todos los parámetros coinciden. Si llegan solicitudes idénticas mientras
se está calculando, comparten ese trabajo. Una partida nueva, una carrera diferente
o el reemplazo de los datos invalida los resultados anteriores, incluso si conserva
los mismos identificadores. Los errores no se guardan.

La caché está en memoria, con hasta **32 resultados**, **4 MiB de claves y resultados
serializados** y **cuatro cálculos distintos simultáneos**. Usa descarte LRU y se
vacía al cerrar la app. Estos límites no representan la RAM total del proceso.

El planificador distingue entre restricciones demostradas imposibles, un cálculo
que terminó sin encontrar solución y un problema interno del modelo. Al agotarse
el tiempo sin una solución, podés **reintentar con hasta 30 segundos**, conservando
las opciones actuales del formulario. Los límites iniciales siguen siendo seis
segundos para partidos y cinco para incorporaciones. Una solución válida encontrada
dentro del tiempo disponible se muestra aunque no se haya probado su optimalidad.

Se conservan las fórmulas de encaje y las restricciones deportivas. La caché acelera
peticiones repetidas; el primer cálculo sigue usando el optimizador.
Consultá [mediciones y validación de 1.6.0](docs/performance-1.6.0.md).

## Rendimiento e interfaz incorporados en 1.5.0

Los dos módulos usan **Fluent System Icons**, con los textos y atajos conservados.
Los vectores se distribuyen localmente: no requieren una fuente ni un servicio web.

Config FM limita su caché de píxeles decodificados a **32 MiB**, conserva las imágenes
más utilizadas y comparte las cargas simultáneas de una misma miniatura. Las vistas
previas se renuevan si cambia el tamaño o la fecha de modificación del archivo.
Las imágenes verticales también respetan el límite de resolución y los originales
pequeños no se amplían en memoria.

En el ensayo de 512 vistas previas de 200 × 200, la memoria de píxeles retenida pasó
de 78,13 a 31,89 MiB (**59,2 % menos**). La comprobación de archivos agrega trabajo
a los aciertos de caché; este resultado no equivale a reducir un 59 % la RAM de toda
la app ni demuestra que todo el análisis sea más rápido.
Consultá la [metodología, tiempos y resultados](docs/performance-1.5.0.md).

## Datos, privacidad y respaldo

| Tema | Comportamiento |
| --- | --- |
| Partidas, planteles y packs | Se procesan en tu PC. No se envían a servicios externos. |
| Colores del club | Consulta opcional del nombre público del club en ESPN y TheSportsDB; se puede desactivar. |
| Datos instalados | `%LOCALAPPDATA%\Touchline\data`, conservados por compatibilidad con la versión anterior. |
| Datos en desarrollo | `data/` del proyecto. `TOUCHLINE_DATA_DIR` permite usar un directorio aislado. |
| XML e imágenes | Config FM respalda el XML anterior al guardar y no modifica las imágenes. |

Para respaldar el Analizador instalado, cerrá FM Hub y copiá su carpeta de datos.
Para los gráficos, conservá una copia de tu pack y sus XML. El cambio de nombre
no cambia las ediciones de Football Manager que cada módulo puede leer o configurar.

## Desarrollo y verificación

Requiere Python 3.12 o superior, Node.js y .NET 10 SDK. En Windows:

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r scripts/requirements-lock-windows.txt
npm ci --ignore-scripts
npm run vendor
npm run vendor:icons
dotnet run --project desktop/src/FmGraphicsStudio.csproj
```

```powershell
.\.venv\Scripts\python.exe -B -m unittest discover -s tests -p "test_*.py"
npm run test:frontend
npx playwright install chromium
npm run test:ui
node tests/browser.test.mjs
.\.venv\Scripts\python.exe -B tools/benchmark_planning_cache.py --output build/performance/planning
```

Para generar el instalador único, instalá PyInstaller y WiX con su extensión UI:

```powershell
.\.venv\Scripts\python.exe -B tools/build_installer.py --version 1.7.0
.\.venv\Scripts\python.exe -B tools/smoke_packaged.py dist/FMHub/analyzer/TouchlineBackend.exe
.\.venv\Scripts\python.exe -B tools/smoke_graphics.py --backend dist/FMHub/analyzer/TouchlineBackend.exe --output build/graphics-packaged-test
.\tools\verify_suite.ps1
.\desktop\build.ps1 -RunTests -RunPerformanceTests -OutputDirectory build/portable-1.7.0
```

Para repetir las mediciones de Python y generar un perfil opcional:

```powershell
.\.venv\Scripts\python.exe -m pip install -r scripts/requirements-dev-windows.txt
.\.venv\Scripts\python.exe -B tools/profile_analyzer.py --profile --output build/performance/analyzer
```

El profiler es una dependencia de desarrollo; se excluye del instalador. La
compilación nativa con ambos switches también ejecuta once pruebas de caché y
su benchmark. Los informes quedan en `desktop/build/test-output/`.

El resultado es **`dist/FMHub-Setup.msi`**. Las pruebas usan datos sintéticos y
directorios aislados; incluyen cambio de módulo sin pérdida de estado,
recuperación del Analizador, cierre coordinado y XML de 600.000 registros.
No reemplazan una comprobación de todos los packs o partidas dentro del juego.

La [evidencia de validación de 1.7.0](docs/validation-1.7.0.md) incluye los
informes nativos, capturas y alcance de las comprobaciones.

El [workflow de GitHub Actions](.github/workflows/ci.yml) verifica y empaqueta la app.
Los [detalles de la integración](docs/suite-integrada.md) describen la arquitectura.
El comando `python app_desktop.py` conserva la entrada del Analizador independiente
para desarrollo. Los identificadores internos y las claves de preferencias anteriores
se mantienen para conservar los datos.

El icono tiene fuente vectorial en `web/fmhub.svg`. Se puede regenerar con
`python tools/build_icon.py` teniendo Pillow instalado. Los avisos y licencias de
los componentes se conservan en [la documentación de terceros](docs/third-party.md)
y en `desktop/docs/Legal/`.

# FM Graphics Studio

**Prepará los gráficos de Football Manager desde una aplicación portable para Windows.**

FM Graphics Studio genera y actualiza el archivo `config.xml` que vincula imágenes locales con los IDs del juego. Incluye una tabla con miniaturas, edición de IDs, validaciones y copias de respaldo. Las imágenes conservan su nombre y contenido.

**Código fuente:** 0.4.0 · **Último release publicado:** 0.3.0 · **Plataforma:** Windows x64 · **Desarrollo:** C# / WPF / .NET 10

![Interfaz 0.4.0 con el pack sintético de ejemplo](docs/images/interfaz-0.4.0.png)

La captura muestra gráficos e IDs sintéticos. Las mejoras de esta revisión están en el código fuente 0.4.0; el ZIP publicado de 0.3.0 conserva su interfaz anterior.

[Empezar](#empezar) · [Cómo funciona](#cómo-funciona) · [Uso con FM26](#uso-con-fm26) · [Probar en otra PC](#probar-en-otra-pc) · [Estado de las pruebas](#estado-de-las-pruebas) · [Desarrollo](#desarrollo) · [Impeccable](#diseño-con-impeccable)

## Novedades del código fuente 0.4.0

- **Elegir, aplicar y guardar son pasos visibles.** La ayuda muestra la regla elegida y explica que Aplicar al pack modifica las filas en memoria. Generar config.xml guarda el resultado.
- **Cambios pendientes precisos.** Se cuentan imágenes nuevas, IDs o reglas modificadas y exclusiones de asociaciones importadas. Al deshacer una edición, el indicador vuelve al estado anterior; guardar lo limpia y cancelar conserva lo pendiente. Cambiar la opción de conservación de mapeos también se indica.
- **Estados vacíos con salida.** El inicio permite elegir carpeta; una carpeta sin imágenes explica qué revisar; una búsqueda sin coincidencias ofrece Mostrar todas las imágenes, sin alterar la inclusión de filas.
- **Ventanas pequeñas.** Por debajo de 1080 DIP de ancho o 720 de alto, la vista previa pasa a un desplegable bajo la tabla. El cuerpo puede desplazarse; Generar y el estado de guardado quedan fijos. Tamaño mínimo: 720 × 540 DIP.
- **Teclado y lectura.** Foco visible en celdas, encabezado Incluir, nombres accesibles y contraste comprobado en los recursos compartidos. Ctrl+O abre carpeta, Ctrl+F busca, F2 edita el ID, Ctrl+S genera y Esc solicita cancelar una operación.
- **Diseño mantenible.** Impeccable queda integrado como skill del proyecto, con contexto de producto y diseño adaptado a WPF. El portable sigue sin necesitar Node ni Impeccable.

## Empezar

### Descargar y abrir

Descargá el [ZIP completo de la versión 0.3.0 para Windows x64](https://github.com/Fede1771/Config-FM/releases/download/v0.3.0/FM-Graphics-Studio-0.3.0-win-x64.zip) desde el [release de GitHub](https://github.com/Fede1771/Config-FM/releases/tag/v0.3.0). Mientras el repositorio sea privado, necesitás iniciar sesión con una cuenta que tenga acceso.

Extraé el ZIP completo. Incluye el ejecutable, las cinco DLL nativas, el runtime, las licencias, una guía de uso y el manifiesto de la compilación. Abrir solo el ejecutable dentro del ZIP no sustituye extraer la carpeta.

### Si ya tenés la versión portable

1. Copiá la carpeta portable completa a una ubicación donde tengas permiso de escritura.
2. Conservá **el ejecutable y todas las DLL juntos**.
3. Abrí `FM Graphics Studio.exe`.

El portable incluye el runtime de .NET. El equipo donde lo uses no necesita el SDK, Java, Ghidra ni REA.

### Para generar el portable desde este repositorio

Necesitás **Windows x64 y .NET 10 SDK**:

```powershell
git clone https://github.com/Fede1771/Config-FM.git
Set-Location Config-FM
.\build.ps1
```

El resultado queda en:

```text
build/portable/
├── FM Graphics Studio.exe
└── DLL nativas que acompañan al ejecutable
```

Para conservar otra versión abierta, podés publicar en una carpeta distinta:

```powershell
.\build.ps1 -OutputDirectory build/portable-0.4.0 -RunTests -RunPerformanceTests
```

El código fuente genera **0.4.0**, que figura en el título de la ventana. El portable de esta revisión se validó en `build/portable-0.4.0/`. No se publicó un release 0.4.0 como parte de esta integración.

Los binarios generados están excluidos de Git. Al clonar el repositorio obtenés el código, la documentación y los ejemplos; el comando anterior construye el portable.

## Cómo funciona

El programa prepara el archivo que le indica a Football Manager **qué imagen usar para cada ID**. Por ejemplo, con `face_29179241.png` y la regla **Caras**, genera esta asociación:

```xml
<record from="face_29179241" to="graphics/pictures/person/29179241/portrait" />
```

`from` identifica el archivo relativo al config, sin su extensión. `to` indica la persona o entidad del juego y el tipo de gráfico. El programa obtiene el ID de un config existente o lo propone a partir del nombre; la elección de la foto correcta para esa persona depende del contenido del pack. No reconoce personas mirando la imagen ni consulta la base de datos del juego.

### Desde la carpeta hasta el config final

| Etapa | Qué hace | Efecto sobre el pack |
| --- | --- | --- |
| **1. Cargar** | Lee el config existente, si lo hay, y enumera PNG, JPG, JPEG y WebP de la carpeta elegida. Recupera los IDs y las reglas reconocidas cuando encuentra una asociación para el archivo. | Solo lectura. Las imágenes se conservan. |
| **2. Procesar las tandas** | Arma grupos de hasta 100.000 imágenes y valida IDs, destinos y nombres base. El índice de duplicados abarca todas las tandas. | Prepara datos en memoria. |
| **3. Revisar** | Muestra hasta 250 filas por página y permite buscar en todo el pack, editar IDs, elegir reglas e incluir o excluir imágenes. | Los cambios de la tabla quedan pendientes en memoria. |
| **4. Generar** | Al pulsar **Generar config.xml**, valida las imágenes incluidas y escribe un único XML temporal por tandas. | Todavía conserva el config anterior. |
| **5. Finalizar el guardado** | Verifica que el XML temporal esté completo y que el config original no haya cambiado desde la carga. Luego publica el nuevo config y conserva un respaldo exacto del anterior, si existía. | Actualiza `config.xml` en la carpeta seleccionada. |

**Cargar una carpeta, buscar, editar un ID o pulsar Aplicar al pack no guarda el config.** En ese flujo, el guardado ocurre al pulsar **Generar config.xml**. Las miniaturas y la vista previa abren las imágenes necesarias para mostrarlas, sin reescribirlas.

### Qué significa trabajar en tandas

Con **583.338 imágenes**, la carga tiene seis tandas: cinco de 100.000 y una última de 83.338. No necesitás dividir la carpeta ni ejecutar el programa seis veces. La carga recorre todo el pack; al generar, la aplicación escribe todas las imágenes incluidas en **un solo config final**.

Las tandas de procesamiento y las páginas de la tabla tienen tamaños distintos:

- **Tanda: hasta 100.000 imágenes.** Organiza el trabajo y permite informar el avance.
- **Página: hasta 250 filas.** Limita el trabajo visual de la ventana.
- **Búsqueda y filtros:** consultan todo el pack.
- **Selección y pegado de IDs:** actúan sobre la página actual.
- **Generar config.xml:** incluye todas las filas marcadas como incluidas, independientemente de la página o del filtro activo.

Al terminar la primera tanda aparece una muestra de imágenes; la edición se habilita al completar la carga global. **Cancelar** permite interrumpir el trabajo. Si cancelás la generación antes del reemplazo definitivo, se conserva el config previo.

### Qué regla e ID se usan

Si el archivo ya tiene una asociación reconocida en el config, se recuperan su ID y su regla. Para un archivo nuevo, se propone el ID cuando su nombre contiene un solo grupo de números y se usa la regla seleccionada al cargar. Un ID vacío, cero o ambiguo necesita revisión.

Elegir **Caras**, **Escudos** o **Camisetas** cambia la regla seleccionada. Para modificar filas que ya están cargadas, pulsá **Aplicar al pack** o aplicá la regla a la selección con el clic derecho. Esto actualiza los datos de la tabla; el config se guarda después con **Generar config.xml**.

### Cómo se combina con un config anterior

La opción **Conservar otros mapeos del XML anterior** está activada por defecto (en 0.3.0 se llama Conservar otros mapeos y crear copia de respaldo):

- **Activada:** mantiene otras asociaciones y los metadatos del XML anterior, actualiza las asociaciones importadas que editaste o excluiste y retira los destinos antiguos de iconos de caras.
- **Desactivada:** construye un config nuevo con las filas incluidas y las opciones predeterminadas, sin conservar las asociaciones ajenas del XML anterior.

En ambos casos, si existía `config.xml`, el guardado conserva una copia exacta con nombre `config.xml.bak-FECHA`. La vista previa del XML muestra hasta 200 asociaciones; el archivo final incluye todas las que corresponden al guardado.

## Uso con FM26

### Generar el config de un pack

1. Abrí FM Graphics Studio. El código de esta revisión muestra **0.4.0** en el título; el ZIP publicado sigue siendo **0.3.0**.
2. **Elegí la carpeta** del pack o arrastrala a la ventana y esperá a que termine la carga.
3. Seleccioná **Caras**, **Escudos** o **Camisetas**. Si querés cambiar la regla de las filas cargadas, pulsá **Aplicar al pack**, o usá el clic derecho para aplicarla solo a la selección.
4. Revisá los IDs y los avisos de problemas; corregí o excluí las filas que correspondan. Las filas que querés exportar deben estar incluidas.
5. Cuando esté habilitado, pulsá **Generar config.xml** y esperá el mensaje de éxito.

Para caras, elegí directamente la carpeta que contiene los PNG, por ejemplo:

```text
Documentos/Sports Interactive/Football Manager 26/graphics/
└── faces/
    ├── face_29179241.png
    ├── otras imágenes…
    └── config.xml
```

Dejá **Incluir subcarpetas** desactivado para esta organización. Si tu colección tiene packs de caras, escudos y camisetas, procesá cada carpeta con su regla correspondiente.

### Rutina para actualizar gráficos

Cuando agregues nuevas imágenes:

1. Cerrá FM26.
2. Terminá de copiar o descargar los archivos a la carpeta del pack.
3. Volvé a cargar esa carpeta en FM Graphics Studio.
4. Generá el `config.xml`.
5. Abrí FM26 y comprobá los cambios.

**La limpieza de caché no es un paso habitual.** En la instalación de prueba las caras funcionaron sin limpiarla. Reservá esa herramienta para cuando un cambio no aparezca después de volver a abrir el juego; usala siempre con FM26 cerrado. La [guía de soporte de SEGA](https://support.sega.com/hc/en-gb/articles/29425337798673-How-to-remove-caches-and-or-preferences-folders-in-Football-Manager) también exige cerrar el juego antes de intervenir sobre la caché.

Si no cambiaste los gráficos, podés entrar directamente al juego.

### Caras e iconfaces

**Caras** genera únicamente retratos normales. Por ejemplo:

```xml
<record from="face_29179241" to="graphics/pictures/person/29179241/portrait" />
```

La [guía de Sports Interactive publicada el 23/10/2025](https://community.sports-interactive.com/forums/topic/593885-fm26-updates-to-custom-graphics/) indica que los iconos de caras ya no son necesarios en FM26 y advierte sobre nombres repetidos.

Por eso, la aplicación:

- Ofrece una sola regla de caras: retrato normal.
- Omite carpetas llamadas `iconfaces`, incluso en el escaneo recursivo o si se abren directamente.
- Retira los antiguos destinos `person/ID/icon` al combinar un XML. El archivo anterior se conserva en un respaldo al guardar.

La aplicación no mueve ni borra los archivos de imagen de esos packs. Si querés conservar iconfaces para otra versión del juego, guardalos fuera de `graphics` de FM26.

## Probar en otra PC

La prueba con la colección completa en un segundo equipo **sigue pendiente**. Para repetirla:

1. Descargá el [ZIP del release 0.3.0](https://github.com/Fede1771/Config-FM/releases/tag/v0.3.0) y extraelo completo en la otra PC. También podés copiar una carpeta portable completa ya extraída.
2. Para una prueba inicial, descargá también la carpeta [examples/ del repositorio](examples/) y trabajá con una copia fuera de la carpeta del juego. Los ejemplos no están incluidos en el ZIP del portable. Elegí **Escudos → Clubes**, aplicá la regla y generá el XML. Deberían aparecer **6 imágenes listas y 6 asociaciones**.
3. Abrí la carpeta real de caras de esa PC. Su ubicación puede ser distinta si Documentos está redirigido o si usás otro disco.
4. Confirmá que terminó la copia de archivos y revisá el total de imágenes, las miniaturas y cualquier problema de IDs antes de generar.
5. Abrí FM26 y contrastá una muestra de jugadores y técnicos cuyo ID tenga una imagen en el pack.

Los ejemplos usan imágenes e IDs sintéticos: permiten comprobar el programa sin tocar gráficos personales, pero no sirven para verificar que esas personas existan en FM26.

Si el pack está en OneDrive, descargá los archivos antes de procesarlos. La aplicación omite los marcados como disponibles solo en la nube. Para packs alojados en otro disco, se admite el recorrido de uniones NTFS con detección de ciclos.

## Interfaz y edición

| Control | Función |
| --- | --- |
| **Caras** | Retratos normales |
| **Escudos** | Clubes, competiciones o naciones; variante normal por defecto |
| **Camisetas** | Local, visitante o tercera |
| **Vista previa** | Imagen seleccionada, dimensiones, tamaño y regla |
| **Herramientas** | Abrir carpetas/XML, ver XML, pegar IDs, limpiar caché e integrar el clic derecho |
| **Opciones de generación** | Subcarpetas, combinación del XML y variantes antiguas de escudos |

Las opciones avanzadas y el destino técnico empiezan plegados. Las variantes de escudos de versiones anteriores se habilitan expresamente; no implican compatibilidad comprobada con FM26.

El ID se propone cuando el nombre del archivo contiene **un solo grupo numérico**:

| Nombre | Resultado |
| --- | --- |
| `1001.png` | ID `1001` |
| `face_1001.png` | ID `1001` |
| `jugador_10_2026.png` | Vacío: requiere elegir el ID |
| `foto.png` | Vacío: requiere ingresar el ID |

- **F2 o doble clic en el ID:** editarlo.
- **Ctrl+O / Ctrl+F / Ctrl+S:** elegir carpeta, buscar y generar cuando esté habilitado.
- **Esc durante una operación:** solicitar su cancelación.
- **Espacio:** incluir o excluir las filas seleccionadas.
- **Ctrl+V / Pegar IDs:** asignar una lista de IDs numéricos positivos siguiendo el orden visible de la selección.
- **Buscar:** filtrar la tabla; el filtro no cambia qué imágenes se exportan.
- **Filtros de estado:** ver listas, problemas o excluidas.

El programa detecta IDs vacíos o inválidos, destinos duplicados y nombres base ambiguos entre extensiones. **No consulta la base de datos del juego:** un número válido puede no existir en tu partida.

## Guardado y solución de problemas

El XML se guarda junto a las imágenes. La combinación conserva otros mapeos y opciones; los registros importados que editaste o excluiste se actualizan en consecuencia. Si existía un config, se crea una copia exacta con nombre `config.xml.bak-FECHA`.

El programa verifica que el config no haya cambiado desde la carga y lo reemplaza de forma atómica. Al reescanear la misma carpeta conserva los IDs editados, las exclusiones y las reglas.

| Situación | Qué revisar |
| --- | --- |
| Aparecen 0 imágenes | Elegí la carpeta que contiene las imágenes; `graphics` puede contener solo subcarpetas |
| Faltan archivos de OneDrive | Completá su descarga y volvé a cargar la carpeta |
| Se informa un ID duplicado | Corregí el ID o excluí la fila que no corresponda |
| El config cambió desde la carga | Recargá la carpeta antes de volver a guardar |
| Una persona sigue sin cara | Comprobá su ID, el archivo correspondiente y la entrada en el XML; después volvé a abrir FM26 |

Desde la versión **0.2.1**, regenerar un XML existente mantiene una asociación por línea, sin acumular líneas vacías. La **0.2.2** corrige la franja clara de los menús Herramientas y de clic derecho. La **0.2.3** mueve el procesamiento pesado fuera del hilo de la ventana e incorpora páginas de 250 imágenes para packs grandes. La **0.3.0** elimina los borrados XML de costo cuadrático, procesa tandas de 100.000 y guarda mediante escritura secuencial.

## Estado de las pruebas

| Comprobación | Resultado |
| --- | --- |
| Motor de escaneo, IDs, XML, respaldo, regeneración y cambios pendientes (0.4.0) | **33 pruebas aprobadas** |
| Controles de la interfaz WPF (0.4.0) | **16 pruebas aprobadas**, incluidos contraste, estados vacíos, cambios pendientes, cancelación, tamaños compactos y 600.000 registros |
| Interfaz con 600.000 registros sintéticos (0.4.0) | Búsqueda, edición, aplicación de regla y exportación completa; pausa máxima medida del dispatcher: 65,0 ms |
| Regeneración de XML existente en 0.4.0 | **600.000 retratos + 1 mapeo ajeno**, seis tandas; dos pasadas de **1,05 s** y **0,93 s**, con respaldos exactos y metadatos conservados |
| Carga real en 0.3.0, solo lectura | **583.338 imágenes en 4,42 s**, 583.338 IDs recuperados; pausa máxima del dispatcher: 80 ms; SHA-256 del config idéntico |
| Pack real de PNG | **35.170 imágenes leídas y decodificadas** |
| XML del pack real | **35.170 asociaciones y destinos únicos** |
| Prueba observada en FM26 26.3.2 | Retrato e ID de Haaland contrastados con el archivo local |
| Revisión manual adicional del usuario | Caras de los jugadores y técnicos identificados se muestran correctamente |
| Otra PC con la colección completa | **Pendiente** |
| Escudos, camisetas y variantes antiguas dentro de FM26 | **Pendientes de validación** |
| JPG/JPEG y WebP dentro de FM26 | **Pendientes de validación** |

La carga real de 0.3.0 se comprobó con la ventana WPF fuera de pantalla, a prioridad baja y fuera del entorno restringido: **4,42 s** para 583.338 imágenes. Incluye renderizado y la comprobación final del hash del config. No se generó ni modificó el config ni las imágenes; FM26 permaneció abierto sin intervención. Es una medición de esta PC y puede variar con la caché y la actividad del disco. Ver [el informe de carga real](docs/real-load-performance.json).

Las mediciones de regeneración de 0.3.0 corresponden a datos sintéticos en esta PC. El ensayo de tandas simula las entradas de directorio y utiliza un XML existente de unos 48 MB; no mide la enumeración de 600.000 archivos físicos. Las asignaciones acumuladas durante cada regeneración fueron de unos 173 MiB; no representan el pico de RAM de toda la aplicación. Ver [el informe de tandas](docs/batch-performance-results.json).

La revisión manual cubre una muestra identificada, no todas las personas del pack. La detección de una extensión WebP tampoco certifica su decodificación o compatibilidad con FM26. Las pruebas de limpieza de caché se hicieron con archivos temporales; no se borró la caché real como parte de la validación.

La evidencia de **0.4.0** está en [el informe de integración](docs/IMPECCABLE.md), [las 33 pruebas del motor](docs/validation-0.4.0/test-results.json), [las 16 pruebas WPF](docs/validation-0.4.0/ui-test-results.json) y [el manifiesto del portable](docs/validation-0.4.0/build-manifest.json). Los informes anteriores permanecen como historial en [VALIDACION.md](docs/VALIDACION.md).

Los renders de 125 %, 150 % y 200 % comprueban distribución y rasterizado con diferentes tamaños en DIP; **no sustituyen ensayos con esos escalados configurados en Windows**. En 0.4.0 se comprobó además la ventana nativa y el flujo F2 → editar → Ctrl+S con una copia de los ejemplos. No se repitió la prueba dentro de FM26 ni se accedió al pack personal para esta integración.

## Desarrollo

La tabla conserva un modelo editable del pack y un índice global; su memoria crece con el número de imágenes. Las tandas limitan los buffers de procesamiento y el guardado evita construir el XML completo en memoria.

```powershell
# Compilar el portable y ejecutar las pruebas
.\build.ps1 -RunTests -RunPerformanceTests -OutputDirectory build/portable-0.4.0

# Ejecutar en desarrollo
dotnet run --project src/FmGraphicsStudio.csproj

# Pruebas por separado
dotnet run --project src/FmGraphicsStudio.csproj -- --self-test build/test-output
dotnet run --project src/FmGraphicsStudio.csproj -- --ui-self-test build/ui-test-output

# XML sintético existente de 600.000 registros; no accede al pack real
dotnet run --project src/FmGraphicsStudio.csproj -- --performance-test build/performance-output

# Comprobar carga y respuesta de la ventana sin modificar el pack
& '.\build\portable-0.4.0\FM Graphics Studio.exe' --ui-load-test 'C:\ruta\faces' 'C:\ruta\informe-carga'

# Auditoría de lectura: el informe debe estar fuera del pack
& '.\build\portable-0.4.0\FM Graphics Studio.exe' --audit-folder 'C:\ruta\faces' 'C:\ruta\informe'
```

Las pruebas con uniones NTFS necesitan un entorno que permita crearlas. Un fallo al crearlas se informa como fallo de prueba.

El proyecto incluye `FmGraphicsStudio.slnx` y tareas de VS Code para compilar, publicar y ejecutar pruebas. `build/`, `bin/`, `obj/`, respaldos, binarios y packs personales están excluidos de Git.

| Ubicación | Contenido |
| --- | --- |
| `src/Core.cs` | Escaneo, reglas, validación, XML, guardado y utilidades del sistema |
| `src/MainWindow.xaml` / `MainWindow.xaml.cs` | Interfaz y sus acciones |
| `src/SelfTests.cs` / `UiSelfTests.cs` | Pruebas del motor y controles |
| `src/StreamingConfig.cs` | Importación y guardado secuencial, respaldo y verificación del config |
| `src/ValidationIndex.cs` | Validación global por tandas, duplicados y cambios pendientes incrementales |
| `src/UiPresentation.cs` | Estados de interfaz, atajos y distribución adaptable |
| `src/Themes/StudioTheme.xaml` | Pinceles, tipografía y estilos compartidos de WPF |
| `src/AsyncImages.cs` | Miniaturas asíncronas y caché LRU |
| `src/PerformanceTests.cs` | Regeneración de XML grande con datos sintéticos |
| `src/PackAudit.cs` | Auditoría de lectura de imágenes |
| `examples/` | Pack sintético de seis imágenes |
| `docs/` | Validación, capturas y análisis del programa original |

## Diseño con Impeccable

La skill oficial está incluida en `.agents/skills/impeccable/`, fijada a la revisión `687bc381bc9091bf252c0a05303640561014a425`. No hace falta instalarla globalmente para trabajar con este repositorio. El contexto está en [PRODUCT.md](PRODUCT.md), las reglas visuales en [DESIGN.md](DESIGN.md) y las instrucciones para agentes en [AGENTS.md](AGENTS.md).

Para cargar el contexto desde PowerShell:

```powershell
.\design.ps1
# O indicar otro archivo de interfaz:
.\design.ps1 -Target src/UiPresentation.cs
```

El launcher descarga el motor de su versión y verifica su checksum la primera vez. `design.ps1` guarda la caché en `build/impeccable-cache/` y desactiva telemetría en esa invocación. La configuración compartida también establece `telemetry: false`.

En el agente podés pedir revisiones acotadas, por ejemplo:

```text
$impeccable critique src/MainWindow.xaml
$impeccable polish los estados vacíos de la ventana principal
```

**Adaptación WPF:** el detector HTML/CSS, los hooks de revisión web y el modo `live` en navegador no validan esta ventana. La integración usa la guía de diseño, revisión de XAML, pruebas nativas y capturas; no se instaló un hook web. Ningún archivo de Impeccable ni su motor se incorpora al portable. Ver [alcance, procedencia y validación](docs/IMPECCABLE.md).

## Documentación y componentes

- [Cómo funciona el FM Graphics Configurator original](docs/Como-funciona-el-original.md).
- [Historial de validación y correcciones](docs/VALIDACION.md).
- [Manifiesto del portable 0.4.0 comprobado](docs/validation-0.4.0/build-manifest.json).
- [Integración de Impeccable y evidencia 0.4.0](docs/IMPECCABLE.md).

Los avisos legales redistribuidos de .NET, WPF e Impeccable se encuentran en `docs/Legal/`. La skill de Impeccable se conserva sin modificaciones, con su licencia Apache 2.0 y los avisos originales.

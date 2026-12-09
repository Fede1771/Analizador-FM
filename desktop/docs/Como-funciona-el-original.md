# Cómo funciona FM Graphics Configurator v1.2

## Qué se examinó

Objetivo indicado por el usuario: `C:\Users\feder\Documents\FM Graphics Configurator v1.2\FM Graphics Configurator.exe`.

- Tamaño: 81.920 bytes.
- SHA-256: `094bd66bb59bbdd9a62eaa76a5d24dd2b3cce2ccb80af5a4a580554055b08282`.
- Ejecutable PE nativo x86 de 32 bits.
- Importa `MFC71.DLL` y `MSVCR71.dll`, además de las API de Windows para ventanas, carpetas y arrastrar archivos.
- Sus recursos muestran el nombre FM Graphics Configurator v1.2 y un copyright de 2006 atribuido a HMan. Son metadatos del propio archivo.
- El README de la carpeta pertenece a un sitio de distribución de DLL; no explica el funcionamiento de la aplicación.

REA se usó para inspeccionar directorio, imports, recursos, cadenas y referencias a `config.xml`. La interfaz se examinó con Computer Use y se ejecutó una prueba sobre imágenes sintéticas en una carpeta de trabajo separada.

## El mecanismo

La aplicación no necesita modificar el ejecutable de Football Manager ni transformar las imágenes para hacer su tarea principal. Genera una tabla XML que relaciona el nombre base del archivo con el recurso que el juego debe mostrar.

Por ejemplo, para un retrato llamado `1001.png`, la salida observada fue:

```xml
<record from="1001" to="graphics/pictures/person/1001/portrait"/>
```

Esa tabla está dentro de `<list id="maps">`, bajo una raíz `<record>`. El programa escribe también las opciones booleanas `preload=false` y `amap=false`. Las imágenes permanecen en su carpeta; la tabla indica cómo las debe buscar el sistema de recursos del juego.

Las cadenas compiladas contienen las familias `person`, `club`, `comp`, `nation`, `team` y `stadium`, junto con sufijos como `portrait`, `icon`, `logo`, `logo/huge`, `logo/background/left`, `logo/background/right`, `kits/home`, `kits/away`, `kits/third` y `background`. La interfaz permite elegir las familias correspondientes.

## Un problema reproducido

Se crearon tres imágenes válidas y se procesaron como retratos normales:

| Archivo | Resultado del original |
| --- | --- |
| `1001.png` | Mapeo a `graphics/pictures/person/1001/portrait` |
| `name_1002.png` | Mapeo a `graphics/pictures/person/0/portrait` |
| `1003.jpg` | No incluido en ese XML |

El programa informó «2 files successfully added to config.xml». La salida completa se conserva en `original-retratos.xml`.

Esto demuestra que ese flujo acepta un nombre no numérico y produce ID cero sin advertencia, y que no incluyó el JPG en esa selección. No demuestra que todos sus modos excluyan JPG ni que toda su lógica de nombres se comporte igual.

## Por qué conviene una reconstrucción

La carpeta suministrada no incluye el proyecto fuente. Cambiar colores o recursos del EXE conservaría sus controles y lógica antiguos. Por eso se escribió una aplicación independiente que usa el mismo esquema de mapeos y permite revisar las decisiones antes de generar el archivo.

La nueva versión separa las reglas de mapeo (`Core.cs`) de la presentación (`MainWindow.xaml`) y de las acciones de interfaz (`MainWindow.xaml.cs`). Se puede cambiar la apariencia o añadir tipos de recurso sin modificar un bloque único del generador.

## Evidencia y límites

- Inventario: `ev_853cb8017689c63c325221343f818774d422dc891a3f7fa69657885f2ec5aef8`.
- Imports: `ev_41095d6b9d8d969d58dbb8e4874926ed90abc4f2e65494adf206db0af588b377`.
- Recursos: `ev_42bb875395046edf30973374880462bdd592247ebcd3aa9a11b51fa81e84a53d`.
- Cadenas: `ev_4a273cf40a0795d70cb7ca1d2ad2101e7026c64e63e6d4a0cc4ad8bc9d80b648`.
- Referencias de `config.xml`: `ev_0c536ea0fac8c92281fdb460c0efae50b2b00ba31df6dbc2c1c256ef321d098b`.
- Función del generador localizada por referencias: `FUN_00401850`, dirección `0x401850`.

Ghidra identificó un cuerpo de aproximadamente 30 KB para esa función. Su proceso descompilador falló al pedir pseudocódigo; REA conservó el análisis de 6.251 instrucciones, bloques, referencias y cadenas. No se afirma haber recuperado el código fuente original ni una equivalencia completa de todas sus ramas.

`rea-evidence.json` conserva los siete registros de evidencia exportados. La sesión de Ghidra se cerró después del análisis.

Las pruebas de la nueva aplicación se conservaron en `test-results.json`. La interfaz generó seis mapeos de escudos y desactivó la exportación cuando se repitió un ID. La compatibilidad dentro del juego sigue pendiente de una prueba con la versión de Football Manager del usuario.

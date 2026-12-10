# FM Hub 1.4.0: Analizador FM y Config FM

La ventana principal es WPF/.NET 10 y vive en `desktop/src/`. Conserva el editor
nativo de Config FM y añade navegación superior entre dos superficies persistentes.
Config FM no necesita abrir una partida ni iniciar el servicio del Analizador.

## Componentes

| Componente | Responsabilidad |
| --- | --- |
| `desktop/src/SuiteHost.cs` | Navegación, WebView2, mensajes de inicio/recuperación y cierre coordinado |
| `desktop/src/AnalyzerService.cs` | Inicio bajo demanda del motor Python, handshake con token por sesión y cierre del proceso propio |
| `desktop/src/MainWindow.xaml`, `Core.cs`, `StreamingConfig.cs`, `ValidationIndex.cs` | Interfaz y motor originales de Config FM |
| `app_desktop.py`, `fm_app/host_lifecycle.py` | Modo headless con puerto efímero, anuncio de disponibilidad y seguimiento del proceso padre |
| `fm_app/`, `web/` | Motor y presentación del Analizador, conservados |
| `tools/build_installer.py` | Publicación .NET autocontenida, Python empaquetado, requisito WebView2 y MSI único |
| `tools/verify_suite.ps1`, `desktop/src/SuiteSelfTests.cs` | Pruebas reales de cambio de módulo, persistencia, XML, recuperación y cierre |

Las dos superficies permanecen en la misma ventana. Ocultarlas no recrea el editor
ni navega otra vez el WebView. Los atajos de Config FM solo se procesan mientras
su sección está activa; Ctrl+1 y Ctrl+2 cambian de módulo. Los enlaces externos
HTTP/HTTPS salen al navegador habitual y no reemplazan la interfaz local.

Un fallo del Analizador deja Config FM disponible. Reintentar recrea el visor y,
si hace falta, inicia otro motor. El cierre pide confirmación si Config FM tiene
ediciones pendientes, solicita el apagado del motor y acota su espera. Si el
contenedor termina inesperadamente, el motor detecta la salida del padre y se cierra.

## Datos y compatibilidad

- Las instalaciones conservan los datos existentes en `%LOCALAPPDATA%/Touchline/data`.
- Desde el código fuente se utiliza `data/` del Analizador. `TOUCHLINE_DATA_DIR`
  permite aislar pruebas sin acceder a partidas personales.
- El perfil del visor integrado se guarda en `suite-webview/`, separado del perfil
  del Analizador independiente. Las preferencias del servicio y partidas se conservan.
- El servicio usa `127.0.0.1` y un puerto asignado por Windows. El handshake se valida
  por token, ya que el lanzador de un entorno Python de Windows puede delegar a otro PID.
- La integración conserva las referencias FM27 del Analizador y las reglas/limitaciones
  FM26 del configurador. No acredita nuevas versiones, formatos ni compatibilidades del juego.
- La copia original de Config FM queda fuera de este repositorio y no se modifica.
- `desktop/docs/` conserva la evidencia histórica y licencias de Config FM; sus
  capturas y resultados anteriores no se presentan como validación nueva de la suite.

## Compilar y verificar

```powershell
.\.venv\Scripts\python.exe -m pip install -r scripts/requirements-lock-windows.txt
npm ci --ignore-scripts
.\.venv\Scripts\python.exe -B -m unittest discover -s tests -p "test_*.py"
npm run test:frontend
npx playwright install chromium
npm run test:ui
.\.venv\Scripts\python.exe -B tools/build_installer.py --version 1.6.0
.\.venv\Scripts\python.exe -B tools/smoke_packaged.py dist/FMHub/analyzer/TouchlineBackend.exe
.\tools\verify_suite.ps1
.\desktop\build.ps1 -RunTests -RunPerformanceTests -OutputDirectory build/portable-1.6.0
```

El constructor utiliza WiX y su extensión UI instalados, conserva el UpgradeCode
del MSI del Analizador y publica `dist/FMHub-Setup.msi`. Los accesos directos
apuntan solo al contenedor `FMHub.exe`; el motor interno queda en `analyzer/`.
Python y .NET se distribuyen dentro del paquete. El bootstrapper WebView2 se descarga
de Microsoft y se verifica con Authenticode antes de incorporarlo. El MSI lo ejecuta
solo si no detecta una versión instalada en HKCU o HKLM. Ese paso necesita Internet.

La distribución de WebView2 sigue la [documentación de Microsoft](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution).
El resto del procesamiento de partidas y gráficos sigue siendo local.

# Guía de Desarrollo y Pruebas · Touchline

Documento interno para desarrolladores y mantenimiento de Touchline.

## Requisitos de Desarrollo
- Python 3.12 o 3.14
- Node.js 18+ (para pruebas de frontend e integración de navegador)
- WiX Toolset 4.0.6 (`dotnet tool install --global wix --version 4.0.6`) y extensión `WixToolset.UI.wixext/4.0.6`

## Ejecución de Pruebas

```powershell
# Pruebas Python (127 tests)
.\.venv\Scripts\python.exe -m unittest discover -s tests

# Pruebas de Frontend (15 tests)
node tests/frontend.test.mjs

# Pruebas de integración en navegador (35 recorridos)
node tests/browser.test.mjs

# Diagnóstico de entorno
.\.venv\Scripts\python.exe scripts/diagnostico.py
```

## Construcción del Instalador Standalone (.msi)

Para compilar el ejecutable y generar el instalador MSI para usuarios finales:

```powershell
# Usando el script batch
.\scripts\Construir_Instalador_MSI.bat

# O directamente vía Python
.\.venv\Scripts\python.exe tools/build_installer.py
```

El instalador resultante se genera en `dist/Touchline-Analizador-FM27.msi`.

## Ejecución en Modo Desarrollo

```powershell
# Ventana nativa de escritorio
.\.venv\Scripts\python.exe app_desktop.py

# Modo solo navegador
.\.venv\Scripts\python.exe app_desktop.py --browser-only --port 8765
```

## Verificación sin ventana

Para comprobar el ejecutable compilado con datos sintéticos y almacenamiento temporal:

```powershell
.\.venv\Scripts\python.exe -B tools/smoke_packaged.py dist/Touchline/Touchline.exe
```

El modo `app_desktop.py --headless --no-sync --port PUERTO` ejecuta el servicio sin abrir WebView ni navegador. No cambia el modo de inicio habitual.

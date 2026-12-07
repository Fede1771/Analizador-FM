# Herramientas auxiliares

Herramientas vigentes, ejecutadas desde la carpeta principal:

- `check_translations.py`: contrasta etiquetas con el relevamiento.
- `compare_controls.py` e `inspect_colectivas.py`: inspeccionan instrucciones colectivas.
- `take_final_screenshots.mjs`: genera las capturas de referencia en `docs/capturas-finales/` usando un servidor y datos de prueba aislados.
- `build_installer.py --version 1.3.1`: compila el ejecutable con PyInstaller, incluido OR-Tools, y genera el MSI. Requiere WiX y `WixToolset.UI.wixext`; se puede configurar el ejecutable con `WIX_EXE`. Se verifica con WiX 4.0.6.
- `backup_user_data.py --include-project --output RUTA_NUEVA`: respalda datos instalados y del proyecto, verificando cada archivo mediante SHA-256 y generando un manifiesto. No modifica los originales.
- `vendor_frontend.mjs`: reproduce los recursos locales de Tabulator y ECharts con licencias y manifiesto de hashes; ejecutar con `npm run vendor` después de `npm ci`.
- `smoke_packaged.py dist/Touchline/Touchline.exe`: comprueba restauración, análisis, simulación, recursos del menú y cierre del ejecutable compilado, usando una carrera sintética y un directorio de datos temporal aislado.
- `publish_release.py --tag 1.1.1 --commit COMMIT --notes docs/releases/1.1.1.md --asset dist/Touchline-Analizador-FM27.msi`: publica el MSI y su checksum después de comprobar que el commit está limpio y subido a main; mantiene las credenciales en memoria y no sobrescribe releases publicados.
- `verify_msi.ps1`: inspecciona las propiedades, los accesos directos y los archivos del instalador generado.

`historicos/` conserva los 23 scripts de migración, parches y reorganizaciones utilizados durante el desarrollo. No se ejecutan al iniciar o instalar Touchline. Son registros de cambios puntuales sobre versiones anteriores, no un procedimiento para actualizar la versión actual; las correcciones vigentes están en el código y en `tests/`.

Los scripts históricos que calculaban la raíz desde su ubicación fueron ajustados a la nueva carpeta. Las herramientas, el instalador y la aplicación mantienen sus puntos de entrada habituales.

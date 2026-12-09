---
target: src/MainWindow.xaml
mode: Operate
---

# Ventana principal WPF

Refinar la herramienta existente conservando su identidad. Orden del trabajo:
elegir carpeta, revisar IDs y problemas, aplicar reglas si corresponde, generar.

La regla seleccionada no es una edición de las filas. Las ediciones y opciones
pendientes deben distinguirse del resultado guardado. Búsqueda sin resultados
y carpeta vacía requieren mensajes y recuperación diferentes.

La tabla tiene prioridad espacial. A menos de 1080 × 720 DIP la vista previa
usa el desplegable inferior; no materializar todas las filas ni todas las imágenes.

Aplicar las reglas de `DESIGN.md` y validar en Windows. Esta superficie no admite
el detector HTML/CSS, `live` ni un servidor de desarrollo web.

# FM Hub

Aplicación portable para Windows: C#, WPF/XAML y .NET 10. Leé `PRODUCT.md`
y `DESIGN.md` antes de modificar la experiencia de usuario.

## Trabajo de interfaz

- Usá la skill local `.agents/skills/impeccable/SKILL.md` para revisiones y
  mejoras de interfaz. Conservá la identidad oscura y el acento verde existentes.
- El contexto y las decisiones para WPF de este repositorio tienen prioridad
  sobre ejemplos de HTML/CSS, iOS o Android de la herramienta.
- Cargá contexto una vez por sesión con `./design.ps1`. Si el motor no está
  disponible, leé los documentos locales y continuá con la tarea autorizada.
- WPF no es un destino del detector web: no uses `detect`, `live`, overlays
  de navegador ni un resultado sin hallazgos como prueba de calidad XAML.
  No instales hooks web en este proyecto. Verificá la ventana nativa.
- Los recursos compartidos viven en `src/Themes/StudioTheme.xaml`.
  Usá pinceles y tamaños semánticos también desde C#; evitá duplicar colores.
- Los cambios de UI deben conservar la virtualización, las páginas de 250
  filas, las miniaturas asíncronas y el procesamiento por tandas.
- Regla elegida, cambios en memoria y XML guardado son estados diferentes.
  Buscar y filtrar nunca cambian el alcance de la exportación.
- Verificá foco de teclado, textos largos, estados vacíos y diseño compacto.
  No agregues animación decorativa. La suite usa WebView2 para alojar el Analizador;
  el motor y los controles de Config FM siguen siendo WPF nativo.

## Verificación

Después de cambios de comportamiento, ejecutá:

```powershell
./build.ps1 -RunTests -RunPerformanceTests -OutputDirectory build/portable-1.6.0
```

Las pruebas generan packs temporales, XML y capturas en `build/test-output/`.
Inspeccioná las capturas de los estados afectados y comprobá la app en Windows
cuando cambie la distribución o la interacción. Los renders de 125/150/200 %
no sustituyen una prueba con el escalado real del sistema.

No accedas ni generes XML en packs personales para probar una modificación.
Usá copias de `examples/` dentro de `build/` y datos sintéticos.

## Impeccable y documentación

La skill se incluye sin modificaciones, con procedencia en
`.impeccable/integration.json` y licencia en `docs/Legal/IMPECCABLE-LICENSE.txt`.
Actualizala como un cambio explícito y revisable; conservá la revisión y los
avisos de licencia. El motor se descarga en `build/impeccable-cache/`, no se
versiona ni se incluye en el portable.

Actualizá README y la evidencia de validación cuando cambie el comportamiento.
Distinguí la versión del código fuente de los releases ya publicados: no crees
enlaces de descarga para una versión que todavía no tenga release.

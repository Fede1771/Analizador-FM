# Componentes externos

Touchline incorpora o utiliza los siguientes proyectos. Las versiones se fijan en `scripts/requirements-lock-windows.txt` y `package-lock.json`.

| Proyecto | Uso | Licencia |
| --- | --- | --- |
| [fmsave](https://github.com/rhiever/fmsave) | Lectura local de FM26 | MIT |
| [OR-Tools](https://github.com/google/or-tools) | Restricciones de rotación y presupuesto | Apache-2.0 |
| [Tabulator](https://github.com/olifolkerd/tabulator) | Tablas, filtros y columnas | MIT |
| [Apache ECharts](https://github.com/apache/echarts) | Gráficos interactivos | Apache-2.0 |
| [Playwright](https://github.com/microsoft/playwright) | Pruebas de navegador en desarrollo | Apache-2.0 |

Las licencias y NOTICE de las bibliotecas web distribuidas están en `web/vendor/`. `manifest.json` registra su versión y SHA-256; `npm run vendor` los reproduce desde las dependencias fijadas. PyInstaller recopila los recursos de las dependencias Python. El optimizador de alineaciones se implementó en Touchline; no se copiaron coeficientes de otros optimizadores ni se presentan como fórmulas oficiales de FM.

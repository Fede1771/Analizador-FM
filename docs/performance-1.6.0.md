# FMHub 1.6.0: planificación y validación

La caché nueva reutiliza planes de partidos e incorporaciones. En un escenario
sintético repetido, la mediana HTTP del plan de tres partidos pasó de **922.64 ms**
con caché vacía a **12.60 ms** al recuperar el mismo resultado.
Es una medición de solicitudes idénticas, no una aceleración del primer cálculo
ni una mejora equivalente en toda la aplicación.

## Método reproducible

Windows x64, Python 3.14.10. Se usa `football_dataset()` con cuatro
recambios para que la rotación de tres partidos, un máximo de dos titularidades
y dos titularidades juveniles tenga solución. Se calientan las importaciones
antes de medir. En cada una de tres rondas:

1. Se limpia la caché asignando de nuevo el snapshot y se hace una solicitud HTTP.
2. Se repite siete veces exactamente la misma solicitud y se verifica igualdad
   de resultados y un único cálculo en esas ocho llamadas.
3. Se vuelve a limpiar y se lanzan seis solicitudes simultáneas. En las tres
   rondas hubo **un cálculo y cinco lectores compartidos**, con resultados iguales.

«Caché vacía» no vacía la caché de disco de Windows. Los tiempos incluyen HTTP
local, serialización, construcción y resolución cuando corresponda. Excluyen la
extracción de una partida real y el arranque completo. La mediana caliente usa
las 21 repeticiones. La PC estaba ejecutando otras aplicaciones; no son tiempos
garantizados para otros equipos o partidas. Los [datos crudos](performance-1.6.0/planning-cache-benchmark.json)
conservan todas las muestras.

```powershell
.\.venv\Scripts\python.exe -B tools/benchmark_planning_cache.py --output build/performance/planning
```

## Límites e invalidación

La caché LRU retiene como máximo 32 resultados y 4 MiB de claves y resultados
JSON serializados. La muestra retuvo un resultado de 17.373 bytes contando
su clave. El presupuesto no incluye todo el overhead de Python ni los modelos
del optimizador en curso y no es un límite de RAM total del proceso.

Los cálculos se comparten por operación, snapshot, carrera y cuerpo completo
de la solicitud. Se normaliza el orden de claves de objetos; los arrays conservan
su orden para no eludir validaciones. Cambiar cualquier campo, incluido el tiempo
de cálculo, genera otra clave. Hay hasta cuatro cálculos distintos simultáneos;
una solicitud idéntica puede compartir uno existente aunque estén ocupados los
cuatro cupos. Si se alcanzan, se pide esperar y reintentar.

Asignar o reemplazar `AppState.dataset` vacía la caché incluso si se conservan
los identificadores. Una generación anterior no puede repoblarla; el transporte
rechaza resultados y errores de snapshots viejos con HTTP 409. El estado y las
importaciones no esperan al optimizador bajo el bloqueo general de la app.
Los errores y los resultados demasiado grandes no se retienen. Cada lector recibe
una copia independiente del resultado, y cerrar el proceso elimina la caché.

## Resultados del optimizador y reintento

Se respeta la distinción de [estados de CP-SAT](https://developers.google.com/optimization/cp/cp_solver#cp-sat-return-values):

| Resultado | Comportamiento |
| --- | --- |
| Óptimo | Muestra el plan y aclara que es óptimo dentro del modelo. |
| Factible | Muestra la solución válida y aclara que no se probó su optimalidad. |
| Sin solución encontrada / UNKNOWN | No afirma que las restricciones sean imposibles; permite reintentar con más tiempo. |
| Imposible demostrado / INFEASIBLE | Pide revisar las restricciones; no ofrece más tiempo como solución. |
| Modelo inválido | Informa un problema del cálculo, sin atribuirlo a las restricciones del usuario. |

El presupuesto inicial sigue siendo seis segundos para partidos y cinco para
incorporaciones. El reintento explícito usa 30 segundos como máximo, con las
opciones actuales del formulario, incluida la táctica, las cotizaciones y los
fijos/descansos. El tiempo extendido no se guarda como preferencia automática.
Los parámetros API se validan como enteros de 1 a 30; no se acepta un presupuesto
ilimitado. Un fallo tras 30 segundos no ofrece extenderlo otra vez.

Al fallar un cálculo, el mensaje recibe foco y se lleva a la zona visible si
el usuario sigue en el formulario correspondiente. Así se puede encontrar el
reintento aunque se haya pulsado Calcular al final de una pantalla larga.

Las pruebas fuerzan cada estado de forma determinista; los casos de interfaz
inyectan un timeout HTTP y luego permiten un cálculo real con el presupuesto
extendido. Se comprueban los parámetros enviados y la conservación del formulario.
No se fabrican datos de una partida real ni se cambia el modelo deportivo.

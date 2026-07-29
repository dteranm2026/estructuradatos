# BankQueueSimulator — Paquete de Presentación

Este paquete contiene los 4 elementos a presentar:

```
codigo_web/       Aplicación web (Blazor Server) — código fuente completo
codigo_pruebas/   Proyecto de pruebas (xUnit) — referencia directa a codigo_web
informe/          Informe académico (Word + PDF), con referencias APA
slides/           Diapositivas de sustentación (PPTX)
BankQueueSolucion.sln   Abre codigo_web + codigo_pruebas juntos en Visual Studio
```

## 1. `codigo_web/` — Aplicación web

Requiere .NET SDK 8.0+. Para ejecutar:

```bash
cd codigo_web
dotnet restore
dotnet run
```

Abrir la URL que indique la consola (ej. `https://localhost:7031`). Incluye:

- **Dashboard** (`/`): colas en vivo, cajas con detalle del cliente atendido,
  gráficos SVG de evolución del TME, panel de alertas, controles de
  pausa/paso a paso/ráfaga/fallo de caja/asignación dinámica.
- **Reportería** (`/reportes`): tarjetas resumen, detalle por categoría y
  por caja, exportación de reporte a CSV desde el navegador.
- Datasets de prueba incluidos en `codigo_web/Data/` (60 a 2000 clientes,
  más los 2 escenarios mínimos: saturación de Preferentes y sin Preferentes).

## 2. `codigo_pruebas/` — Proyecto de pruebas

`BankQueue.Tests` (xUnit), 58 casos que referencian directamente las
clases de `codigo_web/` (Models, DataStructures, Services) — no duplica
ninguna lógica. Para ejecutar:

```bash
cd codigo_pruebas
dotnet restore
dotnet test --logger "console;verbosity=detailed"
```

O desde la raíz, corriendo web + pruebas juntos:

```bash
dotnet test BankQueueSolucion.sln
```

## 3. `informe/` — Informe académico

`BankQueueSimulator_Informe.docx` (y su versión `.pdf`), 21 páginas:
introducción, problema/objetivo/alcance, diseño de EDD, diseño de
algoritmos (con demostración formal de la regla de equidad), análisis de
complejidad en tiempo y memoria, pruebas y validación, resultados
experimentales, discusión, conclusiones y referencias en formato APA.

## 4. `slides/` — Material de sustentación

`BankQueueSimulator_Sustentacion.pptx`, 9 diapositivas: portada,
problema/objetivo, arquitectura de la app web, estructura de datos,
algoritmo de equidad, Dashboard + Reportería, pruebas automatizadas,
evidencia experimental y conclusiones.

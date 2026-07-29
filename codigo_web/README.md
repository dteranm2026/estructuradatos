# Simulador de Colas de Banco — Versión Blazor (v2)

Segunda versión del simulador, con interfaz web real (Blazor Server) en
lugar de consola. Reutiliza el 100% de la lógica de negocio de la versión
de consola: `Nodo`, `ColaSimplementeEnlazada`, `Cliente`, `Categoria`,
`Caja`, `CsvLoader`, `EquidadDispatcher`, `SimulationEngine` y
`AnalisisSensibilidad` — solo cambia la capa de presentación.

## Novedades frente a la versión de consola

- **Gráficos reales**: la evolución del TME se dibuja con SVG (`<polyline>`)
  en vez de caracteres de bloque; no depende de que la terminal soporte
  ciertos glifos.
- **Barras de progreso animadas con CSS** en cada caja y en la utilización.
- **Controles con botones/checkboxes/slider** en vez de teclas — más
  intuitivo, especialmente para mostrar en una demo o exposición.
- **Selector de CSV** (los 4 escenarios ya incluidos) + **subida de tu
  propio archivo CSV** desde el navegador.
- **Panel de alertas** con el mismo criterio que la versión de consola.
- Checkbox de **"Asignación dinámica de cajas"** en vivo (arranca con 2 de
  5 cajas activas y las va prendiendo/apagando según demanda).
- **Detalle del cliente en cada caja**: ya no solo se ve el DNI — cada
  caja muestra una tarjeta con el ícono de categoría, el DNI, la edad y la
  categoría del cliente que está siendo atendido en ese momento, además
  de la barra de progreso de su atención.
- **Pestaña de Reportería** (`/reportes`): tarjetas resumen (cargados,
  atendidos, tiempo transcurrido, cajas activas, ratio de equidad), tabla
  detallada por categoría con % del total atendido, tabla de utilización
  por caja con tiempo activo acumulado, evolución del TME, y un botón
  **"Exportar reporte (CSV)"** que descarga un snapshot completo de las
  métricas directamente desde el navegador.
- El Dashboard y Reportería comparten la **misma simulación en vivo**
  (vía el servicio `SimulacionEstado`, con alcance por sesión/circuito de
  Blazor): puedes navegar entre pestañas sin que la simulación se
  reinicie ni se duplique.

## Requisitos

- .NET SDK 8.0 o superior.
- Un navegador (se abre solo, sirviendo en `https://localhost:XXXX`).

## Ejecutar

```bash
dotnet restore
dotnet run
```

Abre la URL que indique la consola (algo como `https://localhost:7031`).

## Abrir en Visual Studio

Doble clic en `BankQueueSimuladorBlazor.sln`.

## Estructura del proyecto

```
Models/            Cliente, Categoria, Caja                (idéntico a la versión de consola)
DataStructures/     Nodo<T>, ColaSimplementeEnlazada<T>      (idéntico, sin colecciones nativas)
Services/           CsvLoader, EquidadDispatcher, SimulationEngine, AnalisisSensibilidad
Pages/Index.razor   Dashboard principal (toda la UI en vivo)
Components/         ColaPanel.razor, Sparkline.razor (componentes reutilizables)
Shared/MainLayout.razor
wwwroot/css/app.css Estilos del dashboard (tema oscuro)
Data/               Los mismos 4 CSV de prueba de la versión de consola
```

## Pruebas mínimas (igual que en la versión de consola)

1. Selecciona `clientes_saturacion_preferente.csv` en el desplegable →
   observa el mensaje "Racha alta prioridad" y cómo se fuerza el
   despacho a General.
2. Selecciona `clientes_sin_preferente.csv` → columna Preferente vacía,
   operación normal sin alertas.
3. Con cualquier CSV corriendo, haz clic en "Fuera de servicio" sobre una
   caja que esté atendiendo → el cliente vuelve a su cola, las demás cajas
   siguen atendiendo con normalidad.

## Notas de diseño

- El motor (`SimulationEngine`) avanza en un `System.Timers.Timer` cada
  400ms (si no está pausado), y todas las mutaciones de estado + el
  `StateHasChanged()` corren dentro de `InvokeAsync(...)` para evitar
  condiciones de carrera con los clics del usuario (patrón estándar en
  Blazor Server para actualizaciones en segundo plano).
- Los emojis usados como iconos son caracteres Unicode directos (no
  dependen de ninguna librería), por lo que se ven igual en cualquier
  navegador moderno.

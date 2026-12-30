# Bitácora de uso de IA

## 1. Herramientas utilizadas

| Herramienta | Propósito de uso |
| :--- | :--- |
| **Antigravity (asistente de IA en el IDE)** | Análisis preliminar de requerimientos, comparativa de arquitecturas, generación de scaffolding `.NET 10`, implementación incremental por fases bajo control HITL (*Human-in-the-Loop*), generación de pruebas unitarias e integración y redacción inicial de documentación. |
| **CLI de .NET 10 (`dotnet build`, `dotnet test`, `dotnet run`), Windows PowerShell y `curl.exe`** | Compilación, ejecución de la suite completa (235 pruebas), verificación de migraciones SQLite y pruebas manuales en vivo contra los endpoints HTTP. |

---

## 2. Prompts representativos (copiados literalmente)

1. **Evaluación y cuestionamiento arquitectónico:**
   > "analiza las opciones de arquitectura para este escenario"
   > "y porque no la vertical slice?"
   > "has una tabla comparativa de las arquitecturas propuestas"
   - **Impacto:** descartó la sobre-ingeniería de 4 capas y fundamentó **Vertical Slice + Dominio Puro (2 proyectos)** para los 3 endpoints.

2. **Planificación y control humano por fase (HITL):**
   > "/plan dame el plan con la opcion de Vertical Slice"
   > "Ajusta el tema de HITL (Human in the loop por cada fase a implementar )"
   - **Impacto:** impuso revisión humana obligatoria antes de cada commit y un historial Git real e incremental.

3. **Cobertura bancaria y clásica en pruebas unitarias:**
   > "En los casos de borde, añade los mas comunes en el ambiente bancario"
   > "Añade los casos de borde tipicos o clasicos"
   - **Impacto:** amplió las pruebas unitarias de 130 a **207 casos** (precisión `decimal` sin deriva, formatos ERP/Excel, cruces de calendario/bisiestos, nulos defensivos y límites de `decimal`).

4. **Auditoría de exactitud financiera en SQLite:**
   > "el tema del decimal  de los montos, explicame con respecto a lo que se pide y se esta implementando"
   - **Impacto:** validó el uso de `TEXT` + `ValueConverter` en `db/schema.sql` y `AppDbContext` para evitar `REAL` IEEE-754 y `SUM()` en SQLite.

5. **Ejecución en Windows PowerShell, configuración y auditoría de seguridad bancaria:**
   > "en el readme agrega para ejecutar en windows"
   > "porque en el comando  dotnet run --project src/ValidadorLotes.Api -- --Validacion:FechaProceso=2027-01-05, hay que poner validar?"
   > "analicemos el tema de seguridad, al ser un servicio de validacion de pagos bancarios+"
   - **Impacto:** adaptó el `README.md` a PowerShell (`curl.exe` y separador `--`), aseguró entendimiento completo de `Validacion:FechaProceso` e impulsó el endurecimiento de seguridad bancaria antes del cierre (`MaximoOrdenesPorLote`, regex en `idLote` y cabeceras anti-cacheo de PII).

---

## 3. Casos en los que la IA dio algo incorrecto o mejorable

### Caso 1: Recomendación inicial de arquitectura sobre-dimensionada
- **Propuesta inicial de la IA:** La IA recomendó inicialmente Clean Architecture de 4 proyectos (`Domain`, `Application`, `Infrastructure`, `Api`) con puertos y adaptadores separados.
- **Cómo lo detecté:** Revisando el alcance real (solo 3 endpoints y una sesión en vivo de 15 min para recorrer y modificar reglas), cuestioné por qué no usar Vertical Slice (`"y porque no la vertical slice?"`).
- **Cómo lo corregí:** Se ajustó el diseño a **Vertical Slice + Dominio Puro (2 proyectos)**: se mantuvo la barrera física del compilador sobre `ValidadorLotes.Domain`, pero se eliminó la capa intermedia redundante (`IRepository` redundante sobre EF Core).

### Caso 2: Cobertura inicial incompleta de casos borde en pruebas unitarias (Fase 3)
- **Propuesta inicial de la IA:** Una primera suite de 130 pruebas unitarias que cubría las reglas básicas, pero omitía bordes muy frecuentes en banca real y en análisis de valores límite (BVA).
- **Cómo lo detecté:** Al revisar el *HITL Gate 3*, identifiqué que faltaban casos clásicos del ambiente bancario (ceros a la izquierda en cuentas/ERPs, formatos no estandarizados provenientes de Excel como `$100.00` o `(100.00)`, pérdida de cero inicial en cédulas `01`/`09`, cruces de fin de año y febrero bisiesto, duplicado sobre orden `> 50 000`) y casos defensivos (`OrdenEntrada` con campos `null`, `decimal.MaxValue` / overflow, años seculares `2000` y `2100`).
- **Cómo lo corregí:** Solicité dos rondas explícitas de ampliación dentro de la Fase 3 antes de aprobar el commit, pasando de **130 a 207 pruebas unitarias** (`CasosBordeBancariosTests.cs` y `CasosBordeClasicosTests.cs`).

### Caso 3: Errores de compilación/advertencias al generar código (Fases 3 y 4)
- **Propuesta inicial de la IA:** En Fase 3 omitió incluir `global using Xunit;` en `ValidadorLotes.UnitTests` (generando 304 errores `CS0246` al compilar). En Fase 4 dejó una posible desreferencia nula (`CS8602`) en el callback `BadDataFound` de `LectorCsvOrdenes.cs` (`args.Context.Parser.Row`).
- **Cómo lo detecté:** Al ejecutar `dotnet build ValidadorLotes.slnx` como verificación obligatoria antes de aprobar cada gate.
- **Cómo lo corregí:** Se creó `tests/ValidadorLotes.UnitTests/GlobalUsings.cs` con `global using Xunit;` y se cambió a `args.Context.Parser?.Row ?? 0` en `LectorCsvOrdenes.cs`, dejando la solución en **0 advertencias y 0 errores**.

### Caso 4: Instrucciones iniciales del `README.md` poco prácticas en Windows PowerShell
- **Propuesta inicial de la IA:** Ejemplos de prueba pensados para `bash` (`curl` multilínea con `\`, que falla en PowerShell 5.1 porque `curl` es un alias de `Invoke-WebRequest`) y el comando `dotnet run` sin el separador explícito `--` antes de `--Validacion:FechaProceso=2027-01-05`.
- **Cómo lo detecté:** Al revisar el `README.md` y iniciar la API manualmente en Windows PowerShell.
- **Cómo lo corregí:** Se simplificó el `README.md` para dejar únicamente comandos nativos de **Windows PowerShell** usando `curl.exe` en una sola línea y `dotnet run --project src/ValidadorLotes.Api -- --Validacion:FechaProceso=2027-01-05`.

### Caso 5: Endurecimiento de seguridad bancaria incompleto en la primera versión
- **Propuesta inicial de la IA:** Protecciones básicas (límite de tamaño en bytes, UTF-8 estricto, cero credenciales y `Path.GetFileName`), pero sin límite máximo de filas por lote, sin filtro estricto de caracteres en `idLote` y sin cabeceras HTTP contra el cacheo de PII financiero.
- **Cómo lo detecté:** Al solicitar una revisión específica de seguridad enfocada en banca (`"analicemos el tema de seguridad, al ser un servicio de validacion de pagos bancarios+"`).
- **Cómo lo corregí:** Apliqué la **Opción A**: `Limites:MaximoOrdenesPorLote` (`10 000`) en `LectorCsvOrdenes` (`413 LIMITE_ORDENES_EXCEDIDO`), regex estricto `^[A-Za-z0-9._-]+$` en `idLote` contra *log forging*, cabeceras `Cache-Control: no-store`, `Pragma: no-cache` y `X-Content-Type-Options: nosniff`, y **6 nuevas pruebas de integración** (total: **235 pruebas** aprobadas).


---

## 4. Partes que escribí o trabajé yo sin IA, y por qué

Con total transparencia, **el código fuente C# y las pruebas fueron generados de forma asistida por IA**, sin reescribir manualmente clases completas fuera del asistente.

Mi trabajo directo sin IA se concentró en **dirigir, auditar y validar** el desarrollo en cada fase:
- **Decisión de arquitectura:** cuestionar la propuesta inicial y elegir **Vertical Slice + Dominio Puro (2 proyectos)** por criterios de simplicidad operativa y claridad técnica para la sesión de revisión.
- **Gobierno del proceso (HITL):** definir un *gate* humano obligatorio al cierre de cada fase antes de crear cada commit.
- **Auditoría de decisiones bancarias críticas:** revisar `db/schema.sql` y pedir justificación explícita sobre el almacenamiento `TEXT` vs. `REAL` en SQLite para garantizar exactitud en `decimal`, así como comprender y documentar la configuración de `Validacion:FechaProceso` (`2027-01-05`).
- **Exigencia de calidad en pruebas:** solicitar las ampliaciones de casos borde bancarios y clásicos hasta llegar a 207 pruebas unitarias.
- **Auditoría de seguridad bancaria:** detectar brechas propias de un servicio financiero (archivos CSV sobredimensionados en número de filas (*CSV bombs*), *log forging* en `idLote` y cacheo de PII) y decidir implementar su endurecimiento con pruebas de integración adicionales.
- **Verificación manual real en Windows PowerShell:** iniciar la API y ejecutar `curl.exe` contra `samples/lote_ejemplo.csv`, comprobando `201 Created`, reenvío idempotente `200 OK` (con exactamente el mismo `procesadoEnUtc`), `GET /api/lotes/LOTE-EJEMPLO-2027` y `GET .../ordenes?estado=RECHAZADA`.

---

## 5. Estimación del porcentaje del código final generado por la IA

- **`95–100%`** del código fuente y pruebas fue generado inicialmente por la IA, con **`100%` de dirección, revisión crítica por *HITL Gates*, solicitud de correcciones y verificación en vivo realizadas por mí** antes de aprobar cada commit.

---

## 6. Resumen del proceso por fases (Análisis, Planificación, Implementación y Pruebas)

| Etapa | Fase / Commit | Resumen de lo realizado |
| :--- | :--- | :--- |
| **Análisis** | Previo a Fase 1 | Revisión de requerimientos técnicos y funcionales, identificación de casos no cubiertos y tabla comparativa de arquitecturas (se descartó Clean de 4 capas y asincronía en favor de **Vertical Slice + Dominio Puro**). |
| **Planificación** | Previo a Fase 1 | Plan de 7 fases con protocolo **HITL (*Human-in-the-Loop*)** obligatorio por fase, motor de reglas `IReglaValidacionOrden`, `FechaProceso` configurable (`2027-01-05` / `America/Guayaquil`) y persistencia SQLite con montos en `TEXT` exacto (sin `REAL`). |
| **Implementación** | Fase 1 (`d7c42f4`) | Scaffolding `.NET 10`: `global.json` (`10.0.405`), `ValidadorLotes.slnx`, `.gitignore` (`*.db`) y 4 proyectos (`Domain` sin dependencias externas). |
| **Implementación** | Fase 2 (`6f7fa74`) | Dominio puro: entidades, códigos de error, `ValidadorIdentificacionEcuatoriana` (Mód 10 / 11), `OpcionesValidacion`, 8 reglas independientes y `ValidadorLote` (cero `float`/`double`). |
| **Pruebas** | Fase 3 (`d8b5dd5`) | **207 pruebas unitarias (`xUnit`)**: cobertura por regla + casos borde bancarios (`CasosBordeBancariosTests.cs`) y clásicos BVA/nulos (`CasosBordeClasicosTests.cs`). |
| **Implementación** | Fase 4 (`2d4fce6`) | Infraestructura: `LectorCsvOrdenes` (`CsvHelper`, UTF-8 estricto, BOM), `FechaProcesoProvider`, `AppDbContext` (SQLite, `ValueConverter` `decimal <-> TEXT`), migración EF Core 10 y `db/schema.sql`. |
| **Implementación** | Fase 5 (`cb07ad9`) | Vertical Slices HTTP (`POST /api/lotes`, `GET /api/lotes/{idLote}`, `GET /api/lotes/{idLote}/ordenes`), `ProblemDetails` RFC 9457, idempotencia transaccional y límites de tamaño (`413`). |
| **Pruebas** | Fase 6 (`53734d2`) | **22 pruebas de integración** (`WebApplicationFactory` + SQLite real) validando `samples/lote_ejemplo.csv`, `samples/casos_borde.csv`, idempotencia y errores `400`/`404`/`413`/`415`. |
| **Implementación y Pruebas** | Seguridad (`3aea4bb`) | Endurecimiento bancario: `MaximoOrdenesPorLote` (`10 000`), regex estricto en `idLote`, cabeceras `no-store`/`no-cache`/`nosniff` y **+6 pruebas de integración** (**235/235 aprobadas**). |
| **Documentación y Verificación** | Fase 7 (`35af5dc`) + Manual | `README.md` (2 comandos para Windows PowerShell), `BITACORA_IA.md` y prueba manual en vivo (`dotnet run` + `curl.exe`) comprobando `201 Created`, `200 OK` idempotente, `GET` resumen y filtro `?estado=RECHAZADA`. |

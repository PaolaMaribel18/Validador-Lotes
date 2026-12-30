# Validador de Lotes de Pago (.NET 10)

Servicio Web API en **C# / ASP.NET Core 10 (`net10.0`)** que recibe lotes de órdenes de pago en formato CSV, valida cada orden de forma independiente acumulando **todos** los motivos de rechazo, persiste el resultado en **SQLite** con idempotencia transaccional y expone resúmenes y detalles con precisión exacta en `decimal`.

---

## Arquitectura: Vertical Slice + Dominio Puro (2 proyectos)

```text
Validador-Lotes/
├── global.json                              # Fija SDK .NET 10.0.405
├── ValidadorLotes.slnx
├── db/
│   └── schema.sql                           # DDL SQLite equivalente a la migración EF Core
├── samples/
│   ├── lote_ejemplo.csv                     # Archivo de ejemplo del enunciado (FechaProceso: 2027-01-05)
│   └── casos_borde.csv                      # Casos borde adicionales no cubiertos por el ejemplo
├── src/
│   ├── ValidadorLotes.Domain/               # 100% puro, cero paquetes externos
│   │   ├── Entidades/                       # EstadoOrden, ModelosDominio, CodigosErrorValidacion
│   │   ├── Identificacion/                  # ValidadorIdentificacionEcuatoriana (Módulo 10 / 11)
│   │   └── Validacion/                      # IReglaValidacionOrden, OpcionesValidacion, parsers, 8 reglas y ValidadorLote
│   └── ValidadorLotes.Api/                  # ASP.NET Core 10 Minimal APIs
│       ├── Common/                          # ErrorResponses (RFC 9457), GlobalExceptionHandler, LimitesSettings, DI
│       ├── Features/
│       │   ├── ProcesarLote/                # POST /api/lotes
│       │   ├── ObtenerResumenLote/          # GET /api/lotes/{idLote}
│       │   ├── ObtenerOrdenesLote/          # GET /api/lotes/{idLote}/ordenes?estado=
│       │   └── Shared/                      # DTOs y ResumenLoteMapper
│       └── Infrastructure/
│           ├── Csv/                         # LectorCsvOrdenes (CsvHelper, RFC 4180, UTF-8 estricto)
│           ├── Tiempo/                      # FechaProcesoProvider (configurable + America/Guayaquil)
│           └── Persistence/                 # AppDbContext (SQLite, montos en TEXT) y Migrations/
└── tests/
    ├── ValidadorLotes.UnitTests/            # 207 pruebas unitarias (reglas, bordes bancarios y clásicos)
    └── ValidadorLotes.IntegrationTests/     # 28 pruebas end-to-end (WebApplicationFactory + SQLite real)
```

---

## Cómo ejecutar el proyecto (2 comandos)

**Requisito:** `.NET 10 SDK` (fijado mediante [global.json](global.json)) y **Windows PowerShell**. No se requiere Docker, base de datos externa ni credenciales.

1. **Ejecutar toda la suite de pruebas (235 pruebas: 207 unitarias + 28 de integración):**
   ```powershell
   dotnet test
   ```

   ![Resultado de dotnet test: 235 pruebas correctas, 0 errores](docs/images/dotnet-test-235.png)

2. **Levantar la API** (aplica automáticamente la migración inicial de SQLite y fija la fecha de proceso para el archivo de ejemplo):
   ```powershell
   dotnet run --project src/ValidadorLotes.Api -- --Validacion:FechaProceso=2027-01-05
   ```

   ![Inicio de la API y aplicación automática de migración EF Core](docs/images/dotnet-run-migracion.png)

   ![API escuchando en http://localhost:5000](docs/images/dotnet-run-listening.png)

> **Configuración alternativa de `FechaProceso`:**
> - **Variable de entorno en PowerShell:**
>   ```powershell
>   $env:Validacion__FechaProceso="2027-01-05"
>   dotnet run --project src/ValidadorLotes.Api
>   ```
> - **`src/ValidadorLotes.Api/appsettings.json`:** `"Validacion": { "FechaProceso": "2027-01-05" }`
> - Si se deja en `null` o vacío, se utiliza automáticamente la fecha actual en zona horaria **`America/Guayaquil` (UTC-5)**.
>
> **Esquema SQL y OpenAPI:**
> - Script DDL equivalente a las migraciones: [db/schema.sql](db/schema.sql).
> - Especificación OpenAPI disponible en ejecución en: `GET /openapi/v1.json`.

---

## Endpoints y ejemplos de uso

| Método | Ruta | Respuesta exitosa | Descripción |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/lotes` | `201 Created` (nuevo) / `200 OK` (idempotente) | Recibe `multipart/form-data` con `idLote` y `archivo` (CSV). Procesa y devuelve el resumen. |
| `GET` | `/api/lotes/{idLote}` | `200 OK` | Devuelve el resumen del lote ya procesado. |
| `GET` | `/api/lotes/{idLote}/ordenes?estado=` | `200 OK` | Devuelve el detalle en orden de línea con filtro opcional (`VALIDA`, `RECHAZADA`, `REQUIERE_APROBACION`). |

### Probar con `curl.exe` en PowerShell (contra `samples/lote_ejemplo.csv`)

*(Reemplazar `http://localhost:5000` por la URL que imprima `dotnet run` al iniciar. Se usa `curl.exe` para evitar el alias `curl` de `Invoke-WebRequest` en PowerShell 5.1).*

```powershell
# 1. Procesar lote (201 Created, yaExistia: false)
curl.exe -i -X POST http://localhost:5000/api/lotes -F "idLote=LOTE-EJEMPLO-2027" -F "archivo=@samples/lote_ejemplo.csv"

# 2. Reenviar el mismo lote (200 OK, yaExistia: true, sin reprocesar ni duplicar)
curl.exe -i -X POST http://localhost:5000/api/lotes -F "idLote=LOTE-EJEMPLO-2027" -F "archivo=@samples/lote_ejemplo.csv"

# 3. Consultar resumen del lote
curl.exe http://localhost:5000/api/lotes/LOTE-EJEMPLO-2027

# 4. Consultar solo órdenes rechazadas con sus motivos
curl.exe "http://localhost:5000/api/lotes/LOTE-EJEMPLO-2027/ordenes?estado=RECHAZADA"
```

**1. Procesar lote (`201 Created`, `yaExistia: false`):**

![Respuesta POST /api/lotes: 201 Created, cabeceras de seguridad y resumen del lote](docs/images/post-lotes-201-created.png)

**2. Reenvío idempotente (`200 OK`, `yaExistia: true`, mismo `procesadoEnUtc`):**

![Respuesta POST /api/lotes idempotente: 200 OK y yaExistia true](docs/images/post-lotes-200-idempotente.png)

**3. Consultar resumen del lote (`GET /api/lotes/{idLote}`):**

![Respuesta GET /api/lotes/{idLote}: resumen del lote procesado](docs/images/get-lote-resumen.png)

**4. Consultar solo órdenes rechazadas (`GET /api/lotes/{idLote}/ordenes?estado=RECHAZADA`):**

![Respuesta GET /api/lotes/{idLote}/ordenes?estado=RECHAZADA con acumulación de motivos](docs/images/get-ordenes-rechazadas.png)

### Resultado esperado sobre `samples/lote_ejemplo.csv` (`FechaProceso = 2027-01-05`)

| Métrica | Valor |
| :--- | :--- |
| Total de órdenes | `12` |
| `VALIDA` | `3` (`OP-001`, primera `OP-002`, `OP-008`) |
| `REQUIERE_APROBACION` | `1` (`OP-003` — `75000.00`) |
| `RECHAZADA` | `8` (`OP-004`, segunda `OP-002`, `OP-006`, `OP-007`, `OP-009`, `OP-010`, `OP-011`, `OP-012`) |
| `montoTotalValido` | `1570.95` |
| `montoTotalRequiereAprobacion` | `75000.00` |
| `montoValidoPorBanco` | `BG02`: `2` órdenes (`320.20`), `BP01`: `1` orden (`1250.75`) |

### Prueba adicional con `samples/casos_borde.csv` (`FechaProceso = 2027-01-05`)

Valida frontera exacta `50000.00` (`VALIDA`) vs. `50000.01` (`REQUIERE_APROBACION`), normalización de `bp01` → `BP01`, comas entrecomilladas (RFC 4180), RUC privado/público y rechazo de orden `> 50000.00` con moneda inválida:

```powershell
curl.exe -i -X POST http://localhost:5000/api/lotes -F "idLote=LOTE-BORDE-2027" -F "archivo=@samples/casos_borde.csv"
```

![Respuesta POST /api/lotes sobre samples/casos_borde.csv: frontera 50000.00 vs 50000.01](docs/images/post-lotes-casos-borde.png)

### Formato consistente de errores (RFC 9457 `ProblemDetails`)

Todas las respuestas `400`, `404`, `413`, `415` y `500` devuelven un cuerpo uniforme con `code` y `traceId` (sin exponer *stack traces*):

```json
{
  "type": "https://httpstatuses.com/404",
  "title": "Lote no encontrado",
  "status": 404,
  "detail": "No existe un lote procesado con identificador 'no-existe'.",
  "instance": "/api/lotes/no-existe",
  "code": "LOTE_NO_ENCONTRADO",
  "traceId": "00-..."
}
```

---

## Decisiones de diseño

1. **Vertical Slice + Dominio Puro (2 proyectos) en lugar de Clean Architecture de 4 capas:**
   - Para 3 endpoints, crear una capa `Application` + `IRepository` sobre EF Core (que ya implementa *Repository + Unit of Work*) habría añadido *boilerplate* innecesario.
   - Mantener `ValidadorLotes.Domain` como proyecto separado garantiza en tiempo de compilación que las reglas bancarias no dependan de ASP.NET, EF Core ni `CsvHelper`.
   - Organizar `ValidadorLotes.Api` por *feature* (`Features/ProcesarLote`, `Features/ObtenerResumenLote`, `Features/ObtenerOrdenesLote`) permite recorrer cada caso de uso completo en un solo lugar.

2. **Motor de reglas componible (`IReglaValidacionOrden` + `OpcionesValidacion`):**
   - Cada regla de negocio es una clase pequeña e independiente en `src/ValidadorLotes.Domain/Validacion/Reglas/` y se registra explícitamente en `ValidacionServiceCollectionExtensions`.
   - `ValidadorLote` ejecuta **todas** las reglas sobre cada orden sin cortocircuitar al primer fallo, garantizando la acumulación completa de motivos.
   - Todos los umbrales (`50_000.00m`, `2` decimales, `30` días, `10` dígitos de cuenta, `4` caracteres de banco, `100` de beneficiario, `USD`) viven en `OpcionesValidacion`, sin *magic numbers*.

3. **Exactitud financiera (cero punto flotante, incluso en SQLite):**
   - No existe ningún `float` ni `double` en `src/`.
   - El monto se lee como texto crudo (`MontoRaw`), se valida con regex estricto y se parsea directamente a **`decimal`** (`CultureInfo.InvariantCulture`).
   - **Por qué `TEXT` en SQLite:** SQLite no tiene tipo `DECIMAL` nativo; declarar `DECIMAL`/`NUMERIC` almacena valores decimales como `REAL` (IEEE-754) y `SUM()` en SQL también coacciona a `REAL`. Por eso `AppDbContext` persiste `decimal` como `TEXT` exacto mediante `ValueConverter`, y **todas las sumas y agrupaciones por banco se ejecutan en C# con `decimal`**.

4. **Parser CSV estricto con `CsvHelper` (RFC 4180):**
   - Evita `string.Split(',')` para soportar comas dentro de campos entrecomillados (ej. `"COMERCIAL PEÑA, S.A."`).
   - Fuerza UTF-8 válido (`throwOnInvalidBytes: true`) tolerando BOM, lee por nombre de columna (independiente del orden), rechaza encabezados faltantes/duplicados y valida que cada fila tenga la misma cantidad de columnas que el encabezado.

5. **Idempotencia transaccional y concurrencia:**
   - Antes de parsear o reprocesar, `POST /api/lotes` verifica si `idLote` ya existe en `lotes`. Si existe, devuelve el resumen original (`200 OK`, `yaExistia: true`).
   - La inserción del lote y sus órdenes ocurre en una sola transacción atómica. Ante una colisión concurrente sobre `PK_lotes` (SQLite error 19), revierte la transacción y devuelve el registro ganador (`200 OK`, `yaExistia: true`).

6. **Seguridad implementada y tiempo determinista:**
   - Cero credenciales en código o configuración; `.gitignore` excluye `.env` y bases SQLite locales (`*.db`, `*.db-wal`, `*.db-shm`).
   - Límite de tamaño de archivo configurable (`Limites:TamanoMaximoArchivoBytes`, por defecto `5 MB`) aplicado en **3 capas** (Kestrel `MaxRequestBodySize`, `FormOptions.MultipartBodyLengthLimit` y conteo real de bytes leídos del *stream*) → `413 Payload Too Large` (`ARCHIVO_DEMASIADO_GRANDE`).
   - Límite máximo de filas por lote (`Limites:MaximoOrdenesPorLote`, por defecto `10 000`) aplicado en `LectorCsvOrdenes` para mitigar *CSV bombs* (DoS de CPU/RAM) → `413 Payload Too Large` (`LIMITE_ORDENES_EXCEDIDO`).
   - Validación estricta de `idLote` (`^[A-Za-z0-9._-]+$`, 1–100 caracteres) contra *log forging* y rutas malformadas → `400 Bad Request` (`ID_LOTE_INVALIDO`).
   - Cabeceras HTTP de protección contra cacheo de PII financiero en todas las respuestas: `Cache-Control: no-store`, `Pragma: no-cache` y `X-Content-Type-Options: nosniff`.
   - Sanitización de `FileName` (`Path.GetFileName`), validación UTF-8 estricta (`throwOnInvalidBytes: true`), consultas parametrizadas vía EF Core (sin SQL concatenado), hash SHA-256 del archivo recibido y `ProblemDetails` sin exponer *stack traces*.
   - `TimeProvider` inyectado en `FechaProcesoProvider` usando zona `America/Guayaquil` (fallback cross-platform) cuando `Validacion:FechaProceso` no está configurada.

---

## Supuestos tomados en casos no cubiertos

| Caso no definido | Decisión implementada |
| :--- | :--- |
| `banco_destino` (solo en tabla de columnas) | Se valida como obligatorio de exactamente 4 caracteres alfanuméricos ASCII y se normaliza a mayúsculas para agrupar consistentemente en el resumen. |
| Tipos de RUC ecuatoriano terminados en `001` | Se soportan los 3 tipos oficiales del SRI: persona natural (3.er dígito `0–5`, cédula Mód 10 + `001`), sociedad privada (3.er dígito `9`, Mód 11 + `001`) y sector público (3.er dígito `6`, Mód 11 + `0001`). Cédula acepta provincias `01–24` y `30` (exterior). |
| Dígitos en cuentas e identificaciones | Se valida con `char.IsAsciiDigit` para evitar aceptar dígitos Unicode no latinos. |
| Frontera exacta `50 000,00` | `50000.00` es `VALIDA`; desde `50000.01` es `REQUIERE_APROBACION`. |
| Orden `> 50 000,00` con otro error | Queda en estado `RECHAZADA` (el enunciado indica que `REQUIERE_APROBACION` aplica solo si es válida). |
| Totales del resumen con `REQUIERE_APROBACION` | `montoTotalValido` y `montoValidoPorBanco` suman únicamente órdenes `VALIDA` (listas para ejecución automática). Se agrega `montoTotalRequiereAprobacion` aparte para trazabilidad contable. |
| `id_orden` vacío o duplicado | Si viene vacío se rechaza con `ID_ORDEN_REQUERIDO` (no se marca como duplicado). Las repeticiones (tras `Trim()`, sensibles a mayúsculas/minúsculas) acumulan `ID_ORDEN_DUPLICADO` **y** evalúan el resto de reglas. |
| `moneda` en minúsculas (`usd`) | Comparación exacta `USD` (ISO 4217 estricto). |
| Formato de `monto` | Solo punto decimal, sin comas, sin separadores de miles, sin notación científica ni prefijo de moneda. `10.500` se rechaza aunque su último dígito sea cero porque tiene 3 decimales en el archivo. |
| Archivo CSV vacío, solo encabezado, no UTF-8 o corrupto | Rechazo del lote completo con `400 Bad Request` (`ARCHIVO_MAL_FORMADO`). Líneas completamente en blanco y UTF-8 BOM sí se toleran. |
| Código HTTP en reenvío idempotente | `201 Created` (con header `Location` y `yaExistia: false`) la primera vez; `200 OK` (con `yaExistia: true`) si el lote ya existía. |
| Zona horaria cuando no se configura `FechaProceso` | Se usa `America/Guayaquil` (UTC-5) en lugar de UTC, para evitar que después de las 19:00 EC cambie la fecha de proceso. |

---

## Qué mejoraría con más tiempo

- **Procesamiento asíncrono para lotes masivos:** `POST /api/lotes` devolviendo `202 Accepted` + procesamiento en *streaming* con cola/worker (Outbox pattern) y estados de lote (`RECIBIDO`, `VALIDANDO`, `COMPLETADO`, `FALLIDO`), manteniendo el flujo síncrono para lotes pequeños.
- **Paginación y filtros avanzados:** paginación por cursor en `GET /api/lotes/{idLote}/ordenes` y filtros por `banco_destino` o `id_orden`.
- **Motor SQL de producción:** migrar a SQL Server o PostgreSQL usando `DECIMAL(18,2)` nativo (sin cambios en `ValidadorLotes.Domain`).
- **Verificación de integridad en idempotencia:** comparar el `hash_archivo_sha256` almacenado cuando se reenvía el mismo `idLote` con un archivo distinto y decidir política (`409 Conflict` vs. retorno del original según contrato bancario).
- **Reglas de negocio adicionales:** catálogo parametrizable de bancos habilitados, límites acumulados por `cuenta_origen` dentro del lote y listas restrictivas/control de fraude.
- **Flujo operativo de aprobación:** endpoints para aprobar/rechazar órdenes en estado `REQUIERE_APROBACION` con auditoría (*maker-checker*).
- **Observabilidad y seguridad productiva:** trazas/métricas con OpenTelemetry, logs estructurados con `correlationId` (sin PII en texto plano), autenticación **mTLS / OAuth2-JWT** con segregación *maker-checker* (`lotes:procesar`, `lotes:consultar`, `lotes:aprobar`), cifrado en reposo (**TDE / Always Encrypted** en SQL Server para cuentas e identificaciones), *Rate Limiting* sobre `POST /api/lotes`, auditoría *append-only* y neutralización de *CSV Formula Injection* si en el futuro se exportan reportes a Excel.

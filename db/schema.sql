-- Esquema SQLite equivalente a la migracion inicial EF Core (20270105000000_InitialCreate).
-- Nota financiera: SQLite no dispone de tipo DECIMAL nativo; los montos se persisten
-- como TEXT exacto (InvariantCulture) y toda agregacion se realiza en C# con decimal.

PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS "lotes" (
    "id_lote" TEXT NOT NULL CONSTRAINT "PK_lotes" PRIMARY KEY,
    "fecha_proceso" TEXT NOT NULL,
    "procesado_en_utc" TEXT NOT NULL,
    "nombre_archivo" TEXT NOT NULL,
    "hash_archivo_sha256" TEXT NOT NULL,
    "total_ordenes" INTEGER NOT NULL,
    "cantidad_validas" INTEGER NOT NULL,
    "cantidad_rechazadas" INTEGER NOT NULL,
    "cantidad_requiere_aprobacion" INTEGER NOT NULL,
    "monto_total_valido" TEXT NOT NULL,
    "monto_total_requiere_aprobacion" TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS "ordenes_pago" (
    "id" INTEGER NOT NULL CONSTRAINT "PK_ordenes_pago" PRIMARY KEY AUTOINCREMENT,
    "id_lote" TEXT NOT NULL,
    "numero_linea" INTEGER NOT NULL,
    "id_orden" TEXT NOT NULL,
    "cuenta_origen" TEXT NOT NULL,
    "cuenta_destino" TEXT NOT NULL,
    "banco_destino" TEXT NOT NULL,
    "monto_raw" TEXT NOT NULL,
    "monto" TEXT NULL,
    "moneda" TEXT NOT NULL,
    "fecha_valor_raw" TEXT NOT NULL,
    "fecha_valor" TEXT NULL,
    "beneficiario" TEXT NOT NULL,
    "identificacion" TEXT NOT NULL,
    "estado" TEXT NOT NULL,
    "motivos_rechazo_json" TEXT NOT NULL,
    CONSTRAINT "FK_ordenes_pago_lotes_id_lote"
        FOREIGN KEY ("id_lote") REFERENCES "lotes" ("id_lote") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_ordenes_pago_id_lote_estado"
    ON "ordenes_pago" ("id_lote", "estado");

CREATE INDEX IF NOT EXISTS "IX_ordenes_pago_id_lote_numero_linea"
    ON "ordenes_pago" ("id_lote", "numero_linea");

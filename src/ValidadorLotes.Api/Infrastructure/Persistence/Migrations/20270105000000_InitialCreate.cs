using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ValidadorLotes.Api.Infrastructure.Persistence.Migrations;

public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "lotes",
            columns: table => new
            {
                id_lote = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                fecha_proceso = table.Column<string>(type: "TEXT", nullable: false),
                procesado_en_utc = table.Column<string>(type: "TEXT", nullable: false),
                nombre_archivo = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                hash_archivo_sha256 = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                total_ordenes = table.Column<int>(type: "INTEGER", nullable: false),
                cantidad_validas = table.Column<int>(type: "INTEGER", nullable: false),
                cantidad_rechazadas = table.Column<int>(type: "INTEGER", nullable: false),
                cantidad_requiere_aprobacion = table.Column<int>(type: "INTEGER", nullable: false),
                monto_total_valido = table.Column<string>(type: "TEXT", nullable: false),
                monto_total_requiere_aprobacion = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_lotes", x => x.id_lote);
            });

        migrationBuilder.CreateTable(
            name: "ordenes_pago",
            columns: table => new
            {
                id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                id_lote = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                numero_linea = table.Column<int>(type: "INTEGER", nullable: false),
                id_orden = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                cuenta_origen = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                cuenta_destino = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                banco_destino = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                monto_raw = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                monto = table.Column<string>(type: "TEXT", nullable: true),
                moneda = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                fecha_valor_raw = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                fecha_valor = table.Column<string>(type: "TEXT", nullable: true),
                beneficiario = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                identificacion = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                estado = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                motivos_rechazo_json = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ordenes_pago", x => x.id);
                table.ForeignKey(
                    name: "FK_ordenes_pago_lotes_id_lote",
                    column: x => x.id_lote,
                    principalTable: "lotes",
                    principalColumn: "id_lote",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ordenes_pago_id_lote_estado",
            table: "ordenes_pago",
            columns: new[] { "id_lote", "estado" });

        migrationBuilder.CreateIndex(
            name: "IX_ordenes_pago_id_lote_numero_linea",
            table: "ordenes_pago",
            columns: new[] { "id_lote", "numero_linea" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ordenes_pago");

        migrationBuilder.DropTable(
            name: "lotes");
    }
}

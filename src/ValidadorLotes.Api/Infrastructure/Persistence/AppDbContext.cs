using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ValidadorLotes.Api.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    private static readonly ValueConverter<decimal, string> DecimalToTextConverter = new(
        v => v.ToString(CultureInfo.InvariantCulture),
        v => decimal.Parse(v, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture));

    private static readonly ValueConverter<decimal?, string?> NullableDecimalToTextConverter = new(
        v => v.HasValue ? v.Value.ToString(CultureInfo.InvariantCulture) : null,
        v => string.IsNullOrEmpty(v)
            ? null
            : decimal.Parse(v, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture));

    private static readonly ValueConverter<DateOnly, string> DateOnlyToTextConverter = new(
        v => v.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        v => DateOnly.ParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture));

    private static readonly ValueConverter<DateOnly?, string?> NullableDateOnlyToTextConverter = new(
        v => v.HasValue ? v.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
        v => string.IsNullOrEmpty(v) ? null : DateOnly.ParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture));

    private static readonly ValueConverter<DateTimeOffset, string> DateTimeOffsetToTextConverter = new(
        v => v.ToString("O", CultureInfo.InvariantCulture),
        v => DateTimeOffset.ParseExact(v, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<LoteEntity> Lotes => Set<LoteEntity>();

    public DbSet<OrdenPagoEntity> OrdenesPago => Set<OrdenPagoEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LoteEntity>(entity =>
        {
            entity.ToTable("lotes");

            entity.HasKey(e => e.IdLote);

            entity.Property(e => e.IdLote)
                .HasColumnName("id_lote")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.FechaProceso)
                .HasColumnName("fecha_proceso")
                .HasColumnType("TEXT")
                .HasConversion(DateOnlyToTextConverter)
                .IsRequired();

            entity.Property(e => e.ProcesadoEnUtc)
                .HasColumnName("procesado_en_utc")
                .HasColumnType("TEXT")
                .HasConversion(DateTimeOffsetToTextConverter)
                .IsRequired();

            entity.Property(e => e.NombreArchivo)
                .HasColumnName("nombre_archivo")
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(e => e.HashArchivoSha256)
                .HasColumnName("hash_archivo_sha256")
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(e => e.TotalOrdenes)
                .HasColumnName("total_ordenes")
                .IsRequired();

            entity.Property(e => e.CantidadValidas)
                .HasColumnName("cantidad_validas")
                .IsRequired();

            entity.Property(e => e.CantidadRechazadas)
                .HasColumnName("cantidad_rechazadas")
                .IsRequired();

            entity.Property(e => e.CantidadRequiereAprobacion)
                .HasColumnName("cantidad_requiere_aprobacion")
                .IsRequired();

            // SQLite no tiene tipo DECIMAL nativo: se guarda como TEXT exacto
            // y toda agregacion financiera se calcula en C# con decimal.
            entity.Property(e => e.MontoTotalValido)
                .HasColumnName("monto_total_valido")
                .HasColumnType("TEXT")
                .HasConversion(DecimalToTextConverter)
                .IsRequired();

            entity.Property(e => e.MontoTotalRequiereAprobacion)
                .HasColumnName("monto_total_requiere_aprobacion")
                .HasColumnType("TEXT")
                .HasConversion(DecimalToTextConverter)
                .IsRequired();
        });

        modelBuilder.Entity<OrdenPagoEntity>(entity =>
        {
            entity.ToTable("ordenes_pago");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();

            entity.Property(e => e.IdLote)
                .HasColumnName("id_lote")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.NumeroLinea)
                .HasColumnName("numero_linea")
                .IsRequired();

            entity.Property(e => e.IdOrden)
                .HasColumnName("id_orden")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.CuentaOrigen)
                .HasColumnName("cuenta_origen")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.CuentaDestino)
                .HasColumnName("cuenta_destino")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.BancoDestino)
                .HasColumnName("banco_destino")
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(e => e.MontoRaw)
                .HasColumnName("monto_raw")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.Monto)
                .HasColumnName("monto")
                .HasColumnType("TEXT")
                .HasConversion(NullableDecimalToTextConverter);

            entity.Property(e => e.Moneda)
                .HasColumnName("moneda")
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(e => e.FechaValorRaw)
                .HasColumnName("fecha_valor_raw")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.FechaValor)
                .HasColumnName("fecha_valor")
                .HasColumnType("TEXT")
                .HasConversion(NullableDateOnlyToTextConverter);

            entity.Property(e => e.Beneficiario)
                .HasColumnName("beneficiario")
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(e => e.Identificacion)
                .HasColumnName("identificacion")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.Estado)
                .HasColumnName("estado")
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(e => e.MotivosRechazoJson)
                .HasColumnName("motivos_rechazo_json")
                .HasColumnType("TEXT")
                .IsRequired();

            entity.HasOne(e => e.Lote)
                .WithMany(l => l.Ordenes)
                .HasForeignKey(e => e.IdLote)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.IdLote, e.Estado })
                .HasDatabaseName("IX_ordenes_pago_id_lote_estado");

            entity.HasIndex(e => new { e.IdLote, e.NumeroLinea })
                .HasDatabaseName("IX_ordenes_pago_id_lote_numero_linea");
        });
    }
}

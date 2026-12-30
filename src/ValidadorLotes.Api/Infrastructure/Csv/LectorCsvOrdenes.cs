using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Extensions.Options;
using ValidadorLotes.Api.Common;
using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.Api.Infrastructure.Csv;

public sealed class LectorCsvOrdenes : ILectorCsvOrdenes
{
    public const string ColumnaIdOrden = "id_orden";
    public const string ColumnaCuentaOrigen = "cuenta_origen";
    public const string ColumnaCuentaDestino = "cuenta_destino";
    public const string ColumnaBancoDestino = "banco_destino";
    public const string ColumnaMonto = "monto";
    public const string ColumnaMoneda = "moneda";
    public const string ColumnaFechaValor = "fecha_valor";
    public const string ColumnaBeneficiario = "beneficiario";
    public const string ColumnaIdentificacion = "identificacion";

    private static readonly string[] ColumnasRequeridas =
    [
        ColumnaIdOrden,
        ColumnaCuentaOrigen,
        ColumnaCuentaDestino,
        ColumnaBancoDestino,
        ColumnaMonto,
        ColumnaMoneda,
        ColumnaFechaValor,
        ColumnaBeneficiario,
        ColumnaIdentificacion
    ];

    private readonly IOptions<LimitesSettings> _limitesOptions;

    public LectorCsvOrdenes(IOptions<LimitesSettings> limitesOptions)
    {
        ArgumentNullException.ThrowIfNull(limitesOptions);
        _limitesOptions = limitesOptions;
    }

    public async Task<IReadOnlyList<OrdenEntrada>> LeerAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var configuracion = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = ",",
            HasHeaderRecord = true,
            IgnoreBlankLines = true,
            TrimOptions = TrimOptions.None,
            MissingFieldFound = null,
            BadDataFound = args =>
                throw new CsvMalFormadoException($"Sintaxis CSV inválida en la línea {args.Context.Parser?.Row ?? 0}.")
        };

        try
        {
            using var reader = new StreamReader(
                stream,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true),
                detectEncodingFromByteOrderMarks: true,
                bufferSize: 1024,
                leaveOpen: true);

            using var csv = new CsvReader(reader, configuracion);

            if (!await csv.ReadAsync() || !csv.ReadHeader() || csv.HeaderRecord is null || csv.HeaderRecord.Length == 0)
            {
                throw new CsvMalFormadoException("El archivo CSV está vacío o no contiene encabezados.");
            }

            (Dictionary<string, int> mapaColumnas, int cantidadColumnasEncabezado) =
                ValidarYMapearEncabezados(csv.HeaderRecord);

            var ordenes = new List<OrdenEntrada>();
            int maximoOrdenes = _limitesOptions.Value.MaximoOrdenesPorLote;

            while (await csv.ReadAsync())
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (ordenes.Count >= maximoOrdenes)
                {
                    throw new LimiteOrdenesExcedidoException(maximoOrdenes);
                }

                if (csv.Parser.Count != cantidadColumnasEncabezado)
                {
                    throw new CsvMalFormadoException(
                        $"La línea {csv.Parser.Row} tiene {csv.Parser.Count} columnas, pero el encabezado define {cantidadColumnasEncabezado}.");
                }

                ordenes.Add(new OrdenEntrada(
                    NumeroLinea: csv.Parser.Row,
                    IdOrden: ObtenerCampo(csv, mapaColumnas, ColumnaIdOrden),
                    CuentaOrigen: ObtenerCampo(csv, mapaColumnas, ColumnaCuentaOrigen),
                    CuentaDestino: ObtenerCampo(csv, mapaColumnas, ColumnaCuentaDestino),
                    BancoDestino: ObtenerCampo(csv, mapaColumnas, ColumnaBancoDestino),
                    MontoRaw: ObtenerCampo(csv, mapaColumnas, ColumnaMonto),
                    Moneda: ObtenerCampo(csv, mapaColumnas, ColumnaMoneda),
                    FechaValorRaw: ObtenerCampo(csv, mapaColumnas, ColumnaFechaValor),
                    Beneficiario: ObtenerCampo(csv, mapaColumnas, ColumnaBeneficiario),
                    Identificacion: ObtenerCampo(csv, mapaColumnas, ColumnaIdentificacion)));
            }

            if (ordenes.Count == 0)
            {
                throw new CsvMalFormadoException("El archivo CSV no contiene órdenes de pago.");
            }

            return ordenes;
        }
        catch (CsvMalFormadoException)
        {
            throw;
        }
        catch (LimiteOrdenesExcedidoException)
        {
            throw;
        }
        catch (DecoderFallbackException ex)
        {
            throw new CsvMalFormadoException("El archivo no tiene una codificación UTF-8 válida.", ex);
        }
        catch (CsvHelperException ex)
        {
            throw new CsvMalFormadoException($"El archivo CSV está mal formado: {ex.Message}", ex);
        }
    }

    private static (Dictionary<string, int> Mapa, int CantidadColumnas) ValidarYMapearEncabezados(string[] encabezados)
    {
        var mapa = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < encabezados.Length; i++)
        {
            string nombre = (encabezados[i] ?? string.Empty).Trim();
            if (nombre.Length == 0)
            {
                throw new CsvMalFormadoException($"El encabezado CSV contiene una columna vacía en la posición {i + 1}.");
            }

            if (!mapa.TryAdd(nombre, i))
            {
                throw new CsvMalFormadoException($"El encabezado CSV contiene la columna duplicada '{nombre}'.");
            }
        }

        List<string> faltantes = ColumnasRequeridas
            .Where(columna => !mapa.ContainsKey(columna))
            .ToList();

        if (faltantes.Count > 0)
        {
            throw new CsvMalFormadoException(
                $"Faltan columnas requeridas en el encabezado CSV: {string.Join(", ", faltantes)}.");
        }

        return (mapa, encabezados.Length);
    }

    private static string ObtenerCampo(
        CsvReader csv,
        IReadOnlyDictionary<string, int> mapaColumnas,
        string nombreColumna)
    {
        return csv.GetField(mapaColumnas[nombreColumna]) ?? string.Empty;
    }
}

using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ValidadorLotes.Api.Common;
using ValidadorLotes.Api.Features.Shared;
using ValidadorLotes.Api.Infrastructure.Csv;
using ValidadorLotes.Api.Infrastructure.Persistence;
using ValidadorLotes.Api.Infrastructure.Tiempo;
using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Validacion;

namespace ValidadorLotes.Api.Features.ProcesarLote;

public static partial class ProcesarLoteEndpoint
{
    private const int LongitudMaximaIdLote = 100;
    private const int LongitudMaximaNombreArchivo = 255;

    [GeneratedRegex(@"^[A-Za-z0-9._-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex IdLoteSeguroRegex();

    public static RouteHandlerBuilder MapProcesarLote(this IEndpointRouteBuilder endpoints)
    {
        return endpoints
            .MapPost("/api/lotes", HandleAsync)
            .WithName("ProcesarLote")
            .WithTags("Lotes")
            .DisableAntiforgery()
            .Produces<ResumenLoteResponse>(StatusCodes.Status201Created)
            .Produces<ResumenLoteResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType);
    }

    private static async Task<IResult> HandleAsync(
        HttpContext httpContext,
        AppDbContext db,
        ILectorCsvOrdenes lectorCsv,
        ValidadorLote validadorLote,
        IFechaProcesoProvider fechaProvider,
        IOptions<LimitesSettings> limitesOptions,
        CancellationToken cancellationToken)
    {
        if (!httpContext.Request.HasFormContentType)
        {
            return ErrorResponses.CrearProblem(
                httpContext,
                StatusCodes.Status415UnsupportedMediaType,
                "Tipo de contenido no soportado",
                "La solicitud debe enviarse como multipart/form-data con los campos 'idLote' y 'archivo'.",
                "TIPO_CONTENIDO_NO_SOPORTADO");
        }

        IFormCollection form = await httpContext.Request.ReadFormAsync(cancellationToken);

        string idLote = form["idLote"].ToString().Trim();
        if (idLote.Length == 0 || idLote.Length > LongitudMaximaIdLote || !IdLoteSeguroRegex().IsMatch(idLote))
        {
            return ErrorResponses.CrearProblem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "Identificador de lote inválido",
                $"El campo 'idLote' es obligatorio, debe tener entre 1 y {LongitudMaximaIdLote} caracteres y admitir solo letras ASCII, números, '.', '_' y '-'.",
                "ID_LOTE_INVALIDO");
        }

        if (form.Files.Count == 0)
        {
            return ErrorResponses.CrearProblem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "Archivo requerido",
                "Debe adjuntar un archivo CSV en el campo 'archivo'.",
                "ARCHIVO_REQUERIDO");
        }

        IFormFile? archivo = form.Files.GetFile("archivo") ?? (form.Files.Count == 1 ? form.Files[0] : null);
        if (archivo is null)
        {
            return ErrorResponses.CrearProblem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "Archivo inválido",
                "Envíe un único archivo CSV en el campo 'archivo'.",
                "ARCHIVO_INVALIDO");
        }

        long maxBytes = limitesOptions.Value.TamanoMaximoArchivoBytes;
        if (archivo.Length > maxBytes)
        {
            return ErrorResponses.CrearProblem(
                httpContext,
                StatusCodes.Status413PayloadTooLarge,
                "Archivo demasiado grande",
                $"El archivo excede el tamaño máximo permitido de {maxBytes} bytes.",
                "ARCHIVO_DEMASIADO_GRANDE");
        }

        if (archivo.Length == 0)
        {
            return ErrorResponses.CrearProblem(
                httpContext,
                StatusCodes.Status400BadRequest,
                "Archivo CSV mal formado",
                "El archivo CSV está vacío.",
                "ARCHIVO_MAL_FORMADO");
        }

        LoteEntity? existente = await db.Lotes
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.IdLote == idLote, cancellationToken);

        if (existente is not null)
        {
            ResumenLoteResponse resumenExistente =
                await ResumenLoteMapper.DesdePersistenciaAsync(db, existente, yaExistia: true, cancellationToken);
            return Results.Ok(resumenExistente);
        }

        byte[] contenidoBytes;
        await using (Stream fileStream = archivo.OpenReadStream())
        await using (var memoria = new MemoryStream())
        {
            byte[] buffer = new byte[81920];
            long totalLeido = 0;
            int leidos;
            while ((leidos = await fileStream.ReadAsync(buffer, cancellationToken)) > 0)
            {
                totalLeido += leidos;
                if (totalLeido > maxBytes)
                {
                    return ErrorResponses.CrearProblem(
                        httpContext,
                        StatusCodes.Status413PayloadTooLarge,
                        "Archivo demasiado grande",
                        $"El archivo excede el tamaño máximo permitido de {maxBytes} bytes.",
                        "ARCHIVO_DEMASIADO_GRANDE");
                }

                await memoria.WriteAsync(buffer.AsMemory(0, leidos), cancellationToken);
            }

            contenidoBytes = memoria.ToArray();
        }

        string hashSha256 = Convert.ToHexStringLower(SHA256.HashData(contenidoBytes));

        IReadOnlyList<OrdenEntrada> ordenesEntrada;
        using (var csvStream = new MemoryStream(contenidoBytes, writable: false))
        {
            ordenesEntrada = await lectorCsv.LeerAsync(csvStream, cancellationToken);
        }

        DateOnly fechaProceso = fechaProvider.ObtenerFechaProceso();
        DateTimeOffset procesadoEnUtc = fechaProvider.ObtenerUtcActual();

        ResultadoValidacionLote resultado = validadorLote.Validar(idLote, ordenesEntrada, fechaProceso, procesadoEnUtc);
        string nombreArchivo = SanitizarNombreArchivo(archivo.FileName);

        LoteEntity loteEntity = MapearEntidad(resultado, nombreArchivo, hashSha256);

        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            db.Lotes.Add(loteEntity);
            await db.SaveChangesAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            await transaccion.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();

            LoteEntity? concurrente = await db.Lotes
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.IdLote == idLote, cancellationToken);

            if (concurrente is null)
            {
                throw;
            }

            ResumenLoteResponse resumenConcurrente =
                await ResumenLoteMapper.DesdePersistenciaAsync(db, concurrente, yaExistia: true, cancellationToken);
            return Results.Ok(resumenConcurrente);
        }

        ResumenLoteResponse respuesta = ResumenLoteMapper.DesdeDominio(resultado.Resumen);
        return Results.Created($"/api/lotes/{Uri.EscapeDataString(idLote)}", respuesta);
    }

    private static LoteEntity MapearEntidad(
        ResultadoValidacionLote resultado,
        string nombreArchivo,
        string hashSha256)
    {
        ResumenLote r = resultado.Resumen;

        var lote = new LoteEntity
        {
            IdLote = r.IdLote,
            FechaProceso = r.FechaProceso,
            ProcesadoEnUtc = r.ProcesadoEnUtc,
            NombreArchivo = nombreArchivo,
            HashArchivoSha256 = hashSha256,
            TotalOrdenes = r.TotalOrdenes,
            CantidadValidas = r.CantidadValidas,
            CantidadRechazadas = r.CantidadRechazadas,
            CantidadRequiereAprobacion = r.CantidadRequiereAprobacion,
            MontoTotalValido = r.MontoTotalValido,
            MontoTotalRequiereAprobacion = r.MontoTotalRequiereAprobacion
        };

        foreach (OrdenEvaluada orden in resultado.Ordenes)
        {
            lote.Ordenes.Add(new OrdenPagoEntity
            {
                IdLote = r.IdLote,
                NumeroLinea = orden.NumeroLinea,
                IdOrden = orden.IdOrden,
                CuentaOrigen = orden.CuentaOrigen,
                CuentaDestino = orden.CuentaDestino,
                BancoDestino = orden.BancoDestino,
                MontoRaw = orden.MontoRaw,
                Monto = orden.Monto,
                Moneda = orden.Moneda,
                FechaValorRaw = orden.FechaValorRaw,
                FechaValor = orden.FechaValor,
                Beneficiario = orden.Beneficiario,
                Identificacion = orden.Identificacion,
                Estado = orden.Estado.ToString(),
                MotivosRechazoJson = ResumenLoteMapper.SerializarMotivos(orden.MotivosRechazo)
            });
        }

        return lote;
    }

    private static string SanitizarNombreArchivo(string? nombreOriginal)
    {
        string limpio = Path.GetFileName(nombreOriginal ?? string.Empty).Trim();
        if (limpio.Length == 0)
        {
            return "lote.csv";
        }

        return limpio.Length > LongitudMaximaNombreArchivo
            ? limpio[..LongitudMaximaNombreArchivo]
            : limpio;
    }
}

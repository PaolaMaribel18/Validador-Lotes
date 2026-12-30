using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ValidadorLotes.Api.Features.Shared;
using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.IntegrationTests;

public class LoteEjemploTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Post_LoteEjemploDelEnunciado_DevuelveResumenYOrdenesEsperadas()
    {
        using var factory = new LotesApiFactory(fechaProceso: "2027-01-05");
        using HttpClient client = factory.CreateClient();

        byte[] csvBytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "samples", "lote_ejemplo.csv"));
        using var form = LotesApiFactory.CrearFormulario("LOTE-EJEMPLO-2027", csvBytes, "lote_ejemplo.csv");

        HttpResponseMessage postResponse = await client.PostAsync("/api/lotes", form);
        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);
        Assert.Equal("/api/lotes/LOTE-EJEMPLO-2027", postResponse.Headers.Location?.OriginalString);

        ResumenLoteResponse? resumen = await postResponse.Content.ReadFromJsonAsync<ResumenLoteResponse>(JsonOptions);
        Assert.NotNull(resumen);
        Assert.Equal("LOTE-EJEMPLO-2027", resumen.IdLote);
        Assert.Equal(new DateOnly(2027, 1, 5), resumen.FechaProceso);
        Assert.False(resumen.YaExistia);
        Assert.Equal(12, resumen.TotalOrdenes);
        Assert.Equal(3, resumen.CantidadPorEstado.Valida);
        Assert.Equal(1, resumen.CantidadPorEstado.RequiereAprobacion);
        Assert.Equal(8, resumen.CantidadPorEstado.Rechazada);
        Assert.Equal(1570.95m, resumen.MontoTotalValido);
        Assert.Equal(75000.00m, resumen.MontoTotalRequiereAprobacion);
        Assert.Equal(
            [
                new MontoPorBancoDto("BG02", 2, 320.20m),
                new MontoPorBancoDto("BP01", 1, 1250.75m)
            ],
            resumen.MontoValidoPorBanco);

        // GET resumen
        HttpResponseMessage getResumen = await client.GetAsync("/api/lotes/LOTE-EJEMPLO-2027");
        Assert.Equal(HttpStatusCode.OK, getResumen.StatusCode);
        ResumenLoteResponse? resumenConsultado = await getResumen.Content.ReadFromJsonAsync<ResumenLoteResponse>(JsonOptions);
        Assert.NotNull(resumenConsultado);
        Assert.True(resumenConsultado.YaExistia);
        Assert.Equal(1570.95m, resumenConsultado.MontoTotalValido);
        Assert.Equal(resumen.MontoValidoPorBanco, resumenConsultado.MontoValidoPorBanco);

        // GET todas las ordenes en orden de linea
        HttpResponseMessage getOrdenes = await client.GetAsync("/api/lotes/LOTE-EJEMPLO-2027/ordenes");
        Assert.Equal(HttpStatusCode.OK, getOrdenes.StatusCode);
        OrdenesLoteResponse? detalle = await getOrdenes.Content.ReadFromJsonAsync<OrdenesLoteResponse>(JsonOptions);
        Assert.NotNull(detalle);
        Assert.Equal(12, detalle.TotalOrdenes);
        Assert.Equal(Enumerable.Range(2, 12).ToArray(), detalle.Ordenes.Select(o => o.NumeroLinea).ToArray());

        VerificarOrden(detalle.Ordenes[0], "OP-001", "VALIDA");
        VerificarOrden(detalle.Ordenes[1], "OP-002", "VALIDA");
        VerificarOrden(detalle.Ordenes[2], "OP-003", "REQUIERE_APROBACION");
        VerificarOrden(detalle.Ordenes[3], "OP-004", "RECHAZADA", CodigosErrorValidacion.MontoExcedeDecimales);
        VerificarOrden(detalle.Ordenes[4], "OP-002", "RECHAZADA", CodigosErrorValidacion.IdOrdenDuplicado);
        VerificarOrden(detalle.Ordenes[5], "OP-006", "RECHAZADA", CodigosErrorValidacion.CuentasIguales, CodigosErrorValidacion.MonedaInvalida);
        VerificarOrden(detalle.Ordenes[6], "OP-007", "RECHAZADA", CodigosErrorValidacion.IdentificacionInvalida);
        VerificarOrden(detalle.Ordenes[7], "OP-008", "VALIDA");
        VerificarOrden(detalle.Ordenes[8], "OP-009", "RECHAZADA", CodigosErrorValidacion.FechaValorAnterior);
        VerificarOrden(detalle.Ordenes[9], "OP-010", "RECHAZADA", CodigosErrorValidacion.FechaValorPosterior);
        VerificarOrden(detalle.Ordenes[10], "OP-011", "RECHAZADA", CodigosErrorValidacion.CuentaOrigenInvalida);
        VerificarOrden(detalle.Ordenes[11], "OP-012", "RECHAZADA", CodigosErrorValidacion.BeneficiarioRequerido);

        // Filtros por estado
        OrdenesLoteResponse? validas = await client.GetFromJsonAsync<OrdenesLoteResponse>("/api/lotes/LOTE-EJEMPLO-2027/ordenes?estado=VALIDA", JsonOptions);
        OrdenesLoteResponse? aprobacion = await client.GetFromJsonAsync<OrdenesLoteResponse>("/api/lotes/LOTE-EJEMPLO-2027/ordenes?estado=REQUIERE_APROBACION", JsonOptions);
        OrdenesLoteResponse? rechazadas = await client.GetFromJsonAsync<OrdenesLoteResponse>("/api/lotes/LOTE-EJEMPLO-2027/ordenes?estado=RECHAZADA", JsonOptions);

        Assert.Equal(3, validas?.TotalOrdenes);
        Assert.Equal(1, aprobacion?.TotalOrdenes);
        Assert.Equal(8, rechazadas?.TotalOrdenes);
    }

    [Fact]
    public async Task Post_CasosBordeCsv_ValidaCasosNoCubiertosPorEjemplo()
    {
        using var factory = new LotesApiFactory(fechaProceso: "2027-01-05");
        using HttpClient client = factory.CreateClient();

        byte[] csvBytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "samples", "casos_borde.csv"));
        using var form = LotesApiFactory.CrearFormulario("LOTE-CASOS-BORDE", csvBytes, "casos_borde.csv");

        HttpResponseMessage postResponse = await client.PostAsync("/api/lotes", form);
        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);

        ResumenLoteResponse? resumen = await postResponse.Content.ReadFromJsonAsync<ResumenLoteResponse>(JsonOptions);
        Assert.NotNull(resumen);
        Assert.Equal(6, resumen.TotalOrdenes);
        Assert.Equal(1, resumen.CantidadPorEstado.Valida);
        Assert.Equal(1, resumen.CantidadPorEstado.RequiereAprobacion);
        Assert.Equal(4, resumen.CantidadPorEstado.Rechazada);
        Assert.Equal(50000.00m, resumen.MontoTotalValido);
        Assert.Equal(50000.01m, resumen.MontoTotalRequiereAprobacion);
        Assert.Equal([new MontoPorBancoDto("BP01", 1, 50000.00m)], resumen.MontoValidoPorBanco);

        OrdenesLoteResponse? detalle = await client.GetFromJsonAsync<OrdenesLoteResponse>("/api/lotes/LOTE-CASOS-BORDE/ordenes", JsonOptions);
        Assert.NotNull(detalle);
        Assert.Equal(6, detalle.TotalOrdenes);

        // Verifica que la coma entre comillas y la enie se preservaron correctamente.
        Assert.Equal("COMERCIAL PEÑA, S.A.", detalle.Ordenes[0].Beneficiario);
        VerificarOrden(detalle.Ordenes[0], "CB-001", "VALIDA");
        VerificarOrden(detalle.Ordenes[1], "CB-002", "REQUIERE_APROBACION");
        VerificarOrden(detalle.Ordenes[2], "CB-003", "RECHAZADA", CodigosErrorValidacion.MonedaInvalida);
        VerificarOrden(detalle.Ordenes[3], "CB-004", "RECHAZADA", CodigosErrorValidacion.FechaValorPosterior, CodigosErrorValidacion.IdentificacionInvalida);
        VerificarOrden(
            detalle.Ordenes[4],
            "CB-005",
            "RECHAZADA",
            CodigosErrorValidacion.BancoDestinoInvalido,
            CodigosErrorValidacion.MontoNoPositivo,
            CodigosErrorValidacion.BeneficiarioExcedeLongitud);
        VerificarOrden(
            detalle.Ordenes[5],
            "",
            "RECHAZADA",
            CodigosErrorValidacion.IdOrdenRequerido,
            CodigosErrorValidacion.MontoInvalido);
    }

    private static void VerificarOrden(
        OrdenPagoResponse orden,
        string idOrdenEsperado,
        string estadoEsperado,
        params string[] codigosEsperados)
    {
        Assert.Equal(idOrdenEsperado, orden.IdOrden);
        Assert.Equal(estadoEsperado, orden.Estado);

        var codigosActuales = orden.MotivosRechazo.Select(m => m.Codigo).ToHashSet(StringComparer.Ordinal);
        Assert.Equal(codigosEsperados.Length, codigosActuales.Count);
        foreach (string esperado in codigosEsperados)
        {
            Assert.Contains(esperado, codigosActuales);
        }
    }
}

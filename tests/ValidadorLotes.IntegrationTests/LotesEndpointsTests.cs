using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ValidadorLotes.Api.Features.Shared;
using ValidadorLotes.Api.Infrastructure.Persistence;

namespace ValidadorLotes.IntegrationTests;

public class LotesEndpointsTests
{
    private const string EncabezadoValido =
        "id_orden,cuenta_origen,cuenta_destino,banco_destino,monto,moneda,fecha_valor,beneficiario,identificacion";

    private const string FilaValida =
        "ORD-001,2201456789,3304567812,BP01,100.25,USD,2027-01-05,Ana Maria,1710034065";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Post_MismoIdLoteDosVeces_EsIdempotenteYNoDuplicaEnBaseDatos()
    {
        using var factory = new LotesApiFactory();
        using HttpClient client = factory.CreateClient();

        byte[] primerCsv = Encoding.UTF8.GetBytes($"{EncabezadoValido}\n{FilaValida}\n");
        byte[] segundoCsvDistinto = Encoding.UTF8.GetBytes(
            $"{EncabezadoValido}\nORD-999,2201456789,3304567812,BG02,999.99,USD,2027-01-05,Otro Beneficiario,1710034065\n");

        using var form1 = LotesApiFactory.CrearFormulario("LOTE-IDEMP-1", primerCsv);
        HttpResponseMessage primeraRespuesta = await client.PostAsync("/api/lotes", form1);
        Assert.Equal(HttpStatusCode.Created, primeraRespuesta.StatusCode);
        ResumenLoteResponse? primero = await primeraRespuesta.Content.ReadFromJsonAsync<ResumenLoteResponse>(JsonOptions);
        Assert.NotNull(primero);
        Assert.False(primero.YaExistia);
        Assert.Equal(100.25m, primero.MontoTotalValido);

        using var form2 = LotesApiFactory.CrearFormulario("LOTE-IDEMP-1", segundoCsvDistinto);
        HttpResponseMessage segundaRespuesta = await client.PostAsync("/api/lotes", form2);
        Assert.Equal(HttpStatusCode.OK, segundaRespuesta.StatusCode);
        ResumenLoteResponse? segundo = await segundaRespuesta.Content.ReadFromJsonAsync<ResumenLoteResponse>(JsonOptions);
        Assert.NotNull(segundo);
        Assert.True(segundo.YaExistia);
        Assert.Equal(primero.MontoTotalValido, segundo.MontoTotalValido);
        Assert.Equal(primero.TotalOrdenes, segundo.TotalOrdenes);
        Assert.Equal(primero.MontoValidoPorBanco, segundo.MontoValidoPorBanco);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.Lotes.CountAsync(l => l.IdLote == "LOTE-IDEMP-1"));
        Assert.Equal(1, await db.OrdenesPago.CountAsync(o => o.IdLote == "LOTE-IDEMP-1"));
    }

    [Fact]
    public async Task Post_CsvConBomLineasVaciasYColumnasReordenadas_ProcesaCorrectamente()
    {
        using var factory = new LotesApiFactory();
        using HttpClient client = factory.CreateClient();

        string csv =
            "identificacion,beneficiario,fecha_valor,moneda,monto,banco_destino,cuenta_destino,cuenta_origen,id_orden\r\n" +
            "\r\n" +
            "1710034065,Juan Pérez,2027-01-05,USD,250.50,bg02,3304567812,2201456789,ORD-REORD\r\n" +
            "\r\n";

        byte[] bom = [0xEF, 0xBB, 0xBF];
        byte[] payload = [.. bom, .. Encoding.UTF8.GetBytes(csv)];

        using var form = LotesApiFactory.CrearFormulario("LOTE-BOM", payload);
        HttpResponseMessage response = await client.PostAsync("/api/lotes", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        ResumenLoteResponse? resumen = await response.Content.ReadFromJsonAsync<ResumenLoteResponse>(JsonOptions);
        Assert.NotNull(resumen);
        Assert.Equal(1, resumen.CantidadPorEstado.Valida);
        Assert.Equal(250.50m, resumen.MontoTotalValido);
        Assert.Equal([new MontoPorBancoDto("BG02", 1, 250.50m)], resumen.MontoValidoPorBanco);
    }

    [Fact]
    public async Task Post_ArchivoVacio_Devuelve400ProblemDetails()
    {
        using var factory = new LotesApiFactory();
        using HttpClient client = factory.CreateClient();

        using var form = LotesApiFactory.CrearFormulario("LOTE-VACIO", []);
        HttpResponseMessage response = await client.PostAsync("/api/lotes", form);

        await VerificarProblemDetailsAsync(response, HttpStatusCode.BadRequest, "ARCHIVO_MAL_FORMADO");
    }

    [Theory]
    [MemberData(nameof(CsvMalFormados))]
    public async Task Post_CsvMalFormado_Devuelve400ProblemDetails(byte[] contenido)
    {
        using var factory = new LotesApiFactory();
        using HttpClient client = factory.CreateClient();

        using var form = LotesApiFactory.CrearFormulario("LOTE-MALFORMADO", contenido);
        HttpResponseMessage response = await client.PostAsync("/api/lotes", form);

        await VerificarProblemDetailsAsync(response, HttpStatusCode.BadRequest, "ARCHIVO_MAL_FORMADO");
    }

    public static TheoryData<byte[]> CsvMalFormados()
    {
        return new TheoryData<byte[]>
        {
            // Solo encabezados sin filas
            Encoding.UTF8.GetBytes($"{EncabezadoValido}\n"),
            // Columnas requeridas faltantes
            Encoding.UTF8.GetBytes("id_orden,monto\nORD-1,10.00\n"),
            // Encabezado duplicado
            Encoding.UTF8.GetBytes($"{EncabezadoValido},monto\n{FilaValida},10.00\n"),
            // Fila con distinto numero de columnas
            Encoding.UTF8.GetBytes($"{EncabezadoValido}\nORD-1,2201456789,3304567812\n"),
            // Comillas sin cerrar
            Encoding.UTF8.GetBytes($"{EncabezadoValido}\nORD-1,2201456789,3304567812,BP01,10.00,USD,2027-01-05,\"Sin cerrar,1710034065\n"),
            // Bytes no UTF-8
            new byte[] { 0xFF, 0xFE, 0x00, 0x80 }
        };
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Post_IdLoteFaltanteOVacio_Devuelve400ProblemDetails(string? idLote)
    {
        using var factory = new LotesApiFactory();
        using HttpClient client = factory.CreateClient();

        byte[] csv = Encoding.UTF8.GetBytes($"{EncabezadoValido}\n{FilaValida}\n");
        using var form = LotesApiFactory.CrearFormulario(idLote, csv);
        HttpResponseMessage response = await client.PostAsync("/api/lotes", form);

        await VerificarProblemDetailsAsync(response, HttpStatusCode.BadRequest, "ID_LOTE_INVALIDO");
    }

    [Fact]
    public async Task Post_SinArchivoAdjunto_Devuelve400ProblemDetails()
    {
        using var factory = new LotesApiFactory();
        using HttpClient client = factory.CreateClient();

        using var form = LotesApiFactory.CrearFormulario("LOTE-SIN-ARCHIVO", null);
        HttpResponseMessage response = await client.PostAsync("/api/lotes", form);

        await VerificarProblemDetailsAsync(response, HttpStatusCode.BadRequest, "ARCHIVO_REQUERIDO");
    }

    [Theory]
    [InlineData("INVALIDO")]
    [InlineData("0")]
    public async Task GetOrdenes_EstadoInvalido_Devuelve400ProblemDetails(string estadoInvalido)
    {
        using var factory = new LotesApiFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync($"/api/lotes/cualquiera/ordenes?estado={estadoInvalido}");

        await VerificarProblemDetailsAsync(response, HttpStatusCode.BadRequest, "ESTADO_INVALIDO");
    }

    [Theory]
    [InlineData("/api/lotes/lote-inexistente")]
    [InlineData("/api/lotes/lote-inexistente/ordenes")]
    public async Task Get_LoteInexistente_Devuelve404ProblemDetails(string ruta)
    {
        using var factory = new LotesApiFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(ruta);

        await VerificarProblemDetailsAsync(response, HttpStatusCode.NotFound, "LOTE_NO_ENCONTRADO");
    }

    [Fact]
    public async Task Post_TipoContenidoJson_Devuelve415ProblemDetails()
    {
        using var factory = new LotesApiFactory();
        using HttpClient client = factory.CreateClient();

        using var content = new StringContent("{}", Encoding.UTF8, "application/json");
        HttpResponseMessage response = await client.PostAsync("/api/lotes", content);

        await VerificarProblemDetailsAsync(response, HttpStatusCode.UnsupportedMediaType, "TIPO_CONTENIDO_NO_SOPORTADO");
    }

    [Fact]
    public async Task Post_ArchivoExcedeTamanoMaximo_Devuelve413ProblemDetails()
    {
        using var factory = new LotesApiFactory(tamanoMaximoArchivoBytes: 512);
        using HttpClient client = factory.CreateClient();

        var sb = new StringBuilder();
        sb.AppendLine(EncabezadoValido);
        for (int i = 1; i <= 15; i++)
        {
            sb.AppendLine($"ORD-{i:D3},2201456789,3304567812,BP01,100.00,USD,2027-01-05,Beneficiario Largo {i},1710034065");
        }

        byte[] payload = Encoding.UTF8.GetBytes(sb.ToString());
        Assert.True(payload.Length > 512);

        using var form = LotesApiFactory.CrearFormulario("LOTE-GRANDE", payload);
        HttpResponseMessage response = await client.PostAsync("/api/lotes", form);

        await VerificarProblemDetailsAsync(response, HttpStatusCode.RequestEntityTooLarge, "ARCHIVO_DEMASIADO_GRANDE");
    }

    [Theory]
    [InlineData("LOTE 01")]
    [InlineData("LOTE/01")]
    [InlineData("LOTE\n01")]
    [InlineData("LOTE$01")]
    public async Task Post_IdLoteConCaracteresNoPermitidos_Devuelve400ProblemDetails(string idLoteInvalido)
    {
        using var factory = new LotesApiFactory();
        using HttpClient client = factory.CreateClient();

        byte[] csv = Encoding.UTF8.GetBytes($"{EncabezadoValido}\n{FilaValida}\n");
        using var form = LotesApiFactory.CrearFormulario(idLoteInvalido, csv);
        HttpResponseMessage response = await client.PostAsync("/api/lotes", form);

        await VerificarProblemDetailsAsync(response, HttpStatusCode.BadRequest, "ID_LOTE_INVALIDO");
    }

    [Fact]
    public async Task Post_CsvExcedeMaximoOrdenesPorLote_Devuelve413ProblemDetails()
    {
        using var factory = new LotesApiFactory(maximoOrdenesPorLote: 3);
        using HttpClient client = factory.CreateClient();

        var sb = new StringBuilder();
        sb.AppendLine(EncabezadoValido);
        for (int i = 1; i <= 4; i++)
        {
            sb.AppendLine($"ORD-{i:D3},2201456789,3304567812,BP01,100.00,USD,2027-01-05,Beneficiario {i},1710034065");
        }

        byte[] payload = Encoding.UTF8.GetBytes(sb.ToString());
        using var form = LotesApiFactory.CrearFormulario("LOTE-MUCHAS-FILAS", payload);
        HttpResponseMessage response = await client.PostAsync("/api/lotes", form);

        await VerificarProblemDetailsAsync(response, HttpStatusCode.RequestEntityTooLarge, "LIMITE_ORDENES_EXCEDIDO");
    }

    [Fact]
    public async Task RespuestasApi_IncluyenCabecerasDeSeguridadContraCacheoPii()
    {
        using var factory = new LotesApiFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/lotes/no-existe");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Contains("no-cache", response.Headers.Pragma.Select(p => p.Name));
    }

    [Fact]
    public async Task Get_OpenApi_Devuelve200ConRutasDelServicio()
    {
        using var factory = new LotesApiFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        string json = await response.Content.ReadAsStringAsync();
        Assert.Contains("/api/lotes", json);
        Assert.Contains("/api/lotes/{idLote}", json);
        Assert.Contains("/api/lotes/{idLote}/ordenes", json);
    }

    private static async Task VerificarProblemDetailsAsync(
        HttpResponseMessage response,
        HttpStatusCode statusEsperado,
        string codigoEsperado)
    {
        Assert.Equal(statusEsperado, response.StatusCode);

        string cuerpo = await response.Content.ReadAsStringAsync();
        using JsonDocument doc = JsonDocument.Parse(cuerpo);
        JsonElement root = doc.RootElement;

        Assert.Equal((int)statusEsperado, root.GetProperty("status").GetInt32());
        Assert.Equal(codigoEsperado, root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("detail").GetString()));
    }
}

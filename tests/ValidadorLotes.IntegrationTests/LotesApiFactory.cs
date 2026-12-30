using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace ValidadorLotes.IntegrationTests;

public sealed class LotesApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath;
    private readonly string _fechaProceso;
    private readonly long? _tamanoMaximoArchivoBytes;
    private readonly int? _maximoOrdenesPorLote;

    public LotesApiFactory(
        string fechaProceso = "2027-01-05",
        long? tamanoMaximoArchivoBytes = null,
        int? maximoOrdenesPorLote = null)
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"validador_it_{Guid.NewGuid():N}.db");
        _fechaProceso = fechaProceso;
        _tamanoMaximoArchivoBytes = tamanoMaximoArchivoBytes;
        _maximoOrdenesPorLote = maximoOrdenesPorLote;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_dbPath}");
        builder.UseSetting("Validacion:FechaProceso", _fechaProceso);

        if (_tamanoMaximoArchivoBytes.HasValue)
        {
            builder.UseSetting(
                "Limites:TamanoMaximoArchivoBytes",
                _tamanoMaximoArchivoBytes.Value.ToString());
        }

        if (_maximoOrdenesPorLote.HasValue)
        {
            builder.UseSetting(
                "Limites:MaximoOrdenesPorLote",
                _maximoOrdenesPorLote.Value.ToString());
        }
    }

    public static MultipartFormDataContent CrearFormulario(
        string? idLote,
        byte[]? contenidoArchivo,
        string nombreArchivo = "lote.csv",
        string nombreCampoArchivo = "archivo")
    {
        var form = new MultipartFormDataContent();

        if (idLote is not null)
        {
            form.Add(new StringContent(idLote), "idLote");
        }

        if (contenidoArchivo is not null)
        {
            var fileContent = new ByteArrayContent(contenidoArchivo);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
            form.Add(fileContent, nombreCampoArchivo, nombreArchivo);
        }

        return form;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        SqliteConnection.ClearAllPools();

        string[] candidatos = [_dbPath, $"{_dbPath}-shm", $"{_dbPath}-wal"];
        foreach (string archivo in candidatos)
        {
            try
            {
                if (File.Exists(archivo))
                {
                    File.Delete(archivo);
                }
            }
            catch (IOException)
            {
                // Archivo temporal ya liberado o aun en cierre por el SO.
            }
        }
    }
}

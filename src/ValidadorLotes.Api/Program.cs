using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using ValidadorLotes.Api.Common;
using ValidadorLotes.Api.Features.ObtenerOrdenesLote;
using ValidadorLotes.Api.Features.ObtenerResumenLote;
using ValidadorLotes.Api.Features.ProcesarLote;
using ValidadorLotes.Api.Infrastructure.Csv;
using ValidadorLotes.Api.Infrastructure.Persistence;
using ValidadorLotes.Api.Infrastructure.Tiempo;

var builder = WebApplication.CreateBuilder(args);

long tamanoMaximoArchivo = builder.Configuration.GetValue<long?>(
    $"{LimitesSettings.Seccion}:{nameof(LimitesSettings.TamanoMaximoArchivoBytes)}") ?? 5 * 1024 * 1024;
long overheadMultipart = 65_536;

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = tamanoMaximoArchivo + overheadMultipart;
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = tamanoMaximoArchivo + overheadMultipart;
});

builder.Services.Configure<ValidacionSettings>(builder.Configuration.GetSection(ValidacionSettings.Seccion));
builder.Services.Configure<LimitesSettings>(builder.Configuration.GetSection(LimitesSettings.Seccion));

string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=validador_lotes.db";

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IFechaProcesoProvider, FechaProcesoProvider>();
builder.Services.AddSingleton<ILectorCsvOrdenes, LectorCsvOrdenes>();
builder.Services.AddValidacionDominio();

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions.TryAdd("traceId", context.HttpContext.TraceIdentifier);
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.UseExceptionHandler();

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Cache-Control"] = "no-store";
    context.Response.Headers["Pragma"] = "no-cache";
    await next();
});

app.MapOpenApi();

app.MapProcesarLote();
app.MapObtenerResumenLote();
app.MapObtenerOrdenesLote();

app.Run();

public partial class Program;

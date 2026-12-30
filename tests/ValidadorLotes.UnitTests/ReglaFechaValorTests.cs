using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Validacion.Reglas;

namespace ValidadorLotes.UnitTests;

public class ReglaFechaValorTests
{
    private readonly ReglaFechaValor _regla = new();

    [Theory]
    [InlineData("2027-01-05")]
    [InlineData("2027-01-20")]
    [InlineData("2027-02-04")]
    public void Validar_FechaEnRangoPermitido_NoGeneraErrores(string fecha)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConFechaValor(fecha).Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Empty(motivos);
    }

    [Theory]
    [InlineData("2027-01-04")]
    [InlineData("2026-12-31")]
    public void Validar_FechaAnteriorAProceso_ReportaFechaValorAnterior(string fecha)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConFechaValor(fecha).Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.FechaValorAnterior, motivos[0].Codigo);
    }

    [Theory]
    [InlineData("2027-02-05")]
    [InlineData("2027-12-31")]
    public void Validar_FechaPosteriorATreintaDias_ReportaFechaValorPosterior(string fecha)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConFechaValor(fecha).Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.FechaValorPosterior, motivos[0].Codigo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("05/01/2027")]
    [InlineData("2027-1-5")]
    [InlineData("2027-02-29")]
    [InlineData("2027-04-31")]
    [InlineData("2027-01-05T00:00:00")]
    [InlineData("2027-01-05 10:30:00")]
    [InlineData("no-es-fecha")]
    public void Validar_FormatoInvalidoOFechaImposible_ReportaFechaValorInvalida(string fecha)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConFechaValor(fecha).Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.FechaValorInvalida, motivos[0].Codigo);
    }

    [Fact]
    public void Validar_FechaBisiestaValidaEnRango_NoGeneraErrores()
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConFechaValor("2028-02-29").Build();
        var contexto = OrdenEntradaBuilder.CrearContexto(orden, new DateOnly(2028, 2, 15));

        var motivos = _regla.Validar(contexto).ToList();

        Assert.Empty(motivos);
    }

    [Theory]
    [InlineData("2027-01-14", null)]
    [InlineData("2027-01-15", CodigosErrorValidacion.FechaValorPosterior)]
    [InlineData("2026-12-14", CodigosErrorValidacion.FechaValorAnterior)]
    public void Validar_CruceFinDeAnio_RespetaRangoCalendario(string fechaValor, string? codigoEsperado)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConFechaValor(fechaValor).Build();
        var contexto = OrdenEntradaBuilder.CrearContexto(orden, new DateOnly(2026, 12, 15));

        var motivos = _regla.Validar(contexto).ToList();

        if (codigoEsperado is null)
        {
            Assert.Empty(motivos);
        }
        else
        {
            Assert.Single(motivos);
            Assert.Equal(codigoEsperado, motivos[0].Codigo);
        }
    }

    [Theory]
    [InlineData("2027-03-01", null)]
    [InlineData("2027-03-02", CodigosErrorValidacion.FechaValorPosterior)]
    public void Validar_CruceFebreroNoBisiesto_RespetaRangoTreintaDias(string fechaValor, string? codigoEsperado)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConFechaValor(fechaValor).Build();
        var contexto = OrdenEntradaBuilder.CrearContexto(orden, new DateOnly(2027, 1, 30));

        var motivos = _regla.Validar(contexto).ToList();

        if (codigoEsperado is null)
        {
            Assert.Empty(motivos);
        }
        else
        {
            Assert.Single(motivos);
            Assert.Equal(codigoEsperado, motivos[0].Codigo);
        }
    }

    [Theory]
    [InlineData("2028-03-01", null)]
    [InlineData("2028-03-02", CodigosErrorValidacion.FechaValorPosterior)]
    public void Validar_CruceFebreroBisiesto_RespetaRangoTreintaDias(string fechaValor, string? codigoEsperado)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConFechaValor(fechaValor).Build();
        var contexto = OrdenEntradaBuilder.CrearContexto(orden, new DateOnly(2028, 1, 31));

        var motivos = _regla.Validar(contexto).ToList();

        if (codigoEsperado is null)
        {
            Assert.Empty(motivos);
        }
        else
        {
            Assert.Single(motivos);
            Assert.Equal(codigoEsperado, motivos[0].Codigo);
        }
    }
}

using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Validacion.Reglas;

namespace ValidadorLotes.UnitTests;

public class ReglaMontoTests
{
    private readonly ReglaMonto _regla = new();

    [Theory]
    [InlineData("0.01")]
    [InlineData("1")]
    [InlineData("10.5")]
    [InlineData("10.50")]
    [InlineData("50000.00")]
    [InlineData("50000.01")]
    [InlineData("999999999.99")]
    [InlineData(" 250.75 ")]
    [InlineData("000150.50")]
    public void Validar_MontoValido_NoGeneraErrores(string monto)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConMonto(monto).Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Empty(motivos);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("10,50")]
    [InlineData("1,000.00")]
    [InlineData("1e5")]
    [InlineData("1E2")]
    [InlineData(".50")]
    [InlineData("10.")]
    [InlineData("abc")]
    [InlineData("10.50 USD")]
    [InlineData("+10.00")]
    [InlineData("$100.00")]
    [InlineData("USD 100.00")]
    [InlineData("(100.00)")]
    [InlineData("1.000.00")]
    [InlineData("100 .00")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("99999999999999999999999999999999")]
    public void Validar_FormatoInvalido_ReportaMontoInvalido(string monto)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConMonto(monto).Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.MontoInvalido, motivos[0].Codigo);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.00")]
    [InlineData("-0.00")]
    [InlineData("-0.01")]
    [InlineData("-100.00")]
    public void Validar_MontoNoPositivo_ReportaMontoNoPositivo(string monto)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConMonto(monto).Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.MontoNoPositivo, motivos[0].Codigo);
    }

    [Theory]
    [InlineData("10.123")]
    [InlineData("0.001")]
    [InlineData("10.500")]
    public void Validar_MontoConMasDeDosDecimales_ReportaMontoExcedeDecimales(string monto)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConMonto(monto).Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.MontoExcedeDecimales, motivos[0].Codigo);
    }

    [Theory]
    [InlineData("-10.123")]
    [InlineData("-0.001")]
    [InlineData("0.000")]
    public void Validar_MontoNoPositivoYConExcesoDecimales_ReportaAmbosMotivos(string monto)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConMonto(monto).Build();

        var codigos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden))
            .Select(m => m.Codigo)
            .ToList();

        Assert.Contains(CodigosErrorValidacion.MontoNoPositivo, codigos);
        Assert.Contains(CodigosErrorValidacion.MontoExcedeDecimales, codigos);
        Assert.Equal(2, codigos.Count);
    }
}

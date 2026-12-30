using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Validacion.Reglas;

namespace ValidadorLotes.UnitTests;

public class ReglaCuentasTests
{
    private readonly ReglaCuentas _regla = new();

    [Theory]
    [InlineData("1234567890", "0987654321")]
    [InlineData(" 1234567890 ", " 0987654321 ")]
    [InlineData("0000000001", "0000000002")]
    [InlineData("0000000000", "0000000001")]
    public void Validar_CuentasValidasYDistintas_NoGeneraErrores(string origen, string destino)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder()
            .ConCuentaOrigen(origen)
            .ConCuentaDestino(destino)
            .Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Empty(motivos);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123456789")]
    [InlineData("12345678901")]
    [InlineData("123456789A")]
    [InlineData("12345-6789")]
    [InlineData("12345 6789")]
    [InlineData("١٢٣٤٥٦٧٨٩٠")]
    public void Validar_CuentaOrigenInvalida_ReportaCuentaOrigenInvalida(string origen)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder()
            .ConCuentaOrigen(origen)
            .Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.CuentaOrigenInvalida, motivos[0].Codigo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123456789")]
    [InlineData("12345678901")]
    [InlineData("123456789A")]
    [InlineData("12345-6789")]
    [InlineData("12345 6789")]
    [InlineData("١٢٣٤٥٦٧٨٩٠")]
    public void Validar_CuentaDestinoInvalida_ReportaCuentaDestinoInvalida(string destino)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder()
            .ConCuentaDestino(destino)
            .Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.CuentaDestinoInvalida, motivos[0].Codigo);
    }

    [Fact]
    public void Validar_CuentasValidasEIguales_ReportaSoloCuentasIguales()
    {
        OrdenEntrada orden = new OrdenEntradaBuilder()
            .ConCuentaOrigen("1234567890")
            .ConCuentaDestino("1234567890")
            .Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.CuentasIguales, motivos[0].Codigo);
    }

    [Fact]
    public void Validar_CuentasInvalidasEIguales_ReportaLosTresErrores()
    {
        OrdenEntrada orden = new OrdenEntradaBuilder()
            .ConCuentaOrigen("12345")
            .ConCuentaDestino("12345")
            .Build();

        var codigos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden))
            .Select(m => m.Codigo)
            .ToList();

        Assert.Contains(CodigosErrorValidacion.CuentaOrigenInvalida, codigos);
        Assert.Contains(CodigosErrorValidacion.CuentaDestinoInvalida, codigos);
        Assert.Contains(CodigosErrorValidacion.CuentasIguales, codigos);
        Assert.Equal(3, codigos.Count);
    }

    [Fact]
    public void Validar_AmbasCuentasVacias_NoReportaCuentasIguales()
    {
        OrdenEntrada orden = new OrdenEntradaBuilder()
            .ConCuentaOrigen("")
            .ConCuentaDestino("   ")
            .Build();

        var codigos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden))
            .Select(m => m.Codigo)
            .ToList();

        Assert.Contains(CodigosErrorValidacion.CuentaOrigenInvalida, codigos);
        Assert.Contains(CodigosErrorValidacion.CuentaDestinoInvalida, codigos);
        Assert.DoesNotContain(CodigosErrorValidacion.CuentasIguales, codigos);
    }
}

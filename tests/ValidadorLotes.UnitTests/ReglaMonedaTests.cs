using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Validacion.Reglas;

namespace ValidadorLotes.UnitTests;

public class ReglaMonedaTests
{
    private readonly ReglaMoneda _regla = new();

    [Theory]
    [InlineData("USD")]
    [InlineData(" USD ")]
    public void Validar_MonedaUsd_NoGeneraErrores(string moneda)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConMoneda(moneda).Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Empty(motivos);
    }

    [Theory]
    [InlineData("usd")]
    [InlineData("Usd")]
    [InlineData("EUR")]
    [InlineData("PEN")]
    [InlineData("COP")]
    [InlineData("")]
    [InlineData("   ")]
    public void Validar_MonedaNoPermitida_ReportaMonedaInvalida(string moneda)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConMoneda(moneda).Build();

        var motivos = _regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.MonedaInvalida, motivos[0].Codigo);
    }
}

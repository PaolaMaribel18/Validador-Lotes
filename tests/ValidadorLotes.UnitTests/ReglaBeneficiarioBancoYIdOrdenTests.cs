using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Validacion.Reglas;

namespace ValidadorLotes.UnitTests;

public class ReglaBeneficiarioBancoYIdOrdenTests
{
    private readonly ReglaBeneficiario _reglaBeneficiario = new();
    private readonly ReglaBancoDestino _reglaBanco = new();
    private readonly ReglaIdOrden _reglaIdOrden = new();

    [Fact]
    public void ReglaBeneficiario_LongitudExacta100_NoGeneraErrores()
    {
        string nombre = new('A', 100);
        OrdenEntrada orden = new OrdenEntradaBuilder().ConBeneficiario($"  {nombre}  ").Build();

        var motivos = _reglaBeneficiario.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Empty(motivos);
    }

    [Theory]
    [InlineData("COMERCIAL PEÑA & O'CONNOR, S.A. - CIA. LTDA.")]
    [InlineData("JOSÉ MARÍA NÚÑEZ GÜEMES")]
    public void ReglaBeneficiario_CaracteresLatinoamericanosYComas_NoGeneraErrores(string nombre)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConBeneficiario(nombre).Build();

        var motivos = _reglaBeneficiario.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Empty(motivos);
    }

    [Fact]
    public void ReglaBeneficiario_CienCaracteresConTildes_NoGeneraErrores()
    {
        string nombre = new('Á', 100);
        OrdenEntrada orden = new OrdenEntradaBuilder().ConBeneficiario(nombre).Build();

        var motivos = _reglaBeneficiario.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Empty(motivos);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ReglaBeneficiario_VacioOEspacios_ReportaBeneficiarioRequerido(string beneficiario)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConBeneficiario(beneficiario).Build();

        var motivos = _reglaBeneficiario.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.BeneficiarioRequerido, motivos[0].Codigo);
    }

    [Fact]
    public void ReglaBeneficiario_Longitud101_ReportaBeneficiarioExcedeLongitud()
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConBeneficiario(new string('A', 101)).Build();

        var motivos = _reglaBeneficiario.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.BeneficiarioExcedeLongitud, motivos[0].Codigo);
    }

    [Theory]
    [InlineData("B001")]
    [InlineData("pich")]
    [InlineData("0010")]
    public void ReglaBancoDestino_CuatroAlfanumericosAscii_NoGeneraErrores(string banco)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConBancoDestino(banco).Build();

        var motivos = _reglaBanco.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Empty(motivos);
    }

    [Theory]
    [InlineData("")]
    [InlineData("B01")]
    [InlineData("B0001")]
    [InlineData("B-01")]
    [InlineData("BÑ01")]
    public void ReglaBancoDestino_Invalido_ReportaBancoDestinoInvalido(string banco)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConBancoDestino(banco).Build();

        var motivos = _reglaBanco.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.BancoDestinoInvalido, motivos[0].Codigo);
    }

    [Fact]
    public void ReglaIdOrden_Valido_NoGeneraErrores()
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConIdOrden("ORD-001").Build();

        var motivos = _reglaIdOrden.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Empty(motivos);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ReglaIdOrden_Vacio_ReportaIdOrdenRequerido(string idOrden)
    {
        OrdenEntrada orden = new OrdenEntradaBuilder().ConIdOrden(idOrden).Build();

        var motivos = _reglaIdOrden.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.IdOrdenRequerido, motivos[0].Codigo);
    }
}

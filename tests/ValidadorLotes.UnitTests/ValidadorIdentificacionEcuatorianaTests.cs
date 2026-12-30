using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Identificacion;
using ValidadorLotes.Domain.Validacion.Reglas;

namespace ValidadorLotes.UnitTests;

public class ValidadorIdentificacionEcuatorianaTests
{
    [Theory]
    [InlineData("1710034065")]
    [InlineData("1713175071")]
    [InlineData("0102030400")]
    [InlineData("3000000012")]
    [InlineData("2450000019")]
    [InlineData(" 1710034065 ")]
    public void EsValida_CedulasValidas_RetornaTrue(string cedula)
    {
        Assert.True(ValidadorIdentificacionEcuatoriana.EsCedulaValida(cedula));
        Assert.True(ValidadorIdentificacionEcuatoriana.EsValida(cedula));
    }

    [Theory]
    [InlineData("1710034065001")]
    [InlineData("0102030400001")]
    [InlineData("1790016919001")]
    [InlineData("0990020000001")]
    [InlineData("1790000001001")]
    [InlineData("1760001550001")]
    [InlineData(" 1790016919001 ")]
    public void EsValida_RucValidosDeLosTresTiposSri_RetornaTrue(string ruc)
    {
        Assert.True(ValidadorIdentificacionEcuatoriana.EsRucValido(ruc));
        Assert.True(ValidadorIdentificacionEcuatoriana.EsValida(ruc));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("171003406")]
    [InlineData("17100340650")]
    [InlineData("171003406500")]
    [InlineData("171003406A")]
    [InlineData("١٧١٠٠٣٤٠٦٥")]
    [InlineData("0010034065")]
    [InlineData("2510034065")]
    [InlineData("2910034065")]
    [InlineData("3110034065")]
    [InlineData("1760034065")]
    [InlineData("1790034065")]
    [InlineData("1710034064")]
    [InlineData("1710034065002")]
    [InlineData("1710034064001")]
    [InlineData("1790016918001")]
    [InlineData("1790000010001")]
    [InlineData("1790000011001")]
    [InlineData("1760001551001")]
    [InlineData("1760001540001")]
    [InlineData("1770016919001")]
    [InlineData("1780016919001")]
    [InlineData("0000000000")]
    [InlineData("171003406-5")]
    [InlineData("1790016919-001")]
    [InlineData("17100 34065")]
    [InlineData("102030400")]
    [InlineData("1790016919002")]
    [InlineData("1760001550002")]
    [InlineData("1710034065000")]
    public void EsValida_IdentificacionesInvalidas_RetornaFalse(string identificacion)
    {
        Assert.False(ValidadorIdentificacionEcuatoriana.EsValida(identificacion));
    }

    [Fact]
    public void ReglaIdentificacion_ConValorInvalido_ReportaIdentificacionInvalida()
    {
        var regla = new ReglaIdentificacion();
        OrdenEntrada orden = new OrdenEntradaBuilder().ConIdentificacion("1710034064").Build();

        var motivos = regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.IdentificacionInvalida, motivos[0].Codigo);
    }
}

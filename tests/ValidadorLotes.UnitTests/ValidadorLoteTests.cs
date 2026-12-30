using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Validacion;

namespace ValidadorLotes.UnitTests;

public class ValidadorLoteTests
{
    private static readonly DateOnly FechaProceso = OrdenEntradaBuilder.FechaProcesoDefecto;
    private static readonly DateTimeOffset ProcesadoEnUtc = new(2027, 1, 5, 15, 0, 0, TimeSpan.Zero);

    private static ValidadorLote CrearValidadorPorDefecto(OpcionesValidacion? opciones = null) =>
        new(ValidadorLote.CrearReglasPorDefecto(), opciones);

    [Theory]
    [InlineData("50000.00", EstadoOrden.VALIDA)]
    [InlineData("50000.01", EstadoOrden.REQUIERE_APROBACION)]
    public void Validar_FronteraMontoAprobacion_ClasificaCorrectamente(string monto, EstadoOrden estadoEsperado)
    {
        var validador = CrearValidadorPorDefecto();
        var orden = new OrdenEntradaBuilder().ConMonto(monto).Build();

        ResultadoValidacionLote resultado = validador.Validar("LOTE-1", [orden], FechaProceso, ProcesadoEnUtc);

        OrdenEvaluada evaluada = Assert.Single(resultado.Ordenes);
        Assert.Equal(estadoEsperado, evaluada.Estado);
        Assert.Empty(evaluada.MotivosRechazo);
    }

    [Fact]
    public void Validar_MontoMayorAlLimiteConOtroError_QuedaRechazada()
    {
        var validador = CrearValidadorPorDefecto();
        var orden = new OrdenEntradaBuilder()
            .ConMonto("65000.00")
            .ConMoneda("EUR")
            .Build();

        ResultadoValidacionLote resultado = validador.Validar("LOTE-2", [orden], FechaProceso, ProcesadoEnUtc);

        OrdenEvaluada evaluada = Assert.Single(resultado.Ordenes);
        Assert.Equal(EstadoOrden.RECHAZADA, evaluada.Estado);
        Assert.Single(evaluada.MotivosRechazo);
        Assert.Equal(CodigosErrorValidacion.MonedaInvalida, evaluada.MotivosRechazo[0].Codigo);
    }

    [Fact]
    public void Validar_IdOrdenDuplicado_PrimeraValidaYSegundaRechazadaComoDuplicada()
    {
        var validador = CrearValidadorPorDefecto();
        var primera = new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("ORD-DUP").Build();
        var segunda = new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("ORD-DUP").Build();

        ResultadoValidacionLote resultado = validador.Validar("LOTE-3", [primera, segunda], FechaProceso, ProcesadoEnUtc);

        Assert.Equal(EstadoOrden.VALIDA, resultado.Ordenes[0].Estado);
        Assert.Equal(EstadoOrden.RECHAZADA, resultado.Ordenes[1].Estado);
        Assert.Single(resultado.Ordenes[1].MotivosRechazo);
        Assert.Equal(CodigosErrorValidacion.IdOrdenDuplicado, resultado.Ordenes[1].MotivosRechazo[0].Codigo);
    }

    [Fact]
    public void Validar_IdOrdenDuplicadoConPrimeraRechazada_SegundaAcumulaDuplicadoYSusPropiosErrores()
    {
        var validador = CrearValidadorPorDefecto();
        var primera = new OrdenEntradaBuilder()
            .ConNumeroLinea(2)
            .ConIdOrden("ORD-DUP")
            .ConMoneda("EUR")
            .Build();
        var segunda = new OrdenEntradaBuilder()
            .ConNumeroLinea(3)
            .ConIdOrden("ORD-DUP")
            .ConMonto("-25.00")
            .Build();

        ResultadoValidacionLote resultado = validador.Validar("LOTE-4", [primera, segunda], FechaProceso, ProcesadoEnUtc);

        Assert.Equal(EstadoOrden.RECHAZADA, resultado.Ordenes[0].Estado);
        Assert.Equal(EstadoOrden.RECHAZADA, resultado.Ordenes[1].Estado);

        var codigosSegunda = resultado.Ordenes[1].MotivosRechazo.Select(m => m.Codigo).ToList();
        Assert.Contains(CodigosErrorValidacion.IdOrdenDuplicado, codigosSegunda);
        Assert.Contains(CodigosErrorValidacion.MontoNoPositivo, codigosSegunda);
        Assert.Equal(2, codigosSegunda.Count);
    }

    [Fact]
    public void Validar_DosOrdenesConIdOrdenVacio_NoReportaDuplicado()
    {
        var validador = CrearValidadorPorDefecto();
        var primera = new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("").Build();
        var segunda = new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("   ").Build();

        ResultadoValidacionLote resultado = validador.Validar("LOTE-5", [primera, segunda], FechaProceso, ProcesadoEnUtc);

        foreach (OrdenEvaluada evaluada in resultado.Ordenes)
        {
            Assert.Equal(EstadoOrden.RECHAZADA, evaluada.Estado);
            var codigos = evaluada.MotivosRechazo.Select(m => m.Codigo).ToList();
            Assert.Contains(CodigosErrorValidacion.IdOrdenRequerido, codigos);
            Assert.DoesNotContain(CodigosErrorValidacion.IdOrdenDuplicado, codigos);
        }
    }

    [Fact]
    public void Validar_OrdenConMultiplesErrores_RegistraTodosLosMotivos()
    {
        var validador = CrearValidadorPorDefecto();
        var orden = new OrdenEntradaBuilder()
            .ConCuentaOrigen("12345")
            .ConCuentaDestino("12345")
            .ConBancoDestino("B1")
            .ConMonto("-5.123")
            .ConMoneda("EUR")
            .ConFechaValor("2027-01-01")
            .ConIdentificacion("9999999999")
            .ConBeneficiario("")
            .Build();

        ResultadoValidacionLote resultado = validador.Validar("LOTE-6", [orden], FechaProceso, ProcesadoEnUtc);

        OrdenEvaluada evaluada = Assert.Single(resultado.Ordenes);
        Assert.Equal(EstadoOrden.RECHAZADA, evaluada.Estado);

        var codigos = evaluada.MotivosRechazo.Select(m => m.Codigo).ToHashSet(StringComparer.Ordinal);
        string[] esperados =
        [
            CodigosErrorValidacion.CuentaOrigenInvalida,
            CodigosErrorValidacion.CuentaDestinoInvalida,
            CodigosErrorValidacion.CuentasIguales,
            CodigosErrorValidacion.BancoDestinoInvalido,
            CodigosErrorValidacion.MontoNoPositivo,
            CodigosErrorValidacion.MontoExcedeDecimales,
            CodigosErrorValidacion.MonedaInvalida,
            CodigosErrorValidacion.FechaValorAnterior,
            CodigosErrorValidacion.IdentificacionInvalida,
            CodigosErrorValidacion.BeneficiarioRequerido
        ];

        foreach (string esperado in esperados)
        {
            Assert.Contains(esperado, codigos);
        }
    }

    [Fact]
    public void Validar_ResumenFinanciero_UsaDecimalExactoYSoloAgrupaValidas()
    {
        var validador = CrearValidadorPorDefecto();
        OrdenEntrada[] ordenes =
        [
            new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("O1").ConBancoDestino("b001").ConMonto("0.10").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("O2").ConBancoDestino("B001").ConMonto("0.20").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(4).ConIdOrden("O3").ConBancoDestino("B002").ConMonto("0.30").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(5).ConIdOrden("O4").ConBancoDestino("B001").ConMonto("60000.00").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(6).ConIdOrden("O5").ConBancoDestino("B002").ConMonto("500.00").ConMoneda("EUR").Build()
        ];

        ResumenLote resumen = validador.Validar("LOTE-7", ordenes, FechaProceso, ProcesadoEnUtc).Resumen;

        Assert.Equal(5, resumen.TotalOrdenes);
        Assert.Equal(3, resumen.CantidadValidas);
        Assert.Equal(1, resumen.CantidadRequiereAprobacion);
        Assert.Equal(1, resumen.CantidadRechazadas);
        Assert.Equal(0.60m, resumen.MontoTotalValido);
        Assert.Equal(60_000.00m, resumen.MontoTotalRequiereAprobacion);

        Assert.Equal(2, resumen.MontoValidoPorBanco.Count);
        Assert.Equal(new MontoPorBanco("B001", 2, 0.30m), resumen.MontoValidoPorBanco[0]);
        Assert.Equal(new MontoPorBanco("B002", 1, 0.30m), resumen.MontoValidoPorBanco[1]);
    }

    [Fact]
    public void Validar_ConReglaYOpcionesPersonalizadas_PermiteExtenderElMotor()
    {
        var opciones = new OpcionesValidacion { MontoLimiteAprobacion = 100.00m };
        var reglas = ValidadorLote.CrearReglasPorDefecto().Append(new ReglaBancoBloqueadoPrueba("B999"));
        var validador = new ValidadorLote(reglas, opciones);

        var bloqueada = new OrdenEntradaBuilder().ConIdOrden("O1").ConBancoDestino("B999").ConMonto("50.00").Build();
        var requiereAprobacion = new OrdenEntradaBuilder().ConIdOrden("O2").ConBancoDestino("B001").ConMonto("100.01").Build();

        ResultadoValidacionLote resultado = validador.Validar("LOTE-8", [bloqueada, requiereAprobacion], FechaProceso, ProcesadoEnUtc);

        Assert.Equal(EstadoOrden.RECHAZADA, resultado.Ordenes[0].Estado);
        Assert.Equal("BANCO_BLOQUEADO", resultado.Ordenes[0].MotivosRechazo[0].Codigo);
        Assert.Equal(EstadoOrden.REQUIERE_APROBACION, resultado.Ordenes[1].Estado);
    }

    private sealed class ReglaBancoBloqueadoPrueba(string bancoBloqueado) : IReglaValidacionOrden
    {
        public IEnumerable<MotivoRechazo> Validar(ContextoValidacionOrden contexto)
        {
            if (string.Equals(contexto.Orden.BancoDestino?.Trim(), bancoBloqueado, StringComparison.OrdinalIgnoreCase))
            {
                yield return new MotivoRechazo("BANCO_BLOQUEADO", "Banco bloqueado para pruebas.");
            }
        }
    }
}

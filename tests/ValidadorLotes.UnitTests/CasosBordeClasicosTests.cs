using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Identificacion;
using ValidadorLotes.Domain.Validacion;
using ValidadorLotes.Domain.Validacion.Reglas;

namespace ValidadorLotes.UnitTests;

public class CasosBordeClasicosTests
{
    private static readonly DateOnly FechaProceso = OrdenEntradaBuilder.FechaProcesoDefecto;
    private static readonly DateTimeOffset ProcesadoEnUtc = new(2027, 1, 5, 15, 0, 0, TimeSpan.Zero);

    private static ValidadorLote CrearValidador() =>
        new(ValidadorLote.CrearReglasPorDefecto());

    // 1. Contratos defensivos y nulos

    [Fact]
    public void Constructor_ReglasNulas_LanzaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ValidadorLote(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validar_IdLoteNuloOVacio_LanzaArgumentException(string? idLote)
    {
        var validador = CrearValidador();

        Assert.ThrowsAny<ArgumentException>(() =>
            validador.Validar(idLote!, [], FechaProceso, ProcesadoEnUtc));
    }

    [Fact]
    public void Validar_ColeccionOrdenesNula_LanzaArgumentNullException()
    {
        var validador = CrearValidador();

        Assert.Throws<ArgumentNullException>(() =>
            validador.Validar("LOTE-NULL", null!, FechaProceso, ProcesadoEnUtc));
    }

    [Fact]
    public void ValidadorIdentificacion_EntradasNulas_RetornaFalseSinExcepcion()
    {
        Assert.False(ValidadorIdentificacionEcuatoriana.EsValida(null));
        Assert.False(ValidadorIdentificacionEcuatoriana.EsCedulaValida(null));
        Assert.False(ValidadorIdentificacionEcuatoriana.EsRucValido(null));
    }

    [Fact]
    public void Parsers_EntradasNulas_RetornanInvalidoSinExcepcion()
    {
        ResultadoParseoMonto monto = ParserMonto.IntentarParsear(null);
        Assert.False(monto.EsFormatoValido);
        Assert.Null(monto.Valor);
        Assert.Equal(0, monto.CantidadDecimales);

        Assert.False(ParserFechaValor.IntentarParsear(null, out _));
    }

    [Fact]
    public void Validar_OrdenConTodosLosCamposNulos_NoLanzaExcepcionYAcumulaNueveErrores()
    {
        var validador = CrearValidador();
        var orden = new OrdenEntrada(
            NumeroLinea: 2,
            IdOrden: null!,
            CuentaOrigen: null!,
            CuentaDestino: null!,
            BancoDestino: null!,
            MontoRaw: null!,
            Moneda: null!,
            FechaValorRaw: null!,
            Beneficiario: null!,
            Identificacion: null!);

        ResultadoValidacionLote resultado = validador.Validar("LOTE-CAMPOS-NULL", [orden], FechaProceso, ProcesadoEnUtc);

        OrdenEvaluada evaluada = Assert.Single(resultado.Ordenes);
        Assert.Equal(EstadoOrden.RECHAZADA, evaluada.Estado);

        var codigos = evaluada.MotivosRechazo.Select(m => m.Codigo).ToHashSet(StringComparer.Ordinal);
        string[] esperados =
        [
            CodigosErrorValidacion.IdOrdenRequerido,
            CodigosErrorValidacion.CuentaOrigenInvalida,
            CodigosErrorValidacion.CuentaDestinoInvalida,
            CodigosErrorValidacion.BancoDestinoInvalido,
            CodigosErrorValidacion.MontoInvalido,
            CodigosErrorValidacion.MonedaInvalida,
            CodigosErrorValidacion.FechaValorInvalida,
            CodigosErrorValidacion.IdentificacionInvalida,
            CodigosErrorValidacion.BeneficiarioRequerido
        ];

        Assert.Equal(esperados.Length, codigos.Count);
        foreach (string esperado in esperados)
        {
            Assert.Contains(esperado, codigos);
        }
    }

    // 2. Cardinalidad (N = 0, N = 1) y normalización de lote

    [Fact]
    public void Validar_LoteVacio_RetornaResumenEnCero()
    {
        var validador = CrearValidador();

        ResultadoValidacionLote resultado = validador.Validar("LOTE-0", [], FechaProceso, ProcesadoEnUtc);

        Assert.Empty(resultado.Ordenes);
        Assert.Equal("LOTE-0", resultado.Resumen.IdLote);
        Assert.False(resultado.Resumen.YaExistia);
        Assert.Equal(0, resultado.Resumen.TotalOrdenes);
        Assert.Equal(0, resultado.Resumen.CantidadValidas);
        Assert.Equal(0, resultado.Resumen.CantidadRechazadas);
        Assert.Equal(0, resultado.Resumen.CantidadRequiereAprobacion);
        Assert.Equal(0m, resultado.Resumen.MontoTotalValido);
        Assert.Equal(0m, resultado.Resumen.MontoTotalRequiereAprobacion);
        Assert.Empty(resultado.Resumen.MontoValidoPorBanco);
    }

    [Fact]
    public void Validar_LoteConUnaSolaOrdenValida_CalculaResumenExacto()
    {
        var validador = CrearValidador();
        var orden = new OrdenEntradaBuilder().ConBancoDestino("B001").ConMonto("123.45").Build();

        ResultadoValidacionLote resultado = validador.Validar("LOTE-1", [orden], FechaProceso, ProcesadoEnUtc);

        Assert.Single(resultado.Ordenes);
        Assert.Equal(1, resultado.Resumen.TotalOrdenes);
        Assert.Equal(1, resultado.Resumen.CantidadValidas);
        Assert.Equal(123.45m, resultado.Resumen.MontoTotalValido);
        Assert.Equal([new MontoPorBanco("B001", 1, 123.45m)], resultado.Resumen.MontoValidoPorBanco);
    }

    [Fact]
    public void Validar_IdLoteConEspaciosExternos_QuedaRecortadoEnResumen()
    {
        var validador = CrearValidador();

        ResumenLote resumen = validador.Validar("  LOTE-001  ", [], FechaProceso, ProcesadoEnUtc).Resumen;

        Assert.Equal("LOTE-001", resumen.IdLote);
    }

    [Fact]
    public void Validar_BancosDesordenados_ResumenOrdenaAlfabeticamente()
    {
        var validador = CrearValidador();
        OrdenEntrada[] ordenes =
        [
            new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("O1").ConBancoDestino("Z999").ConMonto("10.00").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("O2").ConBancoDestino("A001").ConMonto("20.00").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(4).ConIdOrden("O3").ConBancoDestino("M500").ConMonto("30.00").Build()
        ];

        ResumenLote resumen = validador.Validar("LOTE-ORD-BANCOS", ordenes, FechaProceso, ProcesadoEnUtc).Resumen;

        Assert.Equal(
            ["A001", "M500", "Z999"],
            resumen.MontoValidoPorBanco.Select(b => b.BancoDestino).ToArray());
    }

    // 3. Análisis de Valores Límite (BVA — N-1, N, N+1)

    [Theory]
    [InlineData(1, null)]
    [InlineData(99, null)]
    [InlineData(100, null)]
    [InlineData(101, CodigosErrorValidacion.BeneficiarioExcedeLongitud)]
    public void ReglaBeneficiario_ValoresLimiteLongitud_ClasificaCorrectamente(int longitud, string? codigoEsperado)
    {
        var regla = new ReglaBeneficiario();
        var orden = new OrdenEntradaBuilder().ConBeneficiario(new string('X', longitud)).Build();

        var motivos = regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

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

    [Fact]
    public void Validar_BancoDestinoConEspaciosExternos_EsValidoYSeNormaliza()
    {
        var validador = CrearValidador();
        var orden = new OrdenEntradaBuilder().ConBancoDestino(" b001 ").ConMonto("50.00").Build();

        ResultadoValidacionLote resultado = validador.Validar("LOTE-BANCO-TRIM", [orden], FechaProceso, ProcesadoEnUtc);

        Assert.Equal(EstadoOrden.VALIDA, resultado.Ordenes[0].Estado);
        Assert.Equal("B001", resultado.Ordenes[0].BancoDestino);
        Assert.Equal("B001", resultado.Resumen.MontoValidoPorBanco[0].BancoDestino);
    }

    [Theory]
    [InlineData("49999.99", EstadoOrden.VALIDA)]
    [InlineData("50000.00", EstadoOrden.VALIDA)]
    [InlineData("50000.01", EstadoOrden.REQUIERE_APROBACION)]
    public void Validar_ValoresLimiteUmbralAprobacion_ClasificaCorrectamente(string monto, EstadoOrden esperado)
    {
        var validador = CrearValidador();
        var orden = new OrdenEntradaBuilder().ConMonto(monto).Build();

        OrdenEvaluada evaluada = Assert.Single(
            validador.Validar("LOTE-BVA-MONTO", [orden], FechaProceso, ProcesadoEnUtc).Ordenes);

        Assert.Equal(esperado, evaluada.Estado);
    }

    [Fact]
    public void Validar_MontoIgualADecimalMaxValue_RequiereAprobacionSinOverflow()
    {
        var validador = CrearValidador();
        var orden = new OrdenEntradaBuilder()
            .ConMonto("79228162514264337593543950335")
            .Build();

        ResultadoValidacionLote resultado = validador.Validar("LOTE-DEC-MAX", [orden], FechaProceso, ProcesadoEnUtc);

        OrdenEvaluada evaluada = Assert.Single(resultado.Ordenes);
        Assert.Equal(EstadoOrden.REQUIERE_APROBACION, evaluada.Estado);
        Assert.Equal(decimal.MaxValue, evaluada.Monto);
        Assert.Equal(decimal.MaxValue, resultado.Resumen.MontoTotalRequiereAprobacion);
    }

    [Fact]
    public void Validar_MontoMayorADecimalMaxValue_RechazaComoMontoInvalidoSinOverflow()
    {
        var validador = CrearValidador();
        var orden = new OrdenEntradaBuilder()
            .ConMonto("79228162514264337593543950336")
            .Build();

        OrdenEvaluada evaluada = Assert.Single(
            validador.Validar("LOTE-DEC-OVERFLOW", [orden], FechaProceso, ProcesadoEnUtc).Ordenes);

        Assert.Equal(EstadoOrden.RECHAZADA, evaluada.Estado);
        Assert.Null(evaluada.Monto);
        Assert.Contains(evaluada.MotivosRechazo, m => m.Codigo == CodigosErrorValidacion.MontoInvalido);
    }

    [Fact]
    public void Validar_RepresentacionesEquivalentesDeMonto_SumanExactamente()
    {
        var validador = CrearValidador();
        OrdenEntrada[] ordenes =
        [
            new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("O1").ConMonto("10").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("O2").ConMonto("10.5").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(4).ConIdOrden("O3").ConMonto("10.50").Build()
        ];

        ResumenLote resumen = validador.Validar("LOTE-EQUIV", ordenes, FechaProceso, ProcesadoEnUtc).Resumen;

        Assert.Equal(3, resumen.CantidadValidas);
        Assert.Equal(31.00m, resumen.MontoTotalValido);
    }

    [Fact]
    public void ValidadorIdentificacion_LongitudCatorce_RetornaFalse()
    {
        Assert.False(ValidadorIdentificacionEcuatoriana.EsValida("17100340650010"));
    }

    [Theory]
    [InlineData("2027-00-10")]
    [InlineData("2027-13-01")]
    [InlineData("2027-01-00")]
    [InlineData("2027-01-32")]
    [InlineData("0000-01-01")]
    public void ReglaFechaValor_FechasCalendarioImposibles_ReportaFechaValorInvalida(string fecha)
    {
        var regla = new ReglaFechaValor();
        var orden = new OrdenEntradaBuilder().ConFechaValor(fecha).Build();

        var motivos = regla.Validar(OrdenEntradaBuilder.CrearContexto(orden)).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.FechaValorInvalida, motivos[0].Codigo);
    }

    [Fact]
    public void ReglaFechaValor_AnioSecularNoBisiesto2100_RechazaFebrero29()
    {
        var regla = new ReglaFechaValor();
        var orden = new OrdenEntradaBuilder().ConFechaValor("2100-02-29").Build();
        var contexto = OrdenEntradaBuilder.CrearContexto(orden, new DateOnly(2100, 2, 15));

        var motivos = regla.Validar(contexto).ToList();

        Assert.Single(motivos);
        Assert.Equal(CodigosErrorValidacion.FechaValorInvalida, motivos[0].Codigo);
    }

    [Fact]
    public void ReglaFechaValor_AnioSecularBisiesto2000_AceptaFebrero29()
    {
        var regla = new ReglaFechaValor();
        var orden = new OrdenEntradaBuilder().ConFechaValor("2000-02-29").Build();
        var contexto = OrdenEntradaBuilder.CrearContexto(orden, new DateOnly(2000, 2, 15));

        var motivos = regla.Validar(contexto).ToList();

        Assert.Empty(motivos);
    }

    // 4. Caracteres de control / whitespace no convencional

    [Fact]
    public void Validar_CamposConCaracteresDeControlWhitespace_SeTratanComoVaciosOInvalidos()
    {
        var validador = CrearValidador();
        var orden = new OrdenEntradaBuilder()
            .ConIdOrden("\t\r\n")
            .ConBeneficiario("\t\r\n")
            .ConMoneda("\t\r\n")
            .ConMonto("\t\r\n")
            .Build();

        OrdenEvaluada evaluada = Assert.Single(
            validador.Validar("LOTE-WS", [orden], FechaProceso, ProcesadoEnUtc).Ordenes);

        Assert.Equal(EstadoOrden.RECHAZADA, evaluada.Estado);
        var codigos = evaluada.MotivosRechazo.Select(m => m.Codigo).ToHashSet(StringComparer.Ordinal);
        Assert.Contains(CodigosErrorValidacion.IdOrdenRequerido, codigos);
        Assert.Contains(CodigosErrorValidacion.BeneficiarioRequerido, codigos);
        Assert.Contains(CodigosErrorValidacion.MonedaInvalida, codigos);
        Assert.Contains(CodigosErrorValidacion.MontoInvalido, codigos);
    }
}

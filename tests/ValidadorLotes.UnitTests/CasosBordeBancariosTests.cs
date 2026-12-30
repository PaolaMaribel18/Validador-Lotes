using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Validacion;

namespace ValidadorLotes.UnitTests;

public class CasosBordeBancariosTests
{
    private static readonly DateOnly FechaProceso = OrdenEntradaBuilder.FechaProcesoDefecto;
    private static readonly DateTimeOffset ProcesadoEnUtc = new(2027, 1, 5, 15, 0, 0, TimeSpan.Zero);

    private static ValidadorLote CrearValidador() =>
        new(ValidadorLote.CrearReglasPorDefecto());

    [Fact]
    public void Validar_CienOrdenesConCentavos_NoPresentaDerivaDePrecision()
    {
        var validador = CrearValidador();
        IEnumerable<OrdenEntrada> ordenes = Enumerable.Range(1, 100)
            .Select(i => new OrdenEntradaBuilder()
                .ConNumeroLinea(i + 1)
                .ConIdOrden($"ORD-{i:D3}")
                .ConMonto("0.07")
                .Build());

        ResumenLote resumen = validador.Validar("LOTE-PREC-1", ordenes, FechaProceso, ProcesadoEnUtc).Resumen;

        Assert.Equal(100, resumen.CantidadValidas);
        Assert.Equal(7.00m, resumen.MontoTotalValido);
    }

    [Fact]
    public void Validar_SumaDeCentavosYMontosGrandes_EsExactaEnDecimal()
    {
        var validador = CrearValidador();
        OrdenEntrada[] ordenes =
        [
            new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("O1").ConMonto("19.99").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("O2").ConMonto("0.01").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(4).ConIdOrden("O3").ConMonto("49999.99").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(5).ConIdOrden("O4").ConMonto("50000.00").Build()
        ];

        ResumenLote resumen = validador.Validar("LOTE-PREC-2", ordenes, FechaProceso, ProcesadoEnUtc).Resumen;

        Assert.Equal(4, resumen.CantidadValidas);
        Assert.Equal(100_019.99m, resumen.MontoTotalValido);
    }

    [Fact]
    public void Validar_IdOrdenTriplicado_SoloPrimeraEsValida()
    {
        var validador = CrearValidador();
        OrdenEntrada[] ordenes =
        [
            new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("ORD-TRI").ConMonto("100.00").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("ORD-TRI").ConMonto("100.00").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(4).ConIdOrden("ORD-TRI").ConMonto("100.00").Build()
        ];

        ResultadoValidacionLote resultado = validador.Validar("LOTE-TRI", ordenes, FechaProceso, ProcesadoEnUtc);

        Assert.Equal(EstadoOrden.VALIDA, resultado.Ordenes[0].Estado);
        Assert.Equal(EstadoOrden.RECHAZADA, resultado.Ordenes[1].Estado);
        Assert.Equal(EstadoOrden.RECHAZADA, resultado.Ordenes[2].Estado);
        Assert.Equal(CodigosErrorValidacion.IdOrdenDuplicado, resultado.Ordenes[1].MotivosRechazo[0].Codigo);
        Assert.Equal(CodigosErrorValidacion.IdOrdenDuplicado, resultado.Ordenes[2].MotivosRechazo[0].Codigo);
        Assert.Equal(100.00m, resultado.Resumen.MontoTotalValido);
    }

    [Fact]
    public void Validar_IdOrdenDuplicadoConEspaciosExternos_DetectaDuplicado()
    {
        var validador = CrearValidador();
        OrdenEntrada[] ordenes =
        [
            new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("ORD-001").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("  ORD-001  ").Build()
        ];

        ResultadoValidacionLote resultado = validador.Validar("LOTE-ESP", ordenes, FechaProceso, ProcesadoEnUtc);

        Assert.Equal(EstadoOrden.VALIDA, resultado.Ordenes[0].Estado);
        Assert.Equal(EstadoOrden.RECHAZADA, resultado.Ordenes[1].Estado);
        Assert.Contains(resultado.Ordenes[1].MotivosRechazo, m => m.Codigo == CodigosErrorValidacion.IdOrdenDuplicado);
    }

    [Fact]
    public void Validar_DuplicadoSobreOrdenAltoMonto_NoDuplicaMontoRequiereAprobacion()
    {
        var validador = CrearValidador();
        OrdenEntrada[] ordenes =
        [
            new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("ORD-60K").ConMonto("60000.00").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("ORD-60K").ConMonto("60000.00").Build()
        ];

        ResultadoValidacionLote resultado = validador.Validar("LOTE-DUP-60K", ordenes, FechaProceso, ProcesadoEnUtc);

        Assert.Equal(EstadoOrden.REQUIERE_APROBACION, resultado.Ordenes[0].Estado);
        Assert.Equal(EstadoOrden.RECHAZADA, resultado.Ordenes[1].Estado);
        Assert.Equal(CodigosErrorValidacion.IdOrdenDuplicado, resultado.Ordenes[1].MotivosRechazo[0].Codigo);
        Assert.Equal(1, resultado.Resumen.CantidadRequiereAprobacion);
        Assert.Equal(1, resultado.Resumen.CantidadRechazadas);
        Assert.Equal(0m, resultado.Resumen.MontoTotalValido);
        Assert.Equal(60_000.00m, resultado.Resumen.MontoTotalRequiereAprobacion);
    }

    [Fact]
    public void Validar_LoteTotalmenteRechazado_TotalesEnCeroYSinBancos()
    {
        var validador = CrearValidador();
        OrdenEntrada[] ordenes =
        [
            new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("O1").ConMoneda("EUR").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("O2").ConMonto("0.00").Build()
        ];

        ResumenLote resumen = validador.Validar("LOTE-RECH", ordenes, FechaProceso, ProcesadoEnUtc).Resumen;

        Assert.Equal(2, resumen.TotalOrdenes);
        Assert.Equal(0, resumen.CantidadValidas);
        Assert.Equal(0, resumen.CantidadRequiereAprobacion);
        Assert.Equal(2, resumen.CantidadRechazadas);
        Assert.Equal(0m, resumen.MontoTotalValido);
        Assert.Equal(0m, resumen.MontoTotalRequiereAprobacion);
        Assert.Empty(resumen.MontoValidoPorBanco);
    }

    [Fact]
    public void Validar_LoteSoloRequiereAprobacion_MontoValidoCeroYSinBancosValidos()
    {
        var validador = CrearValidador();
        OrdenEntrada[] ordenes =
        [
            new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("O1").ConMonto("50000.01").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("O2").ConMonto("75000.50").Build()
        ];

        ResumenLote resumen = validador.Validar("LOTE-APROB", ordenes, FechaProceso, ProcesadoEnUtc).Resumen;

        Assert.Equal(2, resumen.TotalOrdenes);
        Assert.Equal(0, resumen.CantidadValidas);
        Assert.Equal(2, resumen.CantidadRequiereAprobacion);
        Assert.Equal(0, resumen.CantidadRechazadas);
        Assert.Equal(0m, resumen.MontoTotalValido);
        Assert.Equal(125_000.51m, resumen.MontoTotalRequiereAprobacion);
        Assert.Empty(resumen.MontoValidoPorBanco);
    }

    [Fact]
    public void Validar_PreservaOrdenYNumeroLineaOriginalSinReordenarPorEstado()
    {
        var validador = CrearValidador();
        OrdenEntrada[] ordenes =
        [
            new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("O1").ConMoneda("EUR").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("O2").ConMonto("60000.00").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(4).ConIdOrden("O3").ConMonto("100.00").Build()
        ];

        ResultadoValidacionLote resultado = validador.Validar("LOTE-ORD", ordenes, FechaProceso, ProcesadoEnUtc);

        Assert.Equal([2, 3, 4], resultado.Ordenes.Select(o => o.NumeroLinea).ToArray());
        Assert.Equal(
            [EstadoOrden.RECHAZADA, EstadoOrden.REQUIERE_APROBACION, EstadoOrden.VALIDA],
            resultado.Ordenes.Select(o => o.Estado).ToArray());
    }

    [Fact]
    public void Validar_IdOrdenSensibleAMayusculas_SeTratanComoDistintos()
    {
        var validador = CrearValidador();
        OrdenEntrada[] ordenes =
        [
            new OrdenEntradaBuilder().ConNumeroLinea(2).ConIdOrden("ORD-001").Build(),
            new OrdenEntradaBuilder().ConNumeroLinea(3).ConIdOrden("ord-001").Build()
        ];

        ResultadoValidacionLote resultado = validador.Validar("LOTE-CASE", ordenes, FechaProceso, ProcesadoEnUtc);

        Assert.Equal(EstadoOrden.VALIDA, resultado.Ordenes[0].Estado);
        Assert.Equal(EstadoOrden.VALIDA, resultado.Ordenes[1].Estado);
        Assert.Equal(2, resultado.Resumen.CantidadValidas);
    }
}

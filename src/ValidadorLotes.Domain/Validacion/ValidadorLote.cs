using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Validacion.Reglas;

namespace ValidadorLotes.Domain.Validacion;

public sealed class ValidadorLote
{
    private readonly IReadOnlyList<IReglaValidacionOrden> _reglas;
    private readonly OpcionesValidacion _opciones;

    public ValidadorLote(
        IEnumerable<IReglaValidacionOrden> reglas,
        OpcionesValidacion? opciones = null)
    {
        ArgumentNullException.ThrowIfNull(reglas);
        _reglas = reglas.ToList();
        _opciones = opciones ?? new OpcionesValidacion();
    }

    public static IReadOnlyList<IReglaValidacionOrden> CrearReglasPorDefecto()
    {
        return
        [
            new ReglaIdOrden(),
            new ReglaCuentas(),
            new ReglaBancoDestino(),
            new ReglaMonto(),
            new ReglaMoneda(),
            new ReglaFechaValor(),
            new ReglaIdentificacion(),
            new ReglaBeneficiario()
        ];
    }

    public ResultadoValidacionLote Validar(
        string idLote,
        IEnumerable<OrdenEntrada> ordenes,
        DateOnly fechaProceso,
        DateTimeOffset procesadoEnUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(idLote);
        ArgumentNullException.ThrowIfNull(ordenes);

        var idsVistos = new HashSet<string>(StringComparer.Ordinal);
        var ordenesEvaluadas = new List<OrdenEvaluada>();

        foreach (OrdenEntrada orden in ordenes)
        {
            string idOrden = orden.IdOrden?.Trim() ?? string.Empty;
            var motivos = new List<MotivoRechazo>();

            if (idOrden.Length > 0 && !idsVistos.Add(idOrden))
            {
                motivos.Add(new MotivoRechazo(
                    CodigosErrorValidacion.IdOrdenDuplicado,
                    $"El id_orden '{idOrden}' está duplicado dentro del lote."));
            }

            var contexto = new ContextoValidacionOrden(orden, fechaProceso, _opciones);
            foreach (IReglaValidacionOrden regla in _reglas)
            {
                motivos.AddRange(regla.Validar(contexto));
            }

            ResultadoParseoMonto montoParseado = ParserMonto.IntentarParsear(orden.MontoRaw);
            DateOnly? fechaValor = ParserFechaValor.IntentarParsear(orden.FechaValorRaw, out DateOnly fechaParsed)
                ? fechaParsed
                : null;

            EstadoOrden estado = DeterminarEstado(motivos.Count, montoParseado.Valor);
            string bancoNormalizado = (orden.BancoDestino?.Trim() ?? string.Empty).ToUpperInvariant();

            ordenesEvaluadas.Add(new OrdenEvaluada(
                NumeroLinea: orden.NumeroLinea,
                IdOrden: idOrden,
                CuentaOrigen: orden.CuentaOrigen?.Trim() ?? string.Empty,
                CuentaDestino: orden.CuentaDestino?.Trim() ?? string.Empty,
                BancoDestino: bancoNormalizado,
                MontoRaw: orden.MontoRaw ?? string.Empty,
                Monto: montoParseado.Valor,
                Moneda: orden.Moneda?.Trim() ?? string.Empty,
                FechaValorRaw: orden.FechaValorRaw ?? string.Empty,
                FechaValor: fechaValor,
                Beneficiario: orden.Beneficiario?.Trim() ?? string.Empty,
                Identificacion: orden.Identificacion?.Trim() ?? string.Empty,
                Estado: estado,
                MotivosRechazo: motivos));
        }

        ResumenLote resumen = ConstruirResumen(idLote.Trim(), fechaProceso, procesadoEnUtc, ordenesEvaluadas);
        return new ResultadoValidacionLote(resumen, ordenesEvaluadas);
    }

    private EstadoOrden DeterminarEstado(int cantidadMotivos, decimal? monto)
    {
        if (cantidadMotivos > 0)
        {
            return EstadoOrden.RECHAZADA;
        }

        if (monto is not null && monto.Value > _opciones.MontoLimiteAprobacion)
        {
            return EstadoOrden.REQUIERE_APROBACION;
        }

        return EstadoOrden.VALIDA;
    }

    private static ResumenLote ConstruirResumen(
        string idLote,
        DateOnly fechaProceso,
        DateTimeOffset procesadoEnUtc,
        IReadOnlyList<OrdenEvaluada> ordenes)
    {
        int cantidadValidas = 0;
        int cantidadRechazadas = 0;
        int cantidadRequiereAprobacion = 0;
        decimal montoTotalValido = 0m;
        decimal montoTotalRequiereAprobacion = 0m;

        var validasPorBanco = new Dictionary<string, (int Cantidad, decimal Monto)>(StringComparer.Ordinal);

        foreach (OrdenEvaluada orden in ordenes)
        {
            switch (orden.Estado)
            {
                case EstadoOrden.VALIDA:
                    cantidadValidas++;
                    decimal montoValido = orden.Monto ?? 0m;
                    montoTotalValido += montoValido;

                    if (validasPorBanco.TryGetValue(orden.BancoDestino, out var acumulado))
                    {
                        validasPorBanco[orden.BancoDestino] = (acumulado.Cantidad + 1, acumulado.Monto + montoValido);
                    }
                    else
                    {
                        validasPorBanco[orden.BancoDestino] = (1, montoValido);
                    }
                    break;

                case EstadoOrden.RECHAZADA:
                    cantidadRechazadas++;
                    break;

                case EstadoOrden.REQUIERE_APROBACION:
                    cantidadRequiereAprobacion++;
                    montoTotalRequiereAprobacion += orden.Monto ?? 0m;
                    break;
            }
        }

        List<MontoPorBanco> montoValidoPorBanco = validasPorBanco
            .OrderBy(kvp => kvp.Key, StringComparer.Ordinal)
            .Select(kvp => new MontoPorBanco(kvp.Key, kvp.Value.Cantidad, kvp.Value.Monto))
            .ToList();

        return new ResumenLote(
            IdLote: idLote,
            FechaProceso: fechaProceso,
            ProcesadoEnUtc: procesadoEnUtc,
            YaExistia: false,
            TotalOrdenes: ordenes.Count,
            CantidadValidas: cantidadValidas,
            CantidadRechazadas: cantidadRechazadas,
            CantidadRequiereAprobacion: cantidadRequiereAprobacion,
            MontoTotalValido: montoTotalValido,
            MontoTotalRequiereAprobacion: montoTotalRequiereAprobacion,
            MontoValidoPorBanco: montoValidoPorBanco);
    }
}

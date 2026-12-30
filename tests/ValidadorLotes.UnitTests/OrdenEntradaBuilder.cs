using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Validacion;

namespace ValidadorLotes.UnitTests;

internal sealed class OrdenEntradaBuilder
{
    public static readonly DateOnly FechaProcesoDefecto = new(2027, 1, 5);

    private int _numeroLinea = 2;
    private string _idOrden = "ORD-001";
    private string _cuentaOrigen = "1234567890";
    private string _cuentaDestino = "0987654321";
    private string _bancoDestino = "B001";
    private string _montoRaw = "150.25";
    private string _moneda = "USD";
    private string _fechaValorRaw = "2027-01-05";
    private string _beneficiario = "Maria Lopez";
    private string _identificacion = "1710034065";

    public OrdenEntradaBuilder ConNumeroLinea(int valor) { _numeroLinea = valor; return this; }
    public OrdenEntradaBuilder ConIdOrden(string valor) { _idOrden = valor; return this; }
    public OrdenEntradaBuilder ConCuentaOrigen(string valor) { _cuentaOrigen = valor; return this; }
    public OrdenEntradaBuilder ConCuentaDestino(string valor) { _cuentaDestino = valor; return this; }
    public OrdenEntradaBuilder ConBancoDestino(string valor) { _bancoDestino = valor; return this; }
    public OrdenEntradaBuilder ConMonto(string valor) { _montoRaw = valor; return this; }
    public OrdenEntradaBuilder ConMoneda(string valor) { _moneda = valor; return this; }
    public OrdenEntradaBuilder ConFechaValor(string valor) { _fechaValorRaw = valor; return this; }
    public OrdenEntradaBuilder ConBeneficiario(string valor) { _beneficiario = valor; return this; }
    public OrdenEntradaBuilder ConIdentificacion(string valor) { _identificacion = valor; return this; }

    public OrdenEntrada Build() => new(
        NumeroLinea: _numeroLinea,
        IdOrden: _idOrden,
        CuentaOrigen: _cuentaOrigen,
        CuentaDestino: _cuentaDestino,
        BancoDestino: _bancoDestino,
        MontoRaw: _montoRaw,
        Moneda: _moneda,
        FechaValorRaw: _fechaValorRaw,
        Beneficiario: _beneficiario,
        Identificacion: _identificacion);

    public static ContextoValidacionOrden CrearContexto(
        OrdenEntrada orden,
        DateOnly? fechaProceso = null,
        OpcionesValidacion? opciones = null)
    {
        return new ContextoValidacionOrden(
            orden,
            fechaProceso ?? FechaProcesoDefecto,
            opciones ?? new OpcionesValidacion());
    }
}

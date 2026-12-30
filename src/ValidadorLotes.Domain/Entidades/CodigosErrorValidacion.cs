namespace ValidadorLotes.Domain.Entidades;

public static class CodigosErrorValidacion
{
    public const string IdOrdenRequerido = "ID_ORDEN_REQUERIDO";
    public const string IdOrdenDuplicado = "ID_ORDEN_DUPLICADO";
    public const string CuentaOrigenInvalida = "CUENTA_ORIGEN_INVALIDA";
    public const string CuentaDestinoInvalida = "CUENTA_DESTINO_INVALIDA";
    public const string CuentasIguales = "CUENTAS_IGUALES";
    public const string BancoDestinoInvalido = "BANCO_DESTINO_INVALIDO";
    public const string MontoInvalido = "MONTO_INVALIDO";
    public const string MontoNoPositivo = "MONTO_NO_POSITIVO";
    public const string MontoExcedeDecimales = "MONTO_EXCEDE_DECIMALES";
    public const string MonedaInvalida = "MONEDA_INVALIDA";
    public const string FechaValorInvalida = "FECHA_VALOR_INVALIDA";
    public const string FechaValorAnterior = "FECHA_VALOR_ANTERIOR";
    public const string FechaValorPosterior = "FECHA_VALOR_POSTERIOR";
    public const string IdentificacionInvalida = "IDENTIFICACION_INVALIDA";
    public const string BeneficiarioRequerido = "BENEFICIARIO_REQUERIDO";
    public const string BeneficiarioExcedeLongitud = "BENEFICIARIO_EXCEDE_LONGITUD";
}

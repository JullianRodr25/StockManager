namespace StockManager.Application.DTOs;

public record LineaVentaRequest(int ProductoId, decimal Cantidad);

/// <summary>
/// Una línea del desglose de un pago "Mixto": cuánto de la venta se pagó con este método
/// individual. Solo tiene sentido cuando el MetodoPago de la venta/cierre es "Mixto" — para
/// cualquier otro método no debe enviarse (ver Venta.ValidarDetallesPago).
/// </summary>
public record DetallePagoRequest(string MetodoPago, decimal Monto);

public record DetallePagoResponse(string MetodoPago, decimal Monto);

public record RegistrarVentaRequest(
    int? ClienteId,
    string? NombreComprador,
    string? TelefonoComprador,
    string? EmailComprador,
    string MetodoPago,
    List<LineaVentaRequest> Lineas,
    decimal? MontoRecibido = null,
    List<DetallePagoRequest>? DetallesPago = null,
    // true si el comprador pidió factura electrónica en esta venta puntual (no es un dato
    // del Cliente: el mismo cliente puede pedirla unas veces y otras no). Si viene true y no
    // se informan los campos fiscales de abajo, VentaService intenta completarlos con los
    // datos guardados en el perfil del Cliente (requiere ClienteId); si tampoco los tiene,
    // la venta se rechaza.
    bool RequiereFacturaElectronica = false,
    // Datos fiscales de ESTA venta: se usan tal cual si vienen informados (ej. el cliente
    // quiere facturar a nombre de una empresa distinta a su perfil, o es un comprador nuevo
    // que se registra en el momento), o quedan null para que se completen desde el Cliente.
    string? TipoDocumentoFiscal = null,
    string? NumeroDocumentoFiscal = null,
    string? RazonSocialFiscal = null,
    string? DireccionFiscal = null,
    string? EmailFacturacion = null,
    // Cotización de origen cuando la venta se arma en Ventas con "traer cotización": sus precios
    // se respetan en los productos que siguen en la venta y queda convertida y ligada a ella.
    int? CotizacionId = null,
    // Datos fiscales de ESTA venta que exige la DIAN: tipo de persona del adquirente y municipio
    // (código DANE). Igual que los demás, si no vienen se completan desde el Cliente.
    string? TipoPersonaFiscal = null,
    string? CodigoMunicipioFiscal = null
);

public record DetalleVentaResponse(
    int Id,
    int ProductoId,
    string ProductoNombre,
    decimal Cantidad,
    decimal PrecioUnitario,
    decimal SubtotalSinIva,
    decimal Iva,
    decimal SubtotalConIva
);

public record VentaResponse(
    int Id,
    int? ClienteId,
    string? NombreComprador,
    string? TelefonoComprador,
    string? EmailComprador,
    string? MetodoPago,
    int EmpleadoId,
    DateTime Fecha,
    string Estado,
    decimal Total,
    string NumeroFactura,
    List<DetalleVentaResponse> Detalles,
    decimal? MontoRecibido = null,
    decimal? Cambio = null,
    List<DetallePagoResponse>? DetallesPago = null,
    bool RequiereFacturaElectronica = false,
    string EstadoFacturaElectronica = "NoAplica",
    string? TipoDocumentoFacturado = null,
    string? NumeroDocumentoFacturado = null,
    string? RazonSocialFacturada = null,
    string? DireccionFacturada = null,
    string? EmailFacturacion = null
);

public record VentaResumenResponse(
    int Id,
    string? NombreComprador,
    int? ClienteId,
    DateTime Fecha,
    string Estado,
    decimal Total,
    string? MetodoPago,
    string NumeroFactura,
    // Suma de los abonos registrados (cuentas abiertas/fiado). 0 en ventas sin abonos.
    decimal TotalAbonado = 0,
    // Valor de lo devuelto en devoluciones/cambios de esta venta (a precio de la venta). 0 si no tiene.
    decimal TotalDevuelto = 0,
    // Valor de lo que el cliente se llevó a cambio en esas devoluciones. Total neto = Total − TotalDevuelto + TotalCambio.
    decimal TotalCambio = 0
);

public record AbrirFiadoRequest(int ClienteId);

public record CerrarFiadoRequest(string MetodoPago, decimal? MontoRecibido = null, List<DetallePagoRequest>? DetallesPago = null);

/// <summary>Nuevo método de pago para una venta ya pagada (mismas reglas que al registrarla).</summary>
public record CambiarMetodoPagoRequest(string MetodoPago, decimal? MontoRecibido = null, List<DetallePagoRequest>? DetallesPago = null);

public record RegistrarAbonoRequest(decimal Monto, string MetodoPago);

public record AbonoResponse(
    int Id,
    int VentaId,
    decimal Monto,
    string MetodoPago,
    DateTime Fecha,
    int EmpleadoId
);

public record EditarCantidadLineaRequest(decimal Cantidad);

/// <summary>
/// Un producto vendido recientemente, para los accesos directos del mostrador en Ventas (el
/// cajero suele vender siempre los mismos productos; esto evita tener que buscarlos cada vez).
/// Solo trae el ID y el nombre: el precio, el stock y el resto de datos para agregarlo al
/// carrito ya los tiene el frontend en la lista de productos que carga Inventario/Ventas, así
/// que no hace falta duplicarlos aquí ni mantenerlos sincronizados en dos lugares.
/// </summary>
public record ProductoVentaRecienteResponse(int ProductoId, string Nombre);

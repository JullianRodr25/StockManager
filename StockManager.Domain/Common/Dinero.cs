namespace StockManager.Domain.Common;

/// <summary>
/// Reglas de dinero en pesos colombianos. Con cantidades decimales (2,5 m de cable) el producto
/// precio × cantidad puede dar fracciones de peso que no existen en caja; cada línea se redondea
/// al peso (mitad hacia arriba) UNA sola vez, aquí, para que ventas, cotizaciones, devoluciones y
/// pedidos calculen exactamente lo mismo y los totales de la factura cuadren con sus líneas.
/// </summary>
public static class Dinero
{
    public static decimal Subtotal(decimal precioUnitario, decimal cantidad) =>
        Math.Round(precioUnitario * cantidad, 0, MidpointRounding.AwayFromZero);
}

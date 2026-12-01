using StockManager.Domain.Common;
using Microsoft.EntityFrameworkCore;
using StockManager.Application.DTOs;
using StockManager.Application.Services;
using StockManager.Domain.Entities;
using StockManager.Domain.Events;
using StockManager.Domain.Exceptions;
using StockManager.Infrastructure.Data;

namespace StockManager.Infrastructure.Services;

public class PedidoService : IPedidoService
{
    private readonly AppDbContext _dbContext;
    private readonly IEventoNotificacionPublisher _eventoPublisher;
    private readonly IStockNotificador _stockNotificador;
    private readonly ITurnoCajaService _turnoCajaService;

    public PedidoService(
        AppDbContext dbContext,
        IEventoNotificacionPublisher eventoPublisher,
        IStockNotificador stockNotificador,
        ITurnoCajaService turnoCajaService)
    {
        _dbContext = dbContext;
        _eventoPublisher = eventoPublisher;
        _stockNotificador = stockNotificador;
        _turnoCajaService = turnoCajaService;
    }

    /// <summary>Ver VentaService.NotificarCambioStockAsync — mismo criterio de "mejor esfuerzo".</summary>
    private async Task NotificarCambioStockAsync(IEnumerable<Producto> productos)
    {
        try
        {
            var cambios = productos
                .Select(p => new CambioStockDto(p.Id, p.StockActual))
                .ToList();
            await _stockNotificador.NotificarCambiosAsync(cambios);
        }
        catch
        {
            // Best-effort: un fallo al avisar en tiempo real no debe afectar el pedido.
        }
    }

    /// <summary>
    /// Crea un pedido a domicilio. Por cada línea con stock suficiente se descuenta el
    /// stock de inmediato (reserva, igual que una venta de mostrador); si no alcanza, la
    /// línea queda "PorEncargo" y se genera un BackorderRequest sin tocar el stock.
    /// </summary>
    public async Task<PedidoResponse> CrearPedidoAsync(CrearPedidoRequest request, int clienteId)
    {
        if (request.Lineas == null || request.Lineas.Count == 0)
            throw new ArgumentException("Debe incluir al menos un producto.");

        if (string.IsNullOrWhiteSpace(request.Direccion))
            throw new ArgumentException("La dirección no puede estar vacía.");

        var cliente = await _dbContext.Clientes.FirstOrDefaultAsync(c => c.Id == clienteId);
        if (cliente == null)
            throw new ArgumentException($"El cliente con ID {clienteId} no existe.");

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        var calculos = new List<CalculoLineaPedido>();

        // FASE DE CÁLCULO: solo lee, no modifica stock ni crea nada todavía.
        foreach (var linea in request.Lineas)
        {
            if (linea.Cantidad <= 0)
                throw new ArgumentException("La cantidad de cada línea debe ser mayor a 0.");

            var producto = await _dbContext.Productos.FirstOrDefaultAsync(p => p.Id == linea.ProductoId);
            if (producto == null)
                throw new ArgumentException($"El producto con ID {linea.ProductoId} no existe.");

            if (!producto.Activo)
                throw new ProductoInactivoException(producto.Id, producto.Nombre);

            producto.ValidarCantidad(linea.Cantidad);

            var disponible = producto.StockActual >= linea.Cantidad;
            calculos.Add(new CalculoLineaPedido(producto, linea.Cantidad, producto.Precio, disponible));
        }

        var total = calculos.Sum(c => Dinero.Subtotal(c.PrecioUnitario, c.Cantidad));

        var pedido = Pedido.Crear(clienteId, request.Direccion, total, request.Latitud, request.Longitud);
        _dbContext.Pedidos.Add(pedido);
        await _dbContext.SaveChangesAsync();

        // Se crean primero todas las líneas y se guardan para obtener sus Id reales
        // (un BackorderRequest necesita el Id real de su DetallePedido para enlazarse).
        var lineasCreadas = new List<(DetallePedido Detalle, CalculoLineaPedido Calculo)>();
        foreach (var calculo in calculos)
        {
            var estadoLinea = calculo.Disponible ? "Disponible" : "PorEncargo";
            var detalle = DetallePedido.Crear(pedido.Id, calculo.Producto.Id, calculo.Cantidad, calculo.PrecioUnitario, estadoLinea);
            _dbContext.DetallesPedido.Add(detalle);
            lineasCreadas.Add((detalle, calculo));
        }
        await _dbContext.SaveChangesAsync();

        // FASE DE APLICACIÓN: reserva stock de las líneas disponibles y registra el
        // backorder de las que no alcanzaron.
        foreach (var (detalle, calculo) in lineasCreadas)
        {
            if (calculo.Disponible)
            {
                calculo.Producto.Vender(calculo.Cantidad);
                var movimiento = MovimientoStock.Crear(calculo.Producto.Id, "SalidaPedido", calculo.Cantidad, "Pedido", pedido.Id);
                _dbContext.MovimientosStock.Add(movimiento);
            }
            else
            {
                var backorder = BackorderRequest.Crear(clienteId, calculo.Producto.Id, calculo.Cantidad, detalle.Id);
                _dbContext.BackorderRequests.Add(backorder);
            }
        }

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyException(
                "El stock de uno de los productos cambió mientras se procesaba el pedido. Intenta de nuevo.");
        }

        await NotificarCambioStockAsync(
            lineasCreadas.Where(x => x.Calculo.Disponible).Select(x => x.Calculo.Producto));

        await transaction.CommitAsync();

        // "Pendiente" es el estado inicial de todo pedido nuevo: este mismo evento le
        // confirma la recepción al cliente y avisa a la tienda de un pedido por atender
        // (ver WhatsAppNotificationBackgroundService).
        _eventoPublisher.Publicar(new PedidoEstadoCambiadoEvent(pedido.Id, pedido.Estado));

        return (await ObtenerPedidoPorIdAsync(pedido.Id))!;
    }

    public async Task<(List<PedidoResumenResponse> Items, int Total)> ObtenerPedidosPaginadoAsync(
        int pagina, int tamanoPagina, string? estado, int? clienteId)
    {
        var query = _dbContext.Pedidos.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(estado))
            query = query.Where(p => p.Estado == estado);

        if (clienteId.HasValue)
            query = query.Where(p => p.ClienteId == clienteId.Value);

        var total = await query.CountAsync();

        var pedidosPagina = await query
            .OrderByDescending(p => p.Fecha)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .Join(
                _dbContext.Clientes.AsNoTracking(),
                pedido => pedido.ClienteId,
                cliente => cliente.Id,
                (pedido, cliente) => new { Pedido = pedido, ClienteNombre = cliente.Nombre })
            .ToListAsync();

        var idsPagina = pedidosPagina.Select(x => x.Pedido.Id).ToList();

        var idsConPorEncargo = (await _dbContext.DetallesPedido
            .AsNoTracking()
            .Where(d => idsPagina.Contains(d.PedidoId) && d.EstadoLinea == "PorEncargo")
            .Select(d => d.PedidoId)
            .Distinct()
            .ToListAsync())
            .ToHashSet();

        var items = pedidosPagina
            .Select(x => new PedidoResumenResponse(
                x.Pedido.Id,
                x.ClienteNombre,
                x.Pedido.Fecha,
                x.Pedido.Estado,
                x.Pedido.Total,
                idsConPorEncargo.Contains(x.Pedido.Id)))
            .ToList();

        return (items, total);
    }

    public async Task<PedidoResponse?> ObtenerPedidoPorIdAsync(int id)
    {
        var pedido = await _dbContext.Pedidos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (pedido == null)
            return null;

        var clienteNombre = await _dbContext.Clientes
            .AsNoTracking()
            .Where(c => c.Id == pedido.ClienteId)
            .Select(c => c.Nombre)
            .FirstOrDefaultAsync() ?? string.Empty;

        var detalles = await ObtenerDetallesPedidoAsync(id);

        return new PedidoResponse(
            pedido.Id,
            pedido.ClienteId,
            clienteNombre,
            pedido.Direccion,
            pedido.Latitud,
            pedido.Longitud,
            pedido.Fecha,
            pedido.Estado,
            pedido.Total,
            pedido.VentaId,
            detalles);
    }

    public Task<PedidoResponse> ConfirmarAsync(int pedidoId) =>
        EjecutarTransicionAsync(pedidoId, p => p.Confirmar());

    public Task<PedidoResponse> IniciarPreparacionAsync(int pedidoId) =>
        EjecutarTransicionAsync(pedidoId, p => p.IniciarPreparacion());

    public Task<PedidoResponse> EnviarACaminoAsync(int pedidoId) =>
        EjecutarTransicionAsync(pedidoId, p => p.EnviarACamino());

    /// <summary>
    /// Marca el pedido como entregado: genera una Venta y su Factura con las mismas
    /// líneas y el mismo total del pedido, para que quede contabilizado en Historial de
    /// Ventas igual que cualquier venta de mostrador. El stock de las líneas "Disponible"
    /// ya se descontó al crear el pedido, así que aquí no se vuelve a tocar.
    /// </summary>
    public async Task<PedidoResponse> MarcarEntregadoAsync(int pedidoId, string metodoPago, int empleadoId)
    {
        // El cobro en efectivo al entregar entra a la caja de quien entrega.
        var turnoCajaId = await _turnoCajaService.ResolverTurnoParaPagoAsync(empleadoId, metodoPago == "Efectivo");

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        var pedido = await _dbContext.Pedidos.FirstOrDefaultAsync(p => p.Id == pedidoId);
        if (pedido == null)
            throw new PedidoNoEncontradoException(pedidoId);

        var detalles = await _dbContext.DetallesPedido.Where(d => d.PedidoId == pedidoId).ToListAsync();
        if (detalles.Count == 0)
            throw new ArgumentException($"El pedido {pedidoId} no tiene líneas.");

        if (detalles.Any(d => d.EstadoLinea == "PorEncargo"))
            throw new OperacionInvalidaPedidoException(
                "No se puede entregar el pedido: todavía tiene productos 'Por encargo' pendientes de llegar.");

        var venta = Venta.Crear(
            empleadoId,
            pedido.ClienteId,
            nombreComprador: null,
            telefonoComprador: null,
            emailComprador: null,
            metodoPago,
            pedido.Total,
            esCotizacion: false,
            estado: "Pagada");

        if (turnoCajaId.HasValue)
            venta.AsignarTurnoCaja(turnoCajaId.Value);

        _dbContext.Ventas.Add(venta);
        await _dbContext.SaveChangesAsync();

        foreach (var detalle in detalles)
        {
            var detalleVenta = DetalleVenta.Crear(venta.Id, detalle.ProductoId, detalle.Cantidad, detalle.PrecioUnitario);
            _dbContext.DetallesVenta.Add(detalleVenta);
        }

        await _dbContext.SaveChangesAsync();

        await GenerarFacturaAsync(venta.Id, venta.Total);

        pedido.MarcarEntregado(venta.Id);
        await _dbContext.SaveChangesAsync();

        await transaction.CommitAsync();

        // GenerarFacturaAsync ya publicó FacturaGeneradaEvent (envía la factura); este
        // evento aparte es el que avisa al cliente que su pedido llegó.
        _eventoPublisher.Publicar(new PedidoEstadoCambiadoEvent(pedido.Id, pedido.Estado));

        return (await ObtenerPedidoPorIdAsync(pedidoId))!;
    }

    /// <summary>
    /// Cancela el pedido: repone el stock de sus líneas "Disponible" (las "PorEncargo"
    /// nunca lo descontaron) y cancela los BackorderRequest pendientes que hubiera creado.
    /// </summary>
    public async Task<PedidoResponse> CancelarAsync(int pedidoId)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        var pedido = await _dbContext.Pedidos.FirstOrDefaultAsync(p => p.Id == pedidoId);
        if (pedido == null)
            throw new PedidoNoEncontradoException(pedidoId);

        var detalles = await _dbContext.DetallesPedido.Where(d => d.PedidoId == pedidoId).ToListAsync();
        var productosAfectados = new List<Producto>();

        foreach (var detalle in detalles.Where(d => d.EstadoLinea == "Disponible"))
        {
            var producto = await _dbContext.Productos.FirstOrDefaultAsync(p => p.Id == detalle.ProductoId);
            if (producto == null)
                throw new ArgumentException($"El producto con ID {detalle.ProductoId} no existe.");

            producto.Reponer(detalle.Cantidad);
            productosAfectados.Add(producto);
            _dbContext.MovimientosStock.Add(
                MovimientoStock.Crear(producto.Id, "Ajuste", detalle.Cantidad, "Pedido", pedido.Id));
        }

        var detalleIds = detalles.Select(d => d.Id).ToList();
        var backordersPendientes = await _dbContext.BackorderRequests
            .Where(b => b.DetallePedidoId != null
                        && detalleIds.Contains(b.DetallePedidoId.Value)
                        && b.Estado == "Pendiente")
            .ToListAsync();

        foreach (var backorder in backordersPendientes)
            backorder.Cancelar();

        pedido.Cancelar();

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyException(
                "El stock de uno de los productos cambió mientras se procesaba la cancelación del pedido. Intenta de nuevo.");
        }

        await NotificarCambioStockAsync(productosAfectados);

        await transaction.CommitAsync();

        _eventoPublisher.Publicar(new PedidoEstadoCambiadoEvent(pedido.Id, pedido.Estado));

        return (await ObtenerPedidoPorIdAsync(pedidoId))!;
    }

    /// <summary>
    /// Ejecuta una transición de estado simple (confirmar/iniciar preparación/enviar a
    /// camino) y publica el evento correspondiente para que el cliente reciba el aviso
    /// por WhatsApp. Compartido por las tres, ya que todas dejan el nuevo estado en
    /// <c>pedido.Estado</c> tras aplicar la transición.
    /// </summary>
    private async Task<PedidoResponse> EjecutarTransicionAsync(int pedidoId, Action<Pedido> transicion)
    {
        var pedido = await _dbContext.Pedidos.FirstOrDefaultAsync(p => p.Id == pedidoId);
        if (pedido == null)
            throw new PedidoNoEncontradoException(pedidoId);

        transicion(pedido);
        await _dbContext.SaveChangesAsync();

        _eventoPublisher.Publicar(new PedidoEstadoCambiadoEvent(pedido.Id, pedido.Estado));

        return (await ObtenerPedidoPorIdAsync(pedidoId))!;
    }

    /// <summary>
    /// Genera y persiste la Factura de una venta: se guarda primero sin Numero para obtener
    /// el Id real asignado por SQL Server, y recién con ese Id se genera el correlativo
    /// definitivo. Misma lógica que VentaService.GenerarFacturaAsync.
    /// </summary>
    private async Task<Factura> GenerarFacturaAsync(int ventaId, decimal total)
    {
        var factura = Factura.Crear(ventaId, null, total);
        _dbContext.Facturas.Add(factura);
        await _dbContext.SaveChangesAsync();

        factura.GenerarNumero();
        await _dbContext.SaveChangesAsync();

        // Único punto donde se sabe que el pago quedó completo: dispara el envío de la
        // factura por WhatsApp (ver WhatsAppNotificationBackgroundService).
        _eventoPublisher.Publicar(new FacturaGeneradaEvent(factura.Id));

        return factura;
    }

    private async Task<List<DetallePedidoResponse>> ObtenerDetallesPedidoAsync(int pedidoId)
    {
        var filas = await _dbContext.DetallesPedido
            .AsNoTracking()
            .Where(d => d.PedidoId == pedidoId)
            .Join(
                _dbContext.Productos.AsNoTracking(),
                detalle => detalle.ProductoId,
                producto => producto.Id,
                (detalle, producto) => new
                {
                    detalle.Id,
                    detalle.ProductoId,
                    producto.Nombre,
                    detalle.Cantidad,
                    detalle.PrecioUnitario,
                    detalle.EstadoLinea
                })
            .ToListAsync();

        // El subtotal se redondea al peso en memoria (Dinero.Subtotal no se traduce a SQL).
        return filas
            .Select(f => new DetallePedidoResponse(
                f.Id, f.ProductoId, f.Nombre, f.Cantidad, f.PrecioUnitario,
                Dinero.Subtotal(f.PrecioUnitario, f.Cantidad), f.EstadoLinea))
            .ToList();
    }

    private sealed record CalculoLineaPedido(Producto Producto, decimal Cantidad, decimal PrecioUnitario, bool Disponible);
}

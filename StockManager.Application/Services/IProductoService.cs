using StockManager.Application.DTOs;

namespace StockManager.Application.Services;

/// <summary>
/// Interfaz para el servicio de gestión de productos.
/// Define operaciones para listar, obtener, crear, importar y gestionar etiquetas.
/// </summary>
public interface IProductoService
{
    /// <summary>
    /// Obtiene un producto por su ID.
    /// </summary>
    Task<ProductoResponse?> ObtenerProductoPorIdAsync(int id);

    /// <summary>
    /// Obtiene un producto por su código de barras.
    /// </summary>
    Task<ProductoResponse?> ObtenerProductoPorCodigoBarrasAsync(string codigoBarras);

    /// <summary>
    /// Obtiene una lista paginada de productos.
    /// </summary>
    /// <param name="pagina">Número de página (1-based)</param>
    /// <param name="tamanoPagina">Cantidad de items por página</param>
    /// <param name="categoriaId">ID de categoría opcional para filtrar</param>
    /// <param name="busqueda">Texto opcional: filtra por nombre (contiene) sobre todo el inventario</param>
    Task<(List<ProductoResponse> Items, int Total)> ObtenerProductosPaginadoAsync(int pagina, int tamanoPagina, int? categoriaId = null, string? busqueda = null);

    /// <summary>
    /// Productos activos que necesitan reposición: stock actual igual o por debajo del mínimo
    /// (mismo criterio que <see cref="StockBajoEvaluador"/>). Los más urgentes primero: los
    /// agotados y luego los de menor stock. La lista es acotada por naturaleza (solo los que
    /// tienen problema), por eso no se pagina.
    /// </summary>
    Task<List<ProductoResponse>> ObtenerAlertasStockAsync();

    /// <summary>
    /// Obtiene el catálogo público paginado de productos activos para clientes. Si se envía
    /// <paramref name="busqueda"/>, solo devuelve los productos cuyo nombre contiene todas sus palabras.
    /// </summary>
    Task<(List<ProductoCatalogoResponse> Items, int Total)> ObtenerCatalogoPaginadoAsync(int pagina, int tamanoPagina, int? categoriaId, string? busqueda = null);

    /// <summary>
    /// Obtiene las categorías que tienen al menos un producto activo, para armar los chips de
    /// filtro del catálogo público (PWA). A diferencia de ICategoriaService.ObtenerTodasAsync
    /// (que lista TODAS las categorías para el panel admin), esta nunca devuelve una categoría
    /// vacía que el cliente no podría filtrar a nada.
    /// </summary>
    Task<List<CategoriaResponse>> ObtenerCategoriasCatalogoAsync();

    /// <summary>
    /// Crea un nuevo producto.
    /// Si CodigoBarras viene vacío, lo genera automáticamente.
    /// </summary>
    Task<ProductoResponse> CrearProductoAsync(CrearProductoRequest request);

    /// <summary>
    /// Actualiza un producto existente.
    /// No modifica StockActual, solo información general (nombre, categoría, precio, stock mínimo, código de barras).
    /// </summary>
    Task<ProductoResponse> ActualizarProductoAsync(int id, ActualizarProductoRequest request);

    /// <summary>
    /// Desactiva un producto (eliminación lógica).
    /// </summary>
    Task DesactivarProductoAsync(int id);

    /// <summary>
    /// Reactiva un producto previamente desactivado.
    /// </summary>
    Task ReactivarProductoAsync(int id);

    /// <summary>
    /// Ajusta manualmente el stock de un producto (entrada de mercancía, corrección de un
    /// conteo físico), fuera del flujo de ventas/pedidos. Registra el movimiento en el
    /// historial (MovimientoStock) y avisa a las pantallas conectadas en tiempo real.
    /// </summary>
    /// <param name="id">Id del producto</param>
    /// <param name="delta">Cuánto sumar (positivo) o restar (negativo) al stock actual</param>
    Task<ProductoResponse> AjustarStockAsync(int id, decimal delta);

    /// <summary>
    /// Obtiene todos los productos que tienen etiquetas pendientes de imprimir.
    /// Filtra por EsCodigoGenerado = true AND FechaImpresionEtiqueta IS NULL.
    /// </summary>
    Task<List<EtiquetaPendienteResponse>> ObtenerEtiquetasPendientesAsync();

    /// <summary>
    /// Genera imágenes de códigos de barras en base64 para una lista de productos.
    /// Marca FechaImpresionEtiqueta = ahora para cada uno.
    /// </summary>
    /// <param name="productosIds">IDs de productos a generar etiquetas</param>
    Task<List<EtiquetaGeneradaResponse>> GenerarEtiquetasAsync(List<int> productosIds);
}

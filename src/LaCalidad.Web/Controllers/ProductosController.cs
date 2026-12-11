using LaCalidad.Web.Data;
using LaCalidad.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LaCalidad.Web.Controllers;

[Authorize(Roles = "Administrador,BodegueroProduccion,CajeroVendedor")]
public class ProductosController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProductosController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? q, int? categoriaId, int page = 1)
    {
        const int pageSize = 10;
        page = page < 1 ? 1 : page;

        var query = _context.Productos
            .AsNoTracking()
            .Include(p => p.Categoria)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.Nombre, term) ||
                EF.Functions.ILike(p.Codigo, term));
        }

        if (categoriaId.HasValue)
        {
            query = query.Where(p => p.CategoriaId == categoriaId.Value);
        }

        ViewBag.TotalProductos = await _context.Productos.CountAsync();
        ViewBag.ProductosActivos = await _context.Productos.CountAsync(p => p.Activo);
        var promedio = await _context.Productos.AverageAsync(p => (decimal?)p.PrecioMinorista);
        ViewBag.PrecioPromedioMinorista = promedio ?? 0m;

        var totalFiltrado = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalFiltrado / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var productos = await query
            .OrderBy(p => p.Categoria != null ? p.Categoria.Nombre : string.Empty)
            .ThenBy(p => p.Nombre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Categorias = new SelectList(await _context.Categorias.OrderBy(c => c.Nombre).ToListAsync(), "Id", "Nombre", categoriaId);
        ViewBag.Query = q;
        ViewBag.CategoriaId = categoriaId;
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalFiltrado = totalFiltrado;
        ViewBag.PageSize = pageSize;

        return View(productos);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();

        var producto = await _context.Productos
            .AsNoTracking()
            .Include(p => p.Categoria)
            .FirstOrDefaultAsync(p => p.Id == id.Value);
        if (producto is null) return NotFound();

        return View(producto);
    }

    [Authorize(Roles = "Administrador,BodegueroProduccion")]
    public async Task<IActionResult> Create()
    {
        await CargarCategorias();
        return View(new Producto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador,BodegueroProduccion")]
    public async Task<IActionResult> Create(Producto producto)
    {
        if (await _context.Productos.AnyAsync(p => p.Codigo == producto.Codigo))
        {
            ModelState.AddModelError(nameof(Producto.Codigo), "Ya existe un producto con este código.");
        }

        if (!ModelState.IsValid)
        {
            await CargarCategorias(producto.CategoriaId);
            return View(producto);
        }

        _context.Productos.Add(producto);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Producto creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Administrador,BodegueroProduccion")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();
        var producto = await _context.Productos.FindAsync(id.Value);
        if (producto is null) return NotFound();

        await CargarCategorias(producto.CategoriaId);
        return View(producto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador,BodegueroProduccion")]
    public async Task<IActionResult> Edit(int id, Producto producto)
    {
        if (id != producto.Id) return NotFound();

        var existeCodigo = await _context.Productos.AnyAsync(p => p.Codigo == producto.Codigo && p.Id != producto.Id);
        if (existeCodigo)
        {
            ModelState.AddModelError(nameof(Producto.Codigo), "Ya existe otro producto con este código.");
        }

        if (!ModelState.IsValid)
        {
            await CargarCategorias(producto.CategoriaId);
            return View(producto);
        }

        try
        {
            _context.Update(producto);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Producto actualizado correctamente.";
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Productos.AnyAsync(p => p.Id == producto.Id)) return NotFound();
            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador,BodegueroProduccion")]
    public async Task<IActionResult> ToggleActivo(int id)
    {
        var producto = await _context.Productos.FindAsync(id);
        if (producto is null) return NotFound();

        producto.Activo = !producto.Activo;
        await _context.SaveChangesAsync();
        TempData["Success"] = producto.Activo ? "Producto activado." : "Producto desactivado.";
        return RedirectToAction(nameof(Index));
    }

    private async Task CargarCategorias(int? seleccionada = null)
    {
        ViewBag.Categorias = new SelectList(
            await _context.Categorias.OrderBy(c => c.Nombre).ToListAsync(),
            "Id", "Nombre", seleccionada);
    }
}

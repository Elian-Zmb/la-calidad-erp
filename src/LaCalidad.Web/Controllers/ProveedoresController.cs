using LaCalidad.Web.Data;
using LaCalidad.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaCalidad.Web.Controllers;

[Authorize(Roles = "Administrador,BodegueroProduccion")]
public class ProveedoresController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProveedoresController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        const int pageSize = 10;
        page = page < 1 ? 1 : page;
        var query = _context.Proveedores.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(p => EF.Functions.ILike(p.Nombre, term) || EF.Functions.ILike(p.Identificacion, term));
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var items = await query.OrderBy(p => p.Nombre).ThenBy(p => p.Identificacion)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Query = q;
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.Total = total;
        return View(items);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();
        var proveedor = await _context.Proveedores.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (proveedor is null) return NotFound();
        return View(proveedor);
    }

    public IActionResult Create() => View(new Proveedor());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Proveedor proveedor)
    {
        if (await _context.Proveedores.AnyAsync(p => p.Identificacion == proveedor.Identificacion))
            ModelState.AddModelError(nameof(Proveedor.Identificacion), "Ya existe un proveedor con esta identificación.");

        if (!ModelState.IsValid) return View(proveedor);
        _context.Proveedores.Add(proveedor);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Proveedor creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();
        var proveedor = await _context.Proveedores.FindAsync(id.Value);
        if (proveedor is null) return NotFound();
        return View(proveedor);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Proveedor proveedor)
    {
        if (id != proveedor.Id) return NotFound();
        if (await _context.Proveedores.AnyAsync(p => p.Identificacion == proveedor.Identificacion && p.Id != id))
            ModelState.AddModelError(nameof(Proveedor.Identificacion), "Ya existe otro proveedor con esta identificación.");
        if (!ModelState.IsValid) return View(proveedor);

        _context.Update(proveedor);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Proveedor actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();
        var proveedor = await _context.Proveedores.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (proveedor is null) return NotFound();
        return View(proveedor);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var proveedor = await _context.Proveedores.FindAsync(id);
        if (proveedor is null) return NotFound();
        _context.Proveedores.Remove(proveedor);
        try
        {
            await _context.SaveChangesAsync();
            TempData["Success"] = "Proveedor eliminado.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "No se puede eliminar el proveedor porque tiene registros asociados.";
        }
        return RedirectToAction(nameof(Index));
    }
}

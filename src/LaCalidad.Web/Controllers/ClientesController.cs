using LaCalidad.Web.Data;
using LaCalidad.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaCalidad.Web.Controllers;

[Authorize(Roles = "Administrador,CajeroVendedor")]
public class ClientesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ClientesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? q, TipoCliente? tipoCliente, int page = 1)
    {
        const int pageSize = 10;
        page = page < 1 ? 1 : page;
        var query = _context.Clientes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(c => EF.Functions.ILike(c.Nombre, term) || EF.Functions.ILike(c.Identificacion, term));
        }
        if (tipoCliente.HasValue)
        {
            query = query.Where(c => c.TipoCliente == tipoCliente.Value);
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var items = await query.OrderBy(c => c.Nombre).ThenBy(c => c.Identificacion)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Query = q;
        ViewBag.TipoCliente = tipoCliente;
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.Total = total;
        return View(items);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();
        var cliente = await _context.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (cliente is null) return NotFound();
        return View(cliente);
    }

    public IActionResult Create() => View(new Cliente());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Cliente cliente)
    {
        if (await _context.Clientes.AnyAsync(c => c.Identificacion == cliente.Identificacion))
            ModelState.AddModelError(nameof(Cliente.Identificacion), "Ya existe un cliente con esta identificación.");
        if (cliente.EsConsumidorFinal)
            ModelState.AddModelError(nameof(Cliente.EsConsumidorFinal), "No se puede crear manualmente otro Consumidor Final.");

        if (!ModelState.IsValid) return View(cliente);

        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Cliente creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();
        var cliente = await _context.Clientes.FindAsync(id.Value);
        if (cliente is null) return NotFound();
        return View(cliente);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Cliente cliente)
    {
        if (id != cliente.Id) return NotFound();
        var existente = await _context.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (existente is null) return NotFound();

        if (existente.EsConsumidorFinal)
        {
            // Proteger identidad/estado del Consumidor Final
            cliente.Identificacion = existente.Identificacion;
            cliente.EsConsumidorFinal = true;
            cliente.Activo = true;
            cliente.TipoCliente = TipoCliente.Minorista;
            cliente.Nombre = "Consumidor Final";
        }

        if (await _context.Clientes.AnyAsync(c => c.Identificacion == cliente.Identificacion && c.Id != id))
            ModelState.AddModelError(nameof(Cliente.Identificacion), "Ya existe otro cliente con esta identificación.");
        if (!ModelState.IsValid) return View(cliente);

        _context.Update(cliente);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Cliente actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();
        var cliente = await _context.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (cliente is null) return NotFound();
        if (cliente.EsConsumidorFinal)
        {
            TempData["Error"] = "No se puede eliminar el cliente Consumidor Final.";
            return RedirectToAction(nameof(Index));
        }
        return View(cliente);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente is null) return NotFound();
        if (cliente.EsConsumidorFinal)
        {
            TempData["Error"] = "No se puede eliminar el cliente Consumidor Final.";
            return RedirectToAction(nameof(Index));
        }

        _context.Clientes.Remove(cliente);
        try
        {
            await _context.SaveChangesAsync();
            TempData["Success"] = "Cliente eliminado.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "No se puede eliminar el cliente porque tiene ventas asociadas. Desactívelo en su lugar.";
        }
        return RedirectToAction(nameof(Index));
    }
}

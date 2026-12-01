using Larkspan.Inventory.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Larkspan.Inventory.Controllers;

[ApiController]
[Route("api/stock")]
public class StockController(CommerceDbContext db) : ControllerBase
{
    public sealed record WarehouseView(string WarehouseCode, int OnHand, int Reserved, int Available);

    public sealed record StockView(string Sku, int Available, IReadOnlyList<WarehouseView> Warehouses);

    /// <summary>Stock for one SKU in every warehouse that carries it.</summary>
    [HttpGet("{sku}")]
    public async Task<ActionResult<StockView>> Get(string sku, CancellationToken ct)
    {
        var levels = await db.StockLevels.AsNoTracking()
            .Where(s => s.Sku == sku)
            .OrderBy(s => s.WarehouseCode)
            .ToListAsync(ct);
        if (levels.Count == 0)
        {
            return NotFound();
        }
        var warehouses = levels.Select(l => new WarehouseView(l.WarehouseCode, l.OnHand, l.Reserved, l.Available)).ToList();
        return new StockView(sku, warehouses.Sum(w => w.Available), warehouses);
    }

    /// <summary>What has been reserved for one order, and where.</summary>
    [HttpGet("reservations/{orderId:long}")]
    public async Task<ActionResult<IReadOnlyList<StockReservation>>> Reservations(long orderId, CancellationToken ct)
    {
        var rows = await db.StockReservations.AsNoTracking()
            .Where(r => r.OrderId == orderId)
            .ToListAsync(ct);
        return rows.Count == 0 ? NotFound() : rows;
    }
}

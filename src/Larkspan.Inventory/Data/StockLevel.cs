using System.ComponentModel.DataAnnotations.Schema;

namespace Larkspan.Inventory.Data;

/// <summary>A row of commerce.stock_levels (schema owned by commerce-db).</summary>
[Table("stock_levels", Schema = "commerce")]
public class StockLevel
{
    [Column("sku")]
    public string Sku { get; set; } = "";

    [Column("warehouse_code")]
    public string WarehouseCode { get; set; } = "";

    [Column("on_hand")]
    public int OnHand { get; set; }

    [Column("reserved")]
    public int Reserved { get; set; }

    [NotMapped]
    public int Available => Math.Max(0, OnHand - Reserved);
}

/// <summary>A row of commerce.stock_reservations, written only by reserve_stock.</summary>
[Table("stock_reservations", Schema = "commerce")]
public class StockReservation
{
    [Column("order_id")]
    public long OrderId { get; set; }

    [Column("sku")]
    public string Sku { get; set; } = "";

    [Column("warehouse_code")]
    public string WarehouseCode { get; set; } = "";

    [Column("quantity")]
    public int Quantity { get; set; }

    [Column("reserved_at")]
    public DateTimeOffset ReservedAt { get; set; }
}

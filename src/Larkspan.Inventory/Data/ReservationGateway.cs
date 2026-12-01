using Dapper;
using Npgsql;

namespace Larkspan.Inventory.Data;

public interface IReservationGateway
{
    /// <summary>Reserve every line of an order in one warehouse, or none of them.</summary>
    Task<bool> ReserveAsync(long orderId, string warehouseCode, CancellationToken ct);
}

/// <summary>Calls commerce.reserve_stock, which is idempotent per order.</summary>
public sealed class ReservationGateway(NpgsqlDataSource commerce) : IReservationGateway
{
    public async Task<bool> ReserveAsync(long orderId, string warehouseCode, CancellationToken ct)
    {
        await using var connection = await commerce.OpenConnectionAsync(ct);
        var reserved = await connection.QuerySingleAsync<bool?>(new CommandDefinition(
            "CALL commerce.reserve_stock(@OrderId, @WarehouseCode, NULL)",
            new { OrderId = orderId, WarehouseCode = warehouseCode },
            cancellationToken: ct));
        return reserved == true;
    }
}

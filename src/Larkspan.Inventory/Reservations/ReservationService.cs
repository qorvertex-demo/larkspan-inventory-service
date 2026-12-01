using Larkspan.Inventory.Data;
using Larkspan.Inventory.Erp;
using Larkspan.Inventory.Messaging;

namespace Larkspan.Inventory.Reservations;

public enum ReservationOutcome
{
    Reserved,
    CreditHold,
    OutOfStock,
}

public sealed record ReservationResult(ReservationOutcome Outcome, string? WarehouseCode = null);

/// <summary>
/// Decides where an order ships from. Partner orders are on account, so the ERP's
/// credit hold is checked first; then each warehouse is tried in preference order
/// until one can take the whole order.
/// </summary>
public sealed class ReservationService(
    IReservationGateway reservations,
    ICustomerCreditReader credit,
    IConfiguration config,
    ILogger<ReservationService> log)
{
    private readonly string[] _warehouses =
        config.GetSection("Inventory:WarehousePreference").Get<string[]>() is { Length: > 0 } w ? w : ["RNO1", "ATL2"];

    public async Task<ReservationResult> ReserveAsync(OrderPlacedMessage order, CancellationToken ct)
    {
        if (order.Channel == "partner" && await credit.IsOnCreditHoldAsync(order.CustomerRef, ct))
        {
            log.LogInformation("{Order}: customer {Customer} is on credit hold; not reserved", order.OrderNumber, order.CustomerRef);
            return new ReservationResult(ReservationOutcome.CreditHold);
        }

        foreach (var warehouse in _warehouses)
        {
            if (await reservations.ReserveAsync(order.OrderId, warehouse, ct))
            {
                return new ReservationResult(ReservationOutcome.Reserved, warehouse);
            }
        }

        log.LogWarning("{Order}: no single warehouse can take the whole order", order.OrderNumber);
        return new ReservationResult(ReservationOutcome.OutOfStock);
    }
}

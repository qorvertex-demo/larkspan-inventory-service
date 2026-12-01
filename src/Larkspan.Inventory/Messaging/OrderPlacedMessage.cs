namespace Larkspan.Inventory.Messaging;

/// <summary>The order.placed message, as order-service and order-events-bridge publish it.</summary>
public sealed record OrderPlacedMessage(
    long OrderId,
    string OrderNumber,
    string CustomerRef,
    string Channel,
    int TotalCents,
    string Currency,
    DateTimeOffset PlacedAt,
    IReadOnlyList<OrderPlacedMessage.Line> Lines)
{
    public sealed record Line(string Sku, int Quantity);
}

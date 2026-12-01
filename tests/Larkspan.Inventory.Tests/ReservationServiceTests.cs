using Larkspan.Inventory.Data;
using Larkspan.Inventory.Erp;
using Larkspan.Inventory.Messaging;
using Larkspan.Inventory.Reservations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Larkspan.Inventory.Tests;

public class ReservationServiceTests
{
    private sealed class FakeGateway(params string[] warehousesWithStock) : IReservationGateway
    {
        public List<string> Tried { get; } = [];

        public Task<bool> ReserveAsync(long orderId, string warehouseCode, CancellationToken ct)
        {
            Tried.Add(warehouseCode);
            return Task.FromResult(warehousesWithStock.Contains(warehouseCode));
        }
    }

    private sealed class FakeCredit(params string[] held) : ICustomerCreditReader
    {
        public int Lookups { get; private set; }

        public Task<bool> IsOnCreditHoldAsync(string customerNo, CancellationToken ct)
        {
            Lookups++;
            return Task.FromResult(held.Contains(customerNo));
        }
    }

    private static IConfiguration Preference(params string[] warehouses) =>
        new ConfigurationBuilder().AddInMemoryCollection(
            warehouses.Select((w, i) => new KeyValuePair<string, string?>($"Inventory:WarehousePreference:{i}", w)))
        .Build();

    private static OrderPlacedMessage Order(string channel, string customer = "C-100245") =>
        new(42, "LK-00100042", customer, channel, 38900, "USD", DateTimeOffset.UtcNow,
            [new OrderPlacedMessage.Line("TNT-2P-ULTRA", 1)]);

    private static ReservationService Service(IReservationGateway g, ICustomerCreditReader c, IConfiguration cfg) =>
        new(g, c, cfg, NullLogger<ReservationService>.Instance);

    [Fact]
    public async Task ReservesInTheFirstPreferredWarehouseThatCanTakeTheOrder()
    {
        var gateway = new FakeGateway("ATL2");
        var result = await Service(gateway, new FakeCredit(), Preference("RNO1", "ATL2")).ReserveAsync(Order("web"), default);

        Assert.Equal(ReservationOutcome.Reserved, result.Outcome);
        Assert.Equal("ATL2", result.WarehouseCode);
        Assert.Equal(["RNO1", "ATL2"], gateway.Tried);
    }

    [Fact]
    public async Task OutOfStockWhenNoWarehouseCanTakeTheWholeOrder()
    {
        var result = await Service(new FakeGateway(), new FakeCredit(), Preference("RNO1", "ATL2")).ReserveAsync(Order("web"), default);
        Assert.Equal(ReservationOutcome.OutOfStock, result.Outcome);
    }

    [Fact]
    public async Task APartnerOrderOnCreditHoldIsNotReserved()
    {
        var gateway = new FakeGateway("RNO1");
        var result = await Service(gateway, new FakeCredit("C-100245"), Preference("RNO1")).ReserveAsync(Order("partner"), default);

        Assert.Equal(ReservationOutcome.CreditHold, result.Outcome);
        Assert.Empty(gateway.Tried);
    }

    [Fact]
    public async Task AWebOrderIsPrepaidSoTheErpIsNotAsked()
    {
        var credit = new FakeCredit("C-100245");
        var result = await Service(new FakeGateway("RNO1"), credit, Preference("RNO1")).ReserveAsync(Order("web"), default);

        Assert.Equal(ReservationOutcome.Reserved, result.Outcome);
        Assert.Equal(0, credit.Lookups);
    }

    [Fact]
    public async Task FallsBackToTheDefaultPreferenceWhenNoneIsConfigured()
    {
        var gateway = new FakeGateway("RNO1");
        await Service(gateway, new FakeCredit(), new ConfigurationBuilder().Build()).ReserveAsync(Order("web"), default);
        Assert.Equal(["RNO1"], gateway.Tried);
    }

    [Fact]
    public void AvailableStockIsNeverNegative()
    {
        Assert.Equal(0, new StockLevel { OnHand = 12, Reserved = 14 }.Available);
        Assert.Equal(2, new StockLevel { OnHand = 3, Reserved = 1 }.Available);
    }
}

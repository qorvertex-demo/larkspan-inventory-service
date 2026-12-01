using System.Text.Json;
using Confluent.Kafka;
using Larkspan.Inventory.Reservations;

namespace Larkspan.Inventory.Messaging;

/// <summary>
/// Reserves stock for every order.placed, from the storefront and (through the
/// order-events-bridge) from the legacy ERP alike. Offsets are committed only
/// after the reservation is decided; reserve_stock is idempotent, so a redelivery
/// after a crash reserves nothing twice.
/// </summary>
public sealed class OrderPlacedConsumer(
    IConfiguration config,
    IServiceScopeFactory scopes,
    ILogger<OrderPlacedConsumer> log) : BackgroundService
{
    public const string Topic = "order.placed";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Run(() => Consume(stoppingToken), stoppingToken);

    private async Task Consume(CancellationToken ct)
    {
        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"] ?? "kafka:9092",
            GroupId = "inventory-service",
            EnableAutoCommit = false,
            AutoOffsetReset = AutoOffsetReset.Earliest,
        };

        using var consumer = new ConsumerBuilder<string, string>(consumerConfig).Build();
        consumer.Subscribe("order.placed");

        while (!ct.IsCancellationRequested)
        {
            ConsumeResult<string, string> record;
            try
            {
                record = consumer.Consume(ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            var order = JsonSerializer.Deserialize<OrderPlacedMessage>(record.Message.Value, Json);
            if (order is null)
            {
                log.LogError("unreadable order.placed at offset {Offset}; skipped", record.TopicPartitionOffset);
                consumer.Commit(record);
                continue;
            }

            using var scope = scopes.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<ReservationService>();
            var result = await service.ReserveAsync(order, ct);
            log.LogInformation("{Order}: {Outcome} {Warehouse}", order.OrderNumber, result.Outcome, result.WarehouseCode);
            consumer.Commit(record);
        }

        consumer.Close();
    }
}

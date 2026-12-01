> **Part of the [QorVertex live demo](https://qorvertex.com).** A small sample application that shows one part of Larkspan Outfitters, a fictional retailer whose repositories span two generations of technology, coupled through shared databases, message queues and API contracts. It is intentionally minimal and not production code.

# inventory-service

> **Larkspan Outfitters is a fictional company.** This repository is sample code
> written for the QorVertex demo; the business, its people and its data are invented.

Stock reservation, in ASP.NET Core. For every order placed — on the storefront,
or in the legacy ERP and relayed by the order-events-bridge — it reserves stock
in the first warehouse that can ship the whole order.

| | |
|---|---|
| consumes | Kafka `order.placed` (group `inventory-service`) |
| database (commerce) | calls `commerce.reserve_stock` (Dapper); reads `commerce.stock_levels`, `commerce.stock_reservations` (EF Core) |
| database (ERP) | reads `erp.Customer.CreditHold` on SQL Server (Dapper) |
| exposes | `GET /api/stock/{sku}`, `GET /api/stock/reservations/{orderId}`, `GET /healthz` |

**Why it still reads the ERP.** Partner orders are on account, and the ERP is
still where credit holds are set. Until credit moves out of the ERP, this
service is one of the reasons `erp.Customer` cannot be retired.

## Configuration

| key | |
|---|---|
| `ConnectionStrings__Commerce` | PostgreSQL (Npgsql) |
| `ConnectionStrings__Erp` | SQL Server (read-only login) |
| `Kafka__BootstrapServers` | default `kafka:9092` |
| `Inventory__WarehousePreference__0`, `__1`, … | default `RNO1`, `ATL2` |

## Build and test

```bash
dotnet test
docker build -t larkspan/inventory-service .   # runs the tests too
```

## License

MIT

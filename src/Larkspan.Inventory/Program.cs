using Larkspan.Inventory.Data;
using Larkspan.Inventory.Erp;
using Larkspan.Inventory.Messaging;
using Larkspan.Inventory.Reservations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var commerce = builder.Configuration.GetConnectionString("Commerce")
    ?? throw new InvalidOperationException("ConnectionStrings:Commerce is not set");

builder.Services.AddSingleton(NpgsqlDataSource.Create(commerce));
builder.Services.AddDbContext<CommerceDbContext>(o => o.UseNpgsql(commerce));
builder.Services.AddSingleton<IReservationGateway, ReservationGateway>();
builder.Services.AddSingleton<ICustomerCreditReader, CustomerCreditReader>();
builder.Services.AddScoped<ReservationService>();
builder.Services.AddHostedService<OrderPlacedConsumer>();
builder.Services.AddControllers();
builder.Services.AddHealthChecks();

var app = builder.Build();
app.MapControllers();
app.MapHealthChecks("/healthz");
app.Run();

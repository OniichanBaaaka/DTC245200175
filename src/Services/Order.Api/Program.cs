using System.Text.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Order.Api.Data;
using Order.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("OrderDb"));

var app = builder.Build();

// Seed du lieu mon an
var sampleMenu = new List<MenuItemDto>
{
    new(1, "Pho bo", 20000, "Ngon"),
    new(2, "Banh mi", 15000, "Gion"),
    new(3, "Bun cha", 25000, "ngon"),
    new(4, "Com tam", 30000, "ngon")
};

//Xem danh sach mon an
app.MapGet("/menu", () => Results.Ok(sampleMenu))
    .WithName("GetMenu");

// Xem tat cac don dat mon 
app.MapGet("/orders", async (AppDbContext db) =>
{
    var entities = await db.Orders.OrderByDescending(o => o.CreatedAt).ToListAsync();

    var orders = entities.Select(e => new OrderDto(
        e.Id,
        e.CustomerName,
        JsonSerializer.Deserialize<List<OrderItemDto>>(e.ItemJson) ?? new(),
        e.TotalAmount,
        e.Status,
        e.CreatedAt,
        e.UpdatedAt
        ));
    return Results.Ok(orders);

}).WithName("GetOrders");

//Tra cuu don mon theo ID
app.MapGet("/orders/{id:guid}", async (Guid id, AppDbContext db) =>
{
    var entity = await db.Orders.FindAsync(id);
    if (entity is null)
    {
        return Results.NotFound(new { Message = $"Khong tim thay don mon voi ID: {id}" });
    }

    var orderDto = new OrderDto(
        entity.Id,
        entity.CustomerName,
        JsonSerializer.Deserialize<List<OrderItemDto>>(entity.ItemJson) ?? new(),
        entity.TotalAmount,
        entity.Status,
        entity.CreatedAt,
        entity.UpdatedAt
    );

    return Results.Ok(orderDto);
}).WithName("GetOrderById");

// Tao don dat mon moi va day vao queue
app.MapPost("/orders", async ([FromBody] CreateOrderRequest request, AppDbContext db, IConfiguration config) =>
{
if (string.IsNullOrWhiteSpace(request.CustomerName) || request.Items == null || !request.Items.Any())
{
    return Results.BadRequest(new { Message = "Ten khach hang va danh sach mon an khong duoc de trong" });
}
// Tinh tong tien
var totalAmount = request.Items.Sum(i => i.Price * i.Quantity);
var now = DateTime.UtcNow;

// Luu don dat mon vao database
var orderEntity = new OrderEntity
{
    Id = Guid.NewGuid(),
    CustomerName = request.CustomerName,
    ItemJson = JsonSerializer.Serialize(request.Items),
    TotalAmount = totalAmount,
    Status = OrderStatus.Pending,
    CreatedAt = now,
    UpdatedAt = now
};

db.Orders.Add(orderEntity);
await db.SaveChangesAsync();

// Day don dat mon vao queue RabbitMQ
var rabbitHost = config["RabbitMQ:Host"] ?? "localhost";
var factory = new ConnectionFactory() { HostName = rabbitHost };

try
{
    using var connection = await factory.CreateConnectionAsync();
    using var channel = await connection.CreateChannelAsync();

    //khai bao queue
    await channel.QueueDeclareAsync(
        queue: "kitchen.oders.jobs",
        durable: true,
        exclusive: false,
        autoDelete: false,
        arguments: null
        );
    var jobMessage = new OrderJobMessages(orderEntity.Id, orderEntity.CreatedAt);
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(jobMessage));

    await channel.BasicPublishAsync(
        exchange: "",
        routingKey: "kitchen.oders.jobs",
        body: body
        );
    app.Logger.LogInformation("Da day don dat mon vao queue RabbitMQ: {OrderId}", orderEntity.Id);
}
catch (Exception ex)
{
    app.Logger.LogWarning("Chua the ket noi RabbitMQ ({Host}): {Message}. Don hang da duoc luu DB.", rabbitHost, ex.Message);
}
var responseDto = new OrderDto(
    orderEntity.Id,
    orderEntity.CustomerName,
    request.Items,
    orderEntity.TotalAmount,
    orderEntity.Status,
    orderEntity.CreatedAt,
    orderEntity.UpdatedAt
);
return Results.Created($"/oders/{orderEntity.Id}", responseDto);
}).WithName("CreateOrder");
app.Run();
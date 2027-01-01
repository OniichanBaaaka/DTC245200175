using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Order.Api.Data;
using Order.Contracts;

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
app.Run();
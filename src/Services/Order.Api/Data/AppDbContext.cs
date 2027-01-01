using Microsoft.EntityFrameworkCore;
using Order.Contracts;

namespace Order.Api.Data;
public class OrderEntity
{
    public Guid Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string ItemJson { get; set; } = "[]"; // Luu danh sach item dang JSON
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options){}
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();
}
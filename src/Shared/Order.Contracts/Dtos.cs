namespace Order.Contracts;

//DTO món ăn trong menu
public record MenuItemDto(int Id, string Name, decimal Price, string Description);

//DTO từng món ăn trong đơn
public record OrderItemDto(int MenuItemId, string MenuItemName , int Quantity, decimal Price);

//DTO yêu cầu tạo đơn món từ Client
public record CreateOrderRequest(string CustomerName, List<OrderItemDto> Items);

//DTO trả về thông tin đơn món
public record OrderDto(
    Guid Id,
    string CustomerName,
    List<OrderItemDto> Items,
    decimal TotalAmount,
    OrderStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
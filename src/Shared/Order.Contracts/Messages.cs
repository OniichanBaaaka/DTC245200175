namespace Order.Contracts;

public record OrderJobMessages(
    Guid OrderId,
    DateTime CreatedAt
    );
public record OrderStatusChangedEvent(
    Guid OrderID,
    OrderStatus NewStatus,
    DateTime UpdateAt
    );
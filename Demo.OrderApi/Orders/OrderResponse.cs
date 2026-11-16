namespace Demo.OrderApi.Orders;

public sealed record OrderResponse(Guid OrderId, string Item, decimal Amount, Guid PaymentId);

namespace Demo.OrderApi.Payments;

/// <summary>What the Payment API sends back.</summary>
public sealed record PaymentResponse(Guid Id, Guid OrderId, decimal Amount, DateTime CreatedUtc);

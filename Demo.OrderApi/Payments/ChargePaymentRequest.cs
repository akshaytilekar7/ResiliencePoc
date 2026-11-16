namespace Demo.OrderApi.Payments;

/// <summary>What we send to the Payment API.</summary>
public sealed record ChargePaymentRequest(Guid OrderId, decimal Amount);

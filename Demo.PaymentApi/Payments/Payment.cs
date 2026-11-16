namespace Demo.PaymentApi.Payments;

public sealed record Payment(Guid Id, Guid OrderId, decimal Amount, DateTime CreatedUtc);

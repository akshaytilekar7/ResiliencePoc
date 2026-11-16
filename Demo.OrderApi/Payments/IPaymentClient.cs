namespace Demo.OrderApi.Payments;

public interface IPaymentClient
{
    Task<PaymentResponse> CreatePaymentAsync(Guid orderId, decimal amount, CancellationToken cancellationToken);
}

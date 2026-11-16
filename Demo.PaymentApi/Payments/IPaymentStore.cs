namespace Demo.PaymentApi.Payments;

public interface IPaymentStore
{
    void Add(Payment payment);

    IReadOnlyList<Payment> GetAll();
}

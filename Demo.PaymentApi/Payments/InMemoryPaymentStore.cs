using System.Collections.Concurrent;

namespace Demo.PaymentApi.Payments;

/// <summary>Keeps payments in memory. Lets us see "how many times was the card charged?".</summary>
public sealed class InMemoryPaymentStore : IPaymentStore
{
    private readonly ConcurrentQueue<Payment> _payments = new();

    public void Add(Payment payment)
    {
        _payments.Enqueue(payment);
    }

    public IReadOnlyList<Payment> GetAll()
    {
        return _payments.ToArray();
    }
}

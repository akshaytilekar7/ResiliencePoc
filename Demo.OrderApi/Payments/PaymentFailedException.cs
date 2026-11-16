namespace Demo.OrderApi.Payments;

/// <summary>
/// The payment could not be done. One simple exception for the caller,
/// with a <see cref="Reason"/> that says which protection (or problem) caused it.
/// </summary>
public sealed class PaymentFailedException(string message, PaymentFailureReason reason, Exception innerException)
    : Exception(message, innerException)
{
    public PaymentFailureReason Reason { get; } = reason;
}

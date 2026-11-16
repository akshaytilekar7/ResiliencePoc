namespace Demo.OrderApi.Payments;

/// <summary>Which protection (or problem) stopped the payment. Shown in the logs and in the response.</summary>
public enum PaymentFailureReason
{
    /// <summary>Payment answered with an error (for example 503, 429) or the connection failed.</summary>
    PaymentError,

    /// <summary>Payment did not answer in time (timeout).</summary>
    Timeout,

    /// <summary>The circuit breaker is open, so we did not even call Payment.</summary>
    CircuitOpen,

    /// <summary>The bulkhead is full (too many payments in progress), so we did not even call Payment.</summary>
    BulkheadFull
}

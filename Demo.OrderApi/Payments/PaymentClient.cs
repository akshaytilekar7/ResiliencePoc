using Polly.CircuitBreaker;
using Polly.RateLimiting;
using Polly.Timeout;

namespace Demo.OrderApi.Payments;

/// <summary>
/// Calls the Payment API over HTTP.
/// The resilience (bulkhead, retry, breaker, timeout) is added in Program.cs, not here.
/// Here we only turn each technical exception into one clear <see cref="PaymentFailedException"/>.
/// </summary>
public sealed class PaymentClient(HttpClient httpClient) : IPaymentClient
{
    public async Task<PaymentResponse> CreatePaymentAsync(Guid orderId, decimal amount, CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.PostAsJsonAsync("payments", new ChargePaymentRequest(orderId, amount), cancellationToken);

            response.EnsureSuccessStatusCode();   // 4xx / 5xx -> HttpRequestException

            var payment = await response.Content.ReadFromJsonAsync<PaymentResponse>(cancellationToken);
            return payment!;
        }
        catch (RateLimiterRejectedException ex)
        {
            throw new PaymentFailedException("Bulkhead is full: too many payments in progress, Payment was not called.",
                PaymentFailureReason.BulkheadFull, ex);
        }
        catch (BrokenCircuitException ex)
        {
            throw new PaymentFailedException("Circuit breaker is open: Payment is being skipped for a while, Payment was not called.",
                PaymentFailureReason.CircuitOpen, ex);
        }
        catch (TimeoutRejectedException ex)
        {
            throw new PaymentFailedException("Timeout: Payment did not answer in time.",
                PaymentFailureReason.Timeout, ex);
        }
        catch (HttpRequestException ex)
        {
            throw new PaymentFailedException($"Payment returned an error or the connection failed: {ex.Message}",
                PaymentFailureReason.PaymentError, ex);
        }
    }
}

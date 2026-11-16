using System.Net;
using Demo.OrderApi.Payments;
using Demo.OrderApi.Recommendations;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.Fallback;
using Polly.Timeout;
using Prometheus;

namespace Demo.OrderApi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            builder.Services.AddOpenApi();

            // Typed client: whoever asks for IPaymentClient gets a PaymentClient with this HttpClient.
            // Resilience (timeout, retry, breaker...) will be added on this one registration.
            var paymentClientBuilder = builder.Services.AddHttpClient<IPaymentClient, PaymentClient>(client =>
            {
                client.BaseAddress = new Uri(builder.Configuration["PaymentApi:BaseUrl"]!);
            });

            paymentClientBuilder.AddResilienceHandler("payment", pipeline =>
            {
                // The order we add them = outside to inside:
                // bulkhead, retry, circuit breaker, attempt timeout.

                // Step 4: bulkhead. At most 3 orders may be waiting on Payment at the same time.
                // The 4th gets rejected immediately (queueLimit 0), so a slow Payment cannot pile up work here.
                // It is outside retry, so one order uses one slot, however many attempts it makes.
                // Demo value: real value = calls per second x normal latency x about 2.
                pipeline.AddConcurrencyLimiter(permitLimit: 3, queueLimit: 0);

                // Step 2: retry short glitches (503, 429, timeout, connection errors).
                // 2 retries = 3 attempts. Wait 200 ms, then about 400 ms, with random jitter.
                // If Payment sends Retry-After (429), wait that long instead.
                pipeline.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = 2,
                    Delay = TimeSpan.FromMilliseconds(200),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    ShouldRetryAfterHeader = true
                });

                // Step 3: circuit breaker. If at least half of the recent calls fail, stop calling Payment
                // for 15 seconds (calls fail instantly), then let one test call through.
                // It sits inside retry, so every single attempt counts, and outside the timeout, so it sees timeouts.
                pipeline.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    SamplingDuration = TimeSpan.FromSeconds(30),   // look at the last 30 s
                    MinimumThroughput = 5,                         // need at least 5 calls before judging (demo value)
                    FailureRatio = 0.5,                            // 50% or more failed = open
                    BreakDuration = TimeSpan.FromSeconds(15)       // stay open 15 s
                });

                // Step 1: each attempt may take at most 2 seconds (Payment's normal p99 is under 1 s).
                pipeline.AddTimeout(TimeSpan.FromSeconds(2));
            });

            // A second client, for a NON-critical service: "you may also like...".
            // Different service = its own pipeline with its own numbers (Way B from the notes).
            var recommendationClientBuilder = builder.Services.AddHttpClient<IRecommendationClient, RecommendationClient>(client =>
            {
                client.BaseAddress = new Uri(builder.Configuration["RecommendationApi:BaseUrl"]!);
            });

            recommendationClientBuilder.AddResilienceHandler("recommendation", (pipeline, context) =>
            {
                var logger = context.ServiceProvider.GetRequiredService<ILogger<RecommendationClient>>();

                // Step 5b: Polly's fallback. Outermost layer, so it catches whatever fails below it.
                // If the call fails (error status, connection problem, timeout), Polly swaps the failed result
                // for a default list. The caller gets 200 and never sees the failure.
                pipeline.AddFallback(new FallbackStrategyOptions<HttpResponseMessage>
                {
                    ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                        .Handle<HttpRequestException>()
                        .Handle<TimeoutRejectedException>()
                        .HandleResult(response => !response.IsSuccessStatusCode),

                    FallbackAction = _ => Outcome.FromResultAsValueTask(new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(new[] { "Popular: USB-C cable", "Popular: Laptop sleeve", "Popular: Wireless mouse" })
                    }),

                    // Never hide a fallback: always log it, so a real outage cannot go unnoticed.
                    OnFallback = args =>
                    {
                        var reason = args.Outcome.Exception?.GetType().Name
                                     ?? $"HTTP {(int)args.Outcome.Result!.StatusCode}";
                        logger.LogWarning("Recommendations fallback used. Reason: {Reason}", reason);
                        return default;
                    }
                });

                // Not critical, so do not wait long: 1 second, no retry.
                pipeline.AddTimeout(TimeSpan.FromSeconds(1));
            });

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            // No HTTPS redirect and no auth: local demo over plain http.
            app.MapControllers();

            // Observability step 1: publish the current metrics as plain text on /metrics, for Prometheus to scrape.
            // (Same prometheus-net library and same call as EC.Api.)
            app.MapMetrics();

            app.Run();
        }
    }
}

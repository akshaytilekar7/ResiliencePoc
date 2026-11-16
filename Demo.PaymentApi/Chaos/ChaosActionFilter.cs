using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Demo.PaymentApi.Chaos;

/// <summary>
/// Makes an action misbehave according to the current <see cref="ChaosMode"/>.
/// Put it on any action with [ServiceFilter(typeof(ChaosActionFilter))].
/// The controller stays clean: it knows nothing about chaos.
/// </summary>
public sealed class ChaosActionFilter(IChaosState chaosState, ILogger<ChaosActionFilter> logger) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var mode = chaosState.Mode;
        var http = context.HttpContext;

        logger.LogInformation("{Method} {Path} received. Chaos mode: {Mode}", http.Request.Method, http.Request.Path, mode);

        switch (mode)
        {
            case ChaosMode.Slow:
                // RequestAborted: if the caller gives up (timeout), we stop waiting too.
                await Task.Delay(TimeSpan.FromSeconds(10), http.RequestAborted);
                await next();
                break;

            case ChaosMode.Flaky:
                // Odd calls fail, even calls work: one retry is enough to get through.
                if (chaosState.NextCallNumber() % 2 == 1)
                    context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
                else
                    await next();
                break;

            case ChaosMode.Http503:
                context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
                break;

            case ChaosMode.Http429:
                http.Response.Headers.RetryAfter = "5";
                context.Result = new StatusCodeResult(StatusCodes.Status429TooManyRequests);
                break;

            case ChaosMode.Drop:
                // The work is done (payment saved), but the caller never receives the answer.
                await next();
                http.Abort();
                break;

            default:
                await next();
                break;
        }
    }
}

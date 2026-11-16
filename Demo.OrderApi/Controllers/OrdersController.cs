using System.Diagnostics;
using Demo.OrderApi.Orders;
using Demo.OrderApi.Payments;
using Microsoft.AspNetCore.Mvc;

namespace Demo.OrderApi.Controllers;

[ApiController]
[Route("orders")]
public class OrdersController(IPaymentClient paymentClient, ILogger<OrdersController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var orderId = Guid.NewGuid();
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var payment = await paymentClient.CreatePaymentAsync(orderId, request.Amount, cancellationToken);

            logger.LogInformation("Order {OrderId} paid (payment {PaymentId}) in {ElapsedMs} ms", orderId, payment.Id, stopwatch.ElapsedMilliseconds);

            return Ok(new OrderResponse(orderId, request.Item, request.Amount, payment.Id));
        }
        catch (PaymentFailedException ex)
        {
            logger.LogWarning("Order {OrderId} failed after {ElapsedMs} ms. Reason: {Reason}. {Message}",
                orderId, stopwatch.ElapsedMilliseconds, ex.Reason, ex.Message);

            return Problem(title: "Payment failed", detail: ex.Message, statusCode: StatusCodes.Status502BadGateway);
        }
    }
}

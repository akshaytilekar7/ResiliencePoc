using Demo.PaymentApi.Chaos;
using Demo.PaymentApi.Payments;
using Microsoft.AspNetCore.Mvc;

namespace Demo.PaymentApi.Controllers;

[ApiController]
[Route("payments")]
public class PaymentsController(IPaymentStore store) : ControllerBase
{
    /// <summary>Takes a payment. The chaos filter decides if this call is slow, fails or drops.</summary>
    [HttpPost]
    [ServiceFilter(typeof(ChaosActionFilter))]
    public ActionResult<Payment> Create(CreatePaymentRequest request)
    {
        var payment = new Payment(Guid.NewGuid(), request.OrderId!.Value, request.Amount, DateTime.UtcNow);
        store.Add(payment);
        return Ok(payment);
    }

    /// <summary>Shows every payment taken so far (no chaos here). Duplicates show up in this list.</summary>
    [HttpGet]
    public ActionResult<IReadOnlyList<Payment>> GetAll() => Ok(store.GetAll());
}

using Demo.PaymentApi.Chaos;
using Microsoft.AspNetCore.Mvc;

namespace Demo.PaymentApi.Controllers;

/// <summary>
/// A second fake dependency: "you may also like..." (NOT critical).
/// It lives in this project only because it is a POC, and it uses the same chaos switch as payments.
/// </summary>
[ApiController]
[Route("recommendations")]
public class RecommendationsController : ControllerBase
{
    [HttpGet]
    [ServiceFilter(typeof(ChaosActionFilter))]
    public ActionResult<string[]> Get() => Ok(new[] { "Mouse", "Keyboard", "Monitor" });
}

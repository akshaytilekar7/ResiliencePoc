using Demo.PaymentApi.Chaos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Demo.PaymentApi.Controllers;

/// <summary>The switch you flip while the Order API is running.</summary>
[ApiController]
[Route("chaos")]
public class ChaosController(IChaosState chaosState) : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { mode = chaosState.Mode.ToString() });
    }

    /// <summary>POST /chaos?mode=ok | slow | drop | 503 | 429</summary>
    [HttpPost]
    public IActionResult Set([FromQuery, BindRequired] ChaosMode mode)
    {
        chaosState.Mode = mode;
        return Ok(new { mode = mode.ToString() });
    }
}

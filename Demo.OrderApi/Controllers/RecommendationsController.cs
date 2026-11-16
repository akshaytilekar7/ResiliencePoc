using Demo.OrderApi.Recommendations;
using Microsoft.AspNetCore.Mvc;

namespace Demo.OrderApi.Controllers;

[ApiController]
[Route("recommendations")]
public class RecommendationsController(IRecommendationClient recommendationClient) : ControllerBase
{
    /// <summary>Always answers 200: if the Recommendation service fails, Polly's fallback supplies a default list.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<string>> Get(CancellationToken cancellationToken)
    {
        return await recommendationClient.GetAsync(cancellationToken);
    }
}

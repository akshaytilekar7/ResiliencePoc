namespace Demo.OrderApi.Recommendations;

/// <summary>
/// Calls the Recommendation service. No try/catch here on purpose:
/// the fallback lives in the HttpClient pipeline (Program.cs), so this class never sees a failure.
/// </summary>
public sealed class RecommendationClient(HttpClient httpClient) : IRecommendationClient
{
    public async Task<IReadOnlyList<string>> GetAsync(CancellationToken cancellationToken)
    {
        var items = await httpClient.GetFromJsonAsync<List<string>>("recommendations", cancellationToken);
        return items ?? [];
    }
}

namespace Demo.OrderApi.Recommendations;

/// <summary>"You may also like..." from the Recommendation service. Nice to have, not critical.</summary>
public interface IRecommendationClient
{
    Task<IReadOnlyList<string>> GetAsync(CancellationToken cancellationToken);
}

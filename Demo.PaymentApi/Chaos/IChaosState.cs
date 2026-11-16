namespace Demo.PaymentApi.Chaos;

/// <summary>Holds the current chaos mode. One value shared by all requests.</summary>
public interface IChaosState
{
    ChaosMode Mode { get; set; }

    /// <summary>1 for the first payment call, 2 for the second, and so on.</summary>
    long NextCallNumber();
}

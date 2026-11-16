namespace Demo.PaymentApi.Chaos;

/// <summary>In-memory chaos mode. Registered as a singleton, so it must be thread-safe.</summary>
public sealed class ChaosState : IChaosState
{
    private int _mode = (int)ChaosMode.Ok;

    public ChaosMode Mode
    {
        get => (ChaosMode)Volatile.Read(ref _mode);
        set => Volatile.Write(ref _mode, (int)value);
    }

    private long _callNumber;

    public long NextCallNumber() => Interlocked.Increment(ref _callNumber);
}

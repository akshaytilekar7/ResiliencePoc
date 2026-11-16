namespace Demo.PaymentApi.Chaos;

/// <summary>
/// How the fake Payment API should behave right now.
/// The numbers for Http503 / Http429 are the real status codes, so
/// POST /chaos?mode=503 and POST /chaos?mode=429 work as well as mode=slow, mode=drop, mode=ok.
/// </summary>
public enum ChaosMode
{
    /// <summary>Works normally.</summary>
    Ok = 0,

    /// <summary>Waits a long time, then works normally (a slow dependency).</summary>
    Slow = 1,

    /// <summary>Does the work, then cuts the connection, so the caller never gets the answer.</summary>
    Drop = 2,

    /// <summary>Fails with 503 on every odd call (1st, 3rd, ...) and works on every even call. A short glitch.</summary>
    Flaky = 3,

    /// <summary>Returns 503 Service Unavailable without doing any work.</summary>
    Http503 = 503,

    /// <summary>Returns 429 Too Many Requests (with Retry-After) without doing any work.</summary>
    Http429 = 429
}

namespace MpftClinicSpace.Tests.Fakes;

/// <summary>A clock that always returns the same time, so date rules can be tested reliably.</summary>
public sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}

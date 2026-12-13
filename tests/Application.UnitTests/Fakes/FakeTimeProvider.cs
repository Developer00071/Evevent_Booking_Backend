namespace Application.UnitTests.Fakes;

/// <summary>Fixed, controllable clock for deterministic tests.</summary>
public sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
{
    public static readonly DateTime DefaultNow = new(2027, 3, 1, 12, 0, 0, DateTimeKind.Utc);

    public FakeTimeProvider() : this(new DateTimeOffset(DefaultNow)) { }

    public DateTimeOffset Now { get; set; } = now;

    public DateTime UtcNow => Now.UtcDateTime;

    public override DateTimeOffset GetUtcNow() => Now;
}

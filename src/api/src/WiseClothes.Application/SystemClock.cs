namespace WiseClothes.Application;

/// <summary>Default <see cref="IClock"/> backed by the system clock.</summary>
public sealed class SystemClock : IClock
{
    /// <summary>Gets the current UTC instant.</summary>
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

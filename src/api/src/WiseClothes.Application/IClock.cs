
namespace WiseClothes.Application;

/// <summary>Clock port so meter windows are testable.</summary>
public interface IClock
{
    /// <summary>Gets the current UTC instant.</summary>
    DateTimeOffset UtcNow { get; }
}

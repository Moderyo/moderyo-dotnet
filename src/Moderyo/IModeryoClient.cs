using Moderyo.Models;

namespace Moderyo;

/// <summary>
/// Interface for Moderyo moderation client
/// </summary>
public interface IModeryoClient : IDisposable
{
    /// <summary>Moderate a single text</summary>
    Task<ModerationResult> ModerateAsync(string input, ModerationOptions? options = null);

    /// <summary>Moderate with full request configuration</summary>
    Task<ModerationResult> ModerateAsync(ModerationRequest request, ModerationOptions? options = null);

    /// <summary>Moderate multiple texts</summary>
    Task<BatchModerationResult> ModerateBatchAsync(IEnumerable<string> inputs, ModerationOptions? options = null);

    /// <summary>Check API health</summary>
    Task<bool> HealthCheckAsync();
}

namespace Moderyo;

/// <summary>
/// Configuration options for ModeryoClient
/// </summary>
public class ModeryoOptions
{
    /// <summary>API key for authentication</summary>
    public required string ApiKey { get; set; }

    /// <summary>Base URL of the Moderyo API</summary>
    public string BaseUrl { get; set; } = "https://api.moderyo.com";

    /// <summary>HTTP request timeout</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Maximum retry attempts for transient failures</summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>Base delay between retries (exponential backoff)</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>Default model to use</summary>
    public string DefaultModel { get; set; } = "omni-moderation-latest";
}

namespace Moderyo;

/// <summary>
/// Base exception for all Moderyo SDK errors
/// </summary>
public class ModeryoException : Exception
{
    /// <summary>
    /// Error code
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// HTTP status code (if applicable)
    /// </summary>
    public int? StatusCode { get; }

    /// <summary>
    /// Request ID for debugging
    /// </summary>
    public string? RequestId { get; }

    public ModeryoException(string message, string code = "MODERYO_ERROR", int? statusCode = null, string? requestId = null)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
        RequestId = requestId;
    }

    public ModeryoException(string message, Exception innerException, string code = "MODERYO_ERROR")
        : base(message, innerException)
    {
        Code = code;
    }
}

/// <summary>
/// Thrown when API key is missing, invalid, or expired
/// </summary>
public class AuthenticationException : ModeryoException
{
    public AuthenticationException(string message = "Invalid or missing API key", string? requestId = null)
        : base(message, "AUTHENTICATION_ERROR", 401, requestId)
    {
    }
}

/// <summary>
/// Thrown when rate limit is exceeded
/// </summary>
public class RateLimitException : ModeryoException
{
    /// <summary>
    /// Time to wait before retrying
    /// </summary>
    public TimeSpan RetryAfter { get; }

    /// <summary>
    /// Request limit
    /// </summary>
    public int Limit { get; }

    /// <summary>
    /// Remaining requests
    /// </summary>
    public int Remaining { get; }

    /// <summary>
    /// When the rate limit resets
    /// </summary>
    public DateTimeOffset Reset { get; }

    public RateLimitException(
        string message = "Rate limit exceeded",
        TimeSpan? retryAfter = null,
        int limit = 0,
        int remaining = 0,
        DateTimeOffset? reset = null,
        string? requestId = null)
        : base(message, "RATE_LIMIT_ERROR", 429, requestId)
    {
        RetryAfter = retryAfter ?? TimeSpan.FromMinutes(1);
        Limit = limit;
        Remaining = remaining;
        Reset = reset ?? DateTimeOffset.UtcNow.Add(RetryAfter);
    }
}

/// <summary>
/// Thrown when request validation fails
/// </summary>
public class ValidationException : ModeryoException
{
    /// <summary>
    /// Field that failed validation
    /// </summary>
    public string? Field { get; }

    /// <summary>
    /// Validation error details
    /// </summary>
    public IDictionary<string, string>? Details { get; }

    public ValidationException(
        string message,
        string? field = null,
        IDictionary<string, string>? details = null,
        string? requestId = null)
        : base(message, "VALIDATION_ERROR", 400, requestId)
    {
        Field = field;
        Details = details;
    }
}

/// <summary>
/// Thrown when quota is exceeded
/// </summary>
public class QuotaExceededException : ModeryoException
{
    /// <summary>
    /// Current usage count
    /// </summary>
    public long CurrentUsage { get; }

    /// <summary>
    /// Usage limit
    /// </summary>
    public long Limit { get; }

    /// <summary>
    /// When the quota resets
    /// </summary>
    public DateTimeOffset? ResetDate { get; }

    public QuotaExceededException(
        string message = "Monthly quota exceeded",
        long currentUsage = 0,
        long limit = 0,
        DateTimeOffset? resetDate = null,
        string? requestId = null)
        : base(message, "QUOTA_EXCEEDED_ERROR", 402, requestId)
    {
        CurrentUsage = currentUsage;
        Limit = limit;
        ResetDate = resetDate;
    }
}

/// <summary>
/// Thrown when a network error occurs
/// </summary>
public class NetworkException : ModeryoException
{
    /// <summary>
    /// Whether the error was due to timeout
    /// </summary>
    public bool IsTimeout { get; }

    public NetworkException(string message = "Network error occurred", bool isTimeout = false, Exception? innerException = null)
        : base(message, innerException ?? new Exception(), isTimeout ? "TIMEOUT_ERROR" : "NETWORK_ERROR")
    {
        IsTimeout = isTimeout;
    }
}

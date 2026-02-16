using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Moderyo.Models;

namespace Moderyo;

/// <summary>
/// Moderyo moderation client — v0.2.0
/// </summary>
public class ModeryoClient : IModeryoClient
{
    private const string SdkVersion = "0.2.0";
    private readonly HttpClient _httpClient;
    private readonly ModeryoOptions _options;
    private readonly bool _ownsHttpClient;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
    };

    // ---- All 27 category keys ----
    public static readonly string[] AllCategories = new[]
    {
        "hate", "hate/threatening",
        "harassment", "harassment/threatening",
        "self-harm", "self-harm/intent", "self-harm/instructions",
        "sexual", "sexual/minors",
        "violence", "violence/graphic",
        "self_harm_ideation", "self_harm_intent", "self_harm_instruction", "self_harm_support",
        "violence_general", "violence_severe", "violence_instruction", "violence_glorification",
        "child_sexual_content", "minor_sexualization", "child_grooming", "age_mention_risk",
        "extremism_violence_call", "extremism_propaganda", "extremism_support", "extremism_symbol_reference",
    };

    // ========================================================================
    // Constructors
    // ========================================================================

    public ModeryoClient(string apiKey, string baseUrl = "https://api.moderyo.com")
        : this(new ModeryoOptions { ApiKey = apiKey, BaseUrl = baseUrl }) { }

    public ModeryoClient(ModeryoOptions options) : this(options, null) { }

    public ModeryoClient(IOptions<ModeryoOptions> options) : this(options.Value, null) { }

    public ModeryoClient(ModeryoOptions options, HttpClient? httpClient)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ApiKey))
            throw new ArgumentException("API key is required", nameof(options));

        _options = options;
        _ownsHttpClient = httpClient is null;
        _httpClient = httpClient ?? new HttpClient();

        _httpClient.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/'));
        _httpClient.Timeout = options.Timeout;
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        _httpClient.DefaultRequestHeaders.Add("User-Agent", $"moderyo-dotnet/{SdkVersion}");
        _httpClient.DefaultRequestHeaders.Add("X-SDK-Version", $"dotnet/{SdkVersion}");
    }

    // ========================================================================
    // Public API
    // ========================================================================

    public Task<ModerationResult> ModerateAsync(string input, ModerationOptions? options = null)
    {
        return ModerateAsync(new ModerationRequest { Input = input, Model = _options.DefaultModel }, options);
    }

    public async Task<ModerationResult> ModerateAsync(ModerationRequest request, ModerationOptions? options = null)
    {
        var body = BuildRequestBody(request);
        var headers = BuildHeaders(options);

        var data = await SendWithRetryAsync<JsonElement>(HttpMethod.Post, "/v1/moderation", body, headers);
        return TransformResponse(data);
    }

    public async Task<BatchModerationResult> ModerateBatchAsync(IEnumerable<string> inputs, ModerationOptions? options = null)
    {
        var results = new List<ModerationResult>();
        foreach (var input in inputs)
        {
            var result = await ModerateAsync(input, options);
            results.Add(result);
        }

        return new BatchModerationResult
        {
            Total = results.Count,
            FlaggedCount = results.Count(r => r.Flagged),
            BlockedCount = results.Count(r => r.IsBlocked),
            Results = results,
        };
    }

    public async Task<bool> HealthCheckAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("/health");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
            _httpClient.Dispose();
    }

    // ========================================================================
    // Internal: Build request
    // ========================================================================

    private Dictionary<string, object> BuildRequestBody(ModerationRequest request)
    {
        var body = new Dictionary<string, object>
        {
            ["input"] = request.Input,
            ["model"] = request.Model,
        };

        if (request.LongTextMode is not null)
            body["long_text_mode"] = request.LongTextMode.Value;
        if (request.LongTextThreshold is not null)
            body["long_text_threshold"] = request.LongTextThreshold.Value;
        if (request.SkipProfanity is not null)
            body["skip_profanity"] = request.SkipProfanity.Value;
        if (request.SkipThreat is not null)
            body["skip_threat"] = request.SkipThreat.Value;
        if (request.SkipMaskedWord is not null)
            body["skip_masked_word"] = request.SkipMaskedWord.Value;

        return body;
    }

    private Dictionary<string, string> BuildHeaders(ModerationOptions? options)
    {
        var headers = new Dictionary<string, string>();
        if (options is null) return headers;

        if (!string.IsNullOrEmpty(options.Mode))
            headers["X-Moderyo-Mode"] = options.Mode!;
        if (!string.IsNullOrEmpty(options.Risk))
            headers["X-Moderyo-Risk"] = options.Risk!;
        if (options.Debug is true)
            headers["X-Moderyo-Debug"] = "true";
        if (!string.IsNullOrEmpty(options.PlayerId))
            headers["X-Moderyo-Player-Id"] = options.PlayerId!;

        return headers;
    }

    // ========================================================================
    // Internal: HTTP with retry
    // ========================================================================

    private async Task<T> SendWithRetryAsync<T>(
        HttpMethod method, string path, object? body = null,
        Dictionary<string, string>? extraHeaders = null)
    {
        Exception? lastException = null;

        for (int attempt = 0; attempt <= _options.MaxRetries; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(method, path);

                if (body is not null)
                    request.Content = JsonContent.Create(body, options: JsonOptions);

                if (extraHeaders is not null)
                {
                    foreach (var kv in extraHeaders)
                        request.Headers.TryAddWithoutValidation(kv.Key, kv.Value);
                }

                using var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    // Retry on 429 / 5xx
                    if (attempt < _options.MaxRetries &&
                        (response.StatusCode == HttpStatusCode.TooManyRequests ||
                         (int)response.StatusCode >= 500))
                    {
                        var waitMs = GetRetryDelay(response, attempt);
                        await Task.Delay(waitMs);
                        continue;
                    }

                    await HandleErrorResponseAsync(response);
                }

                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<T>(json, JsonOptions)!;
            }
            catch (ModeryoException) { throw; }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                lastException = ex;
                if (attempt < _options.MaxRetries)
                {
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)));
                    continue;
                }
                throw new NetworkException("Request timed out", isTimeout: true);
            }
            catch (HttpRequestException ex)
            {
                lastException = ex;
                if (attempt < _options.MaxRetries)
                {
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)));
                    continue;
                }
                throw new NetworkException($"Network error: {ex.Message}");
            }
        }

        throw new NetworkException("Request failed after retries") { };
    }

    private int GetRetryDelay(HttpResponseMessage response, int attempt)
    {
        if (response.Headers.TryGetValues("Retry-After", out var values))
        {
            var raw = values.FirstOrDefault();
            if (int.TryParse(raw, out var seconds))
                return seconds * 1000;
        }
        return (int)(_options.RetryDelay.TotalMilliseconds * Math.Pow(2, attempt));
    }

    private async Task HandleErrorResponseAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        string message;

        try
        {
            var doc = JsonDocument.Parse(text);
            message = doc.RootElement
                .GetProperty("error")
                .GetProperty("message")
                .GetString() ?? text;
        }
        catch
        {
            message = text;
        }

        var requestId = response.Headers.TryGetValues("X-Request-Id", out var ids) ? ids.FirstOrDefault() : null;

        throw (int)response.StatusCode switch
        {
            401 => new AuthenticationException(message, requestId),
            402 => new QuotaExceededException(message),
            429 => HandleRateLimitResponse(response, message, requestId),
            400 or 422 => new ValidationException(message, requestId: requestId),
            _ => new ModeryoException(message, statusCode: (int)response.StatusCode, requestId: requestId),
        };
    }

    private RateLimitException HandleRateLimitResponse(HttpResponseMessage response, string message, string? requestId)
    {
        var retryAfter = TimeSpan.FromSeconds(60);
        if (response.Headers.TryGetValues("Retry-After", out var raValues))
        {
            if (int.TryParse(raValues.FirstOrDefault(), out var seconds))
                retryAfter = TimeSpan.FromSeconds(seconds);
        }

        int? limit = null, remaining = null;
        if (response.Headers.TryGetValues("X-RateLimit-Limit", out var limVals))
            if (int.TryParse(limVals.FirstOrDefault(), out var l)) limit = l;
        if (response.Headers.TryGetValues("X-RateLimit-Remaining", out var remVals))
            if (int.TryParse(remVals.FirstOrDefault(), out var r)) remaining = r;

        return new RateLimitException(message, retryAfter, limit ?? 0, remaining ?? 0, requestId: requestId);
    }

    // ========================================================================
    // Internal: Transform API response → ModerationResult
    // ========================================================================

    private ModerationResult TransformResponse(JsonElement data)
    {
        var result = new ModerationResult
        {
            Id = data.TryGetProperty("id", out var idProp) ? idProp.GetString() ?? "" : "",
            Model = data.TryGetProperty("model", out var modelProp) ? modelProp.GetString() ?? "omni-moderation-latest" : "omni-moderation-latest",
        };

        // results[0]
        if (data.TryGetProperty("results", out var resultsProp) && resultsProp.GetArrayLength() > 0)
        {
            var r0 = resultsProp[0];

            result.Flagged = r0.TryGetProperty("flagged", out var fl) && fl.GetBoolean();

            if (r0.TryGetProperty("categories", out var catsProp))
                result.Categories = JsonSerializer.Deserialize<Categories>(catsProp.GetRawText(), JsonOptions) ?? new();

            if (r0.TryGetProperty("category_scores", out var scoresProp))
                result.CategoryScores = JsonSerializer.Deserialize<CategoryScores>(scoresProp.GetRawText(), JsonOptions) ?? new();
        }

        // Simplified scores (top-level)
        if (data.TryGetProperty("scores", out var simpleScores))
            result.Scores = JsonSerializer.Deserialize<SimplifiedScores>(simpleScores.GetRawText(), JsonOptions) ?? new();

        // Policy decision
        if (data.TryGetProperty("policy_decision", out var pdProp))
            result.PolicyDecision = JsonSerializer.Deserialize<PolicyDecision>(pdProp.GetRawText(), JsonOptions);

        // Detected phrases
        if (data.TryGetProperty("detected_phrases", out var dpProp))
            result.DetectedPhrases = JsonSerializer.Deserialize<List<DetectedPhrase>>(dpProp.GetRawText(), JsonOptions);

        // Long-text analysis
        if (data.TryGetProperty("long_text_analysis", out var ltaProp))
            result.LongTextAnalysis = JsonSerializer.Deserialize<LongTextAnalysis>(ltaProp.GetRawText(), JsonOptions);

        // Metadata
        if (data.TryGetProperty("mode", out var modeProp)) result.Mode = modeProp.GetString();
        if (data.TryGetProperty("risk", out var riskProp)) result.Risk = riskProp.GetString();
        if (data.TryGetProperty("safety_score", out var ssProp)) result.SafetyScore = ssProp.GetInt32();
        if (data.TryGetProperty("abuse_signals", out var asProp))
            result.AbuseSignals = JsonSerializer.Deserialize<Dictionary<string, object>>(asProp.GetRawText(), JsonOptions);
        if (data.TryGetProperty("shadow_decision", out var sdProp))
            result.ShadowDecision = JsonSerializer.Deserialize<Dictionary<string, object>>(sdProp.GetRawText(), JsonOptions);

        // Action
        if (result.PolicyDecision is not null)
            result.Action = result.PolicyDecision.DecisionValue.ToLowerInvariant();
        else if (result.Flagged)
            result.Action = "flag";

        return result;
    }
}

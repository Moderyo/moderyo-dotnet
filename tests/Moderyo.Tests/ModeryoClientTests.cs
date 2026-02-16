using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;
using Moderyo;
using Moderyo.Models;
using Moq;
using Moq.Protected;

namespace Moderyo.Tests;

public class ModeryoClientTests
{
    private readonly Mock<HttpMessageHandler> _mockHandler;
    private readonly HttpClient _httpClient;
    private readonly ModeryoOptions _options;

    public ModeryoClientTests()
    {
        _mockHandler = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_mockHandler.Object)
        {
            BaseAddress = new Uri("https://api.moderyo.com")
        };
        _options = new ModeryoOptions
        {
            ApiKey = "test-api-key",
            BaseUrl = "https://api.moderyo.com",
            MaxRetries = 0
        };
    }

    [Fact]
    public void Constructor_WithEmptyApiKey_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new ModeryoClient(""));
    }

    [Fact]
    public void Constructor_WithValidApiKey_CreatesClient()
    {
        var client = new ModeryoClient("test-api-key");
        Assert.NotNull(client);
    }

    [Fact]
    public async Task ModerateAsync_WithValidContent_ReturnsResult()
    {
        SetupSuccessResponse(new
        {
            id = "modr-123",
            model = "omni-moderation-latest",
            results = new[]
            {
                new
                {
                    flagged = false,
                    categories = new Dictionary<string, bool> { { "violence", false } },
                    category_scores = new Dictionary<string, double> { { "violence", 0.01 } }
                }
            },
            action = "allow"
        });

        var client = new ModeryoClient(_options, _httpClient);
        var result = await client.ModerateAsync("Hello, world!");

        Assert.NotNull(result);
        Assert.Equal("modr-123", result.Id);
        Assert.False(result.Flagged);
        Assert.Equal("allow", result.Action);
    }

    [Fact]
    public async Task ModerateAsync_WithFlaggedContent_ReturnsFlaggedResult()
    {
        SetupSuccessResponse(new
        {
            id = "modr-456",
            model = "omni-moderation-latest",
            results = new[]
            {
                new
                {
                    flagged = true,
                    categories = new Dictionary<string, bool> 
                    { 
                        { "violence", true },
                        { "hate/threatening", true }
                    },
                    category_scores = new Dictionary<string, double> 
                    { 
                        { "violence", 0.95 },
                        { "hate/threatening", 0.88 }
                    }
                }
            },
            policy_decision = new
            {
                decision = "BLOCK",
                reason = "Content contains violent threats",
                confidence = 0.95,
                severity = "high"
            }
        });

        var client = new ModeryoClient(_options, _httpClient);
        var result = await client.ModerateAsync("I will destroy you!");

        Assert.True(result.Flagged);
        Assert.Equal("block", result.Action);
        Assert.True(result.Categories.Violence);
        Assert.True(result.Categories.HateThreatening);
    }

    [Fact]
    public async Task ModerateAsync_WithRequest_IncludesInput()
    {
        string? capturedBody = null;
        
        _mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>(async (req, _) =>
            {
                if (req.Content != null)
                    capturedBody = await req.Content.ReadAsStringAsync();
            })
            .ReturnsAsync(CreateJsonResponse(new
            {
                id = "modr-789",
                results = new[] { new { flagged = false, categories = new { }, category_scores = new { } } },
            }));

        var client = new ModeryoClient(_options, _httpClient);
        await client.ModerateAsync(new ModerationRequest
        {
            Input = "Test message",
        });

        Assert.NotNull(capturedBody);
        Assert.Contains("input", capturedBody);
        Assert.Contains("Test message", capturedBody);
    }

    [Fact]
    public async Task ModerateAsync_With401Response_ThrowsAuthenticationException()
    {
        SetupErrorResponse(HttpStatusCode.Unauthorized, new { error = "Invalid API key" });

        var client = new ModeryoClient(_options, _httpClient);

        await Assert.ThrowsAsync<AuthenticationException>(() => 
            client.ModerateAsync("Test"));
    }

    [Fact]
    public async Task ModerateAsync_With429Response_ThrowsRateLimitException()
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Content = JsonContent.Create(new { error = "Rate limit exceeded" })
        };
        response.Headers.Add("Retry-After", "60");
        response.Headers.Add("X-RateLimit-Limit", "100");
        response.Headers.Add("X-RateLimit-Remaining", "0");

        _mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var client = new ModeryoClient(_options, _httpClient);

        var ex = await Assert.ThrowsAsync<RateLimitException>(() => 
            client.ModerateAsync("Test"));
        
        Assert.Equal(TimeSpan.FromSeconds(60), ex.RetryAfter);
    }

    [Fact]
    public async Task ModerateAsync_With400Response_ThrowsValidationException()
    {
        SetupErrorResponse(HttpStatusCode.BadRequest, new { error = "Invalid request" });

        var client = new ModeryoClient(_options, _httpClient);

        await Assert.ThrowsAsync<ValidationException>(() => 
            client.ModerateAsync("Test"));
    }

    [Fact]
    public async Task ModerateBatchAsync_ProcessesAllItems()
    {
        var callCount = 0;
        _mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(() =>
            {
                var isFlagged = callCount == 2;
                callCount++;
                var response = new Dictionary<string, object>
                {
                    ["id"] = $"modr-{callCount}",
                    ["results"] = new[] { new Dictionary<string, object> { ["flagged"] = isFlagged, ["categories"] = new { }, ["category_scores"] = new { } } },
                };
                if (isFlagged)
                {
                    response["policy_decision"] = new Dictionary<string, object>
                    {
                        ["decision"] = "BLOCK",
                        ["reason"] = "Flagged content",
                        ["confidence"] = 0.9,
                        ["severity"] = "high"
                    };
                }
                return CreateJsonResponse(response);
            });

        var client = new ModeryoClient(_options, _httpClient);
        var result = await client.ModerateBatchAsync(new[] { "Msg1", "Msg2", "Bad msg" });

        Assert.Equal(3, result.Total);
        Assert.Equal(1, result.FlaggedCount);
        Assert.Equal(1, result.BlockedCount);
    }

    [Fact]
    public async Task HealthCheckAsync_WhenHealthy_ReturnsTrue()
    {
        _mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK));

        var client = new ModeryoClient(_options, _httpClient);
        var result = await client.HealthCheckAsync();

        Assert.True(result);
    }

    [Fact]
    public async Task HealthCheckAsync_WhenUnhealthy_ReturnsFalse()
    {
        _mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException());

        var client = new ModeryoClient(_options, _httpClient);
        var result = await client.HealthCheckAsync();

        Assert.False(result);
    }

    private void SetupSuccessResponse(object data)
    {
        _mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(CreateJsonResponse(data));
    }

    private void SetupErrorResponse(HttpStatusCode statusCode, object data)
    {
        _mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(statusCode)
            {
                Content = JsonContent.Create(data)
            });
    }

    private static HttpResponseMessage CreateJsonResponse(object data)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(data, options: new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            })
        };
    }
}

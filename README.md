# Moderyo .NET SDK

Official .NET client library for the Moderyo Content Moderation API.

[![NuGet](https://img.shields.io/nuget/v/Moderyo.svg)](https://www.nuget.org/packages/Moderyo)
[![.NET](https://img.shields.io/badge/.NET-6.0%2B-512BD4)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

## Installation

```bash
dotnet add package Moderyo
```

Or via Package Manager:
```powershell
Install-Package Moderyo
```

## Quick Start

```csharp
using Moderyo;

var client = new ModeryoClient("your-api-key");

// Moderate content
var result = await client.ModerateAsync("Hello, this is a test message");

Console.WriteLine($"Flagged: {result.Flagged}");
Console.WriteLine($"Action: {result.Action}");
```

## Features

- ✅ Full async/await support
- ✅ .NET 6.0, 7.0, 8.0 support
- ✅ Dependency injection ready
- ✅ Automatic retry with exponential backoff
- ✅ Rate limiting handling
- ✅ Batch processing support
- ✅ ASP.NET Core middleware

## Configuration

### Basic Configuration

```csharp
var client = new ModeryoClient(new ModeryoOptions
{
    ApiKey = "your-api-key",
    BaseUrl = "https://api.moderyo.com",
    Timeout = TimeSpan.FromSeconds(30),
    MaxRetries = 3
});
```

### Dependency Injection

```csharp
// Program.cs / Startup.cs
builder.Services.AddModeryo(options =>
{
    options.ApiKey = builder.Configuration["Moderyo:ApiKey"];
});

// In your service
public class ContentService
{
    private readonly IModeryoClient _moderyo;

    public ContentService(IModeryoClient moderyo)
    {
        _moderyo = moderyo;
    }

    public async Task<bool> IsContentSafe(string content)
    {
        var result = await _moderyo.ModerateAsync(content);
        return result.Action == Decision.Allow;
    }
}
```

### Configuration from appsettings.json

```json
{
  "Moderyo": {
    "ApiKey": "your-api-key",
    "BaseUrl": "https://api.moderyo.com",
    "Timeout": "00:00:30",
    "MaxRetries": 3
  }
}
```

```csharp
builder.Services.AddModeryo(builder.Configuration.GetSection("Moderyo"));
```

## Usage Examples

### Basic Moderation

```csharp
var result = await client.ModerateAsync("User message here");

if (result.Flagged)
{
    Console.WriteLine($"Content flagged: {result.Explanation}");
    Console.WriteLine($"Action: {result.Action}");
}
```

### With Context

```csharp
var result = await client.ModerateAsync(new ModerationRequest
{
    Content = "User message",
    Context = new ModerationContext
    {
        UserId = "user_123",
        ContentType = "chat",
        Platform = "mobile"
    }
});
```

### Batch Processing

```csharp
var messages = new[]
{
    "Message 1",
    "Message 2",
    "Message 3"
};

var results = await client.ModerateBatchAsync(messages);

Console.WriteLine($"Total: {results.Total}");
Console.WriteLine($"Flagged: {results.FlaggedCount}");
Console.WriteLine($"Blocked: {results.BlockedCount}");
```

### Check Specific Categories

```csharp
var result = await client.ModerateAsync(content);

if (result.Categories.Violence)
{
    Console.WriteLine($"Violence score: {result.Scores.Violence:P2}");
}

if (result.Categories.Harassment)
{
    Console.WriteLine($"Harassment score: {result.Scores.Harassment:P2}");
}
```

## Error Handling

```csharp
try
{
    var result = await client.ModerateAsync(content);
}
catch (AuthenticationException ex)
{
    // Invalid API key
    Console.WriteLine($"Auth error: {ex.Message}");
}
catch (RateLimitException ex)
{
    // Rate limit exceeded
    Console.WriteLine($"Rate limited. Retry after: {ex.RetryAfter}");
    await Task.Delay(ex.RetryAfter);
}
catch (ValidationException ex)
{
    // Invalid request
    Console.WriteLine($"Validation error: {ex.Message}");
}
catch (ModeryoException ex)
{
    // General API error
    Console.WriteLine($"API error: {ex.Message}");
}
```

## ASP.NET Core Middleware

### Filter Attribute

```csharp
[ApiController]
[Route("api/[controller]")]
public class MessagesController : ControllerBase
{
    [HttpPost]
    [ModerateContent("content")] // Auto-moderate the 'content' field
    public async Task<IActionResult> CreateMessage([FromBody] MessageDto dto)
    {
        // Content is already moderated
        // Check HttpContext.Items["ModerationResult"] for details
        
        return Ok(new { status = "created" });
    }
}
```

### Middleware

```csharp
app.UseModeryo(options =>
{
    options.ModerateRoutes("/api/messages", "/api/comments");
    options.OnBlocked = async context =>
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsJsonAsync(new
        {
            error = "Content blocked by moderation"
        });
    };
});
```

### Minimal API

```csharp
app.MapPost("/api/messages", async (
    MessageDto dto,
    IModeryoClient moderyo) =>
{
    var result = await moderyo.ModerateAsync(dto.Content);
    
    if (result.Action == Decision.Block)
    {
        return Results.BadRequest(new { error = "Content blocked" });
    }
    
    // Process message...
    return Results.Ok();
});
```

## Gaming Integration

```csharp
public class GameChatService
{
    private readonly IModeryoClient _moderyo;

    public GameChatService(IModeryoClient moderyo)
    {
        _moderyo = moderyo;
    }

    public async Task<ChatResult> ProcessChatMessage(
        string playerId, 
        string message)
    {
        var result = await _moderyo.ModerateAsync(new ModerationRequest
        {
            Content = message,
            Context = new ModerationContext
            {
                UserId = playerId,
                ContentType = "game_chat",
                Platform = "game_client"
            }
        });

        return result.Action switch
        {
            Decision.Allow => new ChatResult(true, message),
            Decision.Flag => new ChatResult(true, message, Warning: true),
            Decision.Block => new ChatResult(false, null, Blocked: true),
            _ => new ChatResult(true, message)
        };
    }
}
```

## Playground Examples

Full runnable examples for .NET and other languages:

**[Moderyo/playground-examples](https://github.com/Moderyo/playground-examples/tree/main/dotnet)**

## Development

```bash
# Clone repository
git clone https://github.com/Moderyo/moderyo-dotnet.git
cd moderyo-dotnet

# Build
dotnet build

# Run tests
dotnet test

# Pack for NuGet
dotnet pack src/Moderyo/Moderyo.csproj -c Release -o ./nupkg
```

## Links

- **NuGet:** [nuget.org/packages/Moderyo](https://www.nuget.org/packages/Moderyo)
- **Documentation:** [docs.moderyo.com/sdk/dotnet](https://docs.moderyo.com/sdk/dotnet)
- **GitHub:** [github.com/Moderyo/moderyo-dotnet](https://github.com/Moderyo/moderyo-dotnet)
- **Website:** [moderyo.com](https://moderyo.com)

## License

MIT License - see [LICENSE](LICENSE) for details.

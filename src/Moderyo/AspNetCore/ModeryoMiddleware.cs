using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace Moderyo.AspNetCore;

/// <summary>
/// Options for the Moderyo middleware
/// </summary>
public class ModeryoMiddlewareOptions
{
    /// <summary>Routes to intercept (empty = all)</summary>
    public HashSet<string> Routes { get; set; } = new();

    /// <summary>HTTP methods to intercept</summary>
    public HashSet<string> Methods { get; set; } = new(StringComparer.OrdinalIgnoreCase) { "POST", "PUT", "PATCH" };

    /// <summary>JSON field name containing content to moderate</summary>
    public string ContentField { get; set; } = "input";

    /// <summary>Block request when content is flagged</summary>
    public bool BlockOnFlag { get; set; } = true;

    /// <summary>Callback when content is blocked</summary>
    public Func<HttpContext, Models.ModerationResult, Task>? OnBlocked { get; set; }
}

/// <summary>
/// ASP.NET Core middleware for automatic content moderation.
/// Reads JSON body, extracts the content field, and moderates it.
/// </summary>
public class ModeryoMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ModeryoMiddlewareOptions _options;

    public ModeryoMiddleware(RequestDelegate next, ModeryoMiddlewareOptions? options = null)
    {
        _next = next;
        _options = options ?? new ModeryoMiddlewareOptions();
    }

    public async Task InvokeAsync(HttpContext context, IModeryoClient client)
    {
        if (!ShouldModerate(context.Request))
        {
            await _next(context);
            return;
        }

        // Read body
        context.Request.EnableBuffering();
        using var reader = new StreamReader(context.Request.Body, leaveOpen: true);
        var body = await reader.ReadToEndAsync();
        context.Request.Body.Position = 0;

        if (string.IsNullOrWhiteSpace(body) || !context.Request.HasJsonContentType())
        {
            await _next(context);
            return;
        }

        // Extract content field
        string? content = null;
        try
        {
            var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty(_options.ContentField, out var prop))
                content = prop.GetString();
        }
        catch { }

        if (string.IsNullOrEmpty(content))
        {
            await _next(context);
            return;
        }

        // Moderate
        var result = await client.ModerateAsync(content);
        context.Items["ModerationResult"] = result;

        if (_options.BlockOnFlag && result.IsBlocked)
        {
            if (_options.OnBlocked is not null)
            {
                await _options.OnBlocked(context, result);
                return;
            }

            context.Response.StatusCode = 422;
            context.Response.ContentType = "application/json";
            var reason = result.PolicyDecision?.Reason ?? "Content blocked by moderation policy";
            await context.Response.WriteAsync(
                JsonSerializer.Serialize(new
                {
                    error = "content_blocked",
                    message = reason,
                    action = result.Action,
                })
            );
            return;
        }

        await _next(context);
    }

    private bool ShouldModerate(HttpRequest request)
    {
        if (!_options.Methods.Contains(request.Method))
            return false;

        if (_options.Routes.Count > 0 && !_options.Routes.Contains(request.Path.Value ?? ""))
            return false;

        return true;
    }
}

/// <summary>
/// Action filter attribute for per-action moderation
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class ModerateContentAttribute : ActionFilterAttribute
{
    private readonly string _field;

    public ModerateContentAttribute(string field = "input") => _field = field;

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var client = context.HttpContext.RequestServices.GetRequiredService<IModeryoClient>();

        foreach (var arg in context.ActionArguments.Values)
        {
            if (arg is null) continue;
            var prop = arg.GetType().GetProperty(_field);
            if (prop?.GetValue(arg) is string text && !string.IsNullOrEmpty(text))
            {
                var result = await client.ModerateAsync(text);
                context.HttpContext.Items["ModerationResult"] = result;

                if (result.IsBlocked)
                {
                    context.Result = new Microsoft.AspNetCore.Mvc.ContentResult
                    {
                        StatusCode = 422,
                        ContentType = "application/json",
                        Content = JsonSerializer.Serialize(new
                        {
                            error = "content_blocked",
                            message = result.PolicyDecision?.Reason ?? "Content blocked",
                            action = result.Action,
                        }),
                    };
                    return;
                }
            }
        }

        await next();
    }
}

/// <summary>
/// Extension methods for registering Moderyo middleware
/// </summary>
public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UseModeryo(this IApplicationBuilder app, Action<ModeryoMiddlewareOptions>? configure = null)
    {
        var options = new ModeryoMiddlewareOptions();
        configure?.Invoke(options);
        return app.UseMiddleware<ModeryoMiddleware>(options);
    }
}

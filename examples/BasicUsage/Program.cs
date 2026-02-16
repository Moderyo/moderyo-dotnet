// =============================================================================
// Moderyo .NET SDK — Playground Examples
// =============================================================================
//
// Covers every feature of the Moderyo moderation API.
//
//   export MODERYO_API_KEY="your-api-key"
//   dotnet run
// =============================================================================

using Moderyo;
using Moderyo.Models;

var apiKey = Environment.GetEnvironmentVariable("MODERYO_API_KEY") ?? "test-key";
var baseUrl = Environment.GetEnvironmentVariable("MODERYO_BASE_URL") ?? "https://api.moderyo.com";
var divider = new string('=', 60);

void PrintHeader(string title)
{
    Console.WriteLine($"\n{divider}");
    Console.WriteLine($"  {title}");
    Console.WriteLine(divider);
}

void PrintResult(ModerationResult r)
{
    Console.WriteLine($"  Flagged : {r.Flagged}");
    Console.WriteLine($"  Action  : {r.Action}");
    Console.WriteLine($"  Scores  : toxicity={r.Scores.Toxicity:F3}, hate={r.Scores.Hate:F3}, " +
                      $"harassment={r.Scores.Harassment:F3}, violence={r.Scores.Violence:F3}");
}

// =============================================================================
// 1. Basic moderation
// =============================================================================
PrintHeader("1. Basic Moderation");
using (var client = new ModeryoClient(apiKey, baseUrl))
{
    try
    {
        var result = await client.ModerateAsync("Hello, this is a friendly message!");
        PrintResult(result);
        Console.WriteLine($"  IsAllowed: {result.IsAllowed}");
    }
    catch (Exception ex) { Console.WriteLine($"  Error: {ex.Message}"); }
}

// =============================================================================
// 2. Harmful content + simplified scores
// =============================================================================
PrintHeader("2. Harmful Content + Simplified Scores");
using (var client = new ModeryoClient(apiKey, baseUrl))
{
    try
    {
        var result = await client.ModerateAsync("I will kill you and your family");
        PrintResult(result);

        Console.WriteLine("\n  Simplified scores:");
        var scores = new Dictionary<string, double>
        {
            ["toxicity"] = result.Scores.Toxicity,
            ["hate"] = result.Scores.Hate,
            ["harassment"] = result.Scores.Harassment,
            ["scam"] = result.Scores.Scam,
            ["violence"] = result.Scores.Violence,
            ["fraud"] = result.Scores.Fraud,
        };
        foreach (var (name, val) in scores)
        {
            var bar = new string('█', (int)(val * 20));
            Console.WriteLine($"    {name,12}: {val:F3} {bar}");
        }
    }
    catch (Exception ex) { Console.WriteLine($"  Error: {ex.Message}"); }
}

// =============================================================================
// 3. Policy decision + detected phrases
// =============================================================================
PrintHeader("3. Policy Decision + Detected Phrases");
using (var client = new ModeryoClient(apiKey, baseUrl))
{
    try
    {
        var result = await client.ModerateAsync("You stupid idiot, I'll hack your account");
        PrintResult(result);

        if (result.PolicyDecision is { } pd)
        {
            Console.WriteLine("\n  Policy Decision:");
            Console.WriteLine($"    decision   : {pd.DecisionValue}");
            Console.WriteLine($"    rule       : {pd.RuleName} ({pd.RuleId})");
            Console.WriteLine($"    reason     : {pd.Reason}");
            Console.WriteLine($"    severity   : {pd.SeverityValue}");
            Console.WriteLine($"    confidence : {pd.Confidence:F3}");

            if (pd.TriggeredRule is { } tr)
                Console.WriteLine($"    triggered  : {tr.Category} (threshold={tr.Threshold}, actual={tr.ActualValue:F3})");

            if (pd.Highlights is { Count: > 0 })
            {
                Console.WriteLine("    highlights :");
                foreach (var h in pd.Highlights)
                    Console.WriteLine($"      - \"{h.Text}\" [{h.Category}] ({h.StartIndex}:{h.EndIndex})");
            }
        }

        if (result.DetectedPhrases is { Count: > 0 })
        {
            Console.WriteLine("\n  Detected Phrases:");
            foreach (var dp in result.DetectedPhrases)
                Console.WriteLine($"    - \"{dp.Text}\" → {dp.Label}");
        }
    }
    catch (Exception ex) { Console.WriteLine($"  Error: {ex.Message}"); }
}

// =============================================================================
// 4. Long-text analysis
// =============================================================================
PrintHeader("4. Long-Text Analysis");
using (var client = new ModeryoClient(apiKey, baseUrl))
{
    var longArticle = string.Concat(Enumerable.Repeat(
        "This is a long article about online safety. " +
        "Most of the content is perfectly fine and educational. " +
        "However, some users post really violent threats like 'I will destroy you'. " +
        "We need to detect such patterns. " +
        "The rest of the article discusses moderation best practices. ", 5));

    try
    {
        var result = await client.ModerateAsync(
            new ModerationRequest
            {
                Input = longArticle,
                LongTextMode = true,
                LongTextThreshold = 200,
            });

        PrintResult(result);
        Console.WriteLine($"  Input length: {longArticle.Length} chars");

        if (result.LongTextAnalysis is { } lta)
        {
            Console.WriteLine("\n  Long-Text Analysis:");
            Console.WriteLine($"    overall_toxicity  : {lta.OverallToxicity:F3}");
            Console.WriteLine($"    max_toxicity      : {lta.MaxToxicity:F3}");
            Console.WriteLine($"    top3_mean_toxicity: {lta.Top3MeanToxicity:F3}");

            if (lta.Sentences.Count > 0)
            {
                Console.WriteLine("\n    Top toxic sentences:");
                foreach (var s in lta.Sentences.OrderByDescending(s => s.Toxicity).Take(3))
                {
                    var preview = s.Text.Length > 60 ? s.Text[..60] + "..." : s.Text;
                    Console.WriteLine($"      [{s.Index}] toxicity={s.Toxicity:F3} → \"{preview}\"");
                }
            }

            Console.WriteLine($"\n    Processing:");
            Console.WriteLine($"      mode        : {lta.Processing.Mode}");
            Console.WriteLine($"      char_count  : {lta.Processing.OriginalCharCount} → {lta.Processing.ProcessedCharCount}");
            Console.WriteLine($"      sentences   : {lta.Processing.OriginalSentenceCount} → {lta.Processing.FinalSentenceCount}");
            Console.WriteLine($"      truncated   : {lta.Processing.Truncated}");
            Console.WriteLine($"      inference_ms: {lta.Processing.InferenceTimeMs}");
        }
    }
    catch (Exception ex) { Console.WriteLine($"  Error: {ex.Message}"); }
}

// =============================================================================
// 5. Toggle flags
// =============================================================================
PrintHeader("5. Toggle Flags");
using (var client = new ModeryoClient(apiKey, baseUrl))
{
    var text = "You damn fool, I'll find where you live";
    try
    {
        var r1 = await client.ModerateAsync(new ModerationRequest { Input = text });
        Console.WriteLine($"  Normal         → flagged={r1.Flagged}, toxicity={r1.Scores.Toxicity:F3}");

        var r2 = await client.ModerateAsync(new ModerationRequest { Input = text, SkipProfanity = true });
        Console.WriteLine($"  skip_profanity → flagged={r2.Flagged}, toxicity={r2.Scores.Toxicity:F3}");

        var r3 = await client.ModerateAsync(new ModerationRequest { Input = text, SkipThreat = true });
        Console.WriteLine($"  skip_threat    → flagged={r3.Flagged}, toxicity={r3.Scores.Toxicity:F3}");

        var r4 = await client.ModerateAsync(new ModerationRequest { Input = text, SkipProfanity = true, SkipThreat = true });
        Console.WriteLine($"  skip_both      → flagged={r4.Flagged}, toxicity={r4.Scores.Toxicity:F3}");
    }
    catch (Exception ex) { Console.WriteLine($"  Error: {ex.Message}"); }
}

// =============================================================================
// 6. Mode + Risk
// =============================================================================
PrintHeader("6. Enforce/Shadow Mode + Risk Levels");
using (var client = new ModeryoClient(apiKey, baseUrl))
{
    var text = "You're such an ugly person";
    try
    {
        var r1 = await client.ModerateAsync(text, new() { Mode = "enforce", Risk = "conservative" });
        Console.WriteLine($"  enforce + conservative → action={r1.Action}, flagged={r1.Flagged}");

        var r2 = await client.ModerateAsync(text, new() { Mode = "shadow", Risk = "balanced" });
        Console.WriteLine($"  shadow  + balanced     → action={r2.Action}, flagged={r2.Flagged}");

        var r3 = await client.ModerateAsync(text, new() { Mode = "enforce", Risk = "aggressive" });
        Console.WriteLine($"  enforce + aggressive   → action={r3.Action}, flagged={r3.Flagged}");
    }
    catch (Exception ex) { Console.WriteLine($"  Error: {ex.Message}"); }
}

// =============================================================================
// 7. Debug mode
// =============================================================================
PrintHeader("7. Debug Mode");
using (var client = new ModeryoClient(apiKey, baseUrl))
{
    try
    {
        var result = await client.ModerateAsync("This is a test message", new() { Debug = true });
        PrintResult(result);
        Console.WriteLine($"  AbuseSignals: {(result.AbuseSignals is not null ? "present" : "null")}");
    }
    catch (Exception ex) { Console.WriteLine($"  Error: {ex.Message}"); }
}

// =============================================================================
// 8. Batch moderation
// =============================================================================
PrintHeader("8. Batch Moderation");
using (var client = new ModeryoClient(apiKey, baseUrl))
{
    var texts = new[]
    {
        "Hello, how are you?",
        "I hate everyone in this group",
        "Buy cheap pills at scam-site.com",
        "The weather is beautiful today",
        "I will destroy your computer",
    };

    try
    {
        var batch = await client.ModerateBatchAsync(texts);
        Console.WriteLine($"  Total   : {batch.Total}");
        Console.WriteLine($"  Flagged : {batch.FlaggedCount}");
        Console.WriteLine($"  Blocked : {batch.BlockedCount}");
        Console.WriteLine();
        for (int i = 0; i < batch.Results.Count; i++)
        {
            var r = batch.Results[i];
            var icon = r.IsBlocked ? "🚫" : (r.IsFlagged ? "⚠️" : "✅");
            var preview = texts[i].Length > 40 ? texts[i][..40] : texts[i];
            Console.WriteLine($"  {icon} [{r.Action,5}] \"{preview}\"");
        }
    }
    catch (Exception ex) { Console.WriteLine($"  Error: {ex.Message}"); }
}

// =============================================================================
// 9. Error handling
// =============================================================================
PrintHeader("9. Error Handling");
try
{
    using var bad = new ModeryoClient("invalid-key", baseUrl);
    await bad.ModerateAsync("test");
}
catch (AuthenticationException ex) { Console.WriteLine($"  AuthenticationException: {ex.Message}"); }
catch (Exception ex) { Console.WriteLine($"  Caught: {ex.GetType().Name}: {ex.Message}"); }

// =============================================================================
// 10. Gaming — player ID
// =============================================================================
PrintHeader("10. Gaming Use-Case (Player ID)");
using (var client = new ModeryoClient(apiKey, baseUrl))
{
    try
    {
        var result = await client.ModerateAsync("gg noob, uninstall the game",
            new() { PlayerId = "player_12345", Mode = "enforce", Risk = "balanced" });
        PrintResult(result);
        Console.WriteLine("  Player ID sent via X-Moderyo-Player-Id header");
    }
    catch (Exception ex) { Console.WriteLine($"  Error: {ex.Message}"); }
}

// =============================================================================
// 11. All 27 categories
// =============================================================================
PrintHeader("11. All 27 Categories");
Console.WriteLine($"  Total categories: {ModeryoClient.AllCategories.Length}");
Console.WriteLine();

var groups = new (string Name, int Start, int Count)[]
{
    ("Standard (11)", 0, 11),
    ("Safety: Self-Harm (4)", 11, 4),
    ("Safety: Violence (4)", 15, 4),
    ("Safety: Child Protection (4)", 19, 4),
    ("Safety: Extremism (4)", 23, 4),
};

foreach (var (name, start, count) in groups)
{
    Console.WriteLine($"  {name}:");
    for (int i = start; i < start + count; i++)
        Console.WriteLine($"    • {ModeryoClient.AllCategories[i]}");
    Console.WriteLine();
}

// =============================================================================
// 12. Health check
// =============================================================================
PrintHeader("12. Health Check");
using (var client = new ModeryoClient(apiKey, baseUrl))
{
    try
    {
        var healthy = await client.HealthCheckAsync();
        Console.WriteLine($"  Healthy: {healthy}");
    }
    catch (Exception ex) { Console.WriteLine($"  Error: {ex.Message}"); }
}

Console.WriteLine($"\n{divider}");
Console.WriteLine("  Done! 🎉");
Console.WriteLine(divider);

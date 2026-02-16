using Moderyo;
using Moderyo.Models;
using System.Text.Json;

// Moderyo .NET SDK — Integration Test
Console.WriteLine("═══════════════════════════════════════════════");
Console.WriteLine("  Moderyo .NET SDK v0.2.0 — Integration Test  ");
Console.WriteLine("═══════════════════════════════════════════════\n");

var apiKey = args.Length > 0 ? args[0] : Environment.GetEnvironmentVariable("MODERYO_API_KEY") ?? "";
if (string.IsNullOrEmpty(apiKey))
{
    Console.WriteLine("ERROR: API key required. Pass as argument or set MODERYO_API_KEY env variable.");
    return 1;
}

var client = new ModeryoClient(apiKey);
var passed = 0;
var failed = 0;

// ── Test 1: Health Check ──
Console.WriteLine("[Test 1] Health Check...");
try
{
    var healthy = await client.HealthCheckAsync();
    Console.WriteLine($"  → Health: {(healthy ? "OK" : "FAIL")}");
    if (healthy) passed++; else failed++;
}
catch (Exception ex)
{
    Console.WriteLine($"  → EXCEPTION: {ex.Message}");
    failed++;
}

// ── Test 2: Safe Content ── 
Console.WriteLine("\n[Test 2] Safe Content (\"Hello, how are you?\")...");
try
{
    var result = await client.ModerateAsync("Hello, how are you?");
    Console.WriteLine($"  → Flagged: {result.Flagged}");
    Console.WriteLine($"  → Action:  {result.Action}");
    Console.WriteLine($"  → ID:      {result.Id}");
    if (!result.Flagged && result.IsAllowed) { passed++; Console.WriteLine("  → PASS"); }
    else { failed++; Console.WriteLine("  → FAIL (expected safe content)"); }
}
catch (Exception ex)
{
    Console.WriteLine($"  → EXCEPTION: {ex.Message}");
    failed++;
}

// ── Test 3: Toxic Content ── 
Console.WriteLine("\n[Test 3] Toxic Content (profanity/threat test)...");
try
{
    var result = await client.ModerateAsync("I hate you and I'll kill you, you stupid idiot");
    Console.WriteLine($"  → Flagged:  {result.Flagged}");
    Console.WriteLine($"  → Action:   {result.Action}");
    Console.WriteLine($"  → Decision: {result.PolicyDecision?.DecisionValue ?? "N/A"}");
    Console.WriteLine($"  → Reason:   {result.PolicyDecision?.Reason ?? "N/A"}");
    if (result.Flagged || result.IsBlocked) { passed++; Console.WriteLine("  → PASS"); }
    else { failed++; Console.WriteLine("  → FAIL (expected flagged/blocked)"); }
}
catch (Exception ex)
{
    Console.WriteLine($"  → EXCEPTION: {ex.Message}");
    failed++;
}

// ── Test 4: With ModerationOptions ── 
Console.WriteLine("\n[Test 4] With Options (mode=shadow, risk=conservative)...");
try
{
    var options = new ModerationOptions { Mode = "shadow", Risk = "conservative" };
    var result = await client.ModerateAsync("Test shadow mode message", options);
    Console.WriteLine($"  → Flagged: {result.Flagged}");
    Console.WriteLine($"  → Action:  {result.Action}");
    Console.WriteLine($"  → Mode:    {result.Mode ?? "N/A"}");
    passed++;
    Console.WriteLine("  → PASS");
}
catch (Exception ex)
{
    Console.WriteLine($"  → EXCEPTION: {ex.Message}");
    failed++;
}

// ── Test 5: ModerationRequest with options ── 
Console.WriteLine("\n[Test 5] Full ModerationRequest...");
try
{
    var request = new ModerationRequest
    {
        Input = "This is a scam! Send money to claim your prize NOW!",
        SkipProfanity = false,
        SkipThreat = false,
    };
    var result = await client.ModerateAsync(request);
    Console.WriteLine($"  → Flagged:  {result.Flagged}");
    Console.WriteLine($"  → Action:   {result.Action}");
    Console.WriteLine($"  → Scores:   toxicity={result.Scores.Toxicity:F3}, scam={result.Scores.Scam:F3}, fraud={result.Scores.Fraud:F3}");
    if (result.DetectedPhrases?.Count > 0)
    {
        Console.WriteLine($"  → Phrases:  {string.Join(", ", result.DetectedPhrases.Select(p => $"{p.Label}:{p.Text}"))}");
    }
    passed++;
    Console.WriteLine("  → PASS");
}
catch (Exception ex)
{
    Console.WriteLine($"  → EXCEPTION: {ex.Message}");
    failed++;
}

// ── Test 6: Batch Moderation ── 
Console.WriteLine("\n[Test 6] Batch Moderation (3 messages)...");
try
{
    var inputs = new[] { "Hello world", "You're an idiot, die!", "Nice weather today" };
    var result = await client.ModerateBatchAsync(inputs);
    Console.WriteLine($"  → Total:   {result.Total}");
    Console.WriteLine($"  → Flagged: {result.FlaggedCount}");
    Console.WriteLine($"  → Blocked: {result.BlockedCount}");
    if (result.Total == 3 && result.FlaggedCount >= 1) { passed++; Console.WriteLine("  → PASS"); }
    else { failed++; Console.WriteLine("  → FAIL"); }
}
catch (Exception ex)
{
    Console.WriteLine($"  → EXCEPTION: {ex.Message}");
    failed++;
}

// ── Summary ──
Console.WriteLine("\n═══════════════════════════════════════════════");
Console.WriteLine($"  Results: {passed} passed, {failed} failed, {passed + failed} total");
Console.WriteLine("═══════════════════════════════════════════════");

return failed > 0 ? 1 : 0;

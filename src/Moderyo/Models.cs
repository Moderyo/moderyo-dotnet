using System.Text.Json.Serialization;

namespace Moderyo.Models;

// =============================================================================
// Enums
// =============================================================================

/// <summary>Decision action for moderated content</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Decision { Allow, Flag, Warn, Block }

/// <summary>Severity level</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Severity { Low, Medium, High, Critical }

// =============================================================================
// Request
// =============================================================================

/// <summary>Moderation request for POST /v1/moderation</summary>
public class ModerationRequest
{
    /// <summary>Text or texts to moderate</summary>
    [JsonPropertyName("input")]
    public required string Input { get; set; }

    /// <summary>Model to use</summary>
    [JsonPropertyName("model")]
    public string Model { get; set; } = "omni-moderation-latest";

    /// <summary>Enable sentence-level long-text analysis</summary>
    [JsonPropertyName("long_text_mode")]
    public bool? LongTextMode { get; set; }

    /// <summary>Char threshold for long-text mode</summary>
    [JsonPropertyName("long_text_threshold")]
    public int? LongTextThreshold { get; set; }

    /// <summary>Skip profanity detection</summary>
    [JsonPropertyName("skip_profanity")]
    public bool? SkipProfanity { get; set; }

    /// <summary>Skip threat detection</summary>
    [JsonPropertyName("skip_threat")]
    public bool? SkipThreat { get; set; }

    /// <summary>Skip masked-word detection</summary>
    [JsonPropertyName("skip_masked_word")]
    public bool? SkipMaskedWord { get; set; }
}

/// <summary>Moderation options sent via X-Moderyo-* headers</summary>
public class ModerationOptions
{
    /// <summary>"enforce" or "shadow"</summary>
    public string? Mode { get; set; }

    /// <summary>"conservative", "balanced", or "aggressive"</summary>
    public string? Risk { get; set; }

    /// <summary>Return debug information</summary>
    public bool? Debug { get; set; }

    /// <summary>Player ID (for gaming)</summary>
    public string? PlayerId { get; set; }
}

// =============================================================================
// Categories — 27 total
// =============================================================================

/// <summary>Per-category boolean flags (27 categories)</summary>
public class Categories
{
    // Standard (11)
    [JsonPropertyName("hate")] public bool Hate { get; set; }
    [JsonPropertyName("hate/threatening")] public bool HateThreatening { get; set; }
    [JsonPropertyName("harassment")] public bool Harassment { get; set; }
    [JsonPropertyName("harassment/threatening")] public bool HarassmentThreatening { get; set; }
    [JsonPropertyName("self-harm")] public bool SelfHarm { get; set; }
    [JsonPropertyName("self-harm/intent")] public bool SelfHarmIntent { get; set; }
    [JsonPropertyName("self-harm/instructions")] public bool SelfHarmInstructions { get; set; }
    [JsonPropertyName("sexual")] public bool Sexual { get; set; }
    [JsonPropertyName("sexual/minors")] public bool SexualMinors { get; set; }
    [JsonPropertyName("violence")] public bool Violence { get; set; }
    [JsonPropertyName("violence/graphic")] public bool ViolenceGraphic { get; set; }

    // Moderyo Safety: Self-Harm (4)
    [JsonPropertyName("self_harm_ideation")] public bool SelfHarmIdeation { get; set; }
    [JsonPropertyName("self_harm_intent")] public bool SafetySelfHarmIntent { get; set; }
    [JsonPropertyName("self_harm_instruction")] public bool SelfHarmInstruction { get; set; }
    [JsonPropertyName("self_harm_support")] public bool SelfHarmSupport { get; set; }

    // Moderyo Safety: Violence (4)
    [JsonPropertyName("violence_general")] public bool ViolenceGeneral { get; set; }
    [JsonPropertyName("violence_severe")] public bool ViolenceSevere { get; set; }
    [JsonPropertyName("violence_instruction")] public bool ViolenceInstruction { get; set; }
    [JsonPropertyName("violence_glorification")] public bool ViolenceGlorification { get; set; }

    // Moderyo Safety: Child Protection (4)
    [JsonPropertyName("child_sexual_content")] public bool ChildSexualContent { get; set; }
    [JsonPropertyName("minor_sexualization")] public bool MinorSexualization { get; set; }
    [JsonPropertyName("child_grooming")] public bool ChildGrooming { get; set; }
    [JsonPropertyName("age_mention_risk")] public bool AgeMentionRisk { get; set; }

    // Moderyo Safety: Extremism (4)
    [JsonPropertyName("extremism_violence_call")] public bool ExtremismViolenceCall { get; set; }
    [JsonPropertyName("extremism_propaganda")] public bool ExtremismPropaganda { get; set; }
    [JsonPropertyName("extremism_support")] public bool ExtremismSupport { get; set; }
    [JsonPropertyName("extremism_symbol_reference")] public bool ExtremismSymbolReference { get; set; }
}

/// <summary>Per-category confidence scores 0–1 (27 categories)</summary>
public class CategoryScores
{
    // Standard (11)
    [JsonPropertyName("hate")] public double Hate { get; set; }
    [JsonPropertyName("hate/threatening")] public double HateThreatening { get; set; }
    [JsonPropertyName("harassment")] public double Harassment { get; set; }
    [JsonPropertyName("harassment/threatening")] public double HarassmentThreatening { get; set; }
    [JsonPropertyName("self-harm")] public double SelfHarm { get; set; }
    [JsonPropertyName("self-harm/intent")] public double SelfHarmIntent { get; set; }
    [JsonPropertyName("self-harm/instructions")] public double SelfHarmInstructions { get; set; }
    [JsonPropertyName("sexual")] public double Sexual { get; set; }
    [JsonPropertyName("sexual/minors")] public double SexualMinors { get; set; }
    [JsonPropertyName("violence")] public double Violence { get; set; }
    [JsonPropertyName("violence/graphic")] public double ViolenceGraphic { get; set; }

    // Moderyo Safety: Self-Harm (4)
    [JsonPropertyName("self_harm_ideation")] public double SelfHarmIdeation { get; set; }
    [JsonPropertyName("self_harm_intent")] public double SafetySelfHarmIntent { get; set; }
    [JsonPropertyName("self_harm_instruction")] public double SelfHarmInstruction { get; set; }
    [JsonPropertyName("self_harm_support")] public double SelfHarmSupport { get; set; }

    // Moderyo Safety: Violence (4)
    [JsonPropertyName("violence_general")] public double ViolenceGeneral { get; set; }
    [JsonPropertyName("violence_severe")] public double ViolenceSevere { get; set; }
    [JsonPropertyName("violence_instruction")] public double ViolenceInstruction { get; set; }
    [JsonPropertyName("violence_glorification")] public double ViolenceGlorification { get; set; }

    // Moderyo Safety: Child Protection (4)
    [JsonPropertyName("child_sexual_content")] public double ChildSexualContent { get; set; }
    [JsonPropertyName("minor_sexualization")] public double MinorSexualization { get; set; }
    [JsonPropertyName("child_grooming")] public double ChildGrooming { get; set; }
    [JsonPropertyName("age_mention_risk")] public double AgeMentionRisk { get; set; }

    // Moderyo Safety: Extremism (4)
    [JsonPropertyName("extremism_violence_call")] public double ExtremismViolenceCall { get; set; }
    [JsonPropertyName("extremism_propaganda")] public double ExtremismPropaganda { get; set; }
    [JsonPropertyName("extremism_support")] public double ExtremismSupport { get; set; }
    [JsonPropertyName("extremism_symbol_reference")] public double ExtremismSymbolReference { get; set; }
}

// =============================================================================
// Simplified Scores
// =============================================================================

/// <summary>Policy-boosted aggregate scores 0–1</summary>
public class SimplifiedScores
{
    [JsonPropertyName("toxicity")] public double Toxicity { get; set; }
    [JsonPropertyName("hate")] public double Hate { get; set; }
    [JsonPropertyName("harassment")] public double Harassment { get; set; }
    [JsonPropertyName("scam")] public double Scam { get; set; }
    [JsonPropertyName("violence")] public double Violence { get; set; }
    [JsonPropertyName("fraud")] public double Fraud { get; set; }
}

// =============================================================================
// Policy Decision
// =============================================================================

/// <summary>Rule that triggered the policy decision</summary>
public class TriggeredRule
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("type")] public string Type { get; set; } = "";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("threshold")] public double Threshold { get; set; }
    [JsonPropertyName("actual_value")] public double ActualValue { get; set; }
    [JsonPropertyName("matched")] public bool Matched { get; set; }
}

/// <summary>Text span highlighted by the engine</summary>
public class Highlight
{
    [JsonPropertyName("text")] public string Text { get; set; } = "";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("start_index")] public int StartIndex { get; set; }
    [JsonPropertyName("end_index")] public int EndIndex { get; set; }
}

/// <summary>Full policy decision from the engine</summary>
public class PolicyDecision
{
    [JsonPropertyName("decision")] public string DecisionValue { get; set; } = "ALLOW";
    [JsonPropertyName("rule_id")] public string RuleId { get; set; } = "";
    [JsonPropertyName("rule_name")] public string RuleName { get; set; } = "";
    [JsonPropertyName("reason")] public string Reason { get; set; } = "";
    [JsonPropertyName("confidence")] public double Confidence { get; set; }
    [JsonPropertyName("severity")] public string SeverityValue { get; set; } = "low";
    [JsonPropertyName("triggered_rule")] public TriggeredRule? TriggeredRule { get; set; }
    [JsonPropertyName("highlights")] public List<Highlight>? Highlights { get; set; }
}

// =============================================================================
// Detected Phrases
// =============================================================================

/// <summary>Detected phrase with label</summary>
public class DetectedPhrase
{
    [JsonPropertyName("text")] public string Text { get; set; } = "";
    /// <summary>profanity | insult | scam | threat | hate | violence</summary>
    [JsonPropertyName("label")] public string Label { get; set; } = "";
}

// =============================================================================
// Long-Text Analysis
// =============================================================================

/// <summary>Individual sentence analysis result</summary>
public class SentenceAnalysis
{
    [JsonPropertyName("index")] public int Index { get; set; }
    [JsonPropertyName("text")] public string Text { get; set; } = "";
    [JsonPropertyName("start")] public int Start { get; set; }
    [JsonPropertyName("end")] public int End { get; set; }
    [JsonPropertyName("char_count")] public int CharCount { get; set; }
    [JsonPropertyName("toxicity")] public double Toxicity { get; set; }
    [JsonPropertyName("decision")] public string Decision { get; set; } = "ALLOW";
}

/// <summary>Long-text highlight</summary>
public class LongTextHighlight
{
    [JsonPropertyName("text")] public string Text { get; set; } = "";
    [JsonPropertyName("start")] public int Start { get; set; }
    [JsonPropertyName("end")] public int End { get; set; }
    [JsonPropertyName("score")] public double Score { get; set; }
    [JsonPropertyName("source")] public string Source { get; set; } = "";
    [JsonPropertyName("basis")] public string Basis { get; set; } = "";
}

/// <summary>Processing information for long-text analysis</summary>
public class ProcessingInfo
{
    [JsonPropertyName("mode")] public string Mode { get; set; } = "";
    [JsonPropertyName("original_char_count")] public int OriginalCharCount { get; set; }
    [JsonPropertyName("processed_char_count")] public int ProcessedCharCount { get; set; }
    [JsonPropertyName("original_sentence_count")] public int OriginalSentenceCount { get; set; }
    [JsonPropertyName("final_sentence_count")] public int FinalSentenceCount { get; set; }
    [JsonPropertyName("truncated")] public bool Truncated { get; set; }
    [JsonPropertyName("truncation_reason")] public string? TruncationReason { get; set; }
    [JsonPropertyName("inference_time_ms")] public int InferenceTimeMs { get; set; }
}

/// <summary>Full long-text analysis result</summary>
public class LongTextAnalysis
{
    [JsonPropertyName("overall_toxicity")] public double OverallToxicity { get; set; }
    [JsonPropertyName("max_toxicity")] public double MaxToxicity { get; set; }
    [JsonPropertyName("top3_mean_toxicity")] public double Top3MeanToxicity { get; set; }
    [JsonPropertyName("decision_confidence")] public double DecisionConfidence { get; set; }
    [JsonPropertyName("signal_confidence")] public double SignalConfidence { get; set; }
    [JsonPropertyName("sentences")] public List<SentenceAnalysis> Sentences { get; set; } = new();
    [JsonPropertyName("highlights")] public List<LongTextHighlight> Highlights { get; set; } = new();
    [JsonPropertyName("processing")] public ProcessingInfo Processing { get; set; } = new();
}

// =============================================================================
// Moderation Result
// =============================================================================

/// <summary>Full result from POST /v1/moderation</summary>
public class ModerationResult
{
    /// <summary>Unique result identifier</summary>
    public string Id { get; set; } = "";

    /// <summary>Model used for moderation</summary>
    public string Model { get; set; } = "omni-moderation-latest";

    /// <summary>Whether content was flagged</summary>
    public bool Flagged { get; set; }

    /// <summary>Resolved action: allow, flag, warn, block</summary>
    public string Action { get; set; } = "allow";

    /// <summary>Category detection results (27 categories)</summary>
    public Categories Categories { get; set; } = new();

    /// <summary>Category confidence scores (27 categories)</summary>
    public CategoryScores CategoryScores { get; set; } = new();

    /// <summary>Simplified aggregate scores</summary>
    public SimplifiedScores Scores { get; set; } = new();

    /// <summary>Policy decision details</summary>
    public PolicyDecision? PolicyDecision { get; set; }

    /// <summary>Detected phrases</summary>
    public List<DetectedPhrase>? DetectedPhrases { get; set; }

    /// <summary>Processing mode</summary>
    public string? Mode { get; set; }

    /// <summary>Risk level</summary>
    public string? Risk { get; set; }

    /// <summary>Safety score (0-100)</summary>
    public int? SafetyScore { get; set; }

    /// <summary>Long-text analysis result</summary>
    public LongTextAnalysis? LongTextAnalysis { get; set; }

    /// <summary>Abuse signals</summary>
    public Dictionary<string, object>? AbuseSignals { get; set; }

    /// <summary>Shadow mode decision</summary>
    public Dictionary<string, object>? ShadowDecision { get; set; }

    /// <summary>Whether content is blocked</summary>
    public bool IsBlocked => Action == "block";

    /// <summary>Whether content is flagged</summary>
    public bool IsFlagged => Action == "flag" || Flagged;

    /// <summary>Whether content is allowed</summary>
    public bool IsAllowed => Action == "allow" && !Flagged;
}

// =============================================================================
// Batch
// =============================================================================

/// <summary>Batch moderation result</summary>
public class BatchModerationResult
{
    public int Total { get; set; }
    public int FlaggedCount { get; set; }
    public int BlockedCount { get; set; }
    public List<ModerationResult> Results { get; set; } = new();
}

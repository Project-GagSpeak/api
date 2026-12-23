using GagspeakAPI.Attributes;
using GagspeakAPI.Chat;
using GagspeakAPI.Enums;

namespace GagspeakAPI.HardcoreEscape;

public enum EscapeOutcome : byte
{
    None = 0,
    // Struggle roll failed, no slack or tear gained (may still roll slip if already in slip zone)
    Strained = 1,
    // Struggle roll succeeded, Tightness/Integrity reduced, still bound
    Hit = 2,
    // Slipped free early while Tightness < T_slip
    EscapedSlip = 3,
    // Integrity reached 0 (material snapped/shredded)
    EscapedBreak = 4,
    // Tightness reached 0 (completely undone)
    EscapedSlack = 5,
    // G = 1.0, F = 0, and T >= T_slip (inescapable without key/tool)
    Immobile = 6,
}

// Remove later, mostly for mock-up purposes.
public readonly record struct EscapePreset(
    string Id,
    string Name,
    string Subtitle,
    string Badge,
    byte Tightness,
    byte Integrity,
    byte Rigidity,
    byte Fragility,
    byte Complexity,
    float BasePower,
    string Description);

// Again, this is also not needed, excessive overkill for code language migration in the mockup.
// Mostly used to record history, unless we create a mockup that historically tracks, this is not needed.
// If anything, we would put it strictly on the client.
public readonly record struct StruggleStepMetrics(
    float Tightness,
    float Integrity,
    byte Rigidity,
    byte Fragility,
    byte Complexity,
    float StrugglePower,
    float StructuralGrip,
    float RawStruggleChance,
    float StruggleChance,
    float TearMultiplier,
    float DeltaIntegrity,
    float NextIntegrity,
    float Leverage,
    float DeltaTightnessStretch,
    float DeltaTightnessTear,
    float DeltaTightnessTotal,
    float NextTightness,
    float SlipThreshold,
    float CurrentSlipChance,
    float NextSlipChance,
    bool IsBreakAfterHit)
{
    public float ExpectedTriesPerHit => StruggleChance > 0f ? 1f / StruggleChance : float.PositiveInfinity;
    public bool IsImmobile => DeltaIntegrity < 1e-4f && DeltaTightnessTotal < 1e-4f && CurrentSlipChance <= 0f;
}

/// <summary> Result of a single struggle attempt (either continuous float or quantized byte state. </summary>
/// <remarks> This should be moved to the client when migration is done. Used for demonstrating only. </remarks>
public readonly record struct StruggleRollResult(
    EscapeOutcome Outcome,
    bool IsHit,
    bool IsEscaped,
    float StruggleRoll,
    float StruggleChance,
    float? SlipRoll,
    float SlipChanceChecked,
    float StartTightness,
    float StartIntegrity,
    float EndTightness,
    float EndIntegrity,
    byte NewTightnessByte,
    byte NewIntegrityByte,
    float DeltaTightness,
    float DeltaIntegrity,
    in StruggleStepMetrics StepMetrics);

/// <summary> Single deterministic hit row for the progression table and trajectory chart. </summary>
/// <remarks> Used for the visual demonstration only. </remarks>
public readonly record struct ProgressionHitRow(
    int HitNumber,
    float StartTightness,
    float StartIntegrity,
    float StruggleChance,
    float ExpectedTries,
    float StructuralGrip,
    float TearMultiplier,
    float DeltaIntegrity,
    float DeltaTightnessStretch,
    float DeltaTightnessTear,
    float DeltaTightnessTotal,
    float EndTightness,
    float EndIntegrity,
    float SlipThreshold,
    float PostHitSlipChance,
    bool IsBreak,
    string Narrative);

/// <summary> Benchmark result statistics from a multi-run escape simulation using the current values. </summary>
public readonly record struct AutoStruggleSimResult(
    bool IsImpossible,
    int ValidRuns,
    float AvgAttempts,
    int MedianAttempts,
    int MinAttempts,
    int P90Attempts,
    float AvgSuccessfulHits,
    float SlipEscapePct,
    float BreakEscapePct,
    float AvgRemainingIntegrity,
    float AvgRemainingTightness);
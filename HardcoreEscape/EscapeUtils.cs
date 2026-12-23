using GagspeakAPI.Attributes;
using GagspeakAPI.Chat;
using GagspeakAPI.Data;
using GagspeakAPI.Enums;
using System.Runtime.CompilerServices;

namespace GagspeakAPI.HardcoreEscape;

/// <summary> Holds all of the underlying logic ran to simulate hardcore escape struggling. </summary>
/// <remarks> Generally used by <see cref="IActiveBinding"/></remarks>
public static class EscapeUtils
{
    #region Remove Later - Presets
    // Used only by the demo for having a static list of presets to test.
    public static readonly EscapePreset[] Presets =
    [
        new("heavy-tape", "Multi-Layer Heavy Tape", "Rigid adhesive, rapid tear cascade", "Tape / Adhesive",
        Tightness: 85, Integrity: 90, Rigidity: 85, Fragility: 80, Complexity: 45, BasePower: 8.0f,
        "Hard to budge while intact (26.5% initial struggle chance). Does not stretch easily on its own, but once nicked, tears cascade rapidly and release tension with every split layer."),

        new("simple-rope", "Simple Rope Wrist Tie", "Low complexity, stretches loose", "Simple Rope",
            Tightness: 70, Integrity: 90, Rigidity: 35, Fragility: 15, Complexity: 20, BasePower: 8.0f,
            "Resists tearing (F=15), so Integrity stays high (~76%+). Instead, low Rigidity (R=35) and low Complexity (C=20) let you pull slack into the wraps and slip a hand free early (T_slip = 64.0)."),

        new("box-tie", "Complex Rope Box-Tie", "Takate Kote harness, deep slip threshold", "Complex Harness",
            Tightness: 85, Integrity: 90, Rigidity: 35, Fragility: 15, Complexity: 80, BasePower: 8.0f,
            "Uses the exact same Rope material traits (R=35, F=15) as the wrist tie, but high Complexity (C=80) pushes the Slip Threshold down to T_slip = 31.0, requiring 13+ hits to clear the cinches."),

        new("straitjacket", "Leather Straitjacket", "Tough hide, moderate stretch resistance", "Heavy Leather",
            Tightness: 80, Integrity: 95, Rigidity: 55, Fragility: 10, Complexity: 65, BasePower: 8.0f,
            "Extremely low Fragility (F=10) prevents ripping the leather apart. Escaping requires sustained leveraging against moderate Rigidity (R=55) to create enough slack to wriggle free."),

        new("manacles", "Steel Manacles", "Zero stretch, unbreakable without key/tool", "Rigid Metal",
            Tightness: 75, Integrity: 100, Rigidity: 100, Fragility: 0, Complexity: 50, BasePower: 8.0f,
            "With Rigidity R=100, Integrity D=100, and Fragility F=0, Structural Grip is locked at G=1.0. Neither stretching nor tearing can occur unless T0 is already below T_slip (47.5).")
    ]; // Remove this later, and push into the client's demo GUI file.
    #endregion

    #region Underlying Logic
    /// <summary> Structural Grip:<br/><c>G = (Rigidity / 100) * (Integrity / 100)</c></summary>
    /// <returns> The resulting grip value between 0.0f and 1.0f </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ComputeStructuralGrip(byte rigidity, float integrity)
        => (rigidity * 0.01f) * (Math.Clamp(integrity, 0f, 100f) * 0.01f);

    /// <summary> Struggle Hit Probability:<br/><c>P_str = Clamp(1 - 0.55(Tightness/100) - 0.35(Grip), 0.10, 0.95)</c> </summary>
    /// <returns> The clamped struggle chance, and the raw un-clamped struggle chance as an out parameter. </returns>
    /// <remarks> Resulting value will always be between 0.10f and 0.95f </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ComputeStruggleChance(float tightness, float structuralGrip, out float rawChance)
    {
        rawChance = 1.0f - 0.55f * (Math.Clamp(tightness, 0f, 100f) * 0.01f) - 0.35f * structuralGrip;
        return Math.Clamp(rawChance, 0.10f, 0.95f);
    }

    /// <summary> Tear Multiplier:<br/><c>M_tear = 1 + 3(Fragility/100)(1 - Integrity/100)</c></summary>
    /// <returns> The resulting multiplier, which rests between 1.0f and 4.0f </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ComputeTearMultiplier(byte fragility, float integrity)
        => 1.0f + 3.0f * (fragility * 0.01f) * (1.0f - Math.Clamp(integrity, 0f, 100f) * 0.01f);

    /// <summary> Calculates Integrity Loss:<br/><c>ΔIntegrity = Power * (Fragility/100) * M_tear</c></summary>
    /// <returns> The resulting integrity loss. </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ComputeIntegrityLoss(float strugglePower, byte fragility, float tearMultiplier)
        => strugglePower * (fragility * 0.01f) * tearMultiplier;

    /// <summary> Physical Leverage:<br/><c>Lev = 1 - 0.65(Tightness/100)</c></summary>
    /// <returns> The resulting leverage value between 0.35 and 1.0 </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ComputeLeverage(float tightness)
        => 1.0f - 0.65f * (Math.Clamp(tightness, 0f, 100f) * 0.01f);

    /// <summary> Calculates the Direct Tightness Stretch:<br/><c>ΔT_stretch = Power * Lev * (1 - Grip)</c></summary>
    /// <returns> The resulting tightness stretch value. </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ComputeDirectStretch(float strugglePower, float leverage, float structuralGrip)
        => strugglePower * leverage * (1.0f - structuralGrip);

    /// <summary> Calculates the Tension Released by Tear:<br/><c>ΔT_tear = 0.50 * ΔIntegrity * (Rigidity/100)</c></summary>
    /// <returns> The resulting tear slack value. </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ComputeTearSlack(float deltaIntegrity, byte rigidity)
        => 0.50f * deltaIntegrity * (rigidity * 0.01f);

    /// <summary> Calculates Complexity Slip Threshold:<br/><c>T_slip = 75 - 0.55 * Complexity</c></summary>
    /// <returns> The resulting slip threshold, always clamped between 20.0f and 75.0f </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ComputeSlipThreshold(byte complexity)
        => 75.0f - 0.55f * Math.Min(complexity, (byte)100);

    /// <summary> Calculates Slip-Out Probability:<br/><c>P_slip = Clamp(((T_slip - Tightness) / T_slip)^2 * (1 - 0.40(Complexity/100)), 0, 0.95)</c></summary>
    /// <returns> The resulting slip-out probability. </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ComputeSlipChance(float tightness, float slipThreshold, byte complexity)
    {
        if (tightness >= slipThreshold || slipThreshold <= 0f)
            return 0f;

        var normalizedSlack = (slipThreshold - tightness) / slipThreshold;
        var complexityPenalty = 1.0f - 0.40f * (Math.Min(complexity, (byte)100) * 0.01f);
        return Math.Clamp(normalizedSlack * normalizedSlack * complexityPenalty, 0f, 0.95f);
    }

    #endregion

    // Note that the following is a poor way of handling this, and that we should instead handle the values directly.
    // This process of returning a struct is not desired and should be removed if possible.
    #region Step Evalulation
    public static StruggleStepMetrics CalculateStruggleStep(IActiveBinding binding, float power)
        => CalculateStruggleStep(binding.Tightness, binding.Integrity, binding.Rigidity, binding.Fragility, binding.Complexity, power);

    public static StruggleStepMetrics CalculateStruggleStep(float tightness, float integrity, byte rigidity, byte fragility, byte complexity, float strugglePower)
    {
        tightness = Math.Clamp(tightness, 0f, 100f);
        integrity = Math.Clamp(integrity, 0f, 100f);

        // Step 1: Grip & Struggle Roll Chance
        var g = ComputeStructuralGrip(rigidity, integrity);
        var pStruggle = ComputeStruggleChance(tightness, g, out float rawPStruggle);

        // Step 2: Integrity Tear & Cascade Multiplier
        var mTear = ComputeTearMultiplier(fragility, integrity);
        var deltaD = ComputeIntegrityLoss(strugglePower, fragility, mTear);
        var dNew = Math.Max(0f, integrity - deltaD);

        // Step 3: Tightness Loosening (Direct Stretch + Tear Tension Release)
        var leverage = ComputeLeverage(tightness);
        var deltaTStretch = ComputeDirectStretch(strugglePower, leverage, g);
        var deltaTTear = ComputeTearSlack(deltaD, rigidity);
        var deltaTTotal = deltaTStretch + deltaTTear;
        var tNew = Math.Max(0f, tightness - deltaTTotal);

        // Step 4: Escape Resolution Thresholds & Slip Probabilities
        var tSlip = ComputeSlipThreshold(complexity);
        var pSlipCurrent = ComputeSlipChance(tightness, tSlip, complexity);
        var pSlipAfter = ComputeSlipChance(tNew, tSlip, complexity);
        var isBreakAfter = dNew <= 0.0001f || tNew <= 0.0001f;

        return new StruggleStepMetrics(
            Tightness: tightness,
            Integrity: integrity,
            Rigidity: rigidity,
            Fragility: fragility,
            Complexity: complexity,
            StrugglePower: strugglePower,
            StructuralGrip: g,
            RawStruggleChance: rawPStruggle,
            StruggleChance: pStruggle,
            TearMultiplier: mTear,
            DeltaIntegrity: deltaD,
            NextIntegrity: dNew,
            Leverage: leverage,
            DeltaTightnessStretch: deltaTStretch,
            DeltaTightnessTear: deltaTTear,
            DeltaTightnessTotal: deltaTTotal,
            NextTightness: tNew,
            SlipThreshold: tSlip,
            CurrentSlipChance: pSlipCurrent,
            NextSlipChance: pSlipAfter,
            IsBreakAfterHit: isBreakAfter);
    }
    #endregion

    // Also dislike this implementation method, optimize later so it does not depend on such a poor callstack.
    #region Struggle Helpers
    /// <summary>
    ///   Attempts a struggle roll against an <see cref="IActiveBinding"/>, automatically updating its
    ///   <see cref="IActiveBinding.Tightness"/> and <see cref="IActiveBinding.Integrity"/> bytes if a hit lands or it breaks.
    /// </summary>
    public static StruggleRollResult AttemptStruggle(IActiveBinding binding, float power, Random? rng = null)
    {
        rng ??= Random.Shared;
        var result = AttemptStruggle(binding.Tightness, binding.Integrity, binding.Rigidity, binding.Fragility,
            binding.Complexity, power, rng);

        binding.Tightness = result.NewTightnessByte;
        binding.Integrity = result.NewIntegrityByte;
        return result;
    }

    /// <summary>
    ///   Executes a single struggle attempt from continuous float state (T, D) and returns both exact float
    ///   and stochastic-rounded byte outcomes.
    /// </summary>
    public static StruggleRollResult AttemptStruggle(float currentTightness, float currentIntegrity,
        byte rigidity, byte fragility, byte complexity, float strugglePower, Random rng)
    {
        rng ??= Random.Shared;
        var step = CalculateStruggleStep(currentTightness, currentIntegrity, rigidity, fragility, complexity, strugglePower);

        if (step.IsImmobile)
        {
            return new StruggleRollResult(
                Outcome: EscapeOutcome.Immobile,
                IsHit: false,
                IsEscaped: false,
                StruggleRoll: 1f,
                StruggleChance: step.StruggleChance,
                SlipRoll: null,
                SlipChanceChecked: 0f,
                StartTightness: currentTightness,
                StartIntegrity: currentIntegrity,
                EndTightness: currentTightness,
                EndIntegrity: currentIntegrity,
                NewTightnessByte: (byte)Math.Clamp(MathF.Round(currentTightness), 0f, 100f),
                NewIntegrityByte: (byte)Math.Clamp(MathF.Round(currentIntegrity), 0f, 100f),
                DeltaTightness: 0f,
                DeltaIntegrity: 0f,
                StepMetrics: in step);
        }

        // Step 1: Roll for struggle purchase
        var struggleRoll = rng.NextSingle();
        var isHit = struggleRoll <= step.StruggleChance;

        var updatedT = currentTightness;
        var updatedD = currentIntegrity;
        var newTByte = (byte)Math.Clamp(MathF.Round(currentTightness), 0f, 100f);
        var newDByte = (byte)Math.Clamp(MathF.Round(currentIntegrity), 0f, 100f);
        var pSlipChecked = step.CurrentSlipChance;
        var outcome = EscapeOutcome.Strained;

        if (isHit)
        {
            updatedT = step.NextTightness;
            updatedD = step.NextIntegrity;
            pSlipChecked = step.NextSlipChance;

            newTByte = QuantizeStatDrop(currentTightness, step.DeltaTightnessTotal, rng);
            newDByte = QuantizeStatDrop(currentIntegrity, step.DeltaIntegrity, rng);

            if (updatedD <= 0.0001f || newDByte == 0)
            {
                updatedD = 0f;
                newDByte = 0;
                outcome = EscapeOutcome.EscapedBreak;
            }
            else if (updatedT <= 0.0001f || newTByte == 0)
            {
                updatedT = 0f;
                newTByte = 0;
                outcome = EscapeOutcome.EscapedSlack;
            }
            else
            {
                outcome = EscapeOutcome.Hit;
            }
        }

        // Step 4: Check Slip-Out Roll if not already escaped via break/slack and Tightness < T_slip
        float? slipRoll = null;
        bool isEscaped = outcome is EscapeOutcome.EscapedBreak or EscapeOutcome.EscapedSlack;

        if (!isEscaped && updatedT < step.SlipThreshold && step.SlipThreshold > 0f)
        {
            slipRoll = rng.NextSingle();
            if (slipRoll.Value <= pSlipChecked)
            {
                outcome = EscapeOutcome.EscapedSlip;
                isEscaped = true;
            }
        }

        return new StruggleRollResult(
            Outcome: outcome,
            IsHit: isHit,
            IsEscaped: isEscaped,
            StruggleRoll: struggleRoll,
            StruggleChance: step.StruggleChance,
            SlipRoll: slipRoll,
            SlipChanceChecked: pSlipChecked,
            StartTightness: currentTightness,
            StartIntegrity: currentIntegrity,
            EndTightness: updatedT,
            EndIntegrity: updatedD,
            NewTightnessByte: newTByte,
            NewIntegrityByte: newDByte,
            DeltaTightness: isHit ? step.DeltaTightnessTotal : 0f,
            DeltaIntegrity: isHit ? step.DeltaIntegrity : 0f,
            StepMetrics: in step);
    }
    #endregion

    #region Assistive Helpers
    // TODO: Fix this function, it definitely sounds bullshit and can be likely removed.
    /// <summary>
    ///   Helps take the floating-point stat drop delta to the 0-100 byte, so fractional
    ///   stretches (e.g., ΔT = 0.40) still progress accurately when persisted as bytes.
    /// </summary>
    /// <returns> The new quantized byte value representing the stat drop. </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte QuantizeStatDrop(float startValue, float delta, Random rng)
    {
        if (delta <= 0f)
            return (byte)Math.Clamp(MathF.Round(startValue), 0f, 100f);

        var guaranteedDrop = (int)MathF.Floor(delta);
        var fractionalDrop = delta - guaranteedDrop;
        var extraDrop = rng.NextSingle() < fractionalDrop ? 1 : 0;

        var nextVal = (int)MathF.Round(startValue) - (guaranteedDrop + extraDrop);
        return (byte)Math.Clamp(nextVal, 0, 100);
    }
    #endregion

    // Much of this can be moved over to the client likely. (Or is outright unecessary)
    #region BulkSimulation and Deterministic Progression Math
    public static List<ProgressionHitRow> GetDeterministicProgression(float initialTightness, float initialIntegrity,
        byte rigidity, byte fragility, byte complexity, float strugglePower, int maxHits = 25)
    {
        var rows = new List<ProgressionHitRow>(maxHits);
        var currT = initialTightness;
        var currD = initialIntegrity;

        for (int i = 1; i <= maxHits; i++)
        {
            var step = CalculateStruggleStep(currT, currD, rigidity, fragility, complexity, strugglePower);
            var narrative = DescribePhysicalHit(i, in step, currT);

            rows.Add(new ProgressionHitRow(
                HitNumber: i,
                StartTightness: currT,
                StartIntegrity: currD,
                StruggleChance: step.StruggleChance,
                ExpectedTries: step.ExpectedTriesPerHit,
                StructuralGrip: step.StructuralGrip,
                TearMultiplier: step.TearMultiplier,
                DeltaIntegrity: step.DeltaIntegrity,
                DeltaTightnessStretch: step.DeltaTightnessStretch,
                DeltaTightnessTear: step.DeltaTightnessTear,
                DeltaTightnessTotal: step.DeltaTightnessTotal,
                EndTightness: step.NextTightness,
                EndIntegrity: step.NextIntegrity,
                SlipThreshold: step.SlipThreshold,
                PostHitSlipChance: step.NextSlipChance,
                IsBreak: step.IsBreakAfterHit,
                Narrative: narrative));

            currT = step.NextTightness;
            currD = step.NextIntegrity;

            if (step.IsBreakAfterHit)
                break;

            if (step.DeltaIntegrity < 1e-4f && step.DeltaTightnessTotal < 1e-4f && i >= 3)
                break;
        }

        return rows;
    }

    public static AutoStruggleSimResult RunAutoStruggleSimulation(float initialTightness, float initialIntegrity,
        byte rigidity, byte fragility, byte complexity, float strugglePower, int numRuns = 1000, int maxAttemptsPerRun = 500)
    {
        var rng = Random.Shared;
        var totalAttempts = 0;
        var totalHits = 0;
        var slipEscapes = 0;
        var breakEscapes = 0;
        var stuckRuns = 0;
        var sumRemainingD = 0.0d;
        var sumRemainingT = 0.0d;

        var attemptsDist = new int[numRuns];
        var validCount = 0;

        for (var r = 0; r < numRuns; r++)
        {
            var t = initialTightness;
            var d = initialIntegrity;
            var attempts = 0;
            var hits = 0;
            var escaped = false;
            var isSlip = false;

            while (attempts < maxAttemptsPerRun && !escaped)
            {
                attempts++;
                var step = CalculateStruggleStep(t, d, rigidity, fragility, complexity, strugglePower);

                if (step.IsImmobile)
                    break;

                // Struggle Roll
                if (rng.NextSingle() <= step.StruggleChance)
                {
                    hits++;
                    t = step.NextTightness;
                    d = step.NextIntegrity;

                    if (d <= 0.0001f || t <= 0.0001f)
                    {
                        escaped = true;
                        isSlip = false;
                        break;
                    }
                }

                // Attempt Slip-Out Roll if not already escaped via break/slack and Tightness < T_slip
                if (t < step.SlipThreshold && step.SlipThreshold > 0f)
                {
                    var pSlip = ComputeSlipChance(t, step.SlipThreshold, complexity);
                    if (rng.NextSingle() <= pSlip)
                    {
                        escaped = true;
                        isSlip = true;
                        break;
                    }
                }
            }

            // Log the results of this run if it was valid (escaped) or invalid (stuck)
            if (escaped)
            {
                totalAttempts += attempts;
                totalHits += hits;
                sumRemainingD += d;
                sumRemainingT += t;
                attemptsDist[validCount++] = attempts;

                if (isSlip) slipEscapes++;
                else breakEscapes++;
            }
            else
            {
                stuckRuns++;
            }
        }

        // If no valid runs occurred, return an impossible result.
        if (validCount is 0)
            return new AutoStruggleSimResult(IsImpossible: true, 0, 0f, 0, 0, 0, 0f, 0f, 0f, 0f, 0f);

        // Sort the valid attempts to calculate median and P90
        var validSpan = attemptsDist.AsSpan(0, validCount);
        validSpan.Sort();

        var medianAttempts = validSpan[validCount / 2];
        var minAttempts = validSpan[0];
        var p90Attempts = validSpan[(int)(validCount * 0.9f)];

        return new AutoStruggleSimResult(
            IsImpossible: false,
            ValidRuns: validCount,
            AvgAttempts: (float)totalAttempts / validCount,
            MedianAttempts: medianAttempts,
            MinAttempts: minAttempts,
            P90Attempts: p90Attempts,
            AvgSuccessfulHits: (float)totalHits / validCount,
            SlipEscapePct: (slipEscapes * 100f) / validCount,
            BreakEscapePct: (breakEscapes * 100f) / validCount,
            AvgRemainingIntegrity: (float)(sumRemainingD / validCount),
            AvgRemainingTightness: (float)(sumRemainingT / validCount));
    }

    public static string DescribePhysicalHit(int hitIndex, in StruggleStepMetrics step, float prevTightness)
    {
        if (step.NextIntegrity <= 0.001f)
            return "Integrity hits 0.0: Structural failure! The restraint shreds/snaps completely open.";
        if (step.NextTightness <= 0.001f)
            return "Tightness hits 0.0: Complete slack achieved! You slide effortlessly out of the restraint.";
        if (step.DeltaTightnessTotal < 0.05f && step.DeltaIntegrity < 0.05f)
            return "Immobile lock: High rigidity and zero tear vulnerability prevent any slack or damage.";

        var crossedSlip = prevTightness >= step.SlipThreshold && step.NextTightness < step.SlipThreshold;
        if (crossedSlip)
            return $"Crosses Slip Threshold (T < {step.SlipThreshold:F1}): Enters Slip Zone with a {step.NextSlipChance * 100f:F1}% chance to pull free!";

        if (step.NextTightness < step.SlipThreshold)
        {
            return step.NextSlipChance >= 0.25f
                ? $"Deep in Slip Zone: Loose wraps give a high {step.NextSlipChance * 100f:F1}% chance per struggle to slip out early."
                : $"In Slip Zone: Slack widens; {step.NextSlipChance * 100f:F1}% chance to wriggle a limb through the opening.";
        }

        if (step.DeltaIntegrity > step.DeltaTightnessStretch * 1.5f)
        {
            if (hitIndex == 1)
                return $"First structural nick (-{step.DeltaIntegrity:F1} D); tear releases {step.DeltaTightnessTear:F1} pts of tension.";
            if (step.TearMultiplier >= 2.0f)
                return $"Cascade tearing ({step.TearMultiplier:F2}x mult)! Layers splitting rapidly; grip drops to {step.StructuralGrip:F2}.";
            return $"Tear widens (-{step.DeltaIntegrity:F1} D); struggle success rate climbs as tension releases.";
        }

        return hitIndex == 1
            ? $"Initial leverage stretches -{step.DeltaTightnessStretch:F2} T into the wraps; material resists tearing."
            : $"Working slack into the geometry (-{step.DeltaTightnessTotal:F2} T); need T < {step.SlipThreshold:F1} to clear cinches.";
    }

    #endregion
}
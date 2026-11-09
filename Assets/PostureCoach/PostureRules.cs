public enum PostureProblem { None, Slouching, Leaning, LegsCrossed, WeightShifted }

public struct RuleResult
{
    public PostureProblem problem;  // the worst problem right now (None = good posture)
    public float severity;          // how far past its cutoff: 1.0 = right at the cutoff, 2.0 = twice the cutoff
    public int side;                // -1 = left, +1 = right, 0 = not applicable
}

/// <summary>
/// The five cutoff rules. Input is the CHANGE from the user's calibrated neutral.
/// Each rule gets a severity = value / cutoff. A rule "fires" at severity >= 1.
/// If several fire at once, the one furthest past its cutoff wins, which handles the
/// cross-triggering seen in Phase 1 (e.g. leaning also nudging the slouch rule).
/// </summary>
public static class PostureRules
{
    public static RuleResult Evaluate(PostureMetrics delta, PostureMode mode, CoachSettings s)
    {
        RuleResult best = new RuleResult { problem = PostureProblem.None, severity = 0f, side = 0 };

        if (mode == PostureMode.Sitting)
        {
            // Slouch: hunching forward OR rolling the pelvis back
            float slouch = Max(Ratio(delta.forwardLean, s.sitSlouchForwardLean),
                               Ratio(-delta.pelvicTilt, s.sitSlouchPelvicTilt));
            Consider(ref best, PostureProblem.Slouching, slouch, 0);

            float lean = Ratio(Abs(delta.shoulderTilt), s.sitLeanShoulderTilt);
            Consider(ref best, PostureProblem.Leaning, lean, delta.sideLean < 0 ? -1 : 1);

            float legs = Ratio(delta.thighSymmetry, s.legsCrossedThighSymmetry);
            Consider(ref best, PostureProblem.LegsCrossed, legs, 0);
        }
        else
        {
            float slouch = Max(Ratio(delta.forwardLean, s.standSlouchForwardLean),
                               Ratio(-delta.pelvicTilt, s.standSlouchPelvicTilt));
            Consider(ref best, PostureProblem.Slouching, slouch, 0);

            float shift = Ratio(Abs(delta.bodySway), s.weightShiftBodySway);
            Consider(ref best, PostureProblem.WeightShifted, shift, delta.bodySway < 0 ? -1 : 1);
        }

        return best;
    }

    static void Consider(ref RuleResult best, PostureProblem p, float severity, int side)
    {
        if (severity >= 1f && severity > best.severity)
        {
            best.problem = p;
            best.severity = severity;
            best.side = side;
        }
    }

    static float Ratio(float value, float cutoff)
    {
        if (float.IsNaN(value) || cutoff <= 0f) return 0f;
        return value / cutoff;
    }

    static float Max(float a, float b) { return a > b ? a : b; }
    static float Abs(float a) { return a < 0 ? -a : a; }
}

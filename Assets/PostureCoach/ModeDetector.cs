public enum PostureMode { Sitting, Standing }

/// <summary>
/// Decides sitting vs. standing from the average thigh angle.
/// Phase 1 data: standing never went above 20 deg, sitting never went below 50 deg.
/// Between the two cutoffs (30-40 deg) the mode stays the same, so it doesn't flip back and forth.
/// </summary>
public class ModeDetector
{
    public PostureMode Mode { get; private set; } = PostureMode.Sitting;
    public bool Initialized { get; private set; }

    float holdTimer;

    public void Reset()
    {
        Initialized = false;
        holdTimer = 0f;
    }

    /// <summary>Returns true on the frame the mode switches.</summary>
    public bool Update(float thighAngle, float deltaTime, CoachSettings s)
    {
        if (float.IsNaN(thighAngle)) return false;

        if (!Initialized)
        {
            float middle = (s.sitAboveThighAngle + s.standBelowThighAngle) / 2f;
            Mode = thighAngle > middle ? PostureMode.Sitting : PostureMode.Standing;
            Initialized = true;
            holdTimer = 0f;
            return false;
        }

        bool wantsSwitch =
            (Mode == PostureMode.Standing && thighAngle > s.sitAboveThighAngle) ||
            (Mode == PostureMode.Sitting && thighAngle < s.standBelowThighAngle);

        if (!wantsSwitch)
        {
            holdTimer = 0f;
            return false;
        }

        holdTimer += deltaTime;
        if (holdTimer < s.modeHoldSeconds) return false;

        Mode = Mode == PostureMode.Sitting ? PostureMode.Standing : PostureMode.Sitting;
        holdTimer = 0f;
        return true;
    }
}

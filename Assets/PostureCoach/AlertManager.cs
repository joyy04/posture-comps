public enum CoachLight { Green, Yellow, Red, Paused }

/// <summary>
/// Turns frame-by-frame rule results into what the user sees:
///   Green  = good posture
///   Yellow = bad posture for at least 1 s, but not yet 20 s ("drifting")
///   Red    = bad posture for 20+ s -> alert (repeats every 60 s while it continues)
///   Paused = just sat down / stood up / resumed, alerts held off for a few seconds
/// Short good moments (under 3 s) do NOT reset the timer, so the light doesn't flicker.
/// </summary>
public class AlertManager
{
    public CoachLight Light { get; private set; } = CoachLight.Green;
    public PostureProblem ShownProblem { get; private set; } = PostureProblem.None;
    public int ShownSide { get; private set; }

    /// <summary>Seconds of the current bad-posture stretch (brief good moments don't reset it).</summary>
    public float BadTime { get; private set; }

    /// <summary>True only on frames where an alert sound/message should fire.</summary>
    public bool AlertFiredThisFrame { get; private set; }

    float goodTime;
    float sinceLastAlert;
    float pauseLeft;

    public void Reset()
    {
        Light = CoachLight.Green;
        ShownProblem = PostureProblem.None;
        ShownSide = 0;
        BadTime = 0f;
        goodTime = 0f;
        sinceLastAlert = 0f;
        pauseLeft = 0f;
        AlertFiredThisFrame = false;
    }

    public void Pause(float seconds)
    {
        Reset();
        pauseLeft = seconds;
        Light = CoachLight.Paused;
    }

    public void Update(RuleResult r, float deltaTime, CoachSettings s)
    {
        AlertFiredThisFrame = false;

        if (pauseLeft > 0f)
        {
            pauseLeft -= deltaTime;
            Light = CoachLight.Paused;
            if (pauseLeft <= 0f) Light = CoachLight.Green;
            return;
        }

        if (r.problem != PostureProblem.None)
        {
            BadTime += deltaTime;
            goodTime = 0f;

            if (BadTime >= s.alertAfterSeconds)
            {
                ShownProblem = r.problem;
                ShownSide = r.side;
                if (Light != CoachLight.Red)
                {
                    Light = CoachLight.Red;
                    AlertFiredThisFrame = true;
                    sinceLastAlert = 0f;
                }
                else
                {
                    sinceLastAlert += deltaTime;
                    if (sinceLastAlert >= s.repeatAlertSeconds)
                    {
                        AlertFiredThisFrame = true;
                        sinceLastAlert = 0f;
                    }
                }
            }
            else if (BadTime >= s.yellowAfterSeconds)
            {
                Light = CoachLight.Yellow;
                ShownProblem = r.problem;
                ShownSide = r.side;
            }
        }
        else
        {
            goodTime += deltaTime;
            if (Light != CoachLight.Green && goodTime >= s.clearAfterSeconds)
            {
                Light = CoachLight.Green;
                ShownProblem = PostureProblem.None;
                ShownSide = 0;
                BadTime = 0f;
                sinceLastAlert = 0f;
            }
            else if (Light == CoachLight.Green)
            {
                // Bad blip shorter than the yellow delay: forget it once posture is good again
                BadTime = 0f;
            }
        }
    }
}

/// <summary>
/// Adds up how much monitored time was spent in good posture and in each problem,
/// for the summary shown every few minutes. Paused time (just sat down / stood up) is not counted.
/// </summary>
public class SessionSummary
{
    // Index by (int)PostureProblem: None = good posture
    public readonly float[] secondsByProblem = new float[5];
    public float MonitoredSeconds { get; private set; }
    public float LongestBadStretch { get; private set; }

    public void Reset()
    {
        for (int i = 0; i < secondsByProblem.Length; i++) secondsByProblem[i] = 0f;
        MonitoredSeconds = 0f;
        LongestBadStretch = 0f;
    }

    public void Add(RuleResult r, AlertManager alerts, float deltaTime)
    {
        if (alerts.Light == CoachLight.Paused) return;
        secondsByProblem[(int)r.problem] += deltaTime;
        MonitoredSeconds += deltaTime;
        if (alerts.BadTime > LongestBadStretch) LongestBadStretch = alerts.BadTime;
    }

    public float Percent(PostureProblem p)
    {
        return MonitoredSeconds > 0f ? 100f * secondsByProblem[(int)p] / MonitoredSeconds : 0f;
    }

    public PostureProblem MostCommonProblem()
    {
        PostureProblem worst = PostureProblem.None;
        float most = 0f;
        for (int i = 1; i < secondsByProblem.Length; i++)
        {
            if (secondsByProblem[i] > most)
            {
                most = secondsByProblem[i];
                worst = (PostureProblem)i;
            }
        }
        return worst;
    }
}

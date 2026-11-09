using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Collects frames during the 10-second calibration recording and averages them into
/// the user's neutral posture. Also checks that the user held still and is actually
/// sitting (or standing) as instructed.
/// </summary>
public class CalibrationRecorder
{
    readonly List<float[]> samples = new List<float[]>();

    // Angles checked for wobble: ForwardLean, SideLean, PelvicTilt, ShoulderTilt
    static readonly int[] WobbleChecks = { 1, 2, 3, 5 };
    const int ThighIndex = 6;

    public int SampleCount { get { return samples.Count; } }

    public void Begin() { samples.Clear(); }

    public void Add(PostureMetrics m)
    {
        if (m.valid) samples.Add(m.ToArray());
    }

    /// <summary>
    /// Returns true and the averaged neutral if the recording is usable.
    /// Otherwise returns false and a message explaining what to fix.
    /// </summary>
    public bool TryFinish(PostureMode expected, CoachSettings s, out PostureMetrics neutral, out string problem)
    {
        neutral = PostureMetrics.Invalid();
        problem = null;

        if (samples.Count < 30)
        {
            problem = "Not enough sensor data was received. Check that the sensors are connected, then try again.";
            return false;
        }

        int n = PostureMetrics.Names.Length;
        float[] mean = new float[n];
        float[] sd = new float[n];
        for (int k = 0; k < n; k++)
        {
            double sum = 0; int count = 0;
            foreach (var v in samples) if (!float.IsNaN(v[k])) { sum += v[k]; count++; }
            mean[k] = count > 0 ? (float)(sum / count) : float.NaN;

            double sq = 0;
            foreach (var v in samples) if (!float.IsNaN(v[k])) sq += (v[k] - mean[k]) * (v[k] - mean[k]);
            sd[k] = count > 1 ? Mathf.Sqrt((float)(sq / (count - 1))) : 0f;
        }

        float thigh = mean[ThighIndex];
        if (expected == PostureMode.Sitting && thigh < s.sitAboveThighAngle)
        {
            problem = "It looks like you were standing. Please sit down for this step and try again.";
            return false;
        }
        if (expected == PostureMode.Standing && thigh > s.standBelowThighAngle)
        {
            problem = "It looks like you were sitting. Please stand up for this step and try again.";
            return false;
        }

        foreach (int k in WobbleChecks)
        {
            if (sd[k] > s.maxWobbleDegrees)
            {
                problem = "You moved a bit too much. Get comfortable, hold still, and try again.";
                return false;
            }
        }

        neutral = PostureMetrics.FromArray(mean);
        return true;
    }
}

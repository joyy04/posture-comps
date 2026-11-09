/// <summary>
/// Optional alternative to the live Mocopi avatar as a source of posture angles.
/// If a component on the PostureCoach object implements this and IsActive is true,
/// the coach reads angles from it instead of the sensors (used by CoachTestPlayback).
/// With no such component, the coach uses the sensors as normal.
/// </summary>
public interface IPostureSource
{
    bool IsActive { get; }
    string Description { get; }
    PostureMetrics Next(PostureSourceHint hint, float deltaTime);
}

/// <summary>What the coach is doing, so a playback source can pick suitable recordings.</summary>
public enum PostureSourceHint { Idle, CalibrateSitting, CalibrateStanding, Live }

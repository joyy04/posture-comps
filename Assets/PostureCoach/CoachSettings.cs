using UnityEngine;

/// <summary>
/// Every number the Posture Coach uses, in one place. These show up in the Inspector
/// on the PostureCoach object, so you can change them without editing code.
/// The cutoffs come from the Phase 1 analysis (23 participants, leave-one-out tested).
/// </summary>
[System.Serializable]
public class CoachSettings
{
    [Header("Calibration")]
    [Tooltip("Seconds to get into position after pressing Record")]
    public float prepSeconds = 5f;
    [Tooltip("Seconds of neutral posture to average")]
    public float recordSeconds = 10f;
    [Tooltip("If any key angle wobbles more than this (standard deviation, degrees) the step must be redone")]
    public float maxWobbleDegrees = 2.5f;

    [Header("Sitting / standing detection (average thigh angle from vertical)")]
    public float sitAboveThighAngle = 40f;
    public float standBelowThighAngle = 30f;
    [Tooltip("Seconds the new position must hold before the mode switches")]
    public float modeHoldSeconds = 2f;
    [Tooltip("Seconds alerts are paused after sitting down / standing up")]
    public float pauseAfterSwitchSeconds = 5f;

    [Header("Cutoffs: change from the calibrated neutral")]
    [Tooltip("Sitting slouch if ForwardLean goes above this (deg)...")]
    public float sitSlouchForwardLean = 4.5f;
    [Tooltip("...OR PelvicTilt goes below minus this (deg)")]
    public float sitSlouchPelvicTilt = 15f;
    [Tooltip("Sitting lean if ShoulderTilt goes beyond plus/minus this (deg)")]
    public float sitLeanShoulderTilt = 2.4f;
    [Tooltip("Legs crossed if ThighSymmetry goes above this (deg)")]
    public float legsCrossedThighSymmetry = 5.1f;
    [Tooltip("Standing slouch if ForwardLean goes above this (deg)...")]
    public float standSlouchForwardLean = 3.0f;
    [Tooltip("...OR PelvicTilt goes below minus this (deg)")]
    public float standSlouchPelvicTilt = 23f;
    [Tooltip("Weight shift if BodySway goes beyond plus/minus this (deg)")]
    public float weightShiftBodySway = 2.7f;

    [Header("Alert timing (seconds)")]
    [Tooltip("Bad posture must last this long before the light turns yellow (ignores tiny blips)")]
    public float yellowAfterSeconds = 1f;
    [Tooltip("Bad posture must last this long before the light turns red and an alert plays")]
    public float alertAfterSeconds = 20f;
    [Tooltip("Good posture must last this long before the light goes back to green")]
    public float clearAfterSeconds = 3f;
    [Tooltip("While still in bad posture, repeat the alert this often")]
    public float repeatAlertSeconds = 60f;

    [Header("Session")]
    public float summaryEveryMinutes = 5f;

    [Header("Sound")]
    public bool playSounds = true;
}

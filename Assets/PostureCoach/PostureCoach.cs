using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The Posture Coach: the finalized real-time posture system.
///
/// Each frame:  Mocopi avatar -> angles (PostureMetrics) -> sitting or standing? (ModeDetector)
///              -> subtract that mode's calibrated neutral -> cutoff rules (PostureRules)
///              -> timing + which problem to show (AlertManager) -> screen, summary, CSV log.
///
/// Setup: add this to an empty GameObject, drag in MocopiAvatar (Animator) and SkeletonVisualizer,
/// and drag your old Canvas + PostureManager into "Hide On Start".
/// </summary>
[ExecuteAlways]   // only so the start screen can be previewed while editing; the coach itself runs in Play mode only
public class PostureCoach : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Drag the MocopiAvatar object here (same as PostureManager uses)")]
    public Animator avatarAnimator;
    [Tooltip("Optional: drag the SkeletonVisualizer object here to highlight problem areas")]
    public SkeletonVisualizer skeleton;
    [Tooltip("Objects to switch off while the coach runs, e.g. the old Canvas and PostureManager")]
    public GameObject[] hideOnStart;

    [Header("Settings")]
    public CoachSettings settings = new CoachSettings();

    enum Stage { Connect, Calibrating, Live, Summary, Ended }
    enum CalibPhase { Idle, Prep, Recording }

    Stage stage = Stage.Connect;
    CalibPhase calibPhase = CalibPhase.Idle;
    PostureMode calibMode = PostureMode.Sitting;
    float calibTimer;

    readonly PostureCoachUI ui = new PostureCoachUI();
    readonly CalibrationRecorder recorder = new CalibrationRecorder();
    readonly ModeDetector modeDetector = new ModeDetector();
    readonly AlertManager alerts = new AlertManager();
    readonly SessionSummary summary = new SessionSummary();
    readonly CoachLogger logger = new CoachLogger();

    PostureMetrics sittingNeutral, standingNeutral;
    float sessionTime;       // seconds of live monitoring
    float nextSummaryAt;

    // Sensor check: is the avatar actually moving?
    Vector3 lastHeadOffset;
    float lastMovementTime = -999f;

    // Sounds (generated in code, no audio files needed)
    AudioSource audioSource;
    AudioClip beepStart, beepDone, chimeAlert;

    // Skeleton highlight state
    PostureProblem highlightedProblem = PostureProblem.None;
    CoachLight highlightedLight = CoachLight.Green;

    // ===================== Edit-mode preview =====================
    // Shows the start screen in the Game view while editing. The preview is never saved
    // into the scene, and it is removed automatically when you press Play.

    PostureCoachUI previewUI;

    void OnEnable()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying) UnityEditor.EditorApplication.delayCall += BuildPreview;
#endif
    }

    void OnDisable() { DestroyPreview(); }

    void BuildPreview()
    {
        if (this == null || !isActiveAndEnabled || Application.isPlaying || previewUI != null) return;
        previewUI = new PostureCoachUI();
        previewUI.Build(null, null, null, null, null, null);
        previewUI.Root.name = "PostureCoachCanvas (preview - not saved)";
        foreach (Transform t in previewUI.Root.GetComponentsInChildren<Transform>(true))
            t.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
    }

    void DestroyPreview()
    {
        if (previewUI != null && previewUI.Root != null) DestroyImmediate(previewUI.Root);
        previewUI = null;
    }

    // ===================== Play mode =====================

    void Start()
    {
        if (!Application.isPlaying) return;

        if (hideOnStart != null)
            foreach (GameObject go in hideOnStart)
                if (go != null) go.SetActive(false);

        if (avatarAnimator == null)
            Debug.LogError("PostureCoach: drag the MocopiAvatar into 'Avatar Animator' in the Inspector.");

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        beepStart = Tone("BeepStart", new[] { 880f }, 0.15f);
        beepDone = Tone("BeepDone", new[] { 660f, 990f }, 0.30f);
        chimeAlert = Tone("Alert", new[] { 523f, 659f, 784f }, 0.45f);

        ui.Build(OnStartSession, OnCalibButton, OnRecalibrate, OnEndSession, OnKeepGoing, OnNewSession);

        // Optional replacement for the sensors (e.g. CoachTestPlayback). None = use the sensors.
        altSource = GetComponent<IPostureSource>();
    }

    IPostureSource altSource;
    bool UsingAltSource { get { return altSource != null && altSource.IsActive; } }

    void Update()
    {
        if (!Application.isPlaying) return;
        float dt = Time.deltaTime;
        PostureMetrics m = UsingAltSource ? altSource.Next(CurrentHint(), dt) : PostureMetrics.Compute(avatarAnimator);
        UpdateSensorCheck();

        switch (stage)
        {
            case Stage.Connect:
                ui.SetSensorStatus(SensorsReceiving(), UsingAltSource ? altSource.Description : null);
                break;
            case Stage.Calibrating:
                UpdateCalibration(m, dt);
                break;
            case Stage.Live:
                UpdateLive(m, dt);
                break;
        }
    }

    // ===================== Connect =====================

    void OnStartSession()
    {
        if (string.IsNullOrWhiteSpace(ui.ParticipantId))
        {
            ui.SetConnectMessage("Enter a participant ID first.");
            return;
        }
        if (!SensorsReceiving())
        {
            ui.SetConnectMessage("No sensor data yet. Check that Mocopi is connected and the skeleton is moving.");
            return;
        }

        logger.Open(SafeName(ui.ParticipantId));
        logger.LogEvent(0f, "SessionStart");
        BeginCalibration();
    }

    // ===================== Calibration =====================

    void BeginCalibration()
    {
        stage = Stage.Calibrating;
        calibMode = PostureMode.Sitting;
        calibPhase = CalibPhase.Idle;
        SetHighlight(PostureProblem.None, CoachLight.Green);
        ui.ShowCalibration(1, calibMode);
    }

    void OnCalibButton()
    {
        if (calibPhase != CalibPhase.Idle) return;
        calibPhase = CalibPhase.Prep;
        calibTimer = settings.prepSeconds;
    }

    void UpdateCalibration(PostureMetrics m, float dt)
    {
        string verb = calibMode == PostureMode.Sitting ? "Sit" : "Stand";

        if (calibPhase == CalibPhase.Prep)
        {
            calibTimer -= dt;
            ui.SetCalibration(Mathf.CeilToInt(Mathf.Max(calibTimer, 0f)).ToString(),
                              $"Get into position: {verb.ToLower()} relaxed", false, "Get ready...", "");
            if (calibTimer <= 0f)
            {
                calibPhase = CalibPhase.Recording;
                calibTimer = settings.recordSeconds;
                recorder.Begin();
                Play(beepStart);
            }
        }
        else if (calibPhase == CalibPhase.Recording)
        {
            recorder.Add(m);
            calibTimer -= dt;
            ui.SetCalibration(Mathf.CeilToInt(Mathf.Max(calibTimer, 0f)).ToString(),
                              "Recording: hold still and relax", false, "Recording...", null);
            if (calibTimer <= 0f) FinishCalibrationStep();
        }
    }

    void FinishCalibrationStep()
    {
        Play(beepDone);
        calibPhase = CalibPhase.Idle;

        if (!recorder.TryFinish(calibMode, settings, out PostureMetrics neutral, out string problem))
        {
            ui.SetCalibration("", "Let's try that again", true, "Try again", problem);
            return;
        }

        logger.SaveCalibration(calibMode, neutral);
        logger.LogEvent(sessionTime, $"Calibrated{calibMode}");

        if (calibMode == PostureMode.Sitting)
        {
            sittingNeutral = neutral;
            calibMode = PostureMode.Standing;
            ui.ShowCalibration(2, calibMode);
            ui.SetCalibration("", "Sitting saved!", true, "Record", "");
        }
        else
        {
            standingNeutral = neutral;
            StartLive();
        }
    }

    // ===================== Live monitoring =====================

    void StartLive()
    {
        stage = Stage.Live;
        modeDetector.Reset();
        alerts.Pause(settings.pauseAfterSwitchSeconds);
        if (nextSummaryAt <= 0f) nextSummaryAt = settings.summaryEveryMinutes * 60f;
        ui.ShowLive();
        logger.LogEvent(sessionTime, "MonitoringStart");
    }

    void UpdateLive(PostureMetrics m, float dt)
    {
        if (!m.valid) return;

        sessionTime += dt;

        if (modeDetector.Update(m.hipThighAngle, dt, settings))
        {
            alerts.Pause(settings.pauseAfterSwitchSeconds);
            logger.LogEvent(sessionTime, $"ModeSwitch{modeDetector.Mode}");
        }
        PostureMode mode = modeDetector.Mode;

        PostureMetrics neutral = mode == PostureMode.Sitting ? sittingNeutral : standingNeutral;
        PostureMetrics delta = m.Minus(neutral);

        RuleResult result = PostureRules.Evaluate(delta, mode, settings);
        alerts.Update(result, dt, settings);
        summary.Add(result, alerts, dt);

        if (alerts.AlertFiredThisFrame) Play(chimeAlert);

        ui.SetLive(alerts, mode, sessionTime, nextSummaryAt - sessionTime);
        SetHighlight(alerts.ShownProblem, alerts.Light);
        logger.LogFrame(sessionTime, mode, m, delta, result, alerts, dt);

        if (sessionTime >= nextSummaryAt)
        {
            nextSummaryAt += settings.summaryEveryMinutes * 60f;
            stage = Stage.Summary;
            logger.LogEvent(sessionTime, "SummaryShown");
            ui.ShowSummary(summary, false, settings.summaryEveryMinutes);
        }
    }

    void OnRecalibrate()
    {
        logger.LogEvent(sessionTime, "Recalibrate");
        BeginCalibration();
    }

    void OnKeepGoing()
    {
        ui.HideSummary();
        stage = Stage.Live;
        alerts.Pause(3f);
        logger.LogEvent(sessionTime, "KeepGoing");
    }

    void OnEndSession()
    {
        if (stage == Stage.Ended) return;
        stage = Stage.Ended;
        logger.LogEvent(sessionTime, "SessionEnd");
        logger.Close();
        SetHighlight(PostureProblem.None, CoachLight.Green);
        ui.ShowLive();   // keep the live panel behind the overlay
        ui.ShowSummary(summary, true, settings.summaryEveryMinutes);
    }

    void OnNewSession()
    {
        sessionTime = 0f;
        nextSummaryAt = 0f;
        summary.Reset();
        alerts.Reset();
        modeDetector.Reset();
        stage = Stage.Connect;
        ui.ShowConnect();
    }

    void OnApplicationQuit() { logger.Close(); }
    void OnDestroy() { logger.Close(); DestroyPreview(); }

    // ===================== Helpers =====================

    void UpdateSensorCheck()
    {
        if (avatarAnimator == null) return;
        Transform hips = avatarAnimator.GetBoneTransform(HumanBodyBones.Hips);
        Transform head = avatarAnimator.GetBoneTransform(HumanBodyBones.Head);
        if (hips == null || head == null) return;
        // Head position relative to hips changes with any real body movement, even breathing
        Vector3 p = head.position - hips.position;
        if ((p - lastHeadOffset).sqrMagnitude > 1e-8f) lastMovementTime = Time.time;
        lastHeadOffset = p;
    }

    bool SensorsReceiving() { return UsingAltSource || Time.time - lastMovementTime < 1.5f; }

    PostureSourceHint CurrentHint()
    {
        if (stage == Stage.Calibrating)
            return calibMode == PostureMode.Sitting ? PostureSourceHint.CalibrateSitting : PostureSourceHint.CalibrateStanding;
        if (stage == Stage.Live) return PostureSourceHint.Live;
        return PostureSourceHint.Idle;
    }

    void SetHighlight(PostureProblem problem, CoachLight light)
    {
        if (skeleton == null) return;
        bool show = light == CoachLight.Yellow || light == CoachLight.Red;
        if (!show) problem = PostureProblem.None;
        if (problem == highlightedProblem && light == highlightedLight) return;
        highlightedProblem = problem;
        highlightedLight = light;

        if (problem == PostureProblem.None) { skeleton.ClearHighlight(); return; }
        Color c = light == CoachLight.Red ? PostureCoachUI.RedCol : PostureCoachUI.YellowCol;
        skeleton.SetHighlight(BonesFor(problem), c);
    }

    static readonly HumanBodyBones[] TorsoBones =
        { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head };
    static readonly HumanBodyBones[] ShoulderBones =
        { HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm };
    static readonly HumanBodyBones[] LegBones =
        { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
          HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot };
    static readonly HumanBodyBones[] HipAndLegBones =
        { HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
          HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot };

    static ICollection<HumanBodyBones> BonesFor(PostureProblem p)
    {
        switch (p)
        {
            case PostureProblem.Slouching: return TorsoBones;
            case PostureProblem.Leaning: return ShoulderBones;
            case PostureProblem.LegsCrossed: return LegBones;
            case PostureProblem.WeightShifted: return HipAndLegBones;
            default: return new HumanBodyBones[0];
        }
    }

    void Play(AudioClip clip)
    {
        if (settings.playSounds && clip != null && audioSource != null) audioSource.PlayOneShot(clip);
    }

    // Makes a short tone; several frequencies are played one after another
    static AudioClip Tone(string name, float[] freqs, float totalSeconds)
    {
        const int rate = 44100;
        int perNote = Mathf.RoundToInt(rate * totalSeconds / freqs.Length);
        float[] data = new float[perNote * freqs.Length];
        for (int n = 0; n < freqs.Length; n++)
            for (int i = 0; i < perNote; i++)
            {
                float t = (float)i / rate;
                float fade = Mathf.Min(1f, i / (rate * 0.01f)) * Mathf.Min(1f, (perNote - i) / (rate * 0.03f));
                data[n * perNote + i] = 0.3f * fade * Mathf.Sin(2f * Mathf.PI * freqs[n] * t);
            }
        AudioClip clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static string SafeName(string s)
    {
        foreach (char c in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(c, '-');
        return s.Replace(" ", "");
    }
}
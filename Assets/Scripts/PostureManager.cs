using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.IO;
using System.Text;

public class PostureManager : MonoBehaviour
{
    [Header("UI References")]
    public Image statusIndicator;
    public TMP_Text scoreLabel;
    public Button recordButton;
    public TMP_Text recordButtonLabel;
    public Button modeButton;
    public TMP_Text modeButtonLabel;

    [Header("Mocopi Source")]
    public Animator avatarAnimator;

    [Header("BVH Recording")]
    public BVHRecorder bvhRecorder;

    [Header("Thresholds - Sitting")]
    [Range(0, 100)] public float sittingBadThreshold = 40f;
    [Range(0, 100)] public float sittingGoodThreshold = 70f;
    public float sittingMaxLeanAngle = 30f;

    [Header("Thresholds - Standing")]
    [Range(0, 100)] public float standingBadThreshold = 40f;
    [Range(0, 100)] public float standingGoodThreshold = 70f;
    public float standingMaxLeanAngle = 20f;

    [Header("Colors")]
    public Color goodColor = Color.green;
    public Color okColor = Color.yellow;
    public Color badColor = Color.red;

    private float postureScore = 100f;
    private bool isRecording = false;
    private StringBuilder csvData;
    private float recordingStartTime;
    private bool isStandingMode = false;

    void Start()
    {
        if (recordButton != null)
            recordButton.onClick.AddListener(ToggleRecording);

        if (modeButton != null)
            modeButton.onClick.AddListener(ToggleMode);
    }

    void ToggleMode()
    {
        isStandingMode = !isStandingMode;

        if (modeButtonLabel != null)
            modeButtonLabel.text = isStandingMode ? "Standing" : "Sitting";
    }

    void Update()
    {
        if (avatarAnimator == null) return;

        Transform head = avatarAnimator.GetBoneTransform(HumanBodyBones.Head);
        Transform hips = avatarAnimator.GetBoneTransform(HumanBodyBones.Hips);

        if (head == null || hips == null) return;

        Vector3 spineVector = (head.position - hips.position).normalized;
        float leanAngle = Vector3.Angle(spineVector, Vector3.up);

        float badThreshold = isStandingMode ? standingBadThreshold : sittingBadThreshold;
        float goodThreshold = isStandingMode ? standingGoodThreshold : sittingGoodThreshold;
        float maxLeanAngle = isStandingMode ? standingMaxLeanAngle : sittingMaxLeanAngle;

        postureScore = Mathf.Clamp(100f - (leanAngle / maxLeanAngle) * 100f, 0f, 100f);

        UpdateIndicator(postureScore, badThreshold, goodThreshold);

        if (isRecording)
        {
            string mode = isStandingMode ? "Standing" : "Sitting";
            float elapsed = Time.time - recordingStartTime;
            csvData.AppendLine($"{elapsed:F2},{postureScore:F1},{leanAngle:F1},{mode}");
        }
    }

    void UpdateIndicator(float score, float badThreshold, float goodThreshold)
    {
        Color targetColor;

        if (score < badThreshold)
            targetColor = badColor;
        else if (score < goodThreshold)
            targetColor = okColor;
        else
            targetColor = goodColor;

        if (statusIndicator != null)
            statusIndicator.color = targetColor;

        if (scoreLabel != null)
            scoreLabel.text = Mathf.RoundToInt(score).ToString();
    }

    void ToggleRecording()
    {
        if (!isRecording)
        {
            isRecording = true;
            recordingStartTime = Time.time;
            csvData = new StringBuilder();
            csvData.AppendLine("TimeElapsed,PostureScore,LeanAngle,Mode");

            if (bvhRecorder != null)
            {
                bvhRecorder.clearCapture();
                bvhRecorder.capturing = true;
            }

            if (recordButtonLabel != null)
                recordButtonLabel.text = "Stop Recording";
        }
        else
        {
            isRecording = false;
            SaveRecording();

            if (bvhRecorder != null)
            {
                bvhRecorder.capturing = false;
                string mode = isStandingMode ? "Standing" : "Sitting";
                bvhRecorder.filename = $"PostureSession_{mode}_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.bvh";
                bvhRecorder.saveBVH();
                Debug.Log($"BVH recording saved to: {bvhRecorder.lastSavedFile}");
            }

            if (recordButtonLabel != null)
                recordButtonLabel.text = "Start Recording";
        }
    }

    void SaveRecording()
    {
        string mode = isStandingMode ? "Standing" : "Sitting";
        string fileName = $"PostureSession_{mode}_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.csv";
        string filePath = Path.Combine(Application.persistentDataPath, fileName);
        File.WriteAllText(filePath, csvData.ToString());
        Debug.Log($"CSV recording saved to: {filePath}");
    }
}
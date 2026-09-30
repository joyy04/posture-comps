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

    [Header("Mocopi Source")]
    public Animator avatarAnimator;

    [Header("BVH Recording")]
    public BVHRecorder bvhRecorder; // drag the BVHRecorder component here

    [Header("Thresholds")]
    [Range(0, 100)] public float badThreshold = 40f;
    [Range(0, 100)] public float goodThreshold = 70f;

    [Header("Lean Sensitivity")]
    public float maxLeanAngle = 30f;

    [Header("Colors")]
    public Color goodColor = Color.green;
    public Color okColor = Color.yellow;
    public Color badColor = Color.red;

    private float postureScore = 100f;
    private bool isRecording = false;
    private StringBuilder csvData;
    private float recordingStartTime;

    void Start()
    {
        if (recordButton != null)
            recordButton.onClick.AddListener(ToggleRecording);
    }

    void Update()
    {
        if (avatarAnimator == null) return;

        Transform head = avatarAnimator.GetBoneTransform(HumanBodyBones.Head);
        Transform hips = avatarAnimator.GetBoneTransform(HumanBodyBones.Hips);

        if (head == null || hips == null) return;

        Vector3 spineVector = (head.position - hips.position).normalized;
        float leanAngle = Vector3.Angle(spineVector, Vector3.up);
        postureScore = Mathf.Clamp(100f - (leanAngle / maxLeanAngle) * 100f, 0f, 100f);

        UpdateIndicator(postureScore);

        if (isRecording)
        {
            float elapsed = Time.time - recordingStartTime;
            csvData.AppendLine($"{elapsed:F2},{postureScore:F1},{leanAngle:F1}");
        }
    }

    void UpdateIndicator(float score)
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
            // Start recording
            isRecording = true;
            recordingStartTime = Time.time;
            csvData = new StringBuilder();
            csvData.AppendLine("TimeElapsed,PostureScore,LeanAngle");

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
            // Stop recording and save
            isRecording = false;
            SaveRecording();

            if (bvhRecorder != null)
            {
                bvhRecorder.capturing = false;
                bvhRecorder.filename = $"PostureSession_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.bvh";
                bvhRecorder.saveBVH();
                Debug.Log($"BVH recording saved to: {bvhRecorder.lastSavedFile}");
            }

            if (recordButtonLabel != null)
                recordButtonLabel.text = "Start Recording";
        }
    }

    void SaveRecording()
    {
        string fileName = $"PostureSession_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.csv";
        string filePath = Path.Combine(Application.persistentDataPath, fileName);
        File.WriteAllText(filePath, csvData.ToString());
        Debug.Log($"CSV recording saved to: {filePath}");
    }
}
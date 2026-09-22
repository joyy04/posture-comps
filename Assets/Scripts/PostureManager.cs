using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PostureManager : MonoBehaviour
{
    [Header("UI References")]
    public Image statusIndicator;
    public TMP_Text scoreLabel;

    [Header("Mocopi Source")]
    public Animator avatarAnimator;

    [Header("Thresholds")]
    [Range(0, 100)] public float badThreshold = 40f;
    [Range(0, 100)] public float goodThreshold = 70f;

    [Header("Lean Sensitivity")]
    [Tooltip("Degrees of forward lean that counts as fully bad posture (score 0)")]
    public float maxLeanAngle = 30f;

    [Header("Colors")]
    public Color goodColor = Color.green;
    public Color okColor = Color.yellow;
    public Color badColor = Color.red;

    private float postureScore = 100f;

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
}
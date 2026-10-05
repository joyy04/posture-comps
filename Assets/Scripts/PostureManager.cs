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
    public TMP_InputField participantIdField;
    public TMP_Dropdown conditionDropdown;

    [Header("Mocopi Source")]
    public Animator avatarAnimator;

    [Header("BVH Recording")]
    public BVHRecorder bvhRecorder;

    [Header("Recording Settings")]
    public float recordingDuration = 15f;

    [Header("Thresholds (for live color/score display only)")]
    [Range(0, 100)] public float badThreshold = 40f;
    [Range(0, 100)] public float goodThreshold = 70f;
    public float maxLeanAngle = 30f;

    [Header("Colors")]
    public Color goodColor = Color.green;
    public Color okColor = Color.yellow;
    public Color badColor = Color.red;

    [Header("Participant View")]
    public GameObject[] hideForParticipants;
    public KeyCode toggleViewKey = KeyCode.H;

    private float postureScore = 100f;
    private bool isRecording = false;
    private StringBuilder csvData;
    private float recordingStartTime;
    private bool isStandingMode = false;
    private bool participantViewActive = false;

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

        if (head != null && hips != null)
        {
            Vector3 spineVector = (head.position - hips.position).normalized;
            float leanAngle = Vector3.Angle(spineVector, Vector3.up);
            postureScore = Mathf.Clamp(100f - (leanAngle / maxLeanAngle) * 100f, 0f, 100f);
            UpdateIndicator(postureScore);
        }

        if (isRecording)
        {
            LogFrame();

            float elapsed = Time.time - recordingStartTime;

            if (elapsed >= recordingDuration)
            {
                StopRecording();
            }
        }

        if (Input.GetKeyDown(toggleViewKey))
        {
            participantViewActive = !participantViewActive;
            foreach (GameObject obj in hideForParticipants)
            {
                if (obj != null)
                    obj.SetActive(!participantViewActive);
            }
        }
    }

    void UpdateIndicator(float score)
    {
        Color targetColor;
        if (score < badThreshold) targetColor = badColor;
        else if (score < goodThreshold) targetColor = okColor;
        else targetColor = goodColor;

        if (statusIndicator != null)
            statusIndicator.color = targetColor;

        if (scoreLabel != null)
            scoreLabel.text = Mathf.RoundToInt(score).ToString();
    }

    // ---------- Basic measurement helpers ----------

    float AngleFromVertical(Transform a, Transform b)
    {
        if (a == null || b == null) return -1f;
        Vector3 v = (a.position - b.position).normalized;
        return Vector3.Angle(v, Vector3.up);
    }

    float HeightDifference(Transform a, Transform b)
    {
        if (a == null || b == null) return -1f;
        return Mathf.Abs(a.position.y - b.position.y);
    }

    float HorizontalDistance(Vector3 a, Vector3 b)
    {
        Vector3 aFlat = new Vector3(a.x, 0, a.z);
        Vector3 bFlat = new Vector3(b.x, 0, b.z);
        return Vector3.Distance(aFlat, bFlat);
    }

    // ---------- Body-relative (signed) measurement helpers ----------

    // Builds the participant's own left/right and forward directions from the pelvis.
    // "Right" points from the left hip joint to the right hip joint, flattened to horizontal,
    // so results don't depend on which way the participant is facing in the room.
    bool GetBodyFrame(Transform leftHip, Transform rightHip, out Vector3 bodyRight, out Vector3 bodyForward)
    {
        bodyRight = Vector3.right;
        bodyForward = Vector3.forward;
        if (leftHip == null || rightHip == null) return false;

        Vector3 r = rightHip.position - leftHip.position;
        r.y = 0f;
        if (r.sqrMagnitude < 1e-6f) return false;

        bodyRight = r.normalized;
        bodyForward = Vector3.Cross(bodyRight, Vector3.up).normalized;
        return true;
    }

    // Signed angle (degrees) of the vector from 'bottom' to 'top' away from vertical,
    // measured along 'axis'. Positive = tipped toward 'axis'.
    float SignedTiltAlong(Vector3 bottom, Vector3 top, Vector3 axis)
    {
        Vector3 v = top - bottom;
        float vertical = Vector3.Dot(v, Vector3.up);
        float along = Vector3.Dot(v, axis);
        return Mathf.Atan2(along, vertical) * Mathf.Rad2Deg;
    }

    string Fmt(float value, string format)
    {
        return float.IsNaN(value) ? "NaN" : value.ToString(format);
    }

    void LogFrame()
    {
        float elapsed = Time.time - recordingStartTime;
        string participantId = participantIdField != null ? participantIdField.text : "";
        string condition = conditionDropdown != null ? conditionDropdown.options[conditionDropdown.value].text : "";
        string mode = isStandingMode ? "Standing" : "Sitting";

        Transform head = avatarAnimator.GetBoneTransform(HumanBodyBones.Head);
        Transform hips = avatarAnimator.GetBoneTransform(HumanBodyBones.Hips);
        Transform spine = avatarAnimator.GetBoneTransform(HumanBodyBones.Spine);
        Transform leftUpperArm = avatarAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        Transform rightUpperArm = avatarAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        Transform leftFoot = avatarAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
        Transform rightFoot = avatarAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
        Transform leftUpperLeg = avatarAnimator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        Transform rightUpperLeg = avatarAnimator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        Transform leftLowerLeg = avatarAnimator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        Transform rightLowerLeg = avatarAnimator.GetBoneTransform(HumanBodyBones.RightLowerLeg);

        // ----- Original measurements -----
        float headHipAngle = AngleFromVertical(head, hips);
        float shoulderSymmetry = HeightDifference(leftUpperArm, rightUpperArm);

        // ----- New signed, body-relative measurements (both modes) -----
        float forwardLean = float.NaN;     // + = trunk leaning forward, - = leaning back (deg)
        float sideLean = float.NaN;        // + = trunk leaning to participant's right, - = left (deg)
        float pelvicTilt = float.NaN;      // + = top of pelvis tipped forward (anterior), - = tipped back (posterior, typical of slouching) (deg)
        float pelvicObliquity = float.NaN; // + = right hip joint higher than left, - = left higher (deg)
        float hipSideOffset = float.NaN;   // Standing only: + = hips right of the feet's midpoint, - = left (m)

        // ----- Size-independent versions of the distance measurements -----
        float shoulderTilt = float.NaN;        // + = right shoulder higher, - = left higher (deg)
        float bodySway = float.NaN;            // Standing only: angle of hips over the feet, + = toward participant's right (deg)
        float ankleProximityRatio = float.NaN; // Sitting only: AnkleProximity / average thigh length (unitless)

        if (leftUpperArm != null && rightUpperArm != null)
        {
            Vector3 s = rightUpperArm.position - leftUpperArm.position;
            float shoulderWidth = new Vector3(s.x, 0f, s.z).magnitude;
            shoulderTilt = Mathf.Atan2(s.y, shoulderWidth) * Mathf.Rad2Deg;
        }

        bool hasFrame = GetBodyFrame(leftUpperLeg, rightUpperLeg, out Vector3 bodyRight, out Vector3 bodyForward);

        if (hasFrame)
        {
            if (head != null && hips != null)
            {
                forwardLean = SignedTiltAlong(hips.position, head.position, bodyForward);
                sideLean = SignedTiltAlong(hips.position, head.position, bodyRight);
            }

            // The Spine bone is a child of Hips, so the Hips->Spine direction follows the
            // hip sensor's rotation exactly. It has a fixed rig-dependent offset, so compare
            // values against each participant's own "Straight" trial rather than to 0.
            if (hips != null && spine != null)
                pelvicTilt = SignedTiltAlong(hips.position, spine.position, bodyForward);

            Vector3 hipToHip = rightUpperLeg.position - leftUpperLeg.position;
            float hipWidth = new Vector3(hipToHip.x, 0f, hipToHip.z).magnitude;
            pelvicObliquity = Mathf.Atan2(hipToHip.y, hipWidth) * Mathf.Rad2Deg;

            if (isStandingMode && hips != null && leftFoot != null && rightFoot != null)
            {
                Vector3 feetMid = (leftFoot.position + rightFoot.position) / 2f;
                hipSideOffset = Vector3.Dot(hips.position - feetMid, bodyRight);

                float hipHeightAboveFeet = hips.position.y - feetMid.y;
                bodySway = Mathf.Atan2(hipSideOffset, hipHeightAboveFeet) * Mathf.Rad2Deg;
            }
        }

        string newCols = $"{Fmt(forwardLean, "F1")},{Fmt(sideLean, "F1")},{Fmt(pelvicTilt, "F1")},{Fmt(pelvicObliquity, "F1")}";

        string row;

        if (isStandingMode)
        {
            float ankleSymmetry = HeightDifference(leftFoot, rightFoot);
            Vector3 ankleMidpoint = (leftFoot.position + rightFoot.position) / 2f;
            float hipAnkleAlignment = HorizontalDistance(hips.position, ankleMidpoint);

            row = $"{elapsed:F2},{participantId},{mode},{condition},{headHipAngle:F1},{shoulderSymmetry:F3},{ankleSymmetry:F3},{hipAnkleAlignment:F3},,,,{newCols},{Fmt(hipSideOffset, "F3")},{Fmt(shoulderTilt, "F1")},{Fmt(bodySway, "F1")},";
        }
        else
        {
            // Thigh direction = knee -> hip joint. 0° = thigh vertical (standing), ~90° = thigh horizontal (sitting)
            float hipThighAngleL = AngleFromVertical(leftUpperLeg, leftLowerLeg);
            float hipThighAngleR = AngleFromVertical(rightUpperLeg, rightLowerLeg);
            float hipThighAngle = (hipThighAngleL + hipThighAngleR) / 2f;
            float thighSymmetry = Mathf.Abs(hipThighAngleL - hipThighAngleR);

            // Distance from each ankle to the opposite knee (small when legs are crossed)
            float ankleToOppositeThighL = Vector3.Distance(leftFoot.position, rightLowerLeg.position);
            float ankleToOppositeThighR = Vector3.Distance(rightFoot.position, leftLowerLeg.position);
            float ankleProximity = Mathf.Min(ankleToOppositeThighL, ankleToOppositeThighR);

            // Divide by average thigh length (hip joint -> knee) so the value doesn't depend on body size
            if (leftUpperLeg != null && rightUpperLeg != null && leftLowerLeg != null && rightLowerLeg != null)
            {
                float thighLength = (Vector3.Distance(leftUpperLeg.position, leftLowerLeg.position) +
                                     Vector3.Distance(rightUpperLeg.position, rightLowerLeg.position)) / 2f;
                if (thighLength > 1e-4f)
                    ankleProximityRatio = ankleProximity / thighLength;
            }

            row = $"{elapsed:F2},{participantId},{mode},{condition},{headHipAngle:F1},{shoulderSymmetry:F3},,,{hipThighAngle:F1},{thighSymmetry:F1},{ankleProximity:F3},{newCols},,{Fmt(shoulderTilt, "F1")},,{Fmt(ankleProximityRatio, "F3")}";
        }

        csvData.AppendLine(row);
    }

    void ToggleRecording()
    {
        if (!isRecording)
        {
            // Block recording while the "Condition" placeholder (first option) is selected
            if (conditionDropdown != null && conditionDropdown.value == 0)
            {
                ShowRecordWarning("Pick a condition first");
                return;
            }

            // Block recording without a participant ID (would otherwise save as P00)
            if (participantIdField != null && string.IsNullOrWhiteSpace(participantIdField.text))
            {
                ShowRecordWarning("Enter participant ID");
                return;
            }

            StartRecording();
        }
        else
        {
            StopRecording();
        }
    }

    void ShowRecordWarning(string message)
    {
        Debug.LogWarning($"Recording not started: {message}");
        if (recordButtonLabel != null)
        {
            recordButtonLabel.text = message;
            CancelInvoke(nameof(ResetRecordLabel));
            Invoke(nameof(ResetRecordLabel), 2f);
        }
    }

    void ResetRecordLabel()
    {
        if (!isRecording && recordButtonLabel != null)
            recordButtonLabel.text = "Start Recording";
    }

    void StartRecording()
    {
        CancelInvoke(nameof(ResetRecordLabel));
        isRecording = true;
        recordingStartTime = Time.time;
        csvData = new StringBuilder();
        csvData.AppendLine("TimeElapsed,ParticipantID,Mode,Condition,HeadHipAngle,ShoulderSymmetry,AnkleSymmetry,HipAnkleAlignment,HipThighAngle,ThighSymmetry,AnkleProximity,ForwardLean,SideLean,PelvicTilt,PelvicObliquity,HipSideOffset,ShoulderTilt,BodySway,AnkleProximityRatio");

        if (bvhRecorder != null)
        {
            bvhRecorder.clearCapture();
            bvhRecorder.capturing = true;
        }

        if (recordButtonLabel != null)
            recordButtonLabel.text = "Stop Recording";
    }

    void StopRecording()
    {
        isRecording = false;

        // Build one timestamp so the CSV and BVH files share the same name
        string baseName = BuildBaseFileName();
        SaveRecording(baseName + ".csv");

        if (bvhRecorder != null)
        {
            bvhRecorder.capturing = false;
            bvhRecorder.filename = baseName + ".bvh";
            bvhRecorder.saveBVH();
            Debug.Log($"BVH recording saved to: {bvhRecorder.lastSavedFile}");
        }

        if (recordButtonLabel != null)
            recordButtonLabel.text = "Start Recording";
    }

    // Makes text safe for use in a filename:
    // "Comfortable/Normal" -> "Comfortable-Normal", "Straight (Extreme)" -> "StraightExtreme"
    string SafeName(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            s = s.Replace(c, '-');
        return s.Replace("/", "-").Replace("\\", "-").Replace(" ", "").Replace("(", "").Replace(")", "");
    }

    string BuildBaseFileName()
    {
        string participantId = participantIdField != null && participantIdField.text != "" ? participantIdField.text : "P00";
        string mode = isStandingMode ? "Standing" : "Sitting";
        string condition = conditionDropdown != null ? conditionDropdown.options[conditionDropdown.value].text : "Condition";
        string timestamp = System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");

        return $"{SafeName(participantId)}_{mode}_{SafeName(condition)}_{timestamp}";
    }

    void SaveRecording(string fileName)
    {
        string filePath = Path.Combine(Application.persistentDataPath, fileName);
        File.WriteAllText(filePath, csvData.ToString());
        Debug.Log($"CSV recording saved to: {filePath}");

        LogSession(fileName);
    }

    void LogSession(string savedFileName)
    {
        string logPath = Path.Combine(Application.persistentDataPath, "SessionLog.csv");
        string participantId = participantIdField != null ? participantIdField.text : "";
        string mode = isStandingMode ? "Standing" : "Sitting";
        string condition = conditionDropdown != null ? conditionDropdown.options[conditionDropdown.value].text : "";
        float duration = Time.time - recordingStartTime;

        if (!File.Exists(logPath))
        {
            File.WriteAllText(logPath, "Timestamp,ParticipantID,Mode,Condition,Duration,FileName\n");
        }

        string row = $"{System.DateTime.Now:yyyy-MM-dd HH:mm:ss},{participantId},{mode},{condition},{duration:F1},{savedFileName}\n";
        File.AppendAllText(logPath, row);
    }
}
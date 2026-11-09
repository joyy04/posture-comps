using UnityEngine;

/// <summary>
/// One frame of posture measurements taken from the Mocopi avatar.
///
/// IMPORTANT: every formula here is copied from PostureManager.LogFrame(), because the
/// posture cutoffs were set from data recorded by that script. If you ever change a
/// formula in one place, change it in the other too.
/// </summary>
public struct PostureMetrics
{
    public bool valid;              // false if a needed bone was missing this frame

    public float headHipAngle;      // trunk angle from vertical, any direction (deg)
    public float forwardLean;       // + = trunk leaning forward, - = leaning back (deg)
    public float sideLean;          // + = trunk leaning to participant's right, - = left (deg)
    public float pelvicTilt;        // + = pelvis tipped forward, - = tipped back (slouch) (deg)
    public float pelvicObliquity;   // + = right hip joint higher than left (deg)
    public float shoulderTilt;      // + = right shoulder higher than left (deg)
    public float hipThighAngle;     // average thigh angle from vertical: ~0 standing, ~70 sitting (deg)
    public float thighSymmetry;     // difference between left and right thigh angles (deg)
    public float hipSideOffset;     // hips relative to the feet's midpoint, + = right (m)
    public float bodySway;          // angle of hips over the feet, + = toward participant's right (deg)

    public static PostureMetrics Compute(Animator animator)
    {
        PostureMetrics m = Invalid();
        if (animator == null) return m;

        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        Transform leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        Transform rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        Transform leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        Transform rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        Transform leftUpperLeg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        Transform rightUpperLeg = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        Transform leftLowerLeg = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        Transform rightLowerLeg = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);

        if (head == null || hips == null || spine == null || leftUpperArm == null || rightUpperArm == null ||
            leftFoot == null || rightFoot == null || leftUpperLeg == null || rightUpperLeg == null ||
            leftLowerLeg == null || rightLowerLeg == null)
            return m;

        // Participant's own left/right and forward directions, built from the hip joints
        Vector3 r = rightUpperLeg.position - leftUpperLeg.position;
        r.y = 0f;
        if (r.sqrMagnitude < 1e-6f) return m;
        Vector3 bodyRight = r.normalized;
        Vector3 bodyForward = Vector3.Cross(bodyRight, Vector3.up).normalized;

        m.headHipAngle = Vector3.Angle((head.position - hips.position).normalized, Vector3.up);
        m.forwardLean = SignedTiltAlong(hips.position, head.position, bodyForward);
        m.sideLean = SignedTiltAlong(hips.position, head.position, bodyRight);
        m.pelvicTilt = SignedTiltAlong(hips.position, spine.position, bodyForward);

        Vector3 hipToHip = rightUpperLeg.position - leftUpperLeg.position;
        float hipWidth = new Vector3(hipToHip.x, 0f, hipToHip.z).magnitude;
        m.pelvicObliquity = Mathf.Atan2(hipToHip.y, hipWidth) * Mathf.Rad2Deg;

        Vector3 s = rightUpperArm.position - leftUpperArm.position;
        float shoulderWidth = new Vector3(s.x, 0f, s.z).magnitude;
        m.shoulderTilt = Mathf.Atan2(s.y, shoulderWidth) * Mathf.Rad2Deg;

        // Thigh direction = knee -> hip joint. 0 = vertical (standing), ~90 = horizontal (sitting)
        float thighL = AngleFromVertical(leftUpperLeg, leftLowerLeg);
        float thighR = AngleFromVertical(rightUpperLeg, rightLowerLeg);
        m.hipThighAngle = (thighL + thighR) / 2f;
        m.thighSymmetry = Mathf.Abs(thighL - thighR);

        Vector3 feetMid = (leftFoot.position + rightFoot.position) / 2f;
        m.hipSideOffset = Vector3.Dot(hips.position - feetMid, bodyRight);
        float hipHeightAboveFeet = hips.position.y - feetMid.y;
        m.bodySway = Mathf.Atan2(m.hipSideOffset, hipHeightAboveFeet) * Mathf.Rad2Deg;

        m.valid = true;
        return m;
    }

    /// <summary>This frame minus a calibrated neutral = "how far you've moved from your neutral".</summary>
    public PostureMetrics Minus(PostureMetrics neutral)
    {
        PostureMetrics d = this;
        d.headHipAngle -= neutral.headHipAngle;
        d.forwardLean -= neutral.forwardLean;
        d.sideLean -= neutral.sideLean;
        d.pelvicTilt -= neutral.pelvicTilt;
        d.pelvicObliquity -= neutral.pelvicObliquity;
        d.shoulderTilt -= neutral.shoulderTilt;
        d.hipThighAngle -= neutral.hipThighAngle;
        d.thighSymmetry -= neutral.thighSymmetry;
        d.hipSideOffset -= neutral.hipSideOffset;
        d.bodySway -= neutral.bodySway;
        return d;
    }

    // ----- Helpers used by calibration and logging -----

    public static readonly string[] Names =
    {
        "HeadHipAngle", "ForwardLean", "SideLean", "PelvicTilt", "PelvicObliquity",
        "ShoulderTilt", "HipThighAngle", "ThighSymmetry", "HipSideOffset", "BodySway"
    };

    public float[] ToArray()
    {
        return new[] { headHipAngle, forwardLean, sideLean, pelvicTilt, pelvicObliquity,
                       shoulderTilt, hipThighAngle, thighSymmetry, hipSideOffset, bodySway };
    }

    public static PostureMetrics FromArray(float[] v)
    {
        return new PostureMetrics
        {
            valid = true,
            headHipAngle = v[0], forwardLean = v[1], sideLean = v[2], pelvicTilt = v[3], pelvicObliquity = v[4],
            shoulderTilt = v[5], hipThighAngle = v[6], thighSymmetry = v[7], hipSideOffset = v[8], bodySway = v[9]
        };
    }

    public static PostureMetrics Invalid()
    {
        float n = float.NaN;
        return new PostureMetrics
        {
            valid = false,
            headHipAngle = n, forwardLean = n, sideLean = n, pelvicTilt = n, pelvicObliquity = n,
            shoulderTilt = n, hipThighAngle = n, thighSymmetry = n, hipSideOffset = n, bodySway = n
        };
    }

    static float AngleFromVertical(Transform a, Transform b)
    {
        Vector3 v = (a.position - b.position).normalized;
        return Vector3.Angle(v, Vector3.up);
    }

    // Signed angle (deg) of the vector bottom->top away from vertical, measured along 'axis'.
    static float SignedTiltAlong(Vector3 bottom, Vector3 top, Vector3 axis)
    {
        Vector3 v = top - bottom;
        float vertical = Vector3.Dot(v, Vector3.up);
        float along = Vector3.Dot(v, axis);
        return Mathf.Atan2(along, vertical) * Mathf.Rad2Deg;
    }
}

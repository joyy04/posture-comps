using UnityEngine;
using System.Collections.Generic;

public class SkeletonVisualizer : MonoBehaviour
{
    [Header("Source")]
    public Animator avatarAnimator; // drag MocopiAvatar here

    [Header("Joint Appearance")]
    public float jointSize = 0.05f;
    public Color jointColor = Color.cyan;
    public Color lineColor = Color.white;
    public float lineWidth = 0.02f;

    // The bones we want to visualize, and how they connect to their "parent" bone for line drawing
    private readonly (HumanBodyBones bone, HumanBodyBones parent)[] boneMap = new (HumanBodyBones, HumanBodyBones)[]
    {
        (HumanBodyBones.Head, HumanBodyBones.Neck),
        (HumanBodyBones.Neck, HumanBodyBones.Chest),
        (HumanBodyBones.Chest, HumanBodyBones.Spine),
        (HumanBodyBones.Spine, HumanBodyBones.Hips),
        (HumanBodyBones.LeftUpperArm, HumanBodyBones.Chest),
        (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftUpperArm),
        (HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm),
        (HumanBodyBones.RightUpperArm, HumanBodyBones.Chest),
        (HumanBodyBones.RightLowerArm, HumanBodyBones.RightUpperArm),
        (HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm),
        (HumanBodyBones.LeftUpperLeg, HumanBodyBones.Hips),
        (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftUpperLeg),
        (HumanBodyBones.LeftFoot, HumanBodyBones.LeftLowerLeg),
        (HumanBodyBones.RightUpperLeg, HumanBodyBones.Hips),
        (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightUpperLeg),
        (HumanBodyBones.RightFoot, HumanBodyBones.RightLowerLeg),
    };

    private Dictionary<HumanBodyBones, GameObject> jointSpheres = new Dictionary<HumanBodyBones, GameObject>();
    private Dictionary<HumanBodyBones, LineRenderer> boneLines = new Dictionary<HumanBodyBones, LineRenderer>();

    void Start()
    {
        if (avatarAnimator == null) return;

        foreach (var pair in boneMap)
        {
            // Create joint sphere for the bone if it doesn't exist yet
            if (!jointSpheres.ContainsKey(pair.bone))
            {
                GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = "Joint_" + pair.bone;
                sphere.transform.localScale = Vector3.one * jointSize;
                sphere.GetComponent<Renderer>().material.color = jointColor;
                Destroy(sphere.GetComponent<Collider>()); // don't need physics
                jointSpheres[pair.bone] = sphere;
            }

            // Also make sure the parent bone has a sphere
            if (!jointSpheres.ContainsKey(pair.parent))
            {
                GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = "Joint_" + pair.parent;
                sphere.transform.localScale = Vector3.one * jointSize;
                sphere.GetComponent<Renderer>().material.color = jointColor;
                Destroy(sphere.GetComponent<Collider>());
                jointSpheres[pair.parent] = sphere;
            }

            // Create a line renderer connecting bone -> parent
            GameObject lineObj = new GameObject("Line_" + pair.bone + "_to_" + pair.parent);
            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = lineWidth;
            lr.endWidth = lineWidth;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = lineColor;
            lr.endColor = lineColor;
            boneLines[pair.bone] = lr;
        }
    }

    void Update()
    {
        if (avatarAnimator == null) return;

        // Update sphere positions
        foreach (var kvp in jointSpheres)
        {
            Transform boneTransform = avatarAnimator.GetBoneTransform(kvp.Key);
            if (boneTransform != null)
            {
                kvp.Value.transform.position = boneTransform.position;
            }
        }

        // Update line positions
        foreach (var pair in boneMap)
        {
            Transform boneTransform = avatarAnimator.GetBoneTransform(pair.bone);
            Transform parentTransform = avatarAnimator.GetBoneTransform(pair.parent);

            if (boneTransform != null && parentTransform != null && boneLines.ContainsKey(pair.bone))
            {
                boneLines[pair.bone].SetPosition(0, boneTransform.position);
                boneLines[pair.bone].SetPosition(1, parentTransform.position);
            }
        }
    }
}
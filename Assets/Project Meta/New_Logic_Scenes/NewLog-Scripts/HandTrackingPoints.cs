using UnityEngine;

public class HandTrackingPoints : MonoBehaviour
{
    [Header("Hand References")]
    public OVRHand targetHand;
    public OVRSkeleton handSkeleton;

    [Header("Red Dot Prefab")]
    public GameObject redDotPrefab;

    private Transform wristDot;
    private Transform palmDot;
    private Transform middleTipDot;

    // Public vectors
    [HideInInspector] public Vector3 wristPos;
    [HideInInspector] public Vector3 palmPos;
    [HideInInspector] public Vector3 tipPos;

    void Start()
    {
        // Instantiate dots once
        wristDot = Instantiate(redDotPrefab).transform;
        palmDot = Instantiate(redDotPrefab).transform;
        middleTipDot = Instantiate(redDotPrefab).transform;

        wristDot.name = "WristDot";
        palmDot.name = "PalmDot";
        middleTipDot.name = "MiddleTipDot";
    }

    void Update()
    {
        if (!targetHand || !handSkeleton || !targetHand.IsTracked)
            return;

        if (handSkeleton.GetSkeletonType() != OVRSkeleton.SkeletonType.HandRight)
            return;

        Vector3 indexBase = Vector3.zero;
        Vector3 pinkyBase = Vector3.zero;
        bool indexFound = false;
        bool pinkyFound = false;

        foreach (var bone in handSkeleton.Bones)
        {
            switch (bone.Id)
            {
                case OVRSkeleton.BoneId.Hand_WristRoot:
                    wristPos = bone.Transform.position;
                    wristDot.position = wristPos;
                    break;

                case OVRSkeleton.BoneId.Hand_MiddleTip:
                    tipPos = bone.Transform.position;
                    middleTipDot.position = tipPos;
                    break;

                case OVRSkeleton.BoneId.Hand_Index1:
                    indexBase = bone.Transform.position;
                    indexFound = true;
                    break;

                case OVRSkeleton.BoneId.Hand_Pinky1:
                    pinkyBase = bone.Transform.position;
                    pinkyFound = true;
                    break;
            }
        }

        // Palm center (calculated)
        if (indexFound && pinkyFound)
        {
            palmPos = (indexBase + pinkyBase) * 0.5f;
            palmDot.position = palmPos;
        }
    }
}

using TMPro;
using UnityEngine;

public class HandLineVisualizer : MonoBehaviour
{
    [Header("Hand Tracking")]
    public OVRHand targetHand;
    public OVRSkeleton handSkeleton;

    [Header("Line Settings")]
    public Material lineMaterial;
    public float lineWidth = 0.005f;

    [Header("UI TextMesh Pro (Canvas)")]
    public TMP_Text stageText;
    public TMP_Text distanceText;
    public TMP_Text thresholdText;
    public TMP_Text countText;

    private LineRenderer lineRenderer;

    // -------- STAGE SYSTEM --------
    private int currentStage = 1;
    private int stageCount = 0;
    private bool canCount = true;

    // Thresholds (meters)
    private const float STAGE1_THRESHOLD = 0.085f;
    private const float STAGE2_THRESHOLD = 0.075f;
    private const float STAGE3_THRESHOLD = 0.055f;

    private float currentThreshold;

    void Start()
    {
        // Create line
        GameObject lineObj = new GameObject("HandLine");
        lineRenderer = lineObj.AddComponent<LineRenderer>();
        lineRenderer.material = lineMaterial;
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;

        SetStageThreshold();
        UpdateAllTexts(0f);
    }

    void Update()
    {
        if (targetHand == null || !targetHand.IsTracked)
            return;

        if (handSkeleton == null || !handSkeleton.IsInitialized)
            return;

        if (handSkeleton.Bones.Count <= 15)
            return;

        Vector3 pointA = handSkeleton.Bones[0].Transform.position;
        Vector3 pointB = handSkeleton.Bones[15].Transform.position;

        // Draw line
        lineRenderer.SetPosition(0, pointA);
        lineRenderer.SetPosition(1, pointB);

        float distance = Vector3.Distance(pointA, pointB);

        HandleCounting(distance);
        UpdateAllTexts(distance);
    }

    // ---------------- COUNT LOGIC (UNCHANGED) ----------------
    void HandleCounting(float distance)
    {
        if (distance > currentThreshold)
            canCount = true;

        if (canCount && distance <= currentThreshold)
        {
            stageCount++;
            canCount = false;

            if (stageCount >= 10)
            {
                currentStage++;
                stageCount = 0;

                if (currentStage > 3)
                    currentStage = 3;

                SetStageThreshold();
            }
        }
    }

    void SetStageThreshold()
    {
        switch (currentStage)
        {
            case 1:
                currentThreshold = STAGE1_THRESHOLD;
                break;
            case 2:
                currentThreshold = STAGE2_THRESHOLD;
                break;
            case 3:
                currentThreshold = STAGE3_THRESHOLD;
                break;
        }
    }

    // ---------------- UI TEXT UPDATE ONLY ----------------
    void UpdateAllTexts(float distance)
    {
        string stageLabel = currentStage switch
        {
            1 => "Stage 1 (1 cm)",
            2 => "Stage 2 (2 cm)",
            3 => "Stage 3 (4 cm)",
            _ => "Completed"
        };

        if (stageText != null)
            stageText.text = $"Stage : {stageLabel}";

        if (distanceText != null)
            distanceText.text = $"Distance : {distance:F3} m";

        if (thresholdText != null)
            thresholdText.text = $"Threshold : {currentThreshold:F3} m";

        if (countText != null)
            countText.text = $"Count : {stageCount} / 10";
    }
}
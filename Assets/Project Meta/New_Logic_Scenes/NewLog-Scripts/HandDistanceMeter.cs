using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.IO; // For file I/O
using System;    // For DateTime

// Data structure for a single press
[System.Serializable]
public class PressData
{
    public int pressNumber;
    public float strokeCm;
    public float forceKgf;

    public PressData(int number, float stroke, float force)
    {
        pressNumber = number;
        strokeCm = stroke;
        forceKgf = force;
    }
}

// Data structure for one exercise session
[System.Serializable]
public class ExerciseSession
{
    public string date;
    public string time;
    public string mode; // e.g., "5kgf"
    public string userName; // NEW: name of the logged-in user
    public List<PressData> presses;

    public ExerciseSession(string mode, string userName)
    {
        date = DateTime.Now.ToString("yyyy-MM-dd");
        time = DateTime.Now.ToString("HH:mm:ss");
        this.mode = mode;
        this.userName = userName;
        presses = new List<PressData>();
    }
}

public class HandDistanceMeter : MonoBehaviour
{
    [Header("Hand Tracking")]
    public OVRHand targetHand;
    public OVRSkeleton handSkeleton;

    [Header("UI Text References")]
    public TMP_Text stageDisplayText;
    public TMP_Text strokeLengthDisplayText;
    public TMP_Text forceValueDisplayText;
    public TMP_Text countDisplayText;
    public TMP_Text statusDisplayText;

    [Header("Controls-Value Setup Panel")]
    public GameObject controlsValueSetupPanel; // Stage selection panel

    [Header("Line Settings")]
    public Material lineMaterial;
    public float lineWidth = 0.005f;

    [Header("Toggle Buttons")]
    public Toggle toggle5kgf;
    public Toggle toggle10kgf;
    public Toggle toggle20kgf;

    [Header("Animation Settings")]
    public Animator handAnimator;
    public string idleTrigger = "Idle Trigger";
    public string releaseTrigger = "Release Trigger";
    public string stage1Trigger = "0.5 Trigger";      // For Stage 1 (0cm to 1cm)
    public string stage2Trigger = "1.0 Trigger";     // For Stage 2 (1.1cm to 2cm)
    public string stage3Trigger = "1.5 Trigger";     // For Stage 3 (2.1cm to 4cm)

    [Header("Animation Speed Settings")]
    public float normalAnimationSpeed = 1.0f;   // Speed for 5kgf
    public float fastAnimationSpeed = 0.5f;     // Speed for 10kgf
    public float fastestAnimationSpeed = 0.2f;  // Speed for 20kgf

    // Separate start panels for each force (with continue button)
    [Header("Start Panels")]
    public GameObject start5kgfPanel;   // shown when 5kgf toggle is clicked
    public GameObject start10kgfPanel;  // shown when 10kgf toggle is clicked
    public GameObject start20kgfPanel;  // shown when 20kgf toggle is clicked

    // ===== Start panel instruction hand =====
    public GameObject startPanelInstructionHand;  // The hand model to show on start panels
    public Animator startPanelAnimator;           // Its animator
    public string startPanelAnimState = "InstructionLoop"; // Animation state name
    public AudioSource startPanelAudioSource;     // Audio source for looping instruction
    public AudioClip startPanelAudioClip;         // Audio clip to loop

    // Separate completion panels for each force
    [Header("Completion Panels")]
    public GameObject stage5CompletedPanel;   // for 5kgf
    public GameObject stage10CompletedPanel;  // for 10kgf
    public GameObject stage20CompletedPanel;  // for 20kgf

    // ===== Reference to UI Flow Controller =====
    [Header("UI Flow Controller")]
    public UIFlowController1 uiFlowController;

    // Private variables
    private int currentStage = 0; // 0: None selected, 1:5kgf, 2:10kgf, 3:20kgf
    private float[] stageForces = { 0f, 5f, 10f, 20f };
    private float maxOpenDistance = 0.085f;
    private float minClosedDistance = 0.055f;

    [Header("Counting Settings")]
    private int pressCount = 0;
    private const int MAX_PRESS_COUNT = 10;
    private float pressStartThreshold = 0.5f;
    private bool isPressing = false;
    private bool hasCountedForCurrentPress = false; // Track if we've counted for current press
    private bool exerciseStarted = false;
    private bool countCompleted = false; // Track if we've reached 10 presses

    // Animation tracking
    private enum HandState { Open, Closed }
    private HandState detectedState = HandState.Open;
    private HandState prevState = HandState.Open;
    private bool isInIdleState = true;
    private string currentPressTrigger = "";

    // Stroke thresholds for animation (in cm, converted to meters for comparison)
    private const float STAGE1_MAX_CM = 1.0f;    // 0-1cm for Stage 1 (5kgf)
    private const float STAGE2_MIN_CM = 1.1f;    // 1.1cm for Stage 2 (10kgf)
    private const float STAGE2_MAX_CM = 2.0f;    // up to 2cm
    private const float STAGE3_MIN_CM = 2.1f;    // 2.1cm for Stage 3 (20kgf)
    private const float STAGE3_MAX_CM = 4.0f;    // up to 4cm

    private float currentStrokeCm = 0f;
    private float currentForceKgf = 0f;
    private LineRenderer lineRenderer;

    // Variables to track if animation was triggered
    private bool wasPressAnimationTriggered = false;
    private bool wasReleaseAnimationTriggered = false;

    // Pause flag to stop updates when any panel (start or completion) is shown
    private bool isPausedForContinue = false;

    // Flags for start panel waiting
    private bool waitingForStartContinue = false;
    private int pendingStage = 0; // stage that will start after continue

    // Track which stage was selected (for completion panel logic)
    private int selectedStageFromToggle = 0;

    // Flag to prevent multiple completion panel shows
    private bool panelShownForCompletion = false;

    // ================= DATA SAVING =================
    private ExerciseSession currentSession;          // current session data

    void Start()
    {
        // Create line renderer for hand visualization
        InitializeLineRenderer();

        // Initialize UI - ensure no stage is selected initially
        InitializeUI();

        // Set initial animation state
        if (handAnimator != null)
        {
            handAnimator.speed = normalAnimationSpeed;
            ResetAllTriggers();
            handAnimator.SetTrigger(idleTrigger);
            isInIdleState = true;
        }

        // Ensure all panels are hidden at start
        if (controlsValueSetupPanel != null) controlsValueSetupPanel.SetActive(false);
        if (start5kgfPanel != null) start5kgfPanel.SetActive(false);
        if (start10kgfPanel != null) start10kgfPanel.SetActive(false);
        if (start20kgfPanel != null) start20kgfPanel.SetActive(false);
        if (stage5CompletedPanel != null) stage5CompletedPanel.SetActive(false);
        if (stage10CompletedPanel != null) stage10CompletedPanel.SetActive(false);
        if (stage20CompletedPanel != null) stage20CompletedPanel.SetActive(false);

        // Hide start panel instruction hand initially
        if (startPanelInstructionHand != null) startPanelInstructionHand.SetActive(false);
    }

    void InitializeLineRenderer()
    {
        GameObject lineObj = new GameObject("HandLine");
        lineRenderer = lineObj.AddComponent<LineRenderer>();
        lineRenderer.material = lineMaterial;
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;
    }

    void InitializeUI()
    {
        // Ensure all toggles are initially OFF and no stage is selected
        if (toggle5kgf != null)
        {
            toggle5kgf.isOn = false;
        }

        if (toggle10kgf != null)
        {
            toggle10kgf.isOn = false;
        }

        if (toggle20kgf != null)
        {
            toggle20kgf.isOn = false;
        }

        // Reset current stage to ensure no stage is selected
        currentStage = 0;
        selectedStageFromToggle = 0;
        exerciseStarted = false;
        countCompleted = false;

        // Update UI with initial values
        UpdateUIWithInitialValues();
    }

    // Called externally (e.g., from UIFlowController) to show the setup panel and toggles
    public void InitializeForTraining()
    {
        // Show Controls-Value Setup Panel
        if (controlsValueSetupPanel != null)
        {
            controlsValueSetupPanel.SetActive(true);
            Debug.Log("Controls-Value Setup Panel activated");
        }

        // Show toggle buttons
        if (toggle5kgf != null)
        {
            toggle5kgf.gameObject.SetActive(true);
            toggle5kgf.isOn = false;
        }
        if (toggle10kgf != null)
        {
            toggle10kgf.gameObject.SetActive(true);
            toggle10kgf.isOn = false;
        }
        if (toggle20kgf != null)
        {
            toggle20kgf.gameObject.SetActive(true);
            toggle20kgf.isOn = false;
        }

        UpdateUIWithInitialValues();
        Debug.Log("HandDistanceMeter initialized for training");
    }

    public void UpdateUIWithInitialValues()
    {
        if (stageDisplayText != null) stageDisplayText.text = "Stage: Not selected";
        if (strokeLengthDisplayText != null) strokeLengthDisplayText.text = "Stroke Length: 0.0 cm";
        if (forceValueDisplayText != null) forceValueDisplayText.text = "Force: 0.00 kgf";
        if (countDisplayText != null) countDisplayText.text = $"Count: 0/{MAX_PRESS_COUNT}";
        if (statusDisplayText != null) statusDisplayText.text = "Status: Select resistance force to begin";
    }

    // ---------------- ANIMATION HELPER METHODS ----------------
    void ResetAllTriggers()
    {
        if (handAnimator == null) return;

        handAnimator.ResetTrigger(idleTrigger);
        handAnimator.ResetTrigger(releaseTrigger);
        handAnimator.ResetTrigger(stage1Trigger);
        handAnimator.ResetTrigger(stage2Trigger);
        handAnimator.ResetTrigger(stage3Trigger);
    }

    string GetPressTriggerForStage(int stage)
    {
        return stage switch
        {
            1 => stage1Trigger,  // 0.5 Trigger for Stage 1 (0-1cm)
            2 => stage2Trigger,  // 1.0 Trigger for Stage 2 (1.1-2cm)
            3 => stage3Trigger,  // 1.5 Trigger for Stage 3 (2.1-4cm)
            _ => stage1Trigger
        };
    }

    void HandleAnimation(float strokeCm)
    {
        if (handAnimator == null || currentStage == 0) return;

        // Store previous state BEFORE detecting new one
        prevState = detectedState;

        // Detect hand state based on stroke length
        // If strokeCm is greater than pressStartThreshold (0.5cm), hand is considered "Closed" (pressing)
        // Otherwise, it's "Open"
        if (strokeCm >= pressStartThreshold)
        {
            detectedState = HandState.Closed;
        }
        else
        {
            detectedState = HandState.Open;
        }

        // ANIMATION: When moving from Open to Closed (starting a press)
        if (prevState == HandState.Open && detectedState == HandState.Closed)
        {
            // Only trigger press animation once per press cycle
            if (!wasPressAnimationTriggered)
            {
                // Determine which press trigger to use based on current stroke range
                string pressTrigger = GetPressTriggerForCurrentStroke(strokeCm);

                if (!string.IsNullOrEmpty(pressTrigger))
                {
                    ResetAllTriggers();
                    handAnimator.SetTrigger(pressTrigger);
                    isInIdleState = false;
                    wasPressAnimationTriggered = true;
                    wasReleaseAnimationTriggered = false;

                    // Count immediately when press animation starts
                    if (!hasCountedForCurrentPress && pressCount < MAX_PRESS_COUNT)
                    {
                        pressCount++;
                        hasCountedForCurrentPress = true;
                        Debug.Log($"Counted on press start: {pressCount}/{MAX_PRESS_COUNT}");

                        // Update count in UI immediately
                        if (countDisplayText != null)
                            countDisplayText.text = $"Count: {pressCount}/{MAX_PRESS_COUNT}";

                        // Record press data
                        if (currentSession != null)
                        {
                            currentSession.presses.Add(new PressData(pressCount, currentStrokeCm, currentForceKgf));
                        }

                        // Check if we've reached max count
                        if (pressCount >= MAX_PRESS_COUNT)
                        {
                            // Set countCompleted but don't show completed status yet
                            countCompleted = true;
                            Debug.Log("10th count reached, waiting for release to show completion");
                        }
                    }

                    Debug.Log($"Triggered: {pressTrigger} at {strokeCm:F1}cm");
                }
            }
        }
        // ANIMATION: When moving from Closed back to Open (releasing)
        else if (prevState == HandState.Closed && detectedState == HandState.Open)
        {
            // Only trigger release animation once per release cycle
            if (!wasReleaseAnimationTriggered && wasPressAnimationTriggered)
            {
                // Release animation
                ResetAllTriggers();
                handAnimator.SetTrigger(releaseTrigger);
                isInIdleState = false;
                wasReleaseAnimationTriggered = true;
                wasPressAnimationTriggered = false;

                // If we just completed the 10th count, wait for release animation to finish before showing panel
                if (countCompleted && !panelShownForCompletion)
                {
                    UpdateStatus($"Completed {MAX_PRESS_COUNT} presses!");
                    StartCoroutine(ShowCompletionPanelAfterRelease());
                }

                Debug.Log($"Triggered: {releaseTrigger} at {strokeCm:F1}cm");
            }
        }
        // ANIMATION: When staying in Open and fully open (back to idle)
        else if (detectedState == HandState.Open && strokeCm < 0.1f)
        {
            // Idle animation - only trigger if we're not already in idle state
            if (!isInIdleState)
            {
                ResetAllTriggers();
                handAnimator.SetTrigger(idleTrigger);
                isInIdleState = true;
                wasPressAnimationTriggered = false;
                wasReleaseAnimationTriggered = false;

                // Reset counting flag for next press (unless we've completed)
                if (!countCompleted)
                {
                    hasCountedForCurrentPress = false;
                }
                Debug.Log("Animation Trigger: Idle");
            }
        }
    }

    // Coroutine to show completion panel after a short delay (allowing release animation to finish)
    private IEnumerator ShowCompletionPanelAfterRelease()
    {
        panelShownForCompletion = true;

        // Wait a short time for the release animation to complete (adjust duration as needed)
        yield return new WaitForSeconds(0.5f);

        GameObject panelToShow = null;
        switch (currentStage)
        {
            case 1:
                panelToShow = stage5CompletedPanel;
                break;
            case 2:
                panelToShow = stage10CompletedPanel;
                break;
            case 3:
                panelToShow = stage20CompletedPanel;
                break;
        }
        if (panelToShow != null)
        {
            // 🔔 NEW: Turn off exercise mode so report button becomes visible on the completion panel
            if (uiFlowController != null)
                uiFlowController.SetExerciseMode(false);

            panelToShow.SetActive(true);
            isPausedForContinue = true;

            // Save the session data after completion
            SaveSessionToFile();

            Debug.Log($"Stage {currentStage} completed panel shown after release animation");
        }
    }

    // ================= DATA SAVING METHODS =================
    private void SaveSessionToFile()
    {
        if (currentSession == null || currentSession.presses.Count == 0)
        {
            Debug.LogWarning("No session data to save.");
            return;
        }

        try
        {
            // Create UNIQUE timestamp including milliseconds
            string uniqueTimestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff");

            // Convert to JSON
            string json = JsonUtility.ToJson(currentSession, true);

            // Create unique filename
            string fileName = $"Exercise_{currentSession.mode}_{uniqueTimestamp}.json";
            string filePath = Path.Combine(Application.persistentDataPath, fileName);

            File.WriteAllText(filePath, json);

            Debug.Log("✅ JSON Saved to: " + filePath);

            // Save CSV using same timestamp
            SaveAsCSV(uniqueTimestamp);
        }
        catch (Exception e)
        {
            Debug.LogError("❌ SAVE FAILED: " + e.Message);
        }
    }

    private void SaveAsCSV(string uniqueTimestamp)
    {
        if (currentSession == null) return;

        try
        {
            string csv = "Press Number,Stroke Length (cm),Force (kgf)\n";

            foreach (var press in currentSession.presses)
            {
                csv += $"{press.pressNumber},{press.strokeCm:F2},{press.forceKgf:F2}\n";
            }

            string fileName = $"Exercise_{currentSession.mode}_{uniqueTimestamp}.csv";
            string filePath = Path.Combine(Application.persistentDataPath, fileName);

            File.WriteAllText(filePath, csv);

            Debug.Log("✅ CSV Saved to: " + filePath);
        }
        catch (Exception e)
        {
            Debug.LogError("❌ CSV SAVE FAILED: " + e.Message);
        }
    }

    // Optional: Load and display all sessions (for debugging)
    public void PrintAllSessions()
    {
        string[] files = Directory.GetFiles(Application.persistentDataPath, "*.json");
        foreach (string file in files)
        {
            string json = File.ReadAllText(file);
            ExerciseSession session = JsonUtility.FromJson<ExerciseSession>(json);
            Debug.Log($"Session: {session.mode} on {session.date} at {session.time} by {session.userName}");
            foreach (var press in session.presses)
            {
                Debug.Log($"  Press {press.pressNumber}: {press.strokeCm} cm, {press.forceKgf} kgf");
            }
        }
    }

    // ================= RESET TRAINING METHOD =================
    public void ResetTraining()
    {
        currentStage = 0;
        selectedStageFromToggle = 0;
        pressCount = 0;
        exerciseStarted = false;
        countCompleted = false;
        panelShownForCompletion = false;
        waitingForStartContinue = false;
        pendingStage = 0;
        currentSession = null; // Clear session data

        // Notify UI Flow that exercise mode is off
        if (uiFlowController != null)
            uiFlowController.SetExerciseMode(false);

        // Reset UI displays
        UpdateUISelectedStage(0); // Reset stage and status
        if (strokeLengthDisplayText != null)
            strokeLengthDisplayText.text = "Stroke Length: 0.0 cm";
        if (forceValueDisplayText != null)
            forceValueDisplayText.text = "Force: 0.00 kgf";
        if (countDisplayText != null)
            countDisplayText.text = $"Count: 0/{MAX_PRESS_COUNT}";

        // Hide setup panel and toggles (optional)
        if (controlsValueSetupPanel != null) controlsValueSetupPanel.SetActive(false);
        if (toggle5kgf != null) toggle5kgf.gameObject.SetActive(false);
        if (toggle10kgf != null) toggle10kgf.gameObject.SetActive(false);
        if (toggle20kgf != null) toggle20kgf.gameObject.SetActive(false);
        // Hide all start panels
        if (start5kgfPanel != null) start5kgfPanel.SetActive(false);
        if (start10kgfPanel != null) start10kgfPanel.SetActive(false);
        if (start20kgfPanel != null) start20kgfPanel.SetActive(false);
        // Hide all completion panels
        if (stage5CompletedPanel != null) stage5CompletedPanel.SetActive(false);
        if (stage10CompletedPanel != null) stage10CompletedPanel.SetActive(false);
        if (stage20CompletedPanel != null) stage20CompletedPanel.SetActive(false);

        // Hide start panel instruction
        HideStartPanelInstruction();

        isPausedForContinue = false;
    }

    // ===== Start panel instruction methods =====
    public void ShowStartPanelInstruction()
    {
        if (startPanelInstructionHand == null) return;

        startPanelInstructionHand.SetActive(true);

        if (startPanelAnimator != null && !string.IsNullOrEmpty(startPanelAnimState))
            startPanelAnimator.Play(startPanelAnimState, 0, 0f);

        if (startPanelAudioSource != null && startPanelAudioClip != null)
        {
            startPanelAudioSource.clip = startPanelAudioClip;
            startPanelAudioSource.loop = true;
            startPanelAudioSource.Play();
        }
    }

    public void HideStartPanelInstruction()
    {
        if (startPanelInstructionHand == null) return;

        startPanelInstructionHand.SetActive(false);

        if (startPanelAudioSource != null)
            startPanelAudioSource.Stop();
    }

    // Called by "Select kgf" button on any completion panel
    public void OnSelectKgfButton()
    {
        // Hide all completion panels
        if (stage5CompletedPanel != null) stage5CompletedPanel.SetActive(false);
        if (stage10CompletedPanel != null) stage10CompletedPanel.SetActive(false);
        if (stage20CompletedPanel != null) stage20CompletedPanel.SetActive(false);

        // Stop any ongoing exercise (in case it's still running)
        StopExercise();

        // Show the setup panel and toggles
        if (controlsValueSetupPanel != null) controlsValueSetupPanel.SetActive(true);
        if (toggle5kgf != null) toggle5kgf.gameObject.SetActive(true);
        if (toggle10kgf != null) toggle10kgf.gameObject.SetActive(true);
        if (toggle20kgf != null) toggle20kgf.gameObject.SetActive(true);

        // Reset UI to initial state
        UpdateUIWithInitialValues();

        // Ensure flags are reset
        isPausedForContinue = false;
        exerciseStarted = false;
        countCompleted = false;
        pressCount = 0;
        currentStage = 0;
        selectedStageFromToggle = 0;
        panelShownForCompletion = false;
        waitingForStartContinue = false;
        pendingStage = 0;
        currentSession = null; // Clear session data

        Debug.Log("Returned to setup panel (Select kgf)");
    }

    // Called by "Do Again" button on any completion panel
    public void OnDoAgainButton()
    {
        // Hide all completion panels
        if (stage5CompletedPanel != null) stage5CompletedPanel.SetActive(false);
        if (stage10CompletedPanel != null) stage10CompletedPanel.SetActive(false);
        if (stage20CompletedPanel != null) stage20CompletedPanel.SetActive(false);

        // Restart the same stage that was just completed
        int stageToRestart = selectedStageFromToggle; // The stage we completed
        if (stageToRestart == 0) stageToRestart = currentStage; // fallback

        // Reset all exercise variables and start the same stage again
        if (stageToRestart != 0)
        {
            // Hide setup panel if it's somehow visible
            if (controlsValueSetupPanel != null) controlsValueSetupPanel.SetActive(false);

            // Hide toggle buttons
            if (toggle5kgf != null) toggle5kgf.gameObject.SetActive(false);
            if (toggle10kgf != null) toggle10kgf.gameObject.SetActive(false);
            if (toggle20kgf != null) toggle20kgf.gameObject.SetActive(false);

            // Start the exercise again (directly, no start panel)
            StartExercise(stageToRestart);
            Debug.Log($"Do Again: Restarting stage {stageToRestart}");
        }
        else
        {
            Debug.LogError("No stage to restart!");
        }
    }

    // Called by the continue button on any start panel (e.g., "Start 5kgf" panel)
    public void OnStartContinueButton()
    {
        // Hide all start panels
        if (start5kgfPanel != null) start5kgfPanel.SetActive(false);
        if (start10kgfPanel != null) start10kgfPanel.SetActive(false);
        if (start20kgfPanel != null) start20kgfPanel.SetActive(false);

        // Hide start panel instruction
        HideStartPanelInstruction();

        if (waitingForStartContinue && pendingStage != 0)
        {
            waitingForStartContinue = false;
            isPausedForContinue = false;

            // ===== NEW: Play the temporary grip hand for 4 seconds (only once per session, handled in UIFlowController) =====
            if (uiFlowController != null)
                uiFlowController.PlayTemporaryGripHand(4f);

            // Start the exercise with the pending stage
            StartExercise(pendingStage);
            Debug.Log($"Start continue: Starting stage {pendingStage}");
        }
        else
        {
            Debug.LogWarning("OnStartContinueButton called but not waiting for start");
        }
    }

    // ---------------- REST OF THE SCRIPT ----------------
    string GetPressTriggerForCurrentStroke(float strokeCm)
    {
        if (currentStage == 1) // 5kgf - Stage 1 (0cm to 1cm)
        {
            return stage1Trigger; // 0.5 Trigger for all strokes in this range
        }
        else if (currentStage == 2) // 10kgf - Stage 2 (1.1cm to 2cm)
        {
            return stage2Trigger; // 1.0 Trigger for all strokes in this range
        }
        else if (currentStage == 3) // 20kgf - Stage 3 (2.1cm to 4cm)
        {
            return stage3Trigger; // 1.5 Trigger for all strokes in this range
        }

        return stage1Trigger; // Default
    }

    void SetAnimationSpeedForStage(int stage)
    {
        if (handAnimator == null) return;

        switch (stage)
        {
            case 1: // 5kgf
                handAnimator.speed = normalAnimationSpeed;
                Debug.Log($"Animation speed set to Normal: {normalAnimationSpeed}");
                break;
            case 2: // 10kgf
                handAnimator.speed = fastAnimationSpeed;
                Debug.Log($"Animation speed set to Fast: {fastAnimationSpeed}");
                break;
            case 3: // 20kgf
                handAnimator.speed = fastestAnimationSpeed;
                Debug.Log($"Animation speed set to Fastest: {fastestAnimationSpeed}");
                break;
        }
    }

    // New helper to update UI when a stage is selected (but exercise not yet started)
    void UpdateUISelectedStage(int stage)
    {
        string stageName = stage switch
        {
            1 => "5 kgf",
            2 => "10 kgf",
            3 => "20 kgf",
            _ => "Not selected"
        };
        if (stageDisplayText != null)
            stageDisplayText.text = $"Stage: {stageName}";
        if (statusDisplayText != null)
        {
            if (stage == 0)
                statusDisplayText.text = "Status: Select resistance force to begin";
            else
                statusDisplayText.text = "Status: Click continue to begin";
        }
    }

    // Modified toggle handlers: now show start panel and update UI immediately
    public void On5kgfToggleChanged(bool isOn)
    {
        Debug.Log($"5kgf Toggle clicked: {isOn}, Current Stage: {currentStage}");

        if (isOn)
        {
            // Unselect other toggles
            if (toggle10kgf != null && toggle10kgf.isOn)
            {
                toggle10kgf.isOn = false;
            }

            if (toggle20kgf != null && toggle20kgf.isOn)
            {
                toggle20kgf.isOn = false;
            }

            selectedStageFromToggle = 1;
            pendingStage = 1;
            currentStage = 1; // Set current stage immediately for UI, but exercise not started

            // Hide setup panel and toggle buttons
            if (controlsValueSetupPanel != null) controlsValueSetupPanel.SetActive(false);
            if (toggle5kgf != null) toggle5kgf.gameObject.SetActive(false);
            if (toggle10kgf != null) toggle10kgf.gameObject.SetActive(false);
            if (toggle20kgf != null) toggle20kgf.gameObject.SetActive(false);

            // Hide the pinch instruction hand when a force is selected
            if (uiFlowController != null)
                uiFlowController.HidePinchInstruction();

            // Show the start panel for 5kgf
            if (start5kgfPanel != null)
            {
                start5kgfPanel.SetActive(true);
                waitingForStartContinue = true;
                isPausedForContinue = true;
                Debug.Log("Start panel for 5kgf shown");

                // Show start panel instruction
                ShowStartPanelInstruction();
            }
            else
            {
                // Fallback: start exercise immediately if panel not assigned
                StartExercise(pendingStage);
            }

            // Update UI to show selected stage and new status
            UpdateUISelectedStage(1);
        }
        else
        {
            // If turned off while waiting for start, hide the start panel
            if (waitingForStartContinue && pendingStage == 1)
            {
                if (start5kgfPanel != null) start5kgfPanel.SetActive(false);
                // Hide start panel instruction
                HideStartPanelInstruction();
                waitingForStartContinue = false;
                pendingStage = 0;
                currentStage = 0; // Reset stage
                isPausedForContinue = false;
                // Show setup panel again
                if (controlsValueSetupPanel != null) controlsValueSetupPanel.SetActive(true);
                if (toggle5kgf != null) toggle5kgf.gameObject.SetActive(true);
                if (toggle10kgf != null) toggle10kgf.gameObject.SetActive(true);
                if (toggle20kgf != null) toggle20kgf.gameObject.SetActive(true);

                // Revert UI to initial
                UpdateUISelectedStage(0);
            }
            else if (currentStage == 1 && exerciseStarted)
            {
                StopExercise();
            }
        }
    }

    public void On10kgfToggleChanged(bool isOn)
    {
        Debug.Log($"10kgf Toggle clicked: {isOn}, Current Stage: {currentStage}");

        if (isOn)
        {
            // Unselect other toggles
            if (toggle5kgf != null && toggle5kgf.isOn)
            {
                toggle5kgf.isOn = false;
            }

            if (toggle20kgf != null && toggle20kgf.isOn)
            {
                toggle20kgf.isOn = false;
            }

            selectedStageFromToggle = 2;
            pendingStage = 2;
            currentStage = 2; // Set current stage immediately for UI, but exercise not started

            // Hide setup panel and toggle buttons
            if (controlsValueSetupPanel != null) controlsValueSetupPanel.SetActive(false);
            if (toggle5kgf != null) toggle5kgf.gameObject.SetActive(false);
            if (toggle10kgf != null) toggle10kgf.gameObject.SetActive(false);
            if (toggle20kgf != null) toggle20kgf.gameObject.SetActive(false);

            // Hide the pinch instruction hand when a force is selected
            if (uiFlowController != null)
                uiFlowController.HidePinchInstruction();

            // Show the start panel for 10kgf
            if (start10kgfPanel != null)
            {
                start10kgfPanel.SetActive(true);
                waitingForStartContinue = true;
                isPausedForContinue = true;
                Debug.Log("Start panel for 10kgf shown");

                // Show start panel instruction
                ShowStartPanelInstruction();
            }
            else
            {
                StartExercise(pendingStage);
            }

            // Update UI to show selected stage and new status
            UpdateUISelectedStage(2);
        }
        else
        {
            if (waitingForStartContinue && pendingStage == 2)
            {
                if (start10kgfPanel != null) start10kgfPanel.SetActive(false);
                // Hide start panel instruction
                HideStartPanelInstruction();
                waitingForStartContinue = false;
                pendingStage = 0;
                currentStage = 0; // Reset stage
                isPausedForContinue = false;
                if (controlsValueSetupPanel != null) controlsValueSetupPanel.SetActive(true);
                if (toggle5kgf != null) toggle5kgf.gameObject.SetActive(true);
                if (toggle10kgf != null) toggle10kgf.gameObject.SetActive(true);
                if (toggle20kgf != null) toggle20kgf.gameObject.SetActive(true);

                // Revert UI to initial
                UpdateUISelectedStage(0);
            }
            else if (currentStage == 2 && exerciseStarted)
            {
                StopExercise();
            }
        }
    }

    public void On20kgfToggleChanged(bool isOn)
    {
        Debug.Log($"20kgf Toggle clicked: {isOn}, Current Stage: {currentStage}");

        if (isOn)
        {
            // Unselect other toggles
            if (toggle5kgf != null && toggle5kgf.isOn)
            {
                toggle5kgf.isOn = false;
            }

            if (toggle10kgf != null && toggle10kgf.isOn)
            {
                toggle10kgf.isOn = false;
            }

            selectedStageFromToggle = 3;
            pendingStage = 3;
            currentStage = 3; // Set current stage immediately for UI, but exercise not started

            // Hide setup panel and toggle buttons
            if (controlsValueSetupPanel != null) controlsValueSetupPanel.SetActive(false);
            if (toggle5kgf != null) toggle5kgf.gameObject.SetActive(false);
            if (toggle10kgf != null) toggle10kgf.gameObject.SetActive(false);
            if (toggle20kgf != null) toggle20kgf.gameObject.SetActive(false);

            // Hide the pinch instruction hand when a force is selected
            if (uiFlowController != null)
                uiFlowController.HidePinchInstruction();

            // Show the start panel for 20kgf
            if (start20kgfPanel != null)
            {
                start20kgfPanel.SetActive(true);
                waitingForStartContinue = true;
                isPausedForContinue = true;
                Debug.Log("Start panel for 20kgf shown");

                // Show start panel instruction
                ShowStartPanelInstruction();
            }
            else
            {
                StartExercise(pendingStage);
            }

            // Update UI to show selected stage and new status
            UpdateUISelectedStage(3);
        }
        else
        {
            if (waitingForStartContinue && pendingStage == 3)
            {
                if (start20kgfPanel != null) start20kgfPanel.SetActive(false);
                // Hide start panel instruction
                HideStartPanelInstruction();
                waitingForStartContinue = false;
                pendingStage = 0;
                currentStage = 0; // Reset stage
                isPausedForContinue = false;
                if (controlsValueSetupPanel != null) controlsValueSetupPanel.SetActive(true);
                if (toggle5kgf != null) toggle5kgf.gameObject.SetActive(true);
                if (toggle10kgf != null) toggle10kgf.gameObject.SetActive(true);
                if (toggle20kgf != null) toggle20kgf.gameObject.SetActive(true);

                // Revert UI to initial
                UpdateUISelectedStage(0);
            }
            else if (currentStage == 3 && exerciseStarted)
            {
                StopExercise();
            }
        }
    }

    void UpdateStageUI()
    {
        // Update stage display based on current stage (used during exercise)
        string stageName = currentStage switch
        {
            1 => "5 kgf",
            2 => "10 kgf",
            3 => "20 kgf",
            _ => "Not selected"
        };

        if (stageDisplayText != null)
            stageDisplayText.text = $"Stage: {stageName}";
    }

    void StartExercise(int stage)
    {
        Debug.Log($"Starting exercise with stage: {stage} ({stageForces[stage]} kgf)");

        currentStage = stage; // Already set from toggle, but ensure consistency
        exerciseStarted = true;
        countCompleted = false; // Reset completion flag
        isPausedForContinue = false; // Ensure we're not paused
        panelShownForCompletion = false;
        waitingForStartContinue = false;
        pendingStage = 0;

        // ===== NEW: Notify UI Flow that exercise mode is active (report button hidden) =====
        if (uiFlowController != null)
            uiFlowController.SetExerciseMode(true);

        // ===== NEW: Get the current username from PlayerPrefs =====
        string currentUser = PlayerPrefs.GetString("CurrentUser", "Unknown");

        // Initialize a new session with the username
        string mode = stage switch
        {
            1 => "5kgf",
            2 => "10kgf",
            3 => "20kgf",
            _ => "Unknown"
        };
        currentSession = new ExerciseSession(mode, currentUser);

        // Set animation speed based on stage
        SetAnimationSpeedForStage(stage);

        // Set the current press trigger
        currentPressTrigger = GetPressTriggerForStage(stage);

        // Reset animation state
        if (handAnimator != null)
        {
            ResetAllTriggers();
            handAnimator.SetTrigger(idleTrigger);
            isInIdleState = true;
            wasPressAnimationTriggered = false;
            wasReleaseAnimationTriggered = false;
        }

        // Reset all tracking variables
        pressCount = 0;
        isPressing = false;
        hasCountedForCurrentPress = false;
        currentStrokeCm = 0f;
        currentForceKgf = 0f;

        // Reset hand state tracking
        detectedState = HandState.Open;
        prevState = HandState.Open;

        // Update UI - CRITICAL: This ensures UI shows the correct stage
        UpdateStageUI();

        // Update other UI elements
        if (strokeLengthDisplayText != null)
            strokeLengthDisplayText.text = "Stroke Length: 0.0 cm";

        if (forceValueDisplayText != null)
            forceValueDisplayText.text = "Force: 0.00 kgf";

        if (countDisplayText != null)
            countDisplayText.text = $"Count: 0/{MAX_PRESS_COUNT}";

        if (statusDisplayText != null)
            statusDisplayText.text = $"Status: Exercise started with {stageForces[currentStage]} kgf";

        Debug.Log($"UI Updated: Stage set to {stageForces[currentStage]} kgf, Count reset to 0");

        // Training objects are already activated in OnNext, so no need to call anything here.
    }

    void Update()
    {
        // Don't update if paused (e.g., start or completion panel shown)
        if (isPausedForContinue) return;

        // Only track hand if exercise has started
        if (!exerciseStarted) return;

        // Check hand tracking
        if (targetHand == null || !targetHand.IsTracked)
        {
            UpdateStatus("Hand not tracked");
            return;
        }

        if (handSkeleton == null || !handSkeleton.IsInitialized)
        {
            UpdateStatus("Skeleton not initialized");
            return;
        }

        if (handSkeleton.Bones.Count <= 15)
        {
            UpdateStatus("Insufficient bones");
            return;
        }

        // Get hand positions
        Vector3 pointA = handSkeleton.Bones[0].Transform.position;
        Vector3 pointB = handSkeleton.Bones[15].Transform.position;

        // Draw line between hand points
        if (lineRenderer != null)
        {
            lineRenderer.SetPosition(0, pointA);
            lineRenderer.SetPosition(1, pointB);
        }

        // Calculate distance
        float distance = Vector3.Distance(pointA, pointB);

        // Update exercise values
        CalculateStrokeLength(distance);
        CalculateForce();

        // Handle animation (counting is done inside HandleAnimation)
        HandleAnimation(currentStrokeCm);

        // Handle press state tracking
        HandlePressStateTracking();

        UpdateExerciseUI();
    }

    void CalculateStrokeLength(float distance)
    {
        // Clamp distance within calibration range
        distance = Mathf.Clamp(distance, minClosedDistance, maxOpenDistance);

        // Convert distance to stroke length (0-4cm)
        float normalized = (maxOpenDistance - distance) / (maxOpenDistance - minClosedDistance);
        currentStrokeCm = Mathf.Clamp(normalized * 4f, 0f, 4f);

        // Round to 1 decimal for display
        currentStrokeCm = Mathf.Round(currentStrokeCm * 10f) / 10f;
    }

    void CalculateForce()
    {
        // Force = (StrokeLength/4) × StageMaxForce
        float stageForce = stageForces[currentStage];
        currentForceKgf = (currentStrokeCm / 4f) * stageForce;

        // Round to 2 decimals
        currentForceKgf = Mathf.Round(currentForceKgf * 100f) / 100f;
    }

    void HandlePressStateTracking()
    {
        bool isCurrentlyPressing = currentStrokeCm >= pressStartThreshold;

        // Detect when hand starts pressing (transition from not pressing to pressing)
        if (isCurrentlyPressing && !isPressing)
        {
            // Hand just started pressing
            isPressing = true;
            Debug.Log($"Press started at {currentStrokeCm:F1}cm");
        }
        // Detect when hand stops pressing (transition from pressing to not pressing)
        else if (!isCurrentlyPressing && isPressing)
        {
            // Hand released
            isPressing = false;
            Debug.Log($"Press released at {currentStrokeCm:F1}cm");
        }
    }

    void UpdateExerciseUI()
    {
        // Update stage display
        UpdateStageUI();

        // Update stroke length display
        if (strokeLengthDisplayText != null)
            strokeLengthDisplayText.text = $"Stroke Length: {currentStrokeCm:F1} cm";

        // Update force value display
        if (forceValueDisplayText != null)
            forceValueDisplayText.text = $"Force: {currentForceKgf:F2} kgf";

        // Count display is already updated in HandleAnimation when count happens
        if (countDisplayText != null)
            countDisplayText.text = $"Count: {pressCount}/{MAX_PRESS_COUNT}";

        // Update status (but don't show completed here, it's shown in HandleAnimation after release)
        if (!countCompleted)
        {
            UpdateStatus("Tracking active");
        }
        // If count is completed, the status is already set in HandleAnimation after release
    }

    void UpdateStatus(string message)
    {
        if (statusDisplayText != null)
            statusDisplayText.text = $"Status: {message}";
    }

    public void StopExercise()
    {
        Debug.Log("Stopping exercise");

        exerciseStarted = false;
        currentStage = 0;
        selectedStageFromToggle = 0;
        countCompleted = false;
        panelShownForCompletion = false;
        waitingForStartContinue = false;
        pendingStage = 0;
        currentSession = null; // Clear session data

        // Notify UI Flow that exercise mode is off
        if (uiFlowController != null)
            uiFlowController.SetExerciseMode(false);

        // Reset animation to idle
        if (handAnimator != null)
        {
            ResetAllTriggers();
            handAnimator.SetTrigger(idleTrigger);
            isInIdleState = true;
            handAnimator.speed = normalAnimationSpeed; // Reset to normal speed
            wasPressAnimationTriggered = false;
            wasReleaseAnimationTriggered = false;
        }

        // Reset all values
        pressCount = 0;
        isPressing = false;
        hasCountedForCurrentPress = false;
        currentStrokeCm = 0f;
        currentForceKgf = 0f;

        // Reset hand state tracking
        detectedState = HandState.Open;
        prevState = HandState.Open;

        // Update UI displays
        UpdateUISelectedStage(0);
        if (strokeLengthDisplayText != null)
            strokeLengthDisplayText.text = "Stroke Length: 0.0 cm";
        if (forceValueDisplayText != null)
            forceValueDisplayText.text = "Force: 0.00 kgf";
        if (countDisplayText != null)
            countDisplayText.text = $"Count: 0/{MAX_PRESS_COUNT}";

        // Hide all panels
        if (start5kgfPanel != null) start5kgfPanel.SetActive(false);
        if (start10kgfPanel != null) start10kgfPanel.SetActive(false);
        if (start20kgfPanel != null) start20kgfPanel.SetActive(false);
        if (stage5CompletedPanel != null) stage5CompletedPanel.SetActive(false);
        if (stage10CompletedPanel != null) stage10CompletedPanel.SetActive(false);
        if (stage20CompletedPanel != null) stage20CompletedPanel.SetActive(false);
        isPausedForContinue = false;
    }

    // For calibration
    public void CalibrateOpen()
    {
        if (handSkeleton != null && handSkeleton.Bones.Count > 15)
        {
            Vector3 pointA = handSkeleton.Bones[0].Transform.position;
            Vector3 pointB = handSkeleton.Bones[15].Transform.position;
            maxOpenDistance = Vector3.Distance(pointA, pointB);
            Debug.Log($"Calibrated Open: {maxOpenDistance:F3}m");
        }
    }

    public void CalibrateClosed()
    {
        if (handSkeleton != null && handSkeleton.Bones.Count > 15)
        {
            Vector3 pointA = handSkeleton.Bones[0].Transform.position;
            Vector3 pointB = handSkeleton.Bones[15].Transform.position;
            minClosedDistance = Vector3.Distance(pointA, pointB);
            Debug.Log($"Calibrated Closed: {minClosedDistance:F3}m");
        }
    }

    // Public getters for UIFlowController if needed
    public bool IsExerciseStarted() => exerciseStarted;
    public int GetCurrentStage() => currentStage;
    public int GetPressCount() => pressCount;
    public bool IsCountCompleted() => countCompleted;
}
using UnityEngine;
using TMPro;
using System.Collections;

public class HD : MonoBehaviour
{
    [Header("Hand Reference")]
    public OVRHand targetHand;

    [Header("UI")]
    public TMP_Text pressureText;
    public TMP_Text statusText;
    public TMP_Text countText;
    public TMP_Text completedText;

    public float maxPressureValue = 100f;

    [Header("Counting")]
    public int requiredCountsPerTarget = 10;
    public int ignoreFirstTransitions = 4;

    [Header("Animation Triggers")]
    public Animator handAnimator;
    public string idleTrigger = "Idle Trigger";
    public string releaseTrigger = "Release Trigger";
    public string smallPressTrigger = "0.5 Trigger";
    public string mediumPressTrigger = "1.0 Trigger";
    public string fullPressTrigger = "1.5 Trigger";

    [Header("Animation Speed Settings")]
    public float normalAnimationSpeed = 1.0f;   // Speed for 5kgf
    public float fastAnimationSpeed = 0.5f;     // Speed for 10kgf
    public float fastestAnimationSpeed = 0.2f;  // Speed for 20kgf

    [Header("Panels")]
    public GameObject panel1;
    public GameObject panel2;
    public GameObject panel3;
    public GameObject Completed;
    public GameObject ControlHomeMenu;

    [Header("Controls-Value Setup Panel")]
    public GameObject controlsValueSetupPanel;
    public UnityEngine.UI.Toggle kgf5Toggle;
    public UnityEngine.UI.Toggle kgf10Toggle;
    public UnityEngine.UI.Toggle kgf20Toggle;

    public OVRSkeleton handSkeleton;

    // Reference to UIFlowController for resetting
    private UIFlowController uiFlowController;

    // Track which kgf was selected
    private enum KgForce { None, FiveKg, TenKg, TwentyKg }
    private KgForce selectedKgForce = KgForce.None;

    private float lastPressure = 0f;

    private enum GripStage { Open, Small, Medium, Full }
    private GripStage detectedStage = GripStage.Open;
    private GripStage prevStage = GripStage.Open;

    private int targetStageIndex = 0;
    private static readonly GripStage[] targetOrder =
        { GripStage.Small, GripStage.Medium, GripStage.Full };

    private int stageCount = 0;
    private bool canCount = true;
    private bool wasInOpenState = false;
    private string currentPressTrigger = "";

    private int ignoredTransitions = 0;
    private bool stage1CountingStarted = false;

    private bool panel1WaitingForContinue = false;
    private bool panel2WaitingForContinue = false;
    private bool panel3WaitingForContinue = false;

    private bool isPausedForContinue = false;

    private GripStage lastCountedStage = GripStage.Open;
    private float timeSinceLastCount = 0f;
    private float minTimeBetweenCounts = 0.5f;

    private bool isActive = false;

    // For hand tracking
    private Transform wristRoot = null;
    private Transform palmCenter = null;
    private Transform middleTip = null;
    private bool skeletonInitialized = false;

    void Start()
    {
        // Find UIFlowController
        uiFlowController = FindObjectOfType<UIFlowController>();
        if (uiFlowController == null)
        {
            Debug.LogWarning("UIFlowController not found in scene. Home button functionality may be limited.");
        }

        // Set all panels to false at start
        if (panel1 != null) panel1.SetActive(false);
        if (panel2 != null) panel2.SetActive(false);
        if (panel3 != null) panel3.SetActive(false);
        if (Completed != null) Completed.SetActive(false);
        if (ControlHomeMenu != null) ControlHomeMenu.SetActive(false);

        // Hide Controls-Value Setup Panel at start
        if (controlsValueSetupPanel != null) controlsValueSetupPanel.SetActive(false);

        // Reset ALL kgf toggles - make sure ALL are set to inactive at start
        if (kgf5Toggle != null)
        {
            kgf5Toggle.isOn = false;
            kgf5Toggle.gameObject.SetActive(false);
        }

        if (kgf10Toggle != null)
        {
            kgf10Toggle.isOn = false;
            kgf10Toggle.gameObject.SetActive(false);
        }

        if (kgf20Toggle != null)
        {
            kgf20Toggle.isOn = false;
            kgf20Toggle.gameObject.SetActive(false);
        }

        // Set default animation speed
        if (handAnimator != null)
        {
            handAnimator.speed = normalAnimationSpeed;
        }

        UpdateUI();
        wasInOpenState = true;

        // Set initial press trigger
        if (targetStageIndex < targetOrder.Length)
        {
            currentPressTrigger = GetPressTriggerForStage(targetOrder[targetStageIndex]);
        }
    }

    public void StartExercise()
    {
        isActive = true;
        Debug.Log("Hand Exercise Activated!");

        // Reset counting variables
        lastCountedStage = GripStage.Open;
        timeSinceLastCount = 0f;

        // The Controls-Value Setup Panel is already shown by UIFlowController
        // Just set the exercise to be paused until kgf is selected
        isPausedForContinue = true;

        Debug.Log("Waiting for kgf selection...");
    }

    // Method for 5kgf selection
    public void On5kgfSelected(bool isOn)
    {
        if (!isOn) return;

        Debug.Log("5kgf selected in HandPressureMeter");
        selectedKgForce = KgForce.FiveKg;

        // Reset ALL toggles
        if (kgf5Toggle != null) kgf5Toggle.isOn = false;
        if (kgf10Toggle != null) kgf10Toggle.isOn = false;
        if (kgf20Toggle != null) kgf20Toggle.isOn = false;

        // Hide ALL toggles after selection
        if (kgf5Toggle != null) kgf5Toggle.gameObject.SetActive(false);
        if (kgf10Toggle != null) kgf10Toggle.gameObject.SetActive(false);
        if (kgf20Toggle != null) kgf20Toggle.gameObject.SetActive(false);

        // Set animation speed to normal (1.0)
        if (handAnimator != null)
        {
            handAnimator.speed = normalAnimationSpeed;
            Debug.Log($"Animation speed set to: {normalAnimationSpeed} (5kgf mode)");
        }

        // Hide Controls-Value Setup Panel
        if (controlsValueSetupPanel != null)
        {
            controlsValueSetupPanel.SetActive(false);
            Debug.Log("Controls-Value Setup Panel hidden");
        }

        // Now show the first exercise panel (panel1) - control-0.5 first stage
        ShowPanelAndWaitForContinue(panel1, ref panel1WaitingForContinue);
    }

    // Method for 10kgf selection
    public void On10kgfSelected(bool isOn)
    {
        if (!isOn) return;

        Debug.Log("10kgf selected in HandPressureMeter");
        selectedKgForce = KgForce.TenKg;

        // Reset ALL toggles
        if (kgf5Toggle != null) kgf5Toggle.isOn = false;
        if (kgf10Toggle != null) kgf10Toggle.isOn = false;
        if (kgf20Toggle != null) kgf20Toggle.isOn = false;

        // Hide ALL toggles after selection
        if (kgf5Toggle != null) kgf5Toggle.gameObject.SetActive(false);
        if (kgf10Toggle != null) kgf10Toggle.gameObject.SetActive(false);
        if (kgf20Toggle != null) kgf20Toggle.gameObject.SetActive(false);

        // Set animation speed to fast (1.5)
        if (handAnimator != null)
        {
            handAnimator.speed = fastAnimationSpeed;
            Debug.Log($"Animation speed set to: {fastAnimationSpeed} (10kgf mode)");
        }

        // Hide Controls-Value Setup Panel
        if (controlsValueSetupPanel != null)
        {
            controlsValueSetupPanel.SetActive(false);
            Debug.Log("Controls-Value Setup Panel hidden");
        }

        // Now show the first exercise panel (panel1) - control-0.5 first stage
        ShowPanelAndWaitForContinue(panel1, ref panel1WaitingForContinue);
    }

    // Method for 20kgf selection
    public void On20kgfSelected(bool isOn)
    {
        if (!isOn) return;

        Debug.Log("20kgf selected in HandPressureMeter");
        selectedKgForce = KgForce.TwentyKg;

        // Reset ALL toggles
        if (kgf5Toggle != null) kgf5Toggle.isOn = false;
        if (kgf10Toggle != null) kgf10Toggle.isOn = false;
        if (kgf20Toggle != null) kgf20Toggle.isOn = false;

        // Hide ALL toggles after selection
        if (kgf5Toggle != null) kgf5Toggle.gameObject.SetActive(false);
        if (kgf10Toggle != null) kgf10Toggle.gameObject.SetActive(false);
        if (kgf20Toggle != null) kgf20Toggle.gameObject.SetActive(false);

        // Set animation speed to fastest (2.0)
        if (handAnimator != null)
        {
            handAnimator.speed = fastestAnimationSpeed;
            Debug.Log($"Animation speed set to: {fastestAnimationSpeed} (20kgf mode)");
        }

        // Hide Controls-Value Setup Panel
        if (controlsValueSetupPanel != null)
        {
            controlsValueSetupPanel.SetActive(false);
            Debug.Log("Controls-Value Setup Panel hidden");
        }

        // Now show the first exercise panel (panel1) - control-0.5 first stage
        ShowPanelAndWaitForContinue(panel1, ref panel1WaitingForContinue);
    }

    void Update()
    {
        if (!isActive || isPausedForContinue) return;

        timeSinceLastCount += Time.deltaTime;

        // Check if hand is tracked
        if (targetHand == null || !targetHand.IsTracked)
        {
            pressureText.text = "Hand Not Tracked";
            if (statusText != null) statusText.text = "Status: Hand Not Tracked";
            return;
        }

        // Check if skeleton is initialized
        if (handSkeleton == null)
        {
            pressureText.text = "Skeleton Not Assigned";
            return;
        }

        if (!handSkeleton.IsInitialized)
        {
            pressureText.text = "Initializing Skeleton...";
            return;
        }

        // Initialize skeleton bones on first run
        if (!skeletonInitialized)
        {
            InitializeSkeletonBones();
            if (!skeletonInitialized)
            {
                pressureText.text = "Getting Hand Bones...";
                return;
            }
        }

        // Check if bones are still valid
        if (wristRoot == null || palmCenter == null || middleTip == null)
        {
            pressureText.text = "Bones Missing";
            skeletonInitialized = false;
            return;
        }

        prevStage = detectedStage;

        // Get current positions
        Vector3 wristPos = wristRoot.position;
        Vector3 palmPos = palmCenter.position;
        Vector3 tipPos = middleTip.position;

        // Calculate mid-palm point
        Vector3 midPalmPoint = (wristPos + palmPos) * 0.5f;

        // Calculate distance between middle tip and mid-palm
        float distance = Vector3.Distance(tipPos, midPalmPoint);

        // Debug distance in console (optional)
        Debug.Log($"Distance: {distance:F3}m, Wrist: {wristPos}, Palm: {palmPos}, Tip: {tipPos}");

        // Tune these values based on your hand size
        // These are typical values in meters
        float openDistance = 0.09f;     // Hand fully open (9cm)
        float fullGripDistance = 0.03f; // Hand fully closed (3cm)

        // Normalize the distance to 0-1 range
        float normalizedPressure = Mathf.InverseLerp(openDistance, fullGripDistance, distance);
        normalizedPressure = Mathf.Clamp01(normalizedPressure);

        // Convert to percentage
        float pressurePercentage = normalizedPressure * maxPressureValue;

        // Detect grip stage based on current target
        if (targetStageIndex < targetOrder.Length)
        {
            GripStage currentTarget = targetOrder[targetStageIndex];

            if (currentTarget == GripStage.Small)
            {
                if (pressurePercentage <= 5f)
                    detectedStage = GripStage.Open;
                else if (pressurePercentage <= 35f)
                    detectedStage = GripStage.Small;
                else
                    detectedStage = GripStage.Open;
            }
            else if (currentTarget == GripStage.Medium)
            {
                if (pressurePercentage <= 35f)
                    detectedStage = GripStage.Open;
                else if (pressurePercentage <= 65f)
                    detectedStage = GripStage.Medium;
                else
                    detectedStage = GripStage.Open;
            }
            else if (currentTarget == GripStage.Full)
            {
                if (pressurePercentage <= 65f)
                    detectedStage = GripStage.Open;
                else
                    detectedStage = GripStage.Full;
            }
        }
        else
        {
            // Free mode - detect all stages
            if (pressurePercentage <= 5f)
                detectedStage = GripStage.Open;
            else if (pressurePercentage <= 35f)
                detectedStage = GripStage.Small;
            else if (pressurePercentage <= 65f)
                detectedStage = GripStage.Medium;
            else
                detectedStage = GripStage.Full;
        }

        // Update UI with force display
        string forceText = detectedStage switch
        {
            GripStage.Open => "0.00 kgf",
            GripStage.Small => "1.25 kgf",
            GripStage.Medium => "2.50 kgf",
            GripStage.Full => "5.00 kgf",
            _ => "0.00 kgf"
        };

        string kgModeText = selectedKgForce switch
        {
            KgForce.FiveKg => " (5kgf Mode)",
            KgForce.TenKg => " (10kgf Mode)",
            KgForce.TwentyKg => " (20kgf Mode)",
            _ => ""
        };

        if (pressureText != null)
            pressureText.text = $"Force: {forceText}{kgModeText}\nDistance: {distance:F3}m";

        // Counting Logic
        if (targetStageIndex < targetOrder.Length)
        {
            GripStage currentTarget = targetOrder[targetStageIndex];

            if (detectedStage == GripStage.Open)
            {
                wasInOpenState = true;
                canCount = true;
            }

            if (canCount && wasInOpenState &&
                detectedStage == currentTarget &&
                timeSinceLastCount >= minTimeBetweenCounts &&
                lastCountedStage != currentTarget)
            {
                stageCount++;
                lastCountedStage = currentTarget;
                timeSinceLastCount = 0f;

                canCount = false;
                wasInOpenState = false;

                if (stageCount >= requiredCountsPerTarget)
                {
                    if (currentTarget == GripStage.Small)
                        ShowPanelAndWaitForContinue(panel2, ref panel2WaitingForContinue);
                    else if (currentTarget == GripStage.Medium)
                        ShowPanelAndWaitForContinue(panel3, ref panel3WaitingForContinue);
                    else if (currentTarget == GripStage.Full)
                        ShowCompleted();
                }
            }
        }

        // Animation Control
        float delta = pressurePercentage - lastPressure;

        if (handAnimator != null)
        {
            if (prevStage == GripStage.Open && detectedStage != GripStage.Open)
            {
                ResetAllTriggers();
                handAnimator.SetTrigger(currentPressTrigger);
                Debug.Log($"Animation Trigger: {currentPressTrigger}");
            }
            else if (prevStage != GripStage.Open && detectedStage == GripStage.Open)
            {
                ResetAllTriggers();
                handAnimator.SetTrigger(releaseTrigger);
                Debug.Log("Animation Trigger: Release");
            }
            else if (pressurePercentage < 5f && prevStage != GripStage.Open)
            {
                ResetAllTriggers();
                handAnimator.SetTrigger(idleTrigger);
                Debug.Log("Animation Trigger: Idle");
            }
        }

        lastPressure = pressurePercentage;
        UpdateUI();

        // Visual debug line
        Debug.DrawLine(tipPos, midPalmPoint, Color.red);
    }

    // Method to initialize skeleton bones - FIXED VERSION
    private void InitializeSkeletonBones()
    {
        if (handSkeleton == null || !handSkeleton.IsInitialized || handSkeleton.Bones == null)
        {
            skeletonInitialized = false;
            return;
        }

        wristRoot = null;
        palmCenter = null;
        middleTip = null;

        // Log all available bones for debugging
        Debug.Log("Available bones in skeleton:");
        foreach (var bone in handSkeleton.Bones)
        {
            Debug.Log($"Bone ID: {bone.Id}, Name: {bone.Id.ToString()}");
        }

        // Try to find the bones - using only standard bone IDs
        foreach (var bone in handSkeleton.Bones)
        {
            // For older Oculus SDK versions, use these standard bone IDs
            if (bone.Id == OVRSkeleton.BoneId.Hand_WristRoot)
            {
                wristRoot = bone.Transform;
                Debug.Log($"Found WristRoot: {wristRoot.position}");
            }

            // Try Hand_Middle1 for palm
            if (bone.Id == OVRSkeleton.BoneId.Hand_Middle1)
            {
                palmCenter = bone.Transform;
                Debug.Log($"Found Middle1 (Palm): {palmCenter.position}");
            }

            // Try Hand_Middle3 for tip (distal bone)
            if (bone.Id == OVRSkeleton.BoneId.Hand_Middle3)
            {
                middleTip = bone.Transform;
                Debug.Log($"Found Middle3 (Tip): {middleTip.position}");
            }
        }

        // If we didn't find Middle3, try Middle2 as an alternative for tip
        if (middleTip == null)
        {
            foreach (var bone in handSkeleton.Bones)
            {
                if (bone.Id == OVRSkeleton.BoneId.Hand_Middle2)
                {
                    middleTip = bone.Transform;
                    Debug.Log($"Found Middle2 (Alternative Tip): {middleTip.position}");
                    break;
                }
            }
        }

        // If we still don't have a tip, use any bone that contains "Middle" in the name
        if (middleTip == null)
        {
            foreach (var bone in handSkeleton.Bones)
            {
                string boneName = bone.Id.ToString();
                if (boneName.Contains("Middle") && boneName.Contains("Tip"))
                {
                    middleTip = bone.Transform;
                    Debug.Log($"Found Middle Tip by name: {boneName}");
                    break;
                }
            }
        }

        skeletonInitialized = (wristRoot != null && palmCenter != null && middleTip != null);

        if (skeletonInitialized)
        {
            Debug.Log("Skeleton bones initialized successfully!");
        }
        else
        {
            Debug.LogWarning($"Failed to initialize skeleton bones. Wrist: {wristRoot != null}, Palm: {palmCenter != null}, Tip: {middleTip != null}");
        }
    }

    // Alternative: Try a different approach - use index finger if middle finger doesn't work
    private bool TryAlternativeBones()
    {
        Debug.Log("Trying alternative bones...");

        wristRoot = null;
        palmCenter = null;
        middleTip = null;

        foreach (var bone in handSkeleton.Bones)
        {
            // Wrist
            if (bone.Id == OVRSkeleton.BoneId.Hand_WristRoot)
            {
                wristRoot = bone.Transform;
            }

            // Try using Index1 for palm reference
            if (bone.Id == OVRSkeleton.BoneId.Hand_Index1)
            {
                palmCenter = bone.Transform;
            }

            // Try using Index3 for tip
            if (bone.Id == OVRSkeleton.BoneId.Hand_Index3)
            {
                middleTip = bone.Transform;
            }
        }

        bool success = (wristRoot != null && palmCenter != null && middleTip != null);
        if (success)
        {
            Debug.Log("Using alternative bones (Index finger)");
        }
        return success;
    }

    private void ShowPanelAndWaitForContinue(GameObject panel, ref bool waitingFlag)
    {
        if (panel != null)
        {
            panel.SetActive(true);
            waitingFlag = true;
            isPausedForContinue = true;
            Debug.Log($"Panel shown. Waiting for continue button...");
        }
    }

    public void OnContinueToggle(bool isOn)
    {
        if (!isOn) return;
        OnContinueButtonClicked();
    }

    public void OnContinueButtonClicked()
    {
        UnityEngine.UI.Toggle t =
            UnityEngine.EventSystems.EventSystem.current
            ?.currentSelectedGameObject
            ?.GetComponent<UnityEngine.UI.Toggle>();

        if (t != null)
            t.isOn = false;

        if (panel1WaitingForContinue && panel1 != null)
        {
            panel1.SetActive(false);
            panel1WaitingForContinue = false;
            Debug.Log("Continuing to Small stage (1cm / 1.25 kgf)");
        }
        else if (panel2WaitingForContinue && panel2 != null)
        {
            panel2.SetActive(false);
            panel2WaitingForContinue = false;
            Debug.Log("Continuing to Medium stage (2cm / 2.5 kgf)");
        }
        else if (panel3WaitingForContinue && panel3 != null)
        {
            panel3.SetActive(false);
            panel3WaitingForContinue = false;
            Debug.Log("Continuing to Full stage (4cm / 5 kgf)");
        }

        if (stageCount >= requiredCountsPerTarget)
        {
            targetStageIndex++;
            stageCount = 0;
            canCount = true;
            wasInOpenState = true;
            lastCountedStage = GripStage.Open;

            if (targetStageIndex == 1)
            {
                ignoredTransitions = 0;
                stage1CountingStarted = false;
            }

            if (targetStageIndex < targetOrder.Length)
            {
                currentPressTrigger = GetPressTriggerForStage(targetOrder[targetStageIndex]);
                Debug.Log($"Moving to next stage: {targetOrder[targetStageIndex]}");
            }
        }

        isPausedForContinue = false;
    }

    private void ShowCompleted()
    {
        if (Completed != null)
        {
            Completed.SetActive(true);
            isPausedForContinue = true;
        }
    }

    // Method for Finish toggle in Completed panel
    public void OnFinishToggle(bool isOn)
    {
        if (!isOn) return;

        Debug.Log("Finish toggle clicked. Hiding Completed panel and showing Control-Home Menu.");

        // Hide the Completed panel
        if (Completed != null)
        {
            Completed.SetActive(false);
        }

        // Show the Control-Home Menu panel
        if (ControlHomeMenu != null)
        {
            ControlHomeMenu.SetActive(true);
        }

        // Reset the toggle state
        UnityEngine.UI.Toggle t =
            UnityEngine.EventSystems.EventSystem.current
            ?.currentSelectedGameObject
            ?.GetComponent<UnityEngine.UI.Toggle>();

        if (t != null)
            t.isOn = false;
    }

    // Method for Home toggle in Control-Home Menu panel
    public void OnHomeToggle(bool isOn)
    {
        if (!isOn) return;

        Debug.Log("Home button clicked. Returning to welcome panel.");

        // Hide the Control-Home Menu panel
        if (ControlHomeMenu != null)
        {
            ControlHomeMenu.SetActive(false);
        }

        // Reset the training
        ResetTraining();

        // Reset UIFlowController to show welcome panel
        if (uiFlowController != null)
        {
            ResetUIFlowToWelcome();
        }

        // Reset the toggle state
        UnityEngine.UI.Toggle t =
            UnityEngine.EventSystems.EventSystem.current
            ?.currentSelectedGameObject
            ?.GetComponent<UnityEngine.UI.Toggle>();

        if (t != null)
            t.isOn = false;
    }

    // Helper method to reset UIFlowController to welcome state
    private void ResetUIFlowToWelcome()
    {
        if (uiFlowController == null) return;

        // Hide all panels from HandPressureMeter
        if (panel1 != null) panel1.SetActive(false);
        if (panel2 != null) panel2.SetActive(false);
        if (panel3 != null) panel3.SetActive(false);
        if (Completed != null) Completed.SetActive(false);
        if (ControlHomeMenu != null) ControlHomeMenu.SetActive(false);

        // Hide training objects
        if (uiFlowController.handGripper != null) uiFlowController.handGripper.SetActive(false);
        if (uiFlowController.table != null) uiFlowController.table.SetActive(false);
        if (uiFlowController.countPanel != null) uiFlowController.countPanel.SetActive(false);

        // Stop any hints
        if (uiFlowController.arrowHint != null) uiFlowController.arrowHint.SetActive(false);

        // Show welcome panel and start the sequence again
        if (uiFlowController.welcomePanel != null)
        {
            uiFlowController.welcomePanel.SetActive(true);
        }

        // Hide other panels
        if (uiFlowController.descriptPanel != null) uiFlowController.descriptPanel.SetActive(false);
        if (uiFlowController.imagePanel != null) uiFlowController.imagePanel.SetActive(false);

        // Reset UIFlowController state
        uiFlowController.StopAllCoroutines();
        uiFlowController.StartCoroutine(uiFlowController.WelcomeSequence());
    }

    private void UpdateUI()
    {
        if (targetStageIndex < targetOrder.Length)
        {
            GripStage currentTarget = targetOrder[targetStageIndex];

            string detectedName = detectedStage switch
            {
                GripStage.Open => "Open",
                _ => currentTarget switch
                {
                    GripStage.Small => "Small",
                    GripStage.Medium => "Medium",
                    GripStage.Full => "Full",
                    _ => "Unknown"
                }
            };

            detectedName = detectedStage == GripStage.Open ? "Open" : $"{detectedName} ({GetStageDisplacement(currentTarget)})";

            statusText.text = $"Status: {detectedName}";

            if (currentTarget == GripStage.Small && !stage1CountingStarted)
            {
                int remainingToIgnore = Mathf.Max(0, ignoreFirstTransitions - ignoredTransitions);
            }
            else
            {
                countText.text = $"Progress: {stageCount}/{requiredCountsPerTarget}";
            }
        }
        else
        {
            string detectedName = detectedStage switch
            {
                GripStage.Open => "Open (0cm)",
                GripStage.Small => "Small (1cm)",
                GripStage.Medium => "Medium (2cm)",
                GripStage.Full => "Full (4cm)",
                _ => "Unknown"
            };

            statusText.text = $"Status: {detectedName}";
            countText.text = "";
            completedText.text = "Completed!";
        }
    }

    private string GetStageDisplacement(GripStage stage)
    {
        return stage switch
        {
            GripStage.Small => "1cm",
            GripStage.Medium => "2cm",
            GripStage.Full => "4cm",
            _ => "0cm"
        };
    }

    private string GetPressTriggerForStage(GripStage stage)
    {
        return stage switch
        {
            GripStage.Small => smallPressTrigger,
            GripStage.Medium => mediumPressTrigger,
            GripStage.Full => fullPressTrigger,
            _ => smallPressTrigger
        };
    }

    private void ResetAllTriggers()
    {
        if (handAnimator == null) return;

        handAnimator.ResetTrigger(idleTrigger);
        handAnimator.ResetTrigger(releaseTrigger);
        handAnimator.ResetTrigger(smallPressTrigger);
        handAnimator.ResetTrigger(mediumPressTrigger);
        handAnimator.ResetTrigger(fullPressTrigger);
    }

    public void ResetTraining()
    {
        targetStageIndex = 0;
        stageCount = 0;
        ignoredTransitions = 0;
        stage1CountingStarted = false;
        panel1WaitingForContinue = false;
        panel2WaitingForContinue = false;
        panel3WaitingForContinue = false;
        isPausedForContinue = false;
        lastCountedStage = GripStage.Open;
        timeSinceLastCount = 0f;
        isActive = false;
        selectedKgForce = KgForce.None;
        skeletonInitialized = false;

        if (panel1 != null) panel1.SetActive(false);
        if (panel2 != null) panel2.SetActive(false);
        if (panel3 != null) panel3.SetActive(false);
        if (Completed != null) Completed.SetActive(false);
        if (ControlHomeMenu != null) ControlHomeMenu.SetActive(false);

        if (controlsValueSetupPanel != null) controlsValueSetupPanel.SetActive(false);

        if (kgf5Toggle != null)
        {
            kgf5Toggle.isOn = false;
            kgf5Toggle.gameObject.SetActive(false);
        }

        if (kgf10Toggle != null)
        {
            kgf10Toggle.isOn = false;
            kgf10Toggle.gameObject.SetActive(false);
        }

        if (kgf20Toggle != null)
        {
            kgf20Toggle.isOn = false;
            kgf20Toggle.gameObject.SetActive(false);
        }

        // Reset animation speed to normal
        if (handAnimator != null)
        {
            handAnimator.speed = normalAnimationSpeed;
        }

        if (targetStageIndex < targetOrder.Length)
        {
            currentPressTrigger = GetPressTriggerForStage(targetOrder[targetStageIndex]);
        }

        UpdateUI();
    }
}
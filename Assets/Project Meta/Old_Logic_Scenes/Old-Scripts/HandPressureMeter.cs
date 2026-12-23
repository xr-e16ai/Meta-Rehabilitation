using UnityEngine;
using TMPro;
using System.Collections;

public class HandPressureMeter : MonoBehaviour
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
    public GameObject ControlHomeMenu; // NEW: Home menu panel

    [Header("Controls-Value Setup Panel")]
    public GameObject controlsValueSetupPanel;
    public UnityEngine.UI.Toggle kgf5Toggle;
    public UnityEngine.UI.Toggle kgf10Toggle;
    public UnityEngine.UI.Toggle kgf20Toggle;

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
        if (ControlHomeMenu != null) ControlHomeMenu.SetActive(false); // NEW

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

    // NEW: Method for 20kgf selection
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

        if (targetHand == null || !targetHand.IsTracked)
        {
            pressureText.text = "Hand Not Tracked";
            return;
        }

        prevStage = detectedStage;

        float index = targetHand.GetFingerPinchStrength(OVRHand.HandFinger.Index);
        float middle = targetHand.GetFingerPinchStrength(OVRHand.HandFinger.Middle);
        float ring = targetHand.GetFingerPinchStrength(OVRHand.HandFinger.Ring);
        float pinky = targetHand.GetFingerPinchStrength(OVRHand.HandFinger.Pinky);

        float avgCurl = (index + middle + ring + pinky) / 4f;
        float pressurePercentage = avgCurl * maxPressureValue;

        if (targetStageIndex < targetOrder.Length)
        {
            GripStage currentTarget = targetOrder[targetStageIndex];

            if (currentTarget == GripStage.Small)
            {
                if (pressurePercentage <= 3.5f)
                    detectedStage = GripStage.Open;
                else if (pressurePercentage <= 30f)
                    detectedStage = GripStage.Small;
                else
                    detectedStage = GripStage.Open;
            }
            else if (currentTarget == GripStage.Medium)
            {
                if (pressurePercentage <= 3.5f)
                    detectedStage = GripStage.Open;
                else if (pressurePercentage > 3.5f && pressurePercentage <= 30f)
                    detectedStage = GripStage.Open;
                else if (pressurePercentage <= 60f)
                    detectedStage = GripStage.Medium;
                else
                    detectedStage = GripStage.Open;
            }
            else if (currentTarget == GripStage.Full)
            {
                if (pressurePercentage <= 3.5f)
                    detectedStage = GripStage.Open;
                else if (pressurePercentage > 3.5f && pressurePercentage <= 60f)
                    detectedStage = GripStage.Open;
                else
                    detectedStage = GripStage.Full;
            }
        }
        else
        {
            if (pressurePercentage <= 3.5f) detectedStage = GripStage.Open;
            else if (pressurePercentage <= 30f) detectedStage = GripStage.Small;
            else if (pressurePercentage <= 60f) detectedStage = GripStage.Medium;
            else detectedStage = GripStage.Full;
        }

        string forceText = detectedStage switch
        {
            GripStage.Open => "0.00 kgf",
            GripStage.Small => "1.25 kgf",
            GripStage.Medium => "2.50 kgf",
            GripStage.Full => "5.00 kgf",
            _ => "0.00 kgf"
        };

        // Show current kgf mode in pressure text
        string kgModeText = selectedKgForce switch
        {
            KgForce.FiveKg => " (5kgf Mode)",
            KgForce.TenKg => " (10kgf Mode)",
            KgForce.TwentyKg => " (20kgf Mode)",
            _ => ""
        };
        pressureText.text = $"Force: {forceText}{kgModeText}";

        if (targetStageIndex < targetOrder.Length)
        {
            GripStage currentTarget = targetOrder[targetStageIndex];

            if (detectedStage == GripStage.Open)
            {
                wasInOpenState = true;
                canCount = true;
            }

            if (canCount && wasInOpenState && detectedStage == currentTarget &&
                timeSinceLastCount >= minTimeBetweenCounts &&
                lastCountedStage != currentTarget)
            {
                if (currentTarget == GripStage.Small)
                {
                    if (ignoredTransitions < ignoreFirstTransitions)
                    {
                        ignoredTransitions++;
                        Debug.Log($"Stage 1: Ignored transition {ignoredTransitions}/{ignoreFirstTransitions}");

                        canCount = false;
                        wasInOpenState = false;
                        lastCountedStage = currentTarget;
                        timeSinceLastCount = 0f;

                        lastPressure = pressurePercentage;
                        UpdateUI();
                        return;
                    }
                    else if (!stage1CountingStarted)
                    {
                        stage1CountingStarted = true;
                        stageCount = 1;
                        Debug.Log($"Stage 1: Started counting. Count: {stageCount}");
                        lastCountedStage = currentTarget;
                        timeSinceLastCount = 0f;
                    }
                    else
                    {
                        stageCount++;
                        lastCountedStage = currentTarget;
                        timeSinceLastCount = 0f;
                    }
                }
                else
                {
                    stageCount++;
                    lastCountedStage = currentTarget;
                    timeSinceLastCount = 0f;
                }

                canCount = false;
                wasInOpenState = false;

                if (stageCount >= requiredCountsPerTarget)
                {
                    if (currentTarget == GripStage.Small && !panel2WaitingForContinue && panel2 != null)
                    {
                        ShowPanelAndWaitForContinue(panel2, ref panel2WaitingForContinue);
                    }
                    else if (currentTarget == GripStage.Medium && !panel3WaitingForContinue && panel3 != null)
                    {
                        ShowPanelAndWaitForContinue(panel3, ref panel3WaitingForContinue);
                    }
                    else if (currentTarget == GripStage.Full)
                    {
                        ShowCompleted();
                    }
                }
            }

            if (detectedStage == GripStage.Open)
            {
                lastCountedStage = GripStage.Open;
            }
        }

        float delta = pressurePercentage - lastPressure;

        if (targetStageIndex < targetOrder.Length)
        {
            GripStage currentTarget = targetOrder[targetStageIndex];

            if (prevStage == GripStage.Open && detectedStage == currentTarget)
            {
                if (handAnimator != null && !string.IsNullOrEmpty(currentPressTrigger))
                {
                    ResetAllTriggers();
                    handAnimator.SetTrigger(currentPressTrigger);
                }
            }
            else if (prevStage == currentTarget && detectedStage == GripStage.Open)
            {
                if (handAnimator != null)
                {
                    ResetAllTriggers();
                    handAnimator.SetTrigger(releaseTrigger);
                }
            }
            else if (detectedStage == GripStage.Open && pressurePercentage < 5f)
            {
                if (handAnimator != null)
                {
                    ResetAllTriggers();
                    handAnimator.SetTrigger(idleTrigger);
                }
            }
        }
        else
        {
            if (delta > 2f && handAnimator != null)
            {
                ResetAllTriggers();
                handAnimator.SetTrigger(smallPressTrigger);
            }
            else if (delta < -2f && handAnimator != null)
            {
                ResetAllTriggers();
                handAnimator.SetTrigger(releaseTrigger);
            }
            else if (pressurePercentage < 5f && handAnimator != null)
            {
                ResetAllTriggers();
                handAnimator.SetTrigger(idleTrigger);
            }
        }

        lastPressure = pressurePercentage;
        UpdateUI();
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

    // NEW: Method for Finish toggle in Completed panel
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

    // NEW: Method for Home toggle in Control-Home Menu panel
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
            // We need to add a ResetToWelcome method to UIFlowController
            // For now, we'll manually reset the state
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

    // NEW: Helper method to reset UIFlowController to welcome state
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

            // REMOVED: Speed info from status text
            statusText.text = $"Status: {detectedName}";

            if (currentTarget == GripStage.Small && !stage1CountingStarted)
            {
                int remainingToIgnore = Mathf.Max(0, ignoreFirstTransitions - ignoredTransitions);
                // Optional: You can show warm-up text here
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

            // REMOVED: Speed info from status text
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

        if (panel1 != null) panel1.SetActive(false);
        if (panel2 != null) panel2.SetActive(false);
        if (panel3 != null) panel3.SetActive(false);
        if (Completed != null) Completed.SetActive(false);
        if (ControlHomeMenu != null) ControlHomeMenu.SetActive(false); // NEW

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
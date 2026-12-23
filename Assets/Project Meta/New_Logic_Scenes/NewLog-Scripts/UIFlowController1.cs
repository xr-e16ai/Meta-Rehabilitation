using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class UIFlowController1 : MonoBehaviour
{
    // ================= PANELS =================
    [Header("Panels")]
    public GameObject welcomePanel;
    public GameObject descriptPanel;
    public GameObject imagePanel;
    public GameObject countPanel;

    // ================= LOGIN PANELS =================
    [Header("Login Panels")]
    public GameObject loginScreenPanel;      // Main login screen with two options
    public GameObject signupPanel;           // New user signup panel
    public GameObject existingPanel;         // Existing user login panel
    public GameObject signupSuccessPanel;    // Signup success panel
    public GameObject loginSuccessPanel;     // Login success panel

    // ================= LOGIN UI ELEMENTS =================
    [Header("Login UI Elements")]
    public Toggle signupToggle;               // on loginScreenPanel: "Signup for new user"
    public Toggle existingToggle;              // on loginScreenPanel: "Existing user login"
    public TMP_InputField signupInputField;    // on signupPanel: "Type your name"
    public Toggle signupSubmitToggle;          // on signupPanel: "Click to Signup"
    public Toggle signupBackToggle;            // on signupPanel: Back button
    public TMP_InputField existingInputField;  // on existingPanel: "Type your name"
    public TMP_Dropdown existingDropdown;      // on existingPanel: dropdown of saved users
    public Toggle existingSubmitToggle;        // on existingPanel: "Click to Login"
    public Toggle existingBackToggle;          // on existingPanel: Back button
    public Toggle signupContinueToggle;        // on signupSuccessPanel: "Continue"
    public Toggle loginContinueToggle;         // on loginSuccessPanel: "Continue"
    public TMP_Text signupSuccessGreeting;     // e.g., "Hi John!"
    public TMP_Text loginSuccessGreeting;      // e.g., "Hi John!"

    // ================= SUCCESS PANELS AUDIO/ANIMATION =================
    [Header("Success Panels Audio/Animation")]
    public CanvasGroup signupSuccessTextGroup;   // The CanvasGroup containing the success message text
    public AudioClip signupSuccessAudioClip;     // "You are successfully created your Login username"
    public CanvasGroup loginSuccessTextGroup;    // The CanvasGroup for login success text
    public AudioClip loginSuccessAudioClip;      // "You are successfully logged in with your username"

    // ================= CONTINUE BUTTON INSTRUCTION =================
    [Header("Continue Button Instruction")]
    public GameObject continueInstructionHand;   // Hand+controller model for continue button
    public Animator continueInstructionAnimator;
    public string continueInstructionAnimState = "InstructionLoop"; // looping animation
    public AudioSource continueInstructionAudioSource;
    public AudioClip continueInstructionAudioClip; // "Click the continue button using controller"

    // ================= VALUE SETUP PANEL INTRO =================
    [Header("Value Setup Panel Intro")]
    public CanvasGroup valueSetupText;          // The text "Choose among one of the 3 levels..."
    public AudioClip valueSetupAudioClip;       // Audio that plays with that text

    // ================= PINCH INSTRUCTION HAND =================
    [Header("Pinch Instruction Hand")]
    public GameObject pinchInstructionHand;     // The hand model for pinch instruction
    public Animator pinchInstructionAnimator;   // Its animator
    public string pinchAnimationName = "PinchLoop"; // Animation state name
    public AudioSource pinchAudioSource;        // Audio source for the pinch instruction
    public AudioClip pinchAudioClip;            // Audio clip "Choose your level with hand pinch animation"

    // ================= TEMPORARY GRIP HAND =================
    [Header("Temporary Grip Hand")]
    public GameObject temporaryGripHand;        // Hand+grip model that appears after start panel Continue
    public Animator temporaryGripAnimator;      // Its animator
    public string temporaryGripAnimState = "GripLoop"; // Animation state (should loop)
    public AudioSource temporaryGripAudioSource; // Audio source
    public AudioClip temporaryGripAudioClip;    // Audio clip "Hold your virtual (Digital) gripper in the hand"

    // ================= HAND DISTANCE METER =================
    [Header("Hand Distance Meter")]
    public HandDistanceMeter handDistanceMeter;

    // ================= WELCOME PANEL =================
    [Header("Welcome Panel")]
    public CanvasGroup[] welcomeTexts;
    public AudioClip[] welcomeClips;
    public Toggle welcomeContinueBtnToggle;
    public Toggle welcomeSkipBtnToggle;

    // ================= DESCRIPT PANEL =================
    [Header("Descript Panel")]
    public CanvasGroup[] descriptTexts;
    public AudioClip[] descriptClips;
    public Toggle descriptContinueBtnToggle;
    public Toggle descriptSkipBtnToggle;

    // ================= IMAGE PANEL =================
    [Header("Image Panel")]
    public CanvasGroup imageHeading;
    public AudioClip imageHeadingClip;
    public CanvasGroup[] imageGroups;
    public AudioClip[] imageClips;
    public Toggle nextButtonToggle;   // Continue button for image panel

    // ================= TRAINING OBJECTS =================
    [Header("Training Objects")]
    public GameObject handGripper;
    public GameObject table;

    // ================= AUDIO =================
    [Header("Audio")]
    public AudioSource audioSource;

    // ================= PINCH HINT =================
    [Header("Pinch Hint")]
    public GameObject arrowHint;
    public Animator arrowAnimator;
    public AudioClip pinchHintClip;
    public AudioSource hintAudioSource;

    // ================= INSTRUCTION HAND =================
    [Header("Instruction Hand Animation")]
    public GameObject instructionHandObject;
    public Animator instructionHandAnimator;
    public string instructionTriggerName = "PlayInstruction";

    // ================= TIMING =================
    [Header("Timing")]
    public float fadeDuration = 0.5f;
    public float waitBetween = 0.4f;

    // ================= REPORT BUTTON =================
    [Header("Report")]
    public GameObject viewReportButton;   // Drag your "View Report" button here (Toggle)

    // ================= REPORT PANEL =================
    [Header("Report Panel")]
    public GameObject reportPanel;             // The report UI panel
    public Button reportBackButton;            // Back button on the report panel (standard Button)

    // ================= ADDITIONAL UI ELEMENTS =================
    [Header("Additional UI Elements (to hide/show with report)")]
    public GameObject[] additionalUIElements;  // Drag any extra UI (Start panels, Completed panels, etc.)

    private Coroutine currentSequenceCoroutine;
    private bool canProceedToNextPanel = false;
    private bool isSequencePlaying = false;

    // ================= USER MANAGEMENT =================
    private List<string> userList = new List<string>();
    private const string USER_LIST_KEY = "UserList";

    // ================= INSTRUCTION FLAGS =================
    private bool hasPlayedPinchInstruction = false; // Pinch hand appears only once
    // hasPlayedTemporaryGrip flag removed – now plays every time

    // ================= REPORT STATE MANAGEMENT =================
    private bool wasWelcomePanelActive;
    private bool wasDescriptPanelActive;
    private bool wasImagePanelActive;
    private bool wasCountPanelActive;
    private bool wasValueSetupPanelActive;      // For the panel inside HandDistanceMeter
    private bool isReportShowing = false;

    // ================= ENHANCED REPORT STATE =================
    private bool wasPinchInstructionActive;
    private bool wasTemporaryGripActive;
    private bool wasHintActive;
    private AudioClip savedAudioClip;
    private float savedAudioTime;
    private bool wasAudioPlaying;
    private bool wasSequencePlaying;            // to resume interrupted sequence

    // ================= ADDITIONAL UI STATES =================
    private List<bool> savedAdditionalStates = new List<bool>();

    // ================= LOGIN / EXERCISE STATE =================
    private bool isLoggedIn = false;             // true after successful login/signup
    private bool isExerciseActive = false;       // true during training (after selecting kgf)

    void Start()
    {
        LoadUserList();
        InitializeUI();
        ShowLoginScreen(); // Start with login screen
    }

    void InitializeUI()
    {
        // Hide all main panels initially
        welcomePanel.SetActive(false);
        descriptPanel.SetActive(false);
        imagePanel.SetActive(false);
        countPanel.SetActive(false);
        loginScreenPanel.SetActive(false);
        signupPanel.SetActive(false);
        existingPanel.SetActive(false);
        signupSuccessPanel.SetActive(false);
        loginSuccessPanel.SetActive(false);

        // Hide toggle buttons
        if (welcomeContinueBtnToggle) welcomeContinueBtnToggle.gameObject.SetActive(false);
        if (descriptContinueBtnToggle) descriptContinueBtnToggle.gameObject.SetActive(false);
        if (nextButtonToggle) nextButtonToggle.gameObject.SetActive(false);

        // Hide report button initially (only appears after login)
        if (viewReportButton) viewReportButton.SetActive(false);

        // Hide report panel initially
        if (reportPanel) reportPanel.SetActive(false);

        if (instructionHandObject) instructionHandObject.SetActive(false);
        if (handGripper) handGripper.SetActive(false);
        if (table) table.SetActive(false);

        // Hide value setup text and instruction hands initially
        if (valueSetupText) valueSetupText.gameObject.SetActive(false);
        if (pinchInstructionHand) pinchInstructionHand.SetActive(false);
        if (temporaryGripHand) temporaryGripHand.SetActive(false);

        HideAll(welcomeTexts);
        HideAll(descriptTexts);
        HideAll(imageGroups);

        if (imageHeading)
            imageHeading.gameObject.SetActive(false);

        StopHint();

        // Setup login button listeners
        if (signupToggle) signupToggle.onValueChanged.AddListener(OnSignupToggle);
        if (existingToggle) existingToggle.onValueChanged.AddListener(OnExistingToggle);
        if (signupSubmitToggle) signupSubmitToggle.onValueChanged.AddListener(OnSignupSubmit);
        if (existingSubmitToggle) existingSubmitToggle.onValueChanged.AddListener(OnExistingSubmit);
        // Back button listeners
        if (signupBackToggle) signupBackToggle.onValueChanged.AddListener(OnSignupBack);
        if (existingBackToggle) existingBackToggle.onValueChanged.AddListener(OnExistingBack);
        // Continue button listeners
        if (signupContinueToggle) signupContinueToggle.onValueChanged.AddListener(OnSignupContinue);
        if (loginContinueToggle) loginContinueToggle.onValueChanged.AddListener(OnLoginContinue);

        // Ensure continue toggles are initially hidden (they will be shown by coroutines)
        if (signupContinueToggle) signupContinueToggle.gameObject.SetActive(false);
        if (loginContinueToggle) loginContinueToggle.gameObject.SetActive(false);

        // ===== Report button listener (Toggle) =====
        if (viewReportButton != null)
        {
            Toggle reportToggle = viewReportButton.GetComponent<Toggle>();
            if (reportToggle) reportToggle.onValueChanged.AddListener(OnViewReportToggle);
        }

        // ===== Report back button listener (Button) =====
        if (reportBackButton != null)
        {
            reportBackButton.onClick.AddListener(OnReportBackClicked);
        }
    }

    // ================= LOGIN METHODS =================
    void LoadUserList()
    {
        string saved = PlayerPrefs.GetString(USER_LIST_KEY, "");
        if (!string.IsNullOrEmpty(saved))
            userList = saved.Split(',').ToList();
        else
            userList = new List<string>();
    }

    void SaveUserList()
    {
        string joined = string.Join(",", userList);
        PlayerPrefs.SetString(USER_LIST_KEY, joined);
        PlayerPrefs.Save();
    }

    void ShowLoginScreen()
    {
        loginScreenPanel.SetActive(true);
        signupPanel.SetActive(false);
        existingPanel.SetActive(false);
        signupSuccessPanel.SetActive(false);
        loginSuccessPanel.SetActive(false);
        // Reset toggles
        if (signupToggle) signupToggle.isOn = false;
        if (existingToggle) existingToggle.isOn = false;
    }

    // Called when "Signup for new user" toggle is clicked
    public void OnSignupToggle(bool isOn)
    {
        if (!isOn) return;
        loginScreenPanel.SetActive(false);
        signupPanel.SetActive(true);
        existingPanel.SetActive(false);
        signupSuccessPanel.SetActive(false);
        loginSuccessPanel.SetActive(false);
        if (signupInputField) signupInputField.text = "";
        if (signupSubmitToggle) signupSubmitToggle.isOn = false;
    }

    // Called when "Existing user login" toggle is clicked
    public void OnExistingToggle(bool isOn)
    {
        if (!isOn) return;
        loginScreenPanel.SetActive(false);
        signupPanel.SetActive(false);
        existingPanel.SetActive(true);
        signupSuccessPanel.SetActive(false);
        loginSuccessPanel.SetActive(false);
        if (existingInputField) existingInputField.text = "";
        if (existingDropdown)
        {
            existingDropdown.ClearOptions();
            // Create a list with a placeholder first, then the actual user names
            List<string> options = new List<string> { "Select User" };
            options.AddRange(userList);
            existingDropdown.AddOptions(options);
            // Set selected index to 0 (the placeholder)
            existingDropdown.value = 0;
            existingDropdown.onValueChanged.RemoveAllListeners();
            existingDropdown.onValueChanged.AddListener(OnExistingDropdownValueChanged);
        }
        if (existingSubmitToggle) existingSubmitToggle.isOn = false;
    }

    // Called when dropdown selection changes
    private void OnExistingDropdownValueChanged(int index)
    {
        // Index 0 is the placeholder, so ignore it for filling the input field
        if (index > 0)
        {
            existingInputField.text = existingDropdown.options[index].text;
        }
        else
        {
            // Placeholder selected: clear input field
            existingInputField.text = "";
        }
    }

    // Called when "Click to Signup" toggle is clicked on signup panel
    public void OnSignupSubmit(bool isOn)
    {
        if (!isOn) return;

        string username = signupInputField.text.Trim();
        if (string.IsNullOrEmpty(username))
        {
            Debug.LogWarning("Username cannot be empty");
            signupSubmitToggle.isOn = false;
            return;
        }

        if (userList.Contains(username))
        {
            Debug.LogWarning("Username already exists. Please login as existing.");
            signupSubmitToggle.isOn = false;
            return;
        }

        userList.Add(username);
        SaveUserList();
        PlayerPrefs.SetString("CurrentUser", username);
        PlayerPrefs.Save();

        // Show signup success panel with sequence
        ShowSignupSuccess(username);
    }

    // Called when "Click to Login" toggle is clicked on existing panel
    public void OnExistingSubmit(bool isOn)
    {
        if (!isOn) return;

        string username = existingInputField.text.Trim();
        // If input is empty, try to get the selected dropdown value (if it's not the placeholder)
        if (string.IsNullOrEmpty(username) && existingDropdown.value > 0)
        {
            username = existingDropdown.options[existingDropdown.value].text;
        }

        if (string.IsNullOrEmpty(username) || !userList.Contains(username))
        {
            Debug.LogWarning("Invalid username");
            existingSubmitToggle.isOn = false;
            return;
        }

        PlayerPrefs.SetString("CurrentUser", username);
        PlayerPrefs.Save();

        // Show login success panel with sequence
        ShowLoginSuccess(username);
    }

    // Show signup success panel with greeting and start sequence
    void ShowSignupSuccess(string username)
    {
        signupPanel.SetActive(false);
        signupSuccessPanel.SetActive(true);
        if (signupSuccessGreeting != null)
            signupSuccessGreeting.text = "Hi " + username + "!";
        if (signupContinueToggle)
        {
            signupContinueToggle.gameObject.SetActive(false); // hidden initially
            signupContinueToggle.isOn = false;
        }

        // Start the signup success sequence
        StartCoroutine(SignupSuccessSequence());
    }

    // Show login success panel with greeting and start sequence
    void ShowLoginSuccess(string username)
    {
        existingPanel.SetActive(false);
        loginSuccessPanel.SetActive(true);
        if (loginSuccessGreeting != null)
            loginSuccessGreeting.text = "Hi " + username + "!";
        if (loginContinueToggle)
        {
            loginContinueToggle.gameObject.SetActive(false); // hidden initially
            loginContinueToggle.isOn = false;
        }

        // Start the login success sequence
        StartCoroutine(LoginSuccessSequence());
    }

    // ================= SUCCESS PANEL SEQUENCES =================
    IEnumerator SignupSuccessSequence()
    {
        // Ensure continue instruction hand is hidden at start
        if (continueInstructionHand != null)
            continueInstructionHand.SetActive(false);

        // Fade in the text while playing audio
        if (signupSuccessTextGroup != null && signupSuccessAudioClip != null)
        {
            signupSuccessTextGroup.gameObject.SetActive(true);
            yield return FadeIn(signupSuccessTextGroup);
            if (audioSource != null)
            {
                audioSource.PlayOneShot(signupSuccessAudioClip);
                yield return new WaitForSeconds(signupSuccessAudioClip.length);
            }
        }
        else
        {
            yield return new WaitForSeconds(1f); // fallback
        }

        // Show continue button and play hand+controller instruction
        if (signupContinueToggle != null)
        {
            signupContinueToggle.gameObject.SetActive(true);
            // Play instruction hand animation and audio
            if (continueInstructionHand != null)
            {
                continueInstructionHand.SetActive(true);
                if (continueInstructionAnimator != null && !string.IsNullOrEmpty(continueInstructionAnimState))
                    continueInstructionAnimator.Play(continueInstructionAnimState, 0, 0f);
                if (continueInstructionAudioSource != null && continueInstructionAudioClip != null)
                {
                    continueInstructionAudioSource.clip = continueInstructionAudioClip;
                    continueInstructionAudioSource.loop = true; // loop while waiting for click
                    continueInstructionAudioSource.Play();
                }
            }
        }
    }

    IEnumerator LoginSuccessSequence()
    {
        // Ensure continue instruction hand is hidden at start
        if (continueInstructionHand != null)
            continueInstructionHand.SetActive(false);

        // Fade in the text while playing audio
        if (loginSuccessTextGroup != null && loginSuccessAudioClip != null)
        {
            loginSuccessTextGroup.gameObject.SetActive(true);
            yield return FadeIn(loginSuccessTextGroup);
            if (audioSource != null)
            {
                audioSource.PlayOneShot(loginSuccessAudioClip);
                yield return new WaitForSeconds(loginSuccessAudioClip.length);
            }
        }
        else
        {
            yield return new WaitForSeconds(1f); // fallback
        }

        // Show continue button and play hand+controller instruction
        if (loginContinueToggle != null)
        {
            loginContinueToggle.gameObject.SetActive(true);
            // Play instruction hand animation and audio
            if (continueInstructionHand != null)
            {
                continueInstructionHand.SetActive(true);
                if (continueInstructionAnimator != null && !string.IsNullOrEmpty(continueInstructionAnimState))
                    continueInstructionAnimator.Play(continueInstructionAnimState, 0, 0f);
                if (continueInstructionAudioSource != null && continueInstructionAudioClip != null)
                {
                    continueInstructionAudioSource.clip = continueInstructionAudioClip;
                    continueInstructionAudioSource.loop = true; // loop while waiting for click
                    continueInstructionAudioSource.Play();
                }
            }
        }
    }

    // Called when continue button on signup success panel is clicked
    public void OnSignupContinue(bool isOn)
    {
        if (!isOn) return;

        // Hide instruction hand and stop audio
        if (continueInstructionHand != null)
        {
            continueInstructionHand.SetActive(false);
            if (continueInstructionAudioSource != null)
                continueInstructionAudioSource.Stop();
        }

        signupSuccessPanel.SetActive(false);

        // Enable report button now that user is logged in
        isLoggedIn = true;
        UpdateReportButtonVisibility();

        StartWelcomeSequence();
        if (signupContinueToggle) signupContinueToggle.isOn = false;
    }

    // Called when continue button on login success panel is clicked
    public void OnLoginContinue(bool isOn)
    {
        if (!isOn) return;

        // Hide instruction hand and stop audio
        if (continueInstructionHand != null)
        {
            continueInstructionHand.SetActive(false);
            if (continueInstructionAudioSource != null)
                continueInstructionAudioSource.Stop();
        }

        loginSuccessPanel.SetActive(false);

        // Enable report button now that user is logged in
        isLoggedIn = true;
        UpdateReportButtonVisibility();

        StartWelcomeSequence();
        if (loginContinueToggle) loginContinueToggle.isOn = false;
    }

    // Called when back button on signup panel is clicked
    public void OnSignupBack(bool isOn)
    {
        if (!isOn) return;
        ShowLoginScreen();
        if (signupBackToggle) signupBackToggle.isOn = false;
    }

    // Called when back button on existing panel is clicked
    public void OnExistingBack(bool isOn)
    {
        if (!isOn) return;
        ShowLoginScreen();
        if (existingBackToggle) existingBackToggle.isOn = false;
    }

    // ================= EXISTING SEQUENCE CODE =================
    public void StartWelcomeSequence()
    {
        if (currentSequenceCoroutine != null)
            StopCoroutine(currentSequenceCoroutine);
        welcomePanel.SetActive(true);
        currentSequenceCoroutine = StartCoroutine(WelcomeSequence());
    }

    IEnumerator WelcomeSequence()
    {
        isSequencePlaying = true;
        UpdateReportButtonInteractable();
        canProceedToNextPanel = false;

        yield return PlaySequence(welcomeTexts, welcomeClips);

        isSequencePlaying = false;
        UpdateReportButtonInteractable();

        if (welcomeContinueBtnToggle)
        {
            welcomeContinueBtnToggle.gameObject.SetActive(true);
            welcomeContinueBtnToggle.isOn = false;
        }

        StartHint();
        yield return PlayInstructionAnimation();

        canProceedToNextPanel = true;
    }

    IEnumerator DescriptSequence()
    {
        isSequencePlaying = true;
        UpdateReportButtonInteractable();
        canProceedToNextPanel = false;

        yield return PlaySequence(descriptTexts, descriptClips);

        isSequencePlaying = false;
        UpdateReportButtonInteractable();

        if (descriptContinueBtnToggle)
        {
            descriptContinueBtnToggle.gameObject.SetActive(true);
            descriptContinueBtnToggle.isOn = false;
        }

        StartHint();
        yield return PlayInstructionAnimation();

        canProceedToNextPanel = true;
    }

    IEnumerator ImageSequence()
    {
        isSequencePlaying = true;
        UpdateReportButtonInteractable();
        canProceedToNextPanel = false;

        if (imageHeading)
        {
            imageHeading.gameObject.SetActive(true);
            yield return FadeIn(imageHeading);
        }

        yield return PlaySequence(imageGroups, imageClips);

        isSequencePlaying = false;
        UpdateReportButtonInteractable();

        if (nextButtonToggle)
        {
            nextButtonToggle.gameObject.SetActive(true);
            nextButtonToggle.isOn = false;
        }

        StartHint();
        yield return PlayInstructionAnimation();

        canProceedToNextPanel = true;
    }

    IEnumerator PlayInstructionAnimation()
    {
        if (instructionHandObject == null || instructionHandAnimator == null)
            yield break;

        instructionHandObject.SetActive(true);
        yield return null;

        instructionHandAnimator.ResetTrigger(instructionTriggerName);
        instructionHandAnimator.SetTrigger(instructionTriggerName);
    }

    void StopInstruction()
    {
        if (instructionHandObject)
            instructionHandObject.SetActive(false);
    }

    // --- WELCOME CONTINUE ---
    public void OnWelcomeContinue(bool isOn)
    {
        if (!isOn || !canProceedToNextPanel) return;

        StopCurrentSequence();
        StopInstruction();

        if (welcomeContinueBtnToggle)
        {
            welcomeContinueBtnToggle.gameObject.SetActive(false);
            welcomeContinueBtnToggle.isOn = false;
        }
        if (welcomeSkipBtnToggle)
        {
            welcomeSkipBtnToggle.gameObject.SetActive(false);
            welcomeSkipBtnToggle.isOn = false;
        }
        HideAll(welcomeTexts);

        welcomePanel.SetActive(false);
        descriptPanel.SetActive(true);

        currentSequenceCoroutine = StartCoroutine(DescriptSequence());
    }

    // --- WELCOME SKIP ---
    public void OnWelcomeSkip(bool isOn)
    {
        if (!isOn) return;

        StopCurrentSequence();
        StopInstruction();

        if (welcomeContinueBtnToggle)
        {
            welcomeContinueBtnToggle.gameObject.SetActive(false);
            welcomeContinueBtnToggle.isOn = false;
        }
        if (welcomeSkipBtnToggle)
        {
            welcomeSkipBtnToggle.gameObject.SetActive(false);
            welcomeSkipBtnToggle.isOn = false;
        }
        HideAll(welcomeTexts);

        welcomePanel.SetActive(false);
        descriptPanel.SetActive(true);

        currentSequenceCoroutine = StartCoroutine(DescriptSequence());
    }

    // --- DESCRIPT CONTINUE ---
    public void OnDescriptContinue(bool isOn)
    {
        if (!isOn || !canProceedToNextPanel) return;

        StopCurrentSequence();
        StopInstruction();

        if (descriptContinueBtnToggle)
        {
            descriptContinueBtnToggle.gameObject.SetActive(false);
            descriptContinueBtnToggle.isOn = false;
        }
        if (descriptSkipBtnToggle)
        {
            descriptSkipBtnToggle.gameObject.SetActive(false);
            descriptSkipBtnToggle.isOn = false;
        }
        HideAll(descriptTexts);

        descriptPanel.SetActive(false);
        imagePanel.SetActive(true);

        currentSequenceCoroutine = StartCoroutine(ImageSequence());
    }

    // --- DESCRIPT SKIP ---
    public void OnDescriptSkip(bool isOn)
    {
        if (!isOn) return;

        StopCurrentSequence();
        StopInstruction();

        // Extra audio cleanup
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = null;
        }

        if (descriptContinueBtnToggle)
        {
            descriptContinueBtnToggle.gameObject.SetActive(false);
            descriptContinueBtnToggle.isOn = false;
        }
        if (descriptSkipBtnToggle)
        {
            descriptSkipBtnToggle.gameObject.SetActive(false);
            descriptSkipBtnToggle.isOn = false;
        }
        HideAll(descriptTexts);

        descriptPanel.SetActive(false);
        imagePanel.SetActive(true);

        currentSequenceCoroutine = StartCoroutine(ImageSequence());
    }

    // --- IMAGE CONTINUE (Next) ---
    public void OnNext(bool isOn)
    {
        if (!isOn || !canProceedToNextPanel) return;

        StopCurrentSequence();
        StopInstruction();

        imagePanel.SetActive(false);

        // Activate training objects immediately
        if (handGripper) handGripper.SetActive(true);
        if (table) table.SetActive(true);
        if (countPanel) countPanel.SetActive(true);

        // Prepare value setup panel: hide toggles initially, show panel
        if (handDistanceMeter != null)
        {
            handDistanceMeter.toggle5kgf.gameObject.SetActive(false);
            handDistanceMeter.toggle10kgf.gameObject.SetActive(false);
            handDistanceMeter.toggle20kgf.gameObject.SetActive(false);
            handDistanceMeter.controlsValueSetupPanel.SetActive(true);
        }

        // Start the value setup intro sequence
        currentSequenceCoroutine = StartCoroutine(ValueSetupSequence());
    }

    // ===== Value Setup Panel Intro Sequence =====
    IEnumerator ValueSetupSequence()
    {
        isSequencePlaying = true;
        UpdateReportButtonInteractable();

        // Fade in the intro text
        if (valueSetupText != null)
        {
            valueSetupText.gameObject.SetActive(true);
            yield return FadeIn(valueSetupText);
        }

        // Play the intro audio
        if (audioSource != null && valueSetupAudioClip != null)
        {
            audioSource.PlayOneShot(valueSetupAudioClip);
            yield return new WaitForSeconds(valueSetupAudioClip.length);
        }
        else
        {
            yield return new WaitForSeconds(1f); // fallback wait
        }

        // Play the pinch instruction hand only once
        if (!hasPlayedPinchInstruction)
        {
            PlayPinchInstruction(); // Start it, but don't wait for it to finish
            hasPlayedPinchInstruction = true;
        }

        // Enable the toggle buttons
        if (handDistanceMeter != null)
        {
            handDistanceMeter.toggle5kgf.gameObject.SetActive(true);
            handDistanceMeter.toggle10kgf.gameObject.SetActive(true);
            handDistanceMeter.toggle20kgf.gameObject.SetActive(true);
            // Reset the UI text in HandDistanceMeter (e.g., stage display)
            handDistanceMeter.UpdateUIWithInitialValues();
        }

        isSequencePlaying = false;
        UpdateReportButtonInteractable();
    }

    // ===== Play Pinch Instruction Hand (once) – does not wait =====
    void PlayPinchInstruction()
    {
        if (pinchInstructionHand == null || pinchInstructionAnimator == null || pinchAudioSource == null || pinchAudioClip == null)
            return;

        // Activate the hand
        pinchInstructionHand.SetActive(true);

        // Play animation (assuming it's a non‑looping state)
        if (!string.IsNullOrEmpty(pinchAnimationName))
            pinchInstructionAnimator.Play(pinchAnimationName, 0, 0f);

        // Play audio (one shot)
        pinchAudioSource.PlayOneShot(pinchAudioClip);

        // DO NOT wait or deactivate – the hand will stay until a toggle is clicked.
    }

    // ===== Hide the pinch instruction hand (called from HandDistanceMeter when a toggle is clicked) =====
    public void HidePinchInstruction()
    {
        if (pinchInstructionHand != null)
        {
            pinchInstructionHand.SetActive(false);
        }
        if (pinchAudioSource != null)
        {
            pinchAudioSource.Stop(); // Stop any lingering audio
        }
    }

    // ===== Play Temporary Grip Hand for a given duration – now plays every time it's called =====
    public void PlayTemporaryGripHand(float duration)
    {
        StartCoroutine(PlayTemporaryGripCoroutine(duration));
    }

    private IEnumerator PlayTemporaryGripCoroutine(float duration)
    {
        if (temporaryGripHand == null || temporaryGripAnimator == null || temporaryGripAudioSource == null || temporaryGripAudioClip == null)
            yield break;

        // Activate the hand
        temporaryGripHand.SetActive(true);

        // Play animation (loop)
        if (!string.IsNullOrEmpty(temporaryGripAnimState))
            temporaryGripAnimator.Play(temporaryGripAnimState, 0, 0f);

        // Play audio (one shot)
        temporaryGripAudioSource.PlayOneShot(temporaryGripAudioClip);

        // Wait for the specified duration
        yield return new WaitForSeconds(duration);

        // Deactivate the hand
        temporaryGripHand.SetActive(false);
        // Stop audio just in case
        if (temporaryGripAudioSource.isPlaying)
            temporaryGripAudioSource.Stop();
    }

    // ================= REPORT FUNCTIONALITY =================

    // Called when the "View Report" toggle is clicked
    public void OnViewReportToggle(bool isOn)
    {
        Debug.Log($"[UIFlowController1] OnViewReportToggle: isOn={isOn}");
        if (isOn)
        {
            ShowReport();
            // Immediately turn off the toggle so it doesn't stay pressed
            Toggle reportToggle = viewReportButton.GetComponent<Toggle>();
            if (reportToggle != null && reportToggle.isOn)
            {
                reportToggle.isOn = false; // This will trigger the event again with false, but we guard with if(isOn)
            }
        }
    }

    // Show the report panel and hide everything else
    public void ShowReport()
    {
        Debug.Log("[UIFlowController1] ShowReport called");
        if (isReportShowing) return;

        // Save whether a sequence was playing before we stop it
        wasSequencePlaying = isSequencePlaying;

        // Stop any ongoing sequences and audio to avoid conflicts
        StopCurrentSequence();
        StopInstruction();

        // Save panel active states
        wasWelcomePanelActive = welcomePanel.activeSelf;
        wasDescriptPanelActive = descriptPanel.activeSelf;
        wasImagePanelActive = imagePanel.activeSelf;
        wasCountPanelActive = countPanel.activeSelf;

        // Save instructional hand states
        wasPinchInstructionActive = pinchInstructionHand != null && pinchInstructionHand.activeSelf;
        wasTemporaryGripActive = temporaryGripHand != null && temporaryGripHand.activeSelf;
        wasHintActive = arrowHint != null && arrowHint.activeSelf;

        // Save audio state
        if (audioSource != null)
        {
            wasAudioPlaying = audioSource.isPlaying;
            if (wasAudioPlaying)
            {
                savedAudioClip = audioSource.clip;
                savedAudioTime = audioSource.time;
            }
            else
            {
                savedAudioClip = null;
                savedAudioTime = 0f;
            }
        }

        // Save value setup panel state
        if (handDistanceMeter != null)
        {
            wasValueSetupPanelActive = handDistanceMeter.controlsValueSetupPanel.activeSelf;
        }

        // ===== Save additional UI elements states =====
        savedAdditionalStates.Clear();
        foreach (GameObject obj in additionalUIElements)
        {
            if (obj != null)
            {
                savedAdditionalStates.Add(obj.activeSelf);
                obj.SetActive(false);
            }
            else
            {
                savedAdditionalStates.Add(false); // placeholder for null
            }
        }

        // Hide all main panels
        welcomePanel.SetActive(false);
        descriptPanel.SetActive(false);
        imagePanel.SetActive(false);
        countPanel.SetActive(false);

        // Hide value setup panel and its toggles
        if (handDistanceMeter != null)
        {
            handDistanceMeter.controlsValueSetupPanel.SetActive(false);
            handDistanceMeter.toggle5kgf.gameObject.SetActive(false);
            handDistanceMeter.toggle10kgf.gameObject.SetActive(false);
            handDistanceMeter.toggle20kgf.gameObject.SetActive(false);
        }

        // Hide login panels (just in case)
        loginScreenPanel.SetActive(false);
        signupPanel.SetActive(false);
        existingPanel.SetActive(false);
        signupSuccessPanel.SetActive(false);
        loginSuccessPanel.SetActive(false);

        // Hide instructional hands and hints
        if (pinchInstructionHand) pinchInstructionHand.SetActive(false);
        if (temporaryGripHand) temporaryGripHand.SetActive(false);
        StopHint();

        // Show the report panel
        if (reportPanel) reportPanel.SetActive(true);

        isReportShowing = true;
    }

    // Hide the report panel and restore previous UI state
    public void HideReport()
    {
        Debug.Log("[UIFlowController1] HideReport called");
        if (!isReportShowing) return;

        // Hide report panel
        if (reportPanel) reportPanel.SetActive(false);

        // Restore main panels
        if (wasWelcomePanelActive) welcomePanel.SetActive(true);
        if (wasDescriptPanelActive) descriptPanel.SetActive(true);
        if (wasImagePanelActive) imagePanel.SetActive(true);
        if (wasCountPanelActive) countPanel.SetActive(true);

        // Restore instructional hands
        if (pinchInstructionHand != null && wasPinchInstructionActive)
            pinchInstructionHand.SetActive(true);
        if (temporaryGripHand != null && wasTemporaryGripActive)
            temporaryGripHand.SetActive(true);

        // Restore hint arrow
        if (arrowHint != null && wasHintActive)
            StartHint();  // StartHint reactivates arrow and plays loop audio

        // Restore audio
        if (audioSource != null && wasAudioPlaying && savedAudioClip != null)
        {
            audioSource.clip = savedAudioClip;
            audioSource.time = savedAudioTime;
            audioSource.Play();
        }

        // Restore value setup panel
        if (handDistanceMeter != null && wasValueSetupPanelActive)
        {
            handDistanceMeter.controlsValueSetupPanel.SetActive(true);
            handDistanceMeter.toggle5kgf.gameObject.SetActive(true);
            handDistanceMeter.toggle10kgf.gameObject.SetActive(true);
            handDistanceMeter.toggle20kgf.gameObject.SetActive(true);
        }

        // ===== Restore additional UI elements =====
        for (int i = 0; i < additionalUIElements.Length && i < savedAdditionalStates.Count; i++)
        {
            if (additionalUIElements[i] != null)
            {
                additionalUIElements[i].SetActive(savedAdditionalStates[i]);
            }
        }

        // ===== Resume interrupted sequence =====
        if (wasSequencePlaying)
        {
            if (wasWelcomePanelActive)
            {
                StartWelcomeSequence();
            }
            else if (wasDescriptPanelActive)
            {
                descriptPanel.SetActive(true);
                currentSequenceCoroutine = StartCoroutine(DescriptSequence());
            }
            else if (wasImagePanelActive)
            {
                imagePanel.SetActive(true);
                currentSequenceCoroutine = StartCoroutine(ImageSequence());
            }
            else if (wasValueSetupPanelActive)
            {
                currentSequenceCoroutine = StartCoroutine(ValueSetupSequence());
            }
        }

        isReportShowing = false;
    }

    // Called when the back button on the report panel is clicked (standard Button)
    public void OnReportBackClicked()
    {
        Debug.Log("[UIFlowController1] OnReportBackClicked");
        HideReport();
    }

    // ===== Public method for HandDistanceMeter to call when exercise starts/ends =====
    public void SetExerciseMode(bool exercising)
    {
        isExerciseActive = exercising;
        UpdateReportButtonVisibility();
    }

    // ===== Update report button visibility based on login and exercise state =====
    private void UpdateReportButtonVisibility()
    {
        if (viewReportButton == null) return;

        bool shouldBeVisible = isLoggedIn && !isExerciseActive;
        if (viewReportButton.activeSelf != shouldBeVisible)
        {
            viewReportButton.SetActive(shouldBeVisible);
        }
        // Also update interactability (only if visible)
        UpdateReportButtonInteractable();
    }

    // ===== Update report button interactability based on sequence state =====
    private void UpdateReportButtonInteractable()
    {
        if (viewReportButton == null) return;
        if (!viewReportButton.activeSelf) return; // no need to update if hidden

        Toggle reportToggle = viewReportButton.GetComponent<Toggle>();
        if (reportToggle != null)
        {
            // Disable while a sequence is playing, enable otherwise
            reportToggle.interactable = !isSequencePlaying;
        }
    }

    // ================= RESET TO LOGIN =================
    public void ResetToLogin()
    {
        Debug.Log("Resetting to Login panel");

        StopCurrentSequence();
        StopInstruction();

        if (handDistanceMeter != null)
            handDistanceMeter.ResetTraining();

        // Reset instruction flags so they can play again on next login
        hasPlayedPinchInstruction = false;
        // hasPlayedTemporaryGrip flag removed – no need to reset

        // Reset login flag
        isLoggedIn = false;
        isExerciseActive = false; // ensure exercise mode is off

        // Hide all panels
        welcomePanel.SetActive(false);
        descriptPanel.SetActive(false);
        imagePanel.SetActive(false);
        countPanel.SetActive(false);
        loginScreenPanel.SetActive(false);
        signupPanel.SetActive(false);
        existingPanel.SetActive(false);
        signupSuccessPanel.SetActive(false);
        loginSuccessPanel.SetActive(false);
        if (reportPanel) reportPanel.SetActive(false); // Hide report panel if open

        // Hide all toggle buttons
        if (welcomeContinueBtnToggle) welcomeContinueBtnToggle.gameObject.SetActive(false);
        if (welcomeSkipBtnToggle) welcomeSkipBtnToggle.gameObject.SetActive(false);
        if (descriptContinueBtnToggle) descriptContinueBtnToggle.gameObject.SetActive(false);
        if (descriptSkipBtnToggle) descriptSkipBtnToggle.gameObject.SetActive(false);
        if (nextButtonToggle) nextButtonToggle.gameObject.SetActive(false);

        // Hide report button (user is logging out)
        if (viewReportButton) viewReportButton.SetActive(false);

        if (handGripper) handGripper.SetActive(false);
        if (table) table.SetActive(false);

        // Hide instruction hands
        if (pinchInstructionHand) pinchInstructionHand.SetActive(false);
        if (temporaryGripHand) temporaryGripHand.SetActive(false);

        // Hide additional UI elements (optional, but good practice)
        foreach (GameObject obj in additionalUIElements)
        {
            if (obj != null) obj.SetActive(false);
        }

        HideAll(welcomeTexts);
        HideAll(descriptTexts);
        HideAll(imageGroups);
        if (imageHeading) imageHeading.gameObject.SetActive(false);

        StopHint();

        isReportShowing = false;

        ShowLoginScreen();
    }

    // ================= HELPERS =================
    IEnumerator PlaySequence(CanvasGroup[] groups, AudioClip[] clips)
    {
        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i] == null) continue;

            yield return FadeIn(groups[i]);

            if (i < clips.Length && audioSource && clips[i])
            {
                audioSource.clip = clips[i];
                audioSource.Play();
                yield return new WaitForSeconds(audioSource.clip.length);
            }

            yield return new WaitForSeconds(waitBetween);
        }
    }

    IEnumerator FadeIn(CanvasGroup cg)
    {
        cg.gameObject.SetActive(true);
        cg.alpha = 0f;

        float t = 0;
        while (t < fadeDuration)
        {
            cg.alpha = t / fadeDuration;
            t += Time.deltaTime;
            yield return null;
        }

        cg.alpha = 1f;
    }

    void HideAll(CanvasGroup[] groups)
    {
        if (groups == null) return;

        foreach (var g in groups)
        {
            if (g != null)
            {
                g.alpha = 0f;
                g.gameObject.SetActive(false);
            }
        }
    }

    void StopCurrentSequence()
    {
        if (currentSequenceCoroutine != null)
        {
            StopCoroutine(currentSequenceCoroutine);
            currentSequenceCoroutine = null;
        }

        StopHint();

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = null;
        }

        canProceedToNextPanel = false;
        isSequencePlaying = false;
        UpdateReportButtonInteractable();
    }

    void StartHint()
    {
        if (!arrowHint) return;

        arrowHint.SetActive(true);

        if (arrowAnimator)
            arrowAnimator.Play(0, 0, 0f);

        if (hintAudioSource && pinchHintClip)
        {
            hintAudioSource.clip = pinchHintClip;
            hintAudioSource.loop = true;
            hintAudioSource.Play();
        }
    }

    void StopHint()
    {
        if (arrowHint)
            arrowHint.SetActive(false);

        if (hintAudioSource)
            hintAudioSource.Stop();
    }
}
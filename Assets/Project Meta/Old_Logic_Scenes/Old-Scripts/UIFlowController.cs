using UnityEngine;
using System.Collections;

public class UIFlowController : MonoBehaviour
{
    // ================= PANELS =================
    [Header("Panels")]
    public GameObject welcomePanel;
    public GameObject descriptPanel;
    public GameObject imagePanel;

    [Header("Count Panel")]
    public GameObject countPanel;

    // ================= WELCOME PANEL =================
    [Header("Welcome Panel")]
    public CanvasGroup[] welcomeTexts;
    public AudioClip[] welcomeClips;
    public GameObject welcomeContinueBtn;

    // ================= DESCRIPT PANEL =================
    [Header("Descript Panel")]
    public CanvasGroup[] descriptTexts;
    public AudioClip[] descriptClips;
    public GameObject descriptContinueBtn;

    // ================= IMAGE PANEL =================
    [Header("Image Panel")]
    public CanvasGroup imageHeading;
    public AudioClip imageHeadingClip;

    public CanvasGroup[] imageGroups;
    public AudioClip[] imageClips;
    public GameObject nextButton;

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

    // ================= TIMING =================
    [Header("Timing")]
    public float fadeDuration = 0.5f;
    public float waitBetween = 0.4f;

    // Reference to HandPressureMeter
    private HandPressureMeter handPressureMeter;

    // ================= START =================
    void Start()
    {
        // Get reference to HandPressureMeter
        handPressureMeter = FindObjectOfType<HandPressureMeter>();
        if (handPressureMeter == null)
        {
            Debug.LogError("HandPressureMeter not found in scene!");
        }

        // Initialize all panels
        welcomePanel.SetActive(true);
        descriptPanel.SetActive(false);
        imagePanel.SetActive(false);

        welcomeContinueBtn.SetActive(false);
        descriptContinueBtn.SetActive(false);
        nextButton.SetActive(false);

        // Hide all training objects
        if (handGripper) handGripper.SetActive(false);
        if (table) table.SetActive(false);
        if (countPanel) countPanel.SetActive(false);

        // Hide all text groups
        HideAll(welcomeTexts);
        HideAll(descriptTexts);
        HideAll(imageGroups);

        // Initialize image heading
        if (imageHeading)
        {
            imageHeading.alpha = 0f;
            imageHeading.gameObject.SetActive(false);
        }

        StopHint(); // Ensure hint is off at start

        StartCoroutine(WelcomeSequence());
    }

    // ================= SEQUENCES =================

    // Changed from private to public
    public IEnumerator WelcomeSequence()
    {
        yield return PlaySequence(welcomeTexts, welcomeClips);
        welcomeContinueBtn.SetActive(true);
        StartHint();
    }

    // Changed from private to public
    public IEnumerator DescriptSequence()
    {
        yield return PlaySequence(descriptTexts, descriptClips);
        descriptContinueBtn.SetActive(true);
        StartHint();
    }

    // Changed from private to public
    public IEnumerator ImageSequence()
    {
        if (imageHeading)
        {
            yield return FadeIn(imageHeading);

            if (audioSource && imageHeadingClip)
            {
                audioSource.Stop();
                audioSource.clip = imageHeadingClip;
                audioSource.Play();
                yield return new WaitForSeconds(audioSource.clip.length);
            }

            yield return new WaitForSeconds(waitBetween);
        }

        yield return PlaySequence(imageGroups, imageClips);

        nextButton.SetActive(true);
        StartHint();
    }

    // ================= COMMON PLAYER =================

    IEnumerator PlaySequence(CanvasGroup[] groups, AudioClip[] clips)
    {
        for (int i = 0; i < groups.Length; i++)
        {
            yield return FadeIn(groups[i]);

            if (i < clips.Length && audioSource && clips[i])
            {
                audioSource.Stop();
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

        float t = 0f;
        while (t < fadeDuration)
        {
            cg.alpha = t / fadeDuration;
            t += Time.deltaTime;
            yield return null;
        }

        cg.alpha = 1f;
    }

    // ================= PINCH HINT CONTROL =================

    public void StartHint()
    {
        // Full reset
        if (arrowHint) arrowHint.SetActive(false);

        if (arrowAnimator)
        {
            arrowAnimator.Rebind();
            arrowAnimator.Update(0f);
        }

        if (hintAudioSource)
        {
            hintAudioSource.Stop();
        }

        // Play again
        if (arrowHint) arrowHint.SetActive(true);

        if (arrowAnimator)
            arrowAnimator.Play(0, 0, 0f);

        if (hintAudioSource && pinchHintClip)
        {
            hintAudioSource.clip = pinchHintClip;
            hintAudioSource.loop = true;
            hintAudioSource.Play();
        }
    }

    public void StopHint()
    {
        if (hintAudioSource)
        {
            hintAudioSource.Stop();
            hintAudioSource.clip = null;
        }

        if (arrowHint)
            arrowHint.SetActive(false);

        if (arrowAnimator)
        {
            arrowAnimator.StopPlayback();
            arrowAnimator.Rebind();
        }
    }

    // ================= BUTTON EVENTS =================

    public void OnWelcomeContinue(bool isOn)
    {
        if (!isOn) return;

        StopHint();

        welcomeContinueBtn.SetActive(false);
        welcomePanel.SetActive(false);

        descriptPanel.SetActive(true);
        StartCoroutine(DescriptSequence());
    }

    public void OnDescriptContinue(bool isOn)
    {
        if (!isOn) return;

        StopHint();

        descriptContinueBtn.SetActive(false);
        descriptPanel.SetActive(false);

        imagePanel.SetActive(true);
        StartCoroutine(ImageSequence());
    }

    public void OnNext(bool isOn)
    {
        if (!isOn) return;

        // STOP THE HINT IMMEDIATELY when clicking Continue in image panel
        StopHint();

        nextButton.SetActive(false);
        imagePanel.SetActive(false);

        // 1. FIRST show the model + table + count panel
        if (handGripper) handGripper.SetActive(true);
        if (table) table.SetActive(true);
        if (countPanel) countPanel.SetActive(true);

        // 2. THEN show the Controls-Value Setup Panel from HandPressureMeter
        if (handPressureMeter != null)
        {
            // Show the Controls-Value Setup Panel
            if (handPressureMeter.controlsValueSetupPanel != null)
            {
                handPressureMeter.controlsValueSetupPanel.SetActive(true);
            }

            // Make sure ALL kgf toggles are active
            if (handPressureMeter.kgf5Toggle != null)
            {
                handPressureMeter.kgf5Toggle.gameObject.SetActive(true);
                handPressureMeter.kgf5Toggle.isOn = false;
            }

            if (handPressureMeter.kgf10Toggle != null)
            {
                handPressureMeter.kgf10Toggle.gameObject.SetActive(true);
                handPressureMeter.kgf10Toggle.isOn = false;
            }

            if (handPressureMeter.kgf20Toggle != null)
            {
                handPressureMeter.kgf20Toggle.gameObject.SetActive(true);
                handPressureMeter.kgf20Toggle.isOn = false;
            }

            // Start the exercise logic (it will be paused until kgf is selected)
            handPressureMeter.StartExercise();
        }

        Debug.Log("Image panel completed. Pinch hint stopped.");
    }

    // ================= NEW METHOD: RESET TO WELCOME =================
    public void ResetToWelcome()
    {
        Debug.Log("Resetting UIFlowController to welcome state.");

        // Stop all coroutines
        StopAllCoroutines();

        // Stop hint
        StopHint();

        // Stop any audio
        if (audioSource)
        {
            audioSource.Stop();
        }

        // Reset all panels to initial state
        welcomePanel.SetActive(true);
        descriptPanel.SetActive(false);
        imagePanel.SetActive(false);

        // Hide all buttons
        welcomeContinueBtn.SetActive(false);
        descriptContinueBtn.SetActive(false);
        nextButton.SetActive(false);

        // Hide training objects
        if (handGripper) handGripper.SetActive(false);
        if (table) table.SetActive(false);
        if (countPanel) countPanel.SetActive(false);

        // Hide all text groups
        HideAll(welcomeTexts);
        HideAll(descriptTexts);
        HideAll(imageGroups);

        // Reset image heading
        if (imageHeading)
        {
            imageHeading.alpha = 0f;
            imageHeading.gameObject.SetActive(false);
        }

        // Start the welcome sequence again
        StartCoroutine(WelcomeSequence());
    }

    // ================= UTIL =================
    void HideAll(CanvasGroup[] groups)
    {
        foreach (var g in groups)
        {
            g.alpha = 0f;
            g.gameObject.SetActive(false);
        }
    }
}
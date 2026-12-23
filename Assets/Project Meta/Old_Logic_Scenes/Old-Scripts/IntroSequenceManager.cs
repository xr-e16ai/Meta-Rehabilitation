using System.Collections;
using UnityEngine;

public class IntroSequenceManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject firstPanel;
    public GameObject secondPanel;
    public GameObject textPanel;

    [Header("First Panel Texts")]
    public CanvasGroup[] firstPanelTexts; // 2 texts
    public AudioClip[] firstPanelClips;   // 2 audio clips

    [Header("Second Panel Steps (Image+Text)")]
    public CanvasGroup[] stepGroups;      // 3 steps
    public AudioClip[] stepClips;         // 3 clips

    [Header("Narration Audio")]
    public AudioSource audioSource;

    [Header("Background Music")]
    public AudioSource bgmSource;
    public AudioClip bgmClip;

    [Header("Fade Settings")]
    public float fadeDuration = 0.5f;
    public float waitBetween = 0.5f;

    [Header("Exercise Objects")]
    public GameObject gripModel;
    public GameObject tableTop;

    private void Start()
    {
        // Initial visibility
        firstPanel.SetActive(true);
        secondPanel.SetActive(false);
        textPanel.SetActive(false);

        if (gripModel != null) gripModel.SetActive(false);
        if (tableTop != null) tableTop.SetActive(false);

        // Hide first panel’s texts
        foreach (var cg in firstPanelTexts)
        {
            cg.alpha = 0;
            cg.gameObject.SetActive(false);
        }

        // Hide second panel steps
        foreach (var cg in stepGroups)
        {
            cg.alpha = 0;
            cg.gameObject.SetActive(false);
        }

        // Start background music
        if (bgmSource != null && bgmClip != null)
        {
            bgmSource.clip = bgmClip;
            bgmSource.loop = true;
            bgmSource.Play();
        }

        StartCoroutine(SequenceFlow());
    }

    IEnumerator FadeIn(CanvasGroup cg)
    {
        cg.gameObject.SetActive(true);
        float t = 0f;
        while (t < fadeDuration)
        {
            cg.alpha = t / fadeDuration;
            t += Time.deltaTime;
            yield return null;
        }
        cg.alpha = 1f;
    }

    IEnumerator SequenceFlow()
    {
        // ---------- FIRST PANEL ----------
        for (int i = 0; i < firstPanelTexts.Length; i++)
        {
            yield return FadeIn(firstPanelTexts[i]);

            if (i < firstPanelClips.Length && audioSource != null)
            {
                audioSource.clip = firstPanelClips[i];
                audioSource.Play();
                yield return new WaitForSeconds(audioSource.clip.length);
            }

            yield return new WaitForSeconds(waitBetween);
        }

        // Hide first panel
        firstPanel.SetActive(false);

        // ---------- SECOND PANEL ----------
        secondPanel.SetActive(true);

        for (int i = 0; i < stepGroups.Length; i++)
        {
            yield return FadeIn(stepGroups[i]);

            if (i < stepClips.Length && audioSource != null)
            {
                audioSource.clip = stepClips[i];
                audioSource.Play();
                yield return new WaitForSeconds(audioSource.clip.length);
            }

            yield return new WaitForSeconds(waitBetween);
        }

        // Disable panel & show grip scene
        secondPanel.SetActive(false);

        if (gripModel != null) gripModel.SetActive(true);
        if (tableTop != null) tableTop.SetActive(true);
        textPanel.SetActive(true);

        FindObjectOfType<HandPressureMeter>().StartExercise();

        Debug.Log("Intro complete → Start hand exercise!");
    }
}

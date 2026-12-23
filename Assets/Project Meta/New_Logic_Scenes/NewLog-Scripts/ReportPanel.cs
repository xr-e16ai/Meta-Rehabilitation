using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public class ReportPanel : MonoBehaviour
{
    [Header("MAIN REPORT PANEL")]
    public GameObject sessionPrefab;
    public Transform sessionParent;
    public GameObject reportPanelRoot;
    public Button backButton;

    [Header("DETAIL PANEL")]
    public GameObject detailPanel;
    public Button detailBackButton;
    public TMP_Text sessionInfoText;

    [Header("PRESS ROW TEMPLATE")]
    public GameObject pressRowTemplate;
    public Transform pressRowParent;

    public TMP_Text debugText;
    public TMP_Text clickStatusText;

    private List<GameObject> spawnedSessions = new List<GameObject>();
    private List<GameObject> spawnedPressRows = new List<GameObject>();

    private string dataPath;
    private string currentUser; // 👈 NEW: store the logged-in user

    void Awake()
    {
        dataPath = Application.persistentDataPath;

        if (debugText != null)
            debugText.text = "Path:\n" + dataPath;

        if (sessionPrefab != null)
            sessionPrefab.SetActive(false);

        if (pressRowTemplate != null)
            pressRowTemplate.SetActive(false);

        if (detailPanel != null)
            detailPanel.SetActive(false);

        SetupButtons();
    }

    void OnEnable()
    {
        // 👇 NEW: Load the current user from PlayerPrefs every time the panel becomes active
        currentUser = PlayerPrefs.GetString("CurrentUser", "Unknown");
        if (debugText != null)
            debugText.text = $"User: {currentUser}\nPath:\n{dataPath}";

        RefreshReport();
    }

    void SetupButtons()
    {
        backButton.onClick.RemoveAllListeners();
        backButton.onClick.AddListener(() =>
        {
            reportPanelRoot.SetActive(false);
        });

        detailBackButton.onClick.RemoveAllListeners();
        detailBackButton.onClick.AddListener(() =>
        {
            detailPanel.SetActive(false);
            reportPanelRoot.SetActive(true);
        });
    }

    public void RefreshReport()
    {
        ClearSessions();
        LoadSessions();
    }

    void ClearSessions()
    {
        foreach (var obj in spawnedSessions)
            Destroy(obj);

        spawnedSessions.Clear();
    }

    void ClearPressRows()
    {
        foreach (var obj in spawnedPressRows)
            Destroy(obj);

        spawnedPressRows.Clear();
    }

    void LoadSessions()
    {
        if (!Directory.Exists(dataPath))
            return;

        string[] files = Directory.GetFiles(dataPath, "*.json")
                                  .OrderByDescending(f => File.GetLastWriteTime(f))
                                  .ToArray();

        foreach (var file in files)
        {
            string json = File.ReadAllText(file);
            ExerciseSession session = JsonUtility.FromJson<ExerciseSession>(json);

            if (session == null || session.presses == null)
                continue;

            // 👇 NEW: Only show sessions belonging to the current user
            if (session.userName != currentUser)
                continue;

            CreateSessionRow(session);
        }

        UpdateStatus(spawnedSessions.Count + " sessions loaded");
    }

    void CreateSessionRow(ExerciseSession session)
    {
        GameObject newRow = Instantiate(sessionPrefab, sessionParent);
        newRow.SetActive(true);

        spawnedSessions.Add(newRow);

        Transform modeTransform = newRow.transform.Find("Mode");
        Transform dateTransform = newRow.transform.Find("Date");
        Transform timeTransform = newRow.transform.Find("Time");
        Transform maxForceTransform = newRow.transform.Find("MaxForce");

        if (modeTransform == null || dateTransform == null || timeTransform == null || maxForceTransform == null)
        {
            Debug.LogError("Session prefab structure incorrect.");
            return;
        }

        Button modeButton = modeTransform.GetComponent<Button>();
        TMP_Text modeText = modeTransform.GetComponentInChildren<TMP_Text>();

        TMP_Text dateText = dateTransform.GetComponent<TMP_Text>();
        TMP_Text timeText = timeTransform.GetComponent<TMP_Text>();
        TMP_Text maxForceText = maxForceTransform.GetComponent<TMP_Text>();

        string userName = string.IsNullOrEmpty(session.userName) ? "Unknown" : session.userName;

        modeText.text = $"{userName} - {session.mode}";
        dateText.text = session.date;
        timeText.text = session.time;

        // 🔴 Calculate MAX force from all presses
        float maxForce = session.presses.Max(p => p.forceKgf);

        maxForceText.text = maxForce.ToString("F2") + " kgf";

        modeButton.onClick.RemoveAllListeners();
        modeButton.onClick.AddListener(() =>
        {
            OpenDetailPanel(session);
        });
    }

    void OpenDetailPanel(ExerciseSession session)
    {
        reportPanelRoot.SetActive(false);
        detailPanel.SetActive(true);

        sessionInfoText.text =
            $"{session.userName} - {session.mode} - {session.date} {session.time}";

        ClearPressRows();

        foreach (var press in session.presses)
        {
            GameObject row = Instantiate(pressRowTemplate, pressRowParent);
            row.SetActive(true);

            spawnedPressRows.Add(row);

            TMP_Text pressText = row.transform.Find("Text_Press")?.GetComponent<TMP_Text>();
            TMP_Text strokeText = row.transform.Find("Text_Stroke")?.GetComponent<TMP_Text>();
            TMP_Text forceText = row.transform.Find("Text_Force")?.GetComponent<TMP_Text>();

            if (pressText != null)
                pressText.text = press.pressNumber.ToString();

            if (strokeText != null)
                strokeText.text = press.strokeCm.ToString("F2");

            if (forceText != null)
                forceText.text = press.forceKgf.ToString("F2");
        }

        UpdateStatus("Opened detail");
    }

    void UpdateStatus(string msg)
    {
        if (clickStatusText != null)
            clickStatusText.text = msg;
    }
}
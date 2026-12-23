using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ReportPanelController : MonoBehaviour
{
    [Header("Main Panel")]
    public Transform sessionContentParent;
    public GameObject reportItemPrefab;
    public Toggle backToggle;

    [Header("Detail Panel")]
    public GameObject detailPanel;
    public Transform detailContentParent;
    public GameObject pressRowPrefab;
    public Toggle detailBackToggle;
    public TMP_Text sessionInfoText;

    private string dataPath;
    private List<ExerciseSession> loadedSessions = new List<ExerciseSession>();

    void Start()
    {
        dataPath = Application.persistentDataPath;

        if (backToggle != null)
        {
            backToggle.onValueChanged.AddListener((isOn) =>
            {
                if (!isOn) return;
                gameObject.SetActive(false);
                backToggle.isOn = false;
            });

            backToggle.isOn = false;
        }

        if (detailBackToggle != null)
        {
            detailBackToggle.onValueChanged.AddListener((isOn) =>
            {
                if (!isOn) return;
                detailPanel.SetActive(false);
                detailBackToggle.isOn = false;
            });

            detailBackToggle.isOn = false;
        }
    }

    void OnEnable()
    {
        LoadSessions();
    }

    void LoadSessions()
    {
        foreach (Transform child in sessionContentParent)
            Destroy(child.gameObject);

        loadedSessions.Clear();

        if (!Directory.Exists(dataPath))
            return;

        string[] files = Directory.GetFiles(dataPath, "*.json");

        foreach (string file in files)
        {
            try
            {
                string json = File.ReadAllText(file);
                ExerciseSession session =
                    JsonUtility.FromJson<ExerciseSession>(json);

                if (session != null && session.presses != null)
                {
                    loadedSessions.Add(session);
                    CreateListItem(session, loadedSessions.Count - 1);
                }
            }
            catch { }
        }
    }

    void CreateListItem(ExerciseSession session, int index)
    {
        GameObject item =
            Instantiate(reportItemPrefab, sessionContentParent);

        TMP_Text text =
            item.GetComponentInChildren<TMP_Text>();

        if (text != null)
            text.text = session.mode + " - " + session.date + " " + session.time;

        Toggle toggle = item.GetComponent<Toggle>();

        if (toggle != null)
        {
            toggle.isOn = false;
            toggle.onValueChanged.RemoveAllListeners();

            int capturedIndex = index;

            toggle.onValueChanged.AddListener((isOn) =>
            {
                if (!isOn) return;

                Debug.Log("Inspector Style Toggle Click");

                OpenDetailByIndex(capturedIndex);

                toggle.isOn = false;
            });
        }
    }

    public void OpenDetailByIndex(int index)
    {
        if (index < 0 || index >= loadedSessions.Count)
            return;

        ExerciseSession session = loadedSessions[index];

        if (detailPanel != null)
            detailPanel.SetActive(true);

        if (sessionInfoText != null)
            sessionInfoText.text =
                session.mode + " - " + session.date + " " + session.time;

        foreach (Transform child in detailContentParent)
            Destroy(child.gameObject);

        CreatePressRow("Press", "Stroke (cm)", "Force (kgf)", true);

        foreach (PressData press in session.presses)
        {
            CreatePressRow(
                press.pressNumber.ToString(),
                press.strokeCm.ToString("F2"),
                press.forceKgf.ToString("F2")
            );
        }
    }

    void CreatePressRow(string col1, string col2, string col3, bool isHeader = false)
    {
        GameObject row =
            Instantiate(pressRowPrefab, detailContentParent);

        TMP_Text[] texts =
            row.GetComponentsInChildren<TMP_Text>();

        if (texts.Length >= 3)
        {
            texts[0].text = col1;
            texts[1].text = col2;
            texts[2].text = col3;

            if (isHeader)
            {
                foreach (TMP_Text t in texts)
                    t.fontStyle = FontStyles.Bold;
            }
        }
    }
}

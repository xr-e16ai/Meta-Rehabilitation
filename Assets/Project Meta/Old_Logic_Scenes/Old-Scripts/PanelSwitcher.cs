using UnityEngine;

public class PanelSwitcher : MonoBehaviour
{
    public GameObject welcomePanel;
    public GameObject imagePanel;

    // Called by Toggle
    public void OnToggleChanged(bool isOn)
    {
        if (isOn)
        {
            welcomePanel.SetActive(false);
            imagePanel.SetActive(true);
        }
    }
}

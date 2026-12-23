using UnityEngine;

public class QuitAppToggle : MonoBehaviour
{
    // This will be called by the Toggle (On Value Changed)
    public void OnQuitToggleChanged(bool isOn)
    {
        if (!isOn) return; // Only quit when toggled ON

        Debug.Log("Quit Toggle Activated");

#if UNITY_EDITOR
        // Stop play mode in Editor
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // Quit app on Meta Quest / Android
        Application.Quit();
#endif
    }
}

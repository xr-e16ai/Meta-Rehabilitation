using UnityEngine;
using System.IO;
using System.Collections.Generic;

public class DeleteAllData : MonoBehaviour
{
    void Start()
    {
        // Delete the user list
        PlayerPrefs.DeleteKey("UserList");

        // Also delete the current logged-in user (optional)
        PlayerPrefs.DeleteKey("CurrentUser");

        // Save changes
        PlayerPrefs.Save();

        Debug.Log("✅ User list has been completely deleted!");

        // Show confirmation
        string check = PlayerPrefs.GetString("UserList", "EMPTY");
        Debug.Log("Current UserList: " + check);
    }
}
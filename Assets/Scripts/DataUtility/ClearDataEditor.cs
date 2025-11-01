using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
using System.IO;

public static class ClearDataEditor
{
#if UNITY_EDITOR
    private const string MenuItemName = "Tools/Data Utility/Clear All Data";

    [MenuItem(MenuItemName)]
    private static void ClearAllData()
    {
        // Delete all PlayerPrefs
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save(); // Ensure changes are saved immediately

        // Delete all files and directories in PersistentDataPath
        string persistentDataPath = Application.persistentDataPath;

        if (Directory.Exists(persistentDataPath))
        {
            try
            {
                Directory.Delete(persistentDataPath, true);
                Directory.CreateDirectory(persistentDataPath); // Recreate the directory to avoid issues
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to clear PersistentDataPath: {e.Message}");
                return;
            }
        }

        Debug.Log("All PlayerPrefs and PersistentDataPath data have been cleared.");
    }
#endif
}
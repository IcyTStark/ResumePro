using UnityEngine;
using UnityEditor;
using UnityEngine.Networking;
using System.Text;
using System.Security.Cryptography;
using System;
using System.Threading.Tasks;
using System.Collections.Generic;

public class DeleteUserEditorTool : EditorWindow
{
    private enum Environment
    {
        Sandbox,
        Production
    }

    private Environment selectedEnvironment = Environment.Sandbox;
    private string mobileNumbersText = ""; // For multiple numbers (comma/newline separated)

    private const string SECRET_KEY = "TecHtreEiTSYsteM";
    private const string IV = "TecHtreEiTSYsteM";

    private const string SANDBOX_URL = "https://nbsaff-sit.reciproci.com";
    private const string PROD_URL = "https://nukebox-api.reciproci.com";

    private const string ENDPOINT = "/api/ns/customer/affiliatenb/unsec/v1/deleteUser";

    [MenuItem("Tools/Delete User Tool")]
    public static void ShowWindow()
    {
        GetWindow<DeleteUserEditorTool>("Delete User Tool");
    }

    private void OnGUI()
    {
        GUILayout.Label("Delete Registered Mobile Numbers", EditorStyles.boldLabel);

        // Environment selection
        selectedEnvironment = (Environment)EditorGUILayout.EnumPopup("Environment", selectedEnvironment);

        // Multi-number input
        GUILayout.Label("Mobile Numbers (comma or newline separated)", EditorStyles.label);
        mobileNumbersText = EditorGUILayout.TextArea(mobileNumbersText, GUILayout.Height(100));

        if (GUILayout.Button("Delete Users"))
        {
            List<string> numbersToDelete = ParseMobileNumbers(mobileNumbersText);
            if (numbersToDelete.Count == 0)
            {
                EditorUtility.DisplayDialog("Error", "Please enter at least one mobile number.", "OK");
                return;
            }

            DeleteUsers(numbersToDelete);
        }
    }

    private List<string> ParseMobileNumbers(string text)
    {
        var separators = new char[] { ',', '\n', '\r' };
        var numbers = new List<string>();

        foreach (var num in text.Split(separators, StringSplitOptions.RemoveEmptyEntries))
        {
            string trimmed = num.Trim();
            if (!string.IsNullOrEmpty(trimmed))
                numbers.Add(trimmed);
        }

        return numbers;
    }

    private string GetBaseUrl()
    {
        return selectedEnvironment == Environment.Sandbox ? SANDBOX_URL : PROD_URL;
    }

    private async void DeleteUsers(List<string> mobileNumbers)
    {
        foreach (var number in mobileNumbers)
        {
            await DeleteUser(number);
        }

        EditorUtility.DisplayDialog("Done", "Processed all numbers.", "OK");
    }

    private async Task DeleteUser(string mobileNumber)
    {
        mobileNumber = "91" + mobileNumber;
        string encryptedMobile = EncryptMobileNumber(mobileNumber);
        string jsonBody = JsonUtility.ToJson(new MobileNumberData(encryptedMobile));
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        using (UnityWebRequest www = new UnityWebRequest(GetBaseUrl() + ENDPOINT, "POST"))
        {
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            Debug.Log("Request: " + jsonBody);

            var operation = www.SendWebRequest();

            while (!operation.isDone)
                await Task.Yield();

#if UNITY_2020_1_OR_NEWER
            if (www.result == UnityWebRequest.Result.Success)
#else
            if (!www.isNetworkError && !www.isHttpError)
#endif
            {
                Debug.Log($"Delete user {mobileNumber} success: {www.downloadHandler.text}");
            }
            else
            {
                Debug.LogError($"Delete user {mobileNumber} failed: {www.error}\n{www.downloadHandler.text}");
            }
        }
    }

    private string EncryptMobileNumber(string mobileNumber)
    {
        byte[] keyBytes = Encoding.UTF8.GetBytes(SECRET_KEY);
        byte[] ivBytes = Encoding.UTF8.GetBytes(IV);

        using (Aes aes = Aes.Create())
        {
            aes.KeySize = 128;
            aes.BlockSize = 128;
            aes.Key = keyBytes;
            aes.IV = ivBytes;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
            byte[] plainBytes = Encoding.UTF8.GetBytes(mobileNumber);
            byte[] encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

            return Convert.ToBase64String(encryptedBytes);
        }
    }

    [Serializable]
    private class MobileNumberData
    {
        public string mobileNumber;
        public MobileNumberData(string mobileNumber)
        {
            this.mobileNumber = mobileNumber;
        }
    }
}

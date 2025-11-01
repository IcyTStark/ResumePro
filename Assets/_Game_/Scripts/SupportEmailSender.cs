using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.MissionSystem;
using Nukebox.Games.Playfab.Controller;
using UnityEngine;
using UnityEngine.Networking;

public class SupportEmailSender : MonoBehaviour
{
    [Header("Support Settings")]
    [SerializeField] private string supportEmail = "support@nukeboxstudios.com";
    [SerializeField] private string gameName = "Sanatan Mahadev Mandir";

    public void SendSupportMail()
    {
        var authManager = PlayFabAuthManager.Instance;

        string version = Application.version;
        string subject = EscapeURL($"{gameName} Support Request (v{version})");

        string bodyRaw =
            "Hi Support Team,\n\n" +
            "Please describe your issue below:\n" +
            "----------------------------------------------------\n" +
            "[Describe your issue here]\n" +
            "\n\n\n\n\n\n\n\n\n\n" + // 10 blank lines
            "----------------------------------------------------\n\n" +

            "📱 Device Information:\n" +
            "Device Model: " + SystemInfo.deviceModel + "\n" +
            "Device Name: " + SystemInfo.deviceName + "\n" +
            "Operating System: " + SystemInfo.operatingSystem + "\n" +
            "Processor: " + SystemInfo.processorType + "\n" +
            "System Memory: " + SystemInfo.systemMemorySize + " MB\n\n" +

            "🎮 Game Information:\n" +
            "Game Version: " + version + "\n" +
            "Platform: " + Application.platform + "\n" +
            "Divinity Level: " + (SaveSystemHelper.GameData?.Data?.divinityLevel ?? 0) + "\n" +
            "Playfab Id: " + (authManager?.CurrentPlayFabId ?? "N/A") + "\n" +
            "----------------------------------------------------\n" +
            "Thank you! Our team will get back to you soon.\n";

        string body = EscapeURL(bodyRaw);
        string mailto = $"mailto:{supportEmail}?subject={subject}&body={body}";

        Application.OpenURL(mailto);
    }

    private string EscapeURL(string text)
    {
        return UnityWebRequest.EscapeURL(text).Replace("+", "%20");
    }
}

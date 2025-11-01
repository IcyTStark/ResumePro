using UnityEngine;

namespace Nukebox.Games.Feature.SaadhuRudraModule.Data
{
    [System.Serializable]
    public class UIConfig
    {
        [Header("Main UI Settings")]
        [Tooltip("Header text localization key")]
        public string headerTextKey = "saadhu_rudra_header";

        [Tooltip("Description text localization key")]
        public string descriptionTextKey = "saadhu_rudra_desc";

        [Tooltip("Saadhu Rudra character portrait")]
        public Sprite saadhuPortrait;

        [Header("Button Settings")]
        [Tooltip("Watch Ad button normal state sprite")]
        public Sprite adButtonNormal;

        [Tooltip("Watch Ad button disabled state sprite")]
        public Sprite adButtonDisabled;

        [Tooltip("Lock icon sprite")]
        public Sprite lockIcon;

        [Header("Progress Settings")]
        [Tooltip("Progress slider background color")]
        public Color sliderBgColor = Color.gray;

        [Tooltip("Active progress fill color")]
        public Color activeProgressColor = Color.green;

        [Tooltip("Cooldown progress fill color")]
        public Color cooldownProgressColor = Color.red;

        [Header("Default Fallback Text")]
        [Tooltip("Default header text if localization fails")]
        public string defaultHeaderText = "SAADHU RUDRA";

        [Tooltip("Default description text if localization fails")]
        public string defaultDescriptionText = "Use Miracles from Saadhu Rudra to Preach Sanatan Dharma";

        [Tooltip("Default unlock text")]
        public string defaultUnlockText = "UNLOCK AT";
    }
}

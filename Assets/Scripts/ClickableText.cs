using Nukebox.Games.Analytics.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Nukebox.Games.CC.UIScreens
{
    [RequireComponent(typeof(TMP_Text))]
    public class ClickableText : MonoBehaviour, IPointerClickHandler
    {
        #region Variables
        private string termsOfService = "https://nukeboxstudios.com/terms-of-services/";
        private string privacyPolicy = "https://nukeboxstudios.com/privacy-policy/";
        #endregion

        #region Methods
        public void OnPointerClick(PointerEventData eventData)
        {
            TMP_Text pTextMeshPro = GetComponent<TMP_Text>();
            int linkIndex = TMP_TextUtilities.FindIntersectingLink(
                pTextMeshPro,
                eventData.position,
                eventData.pressEventCamera
            );

            if (linkIndex != -1)
            {
                TMP_LinkInfo linkInfo = pTextMeshPro.textInfo.linkInfo[linkIndex];
                string linkId = linkInfo.GetLinkID(); // e.g. "terms" or "privacy"

                switch (linkId)
                {
                    case "terms":
                        Application.OpenURL(termsOfService);
                        break;
                    case "privacy":
                        Application.OpenURL(privacyPolicy);
                        break;
                }
            }
        }

        public void OpenTermOfService()
        {
            try
            {
                AnalyticsManager.Instance.LogEvent("link_click", AnalyticsProviders.Firebase, new AnalyticsParameter("ftue_0_link", "TermOfService"));
            }
            catch
            {

            }
            Application.OpenURL(termsOfService);
        }

        public void OpenPrivacyPolicye()
        {
            try
            {
                AnalyticsManager.Instance.LogEvent("link_click", AnalyticsProviders.Firebase, new AnalyticsParameter("ftue_0_link", "PrivacyPolicy"));
            }
            catch
            {

            }
            Application.OpenURL(privacyPolicy);
        }
        #endregion
    }
}

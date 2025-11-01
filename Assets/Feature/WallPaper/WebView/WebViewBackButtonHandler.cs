using Nukebox.Games.UI;
using UnityEngine;

namespace Nukebox.Games.Feature.WallPaper.WebView
{
    public class WebViewBackButtonHandler :  MonoBehaviour, IAndroidBackButtonReceiver
    {
        private void OnEnable()
        {
            BackButtonDispatcher.Instance?.AddReceiver(this);
        }

        private void OnDisable()
        {
            if (BackButtonDispatcher.Instance)
            {
                BackButtonDispatcher.Instance.RemoveReceiver(this);
            }
        }

        public void OnBackKeyPressed()
        {
            WebViewOverlayController.Instance.HideWebView();
        }
    }
}

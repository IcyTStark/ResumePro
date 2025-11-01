using UnityEngine;
namespace Nukebox.Games.Feature.Satsang
{
    public class SatsangController : Singleton<SatsangController>
    {
        private void Start()
        {
            if (!Firebase.SatsangDataController.Instance.IsEnabled)
            {
                Debug.Log("[Satsang] is not enabled hence not doing anything");
                return;
            }
            SatsangCacheService.Initialize();
            SatsangDownloadManager.Instance.StartDownload();

        }
    }
}
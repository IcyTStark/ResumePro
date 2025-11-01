
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications;
using UnityEngine.Android;
using System.Collections;
using System.Collections.Generic;
using Unity.Notifications.Android;
#endif

public class LocalNotifications : MonoBehaviour
{
    private void Awake()
    {
        RequestNotificationPermission();
    }

    private void RequestNotificationPermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // Check Android version first
        AndroidJavaClass versionClass = new AndroidJavaClass("android.os.Build$VERSION");
        int sdkInt = versionClass.GetStatic<int>("SDK_INT");

        if (sdkInt >= 33) // Android 13+ only
        {
            if (!Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
            {
                Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
            }
        }
        // For Android 12 and below, do nothing - notifications work automatically

        if (!Permission.HasUserAuthorizedPermission(Permission.ExternalStorageWrite))
        {
            Permission.RequestUserPermission(Permission.ExternalStorageWrite);
        }

#endif
    }
}
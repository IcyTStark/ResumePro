using System;
using UnityEngine;

public static class AppUtils
{
    public static string GetVersion()
    {
        return Application.version;
    }

    public static string GetBuildGUID()
    {
        return Application.buildGUID;
    }
}
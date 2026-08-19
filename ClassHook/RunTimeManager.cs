using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using PTBnv.Utils;
using UnityEngine;
using UnityEngine.Scripting;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(RunTimeManager))]
    internal class OverrideRunTimeManager
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(RunTimeManager.Post))]
        internal static bool PostPrefix(
            DownloadLoginInfo __instance,
            ref string __result,
            string url
        )
        {
            if (url.Contains("/value/"))
            {
                __result = "1.0";
            }
            else
            {
                __result = "";
            }
            return false;
        }
    }
}

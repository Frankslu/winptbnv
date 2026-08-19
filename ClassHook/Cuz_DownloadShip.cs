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
    [HarmonyPatch(typeof(Cuz_DownLoadShip))]
    internal class OverrideCuz_DownloadShip
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(Cuz_DownLoadShip.getShips))]
        static bool getShipsPrefix(Cuz_DownLoadShip __instance)
        {
            __instance.isDownloading = false;
            if (__instance.DownloadPrograssPanel != null)
            {
                __instance.DownloadPrograssPanel.SetActive(false);
            }
            if (__instance.LoadScenceProObject != null)
            {
                if (
                    Application.platform == RuntimePlatform.Android
                    || Application.platform == RuntimePlatform.IPhonePlayer
                )
                {
                    __instance.LoadScenceProObject.GetComponent<Scene_Loader>().OnClick();
                }
                else
                {
                    __instance.LoadScenceProObject.GetComponent<Scene_Loader_Pro>().OnClick();
                }
            }
            if (__instance.UIManager != null)
            {
                __instance.UIManager.GetComponent<UI_Ships>().ReloadSY();
            }
            return false;
        }
    }

    [HarmonyPatch]
    internal static class Cuz_DownloadShip_DownloadShip_Patch
    {
        static MethodBase TargetMethod()
        {
            const string typeName = "Cuz_DownLoadShip+<DownloadShip>d__26";

            try
            {
                var t = typeName.TypeByName();
                var m = t.Method("MoveNext");
                return m;
            }
            catch (Exception e)
            {
                PluginLogger.LogError($"Error finding target method: {e}");
                throw;
            }
        }

        static bool Prefix(object __instance, ref bool __result)
        {
            __instance.Field("<>1__state").Set(-1);
            __result = false;
            return false;
        }
    }
}

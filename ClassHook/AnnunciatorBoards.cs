using System;
using System.IO;
using System.Linq;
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
    [HarmonyPatch]
    internal static class AnnunciatorBoards_DownloadBoardInfo_Patch
    {
        static MethodBase TargetMethod()
        {
            const string typeName = "AnnunciatorBoards+<DownloadBoardInfo>d__30";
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

    [HarmonyPatch]
    internal static class AnnunciatorBoards_DownloadActiveInfo_Patch
    {
        static MethodBase TargetMethod()
        {
            const string typeName = "AnnunciatorBoards+<DownloadActiveInfo>d__34";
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

    [HarmonyPatch(typeof(AnnunciatorBoards))]
    internal class AnnunciatorBoardsPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(AnnunciatorBoards.DownLoadActive))]
        static bool DownLoadActivePrefix(AnnunciatorBoards __instance)
        {
            __instance.Field("activeEnable").Set(false);
            __instance.transform.parent.parent.gameObject.SetActive(true);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(AnnunciatorBoards.refreshActiveUI))]
        static bool refreshActiveUIPrefix(AnnunciatorBoards __instance)
        {
            return false;
        }
    }
}

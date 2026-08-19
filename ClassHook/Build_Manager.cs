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
    [HarmonyPatch(typeof(Build_Manager))]
    internal class OverrideBuild_Manager
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(Build_Manager.GetTechTree))]
        static bool GetTechTreePrefix(Build_Manager __instance)
        {
            __instance.weaponAuthorizatio = new List<string>();
            for (int i = 0; i <= 103; i++)
            {
                __instance.weaponAuthorizatio.Add("1100" + i.ToString("D3"));
            }
            __instance.WM.teahOnly.isOn = (
                int.Parse(__instance.playerInfo.ID) % 2 == 0
                && int.Parse(__instance.playerInfo.ID) > 125000
            );
            __instance.WM.filter();
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Build_Manager.HideADDecoration))]
        static bool HideADDecorationPrefix()
        {
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Build_Manager.Post))]
        static bool PostPrefix(Build_Manager __instance, string url, ref string __result)
        {
            if (url.EndsWith("/mod/list/", StringComparison.Ordinal))
            {
                goto Unkown;
            }
            else if (url.EndsWith("/component/add/", StringComparison.Ordinal))
            {
                goto Unkown;
            }
            else if (url.EndsWith("/design/md5s/create/", StringComparison.Ordinal))
            {
                return false;
            }
            else if (url.EndsWith("/tech/unlock_nodes/", StringComparison.Ordinal))
            {
                goto Unkown;
            }
            else if (url.EndsWith("/user/info/", StringComparison.Ordinal))
            {
                string json = File.ReadAllText(
                    Application.persistentDataPath + "/Account/OffLineAccount.json"
                );
                __result = json;
            }
            return false;
            Unkown:
            PluginLogger.LogError($"Unknown URL: {url}");
            Environment.Exit(1);
            return false;
        }
    }
}

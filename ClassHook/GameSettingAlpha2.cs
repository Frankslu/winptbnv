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
    [HarmonyPatch(typeof(GameSettingAlpha2))]
    internal class OverrideGameSettingAlpha2
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(GameSettingAlpha2.LoadPushSetting))]
        static bool LoadPushSettingPrefix()
        {
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(GameSettingAlpha2.SavePushSetting))]
        static bool SavePushSettingPrefix(GameSettingAlpha2 __instance)
        {
            if (
                __instance.PushButton.gameObject.activeSelf
                && __instance.playerInfo == null
                && GameObject.Find("PlayerInfo") != null
            )
            {
                __instance.playerInfo = GameObject.Find("PlayerInfo").GetComponent<PlayerInfo>();
                __instance.host = __instance.playerInfo.host;
            }
            return false;
        }
    }
}

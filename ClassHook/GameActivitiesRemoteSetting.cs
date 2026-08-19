using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using PTBnv.Utils;
using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.UI;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(GameActivitiesRemoteSetting))]
    internal class OverrideGameActivitiesRemoteSetting
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(GameActivitiesRemoteSetting.refresh))]
        static bool refreshPrefix(GameActivitiesRemoteSetting __instance)
        {
            __instance.Button.SetActive(false);
            return false;
        }
    }
}

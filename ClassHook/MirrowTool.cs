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
    [HarmonyPatch(typeof(MirrowTool))]
    internal class OverrideMirrorTool
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(MirrowTool.FreshMirrowObject))]
        static bool FreshMirrowObjectPrefix(MirrowTool __instance)
        {
            PluginLogger.LogInfo("TODO: OverrideMirrorTool.FreshMirrowObjectPrefix");
            return true;
        }
    }
}

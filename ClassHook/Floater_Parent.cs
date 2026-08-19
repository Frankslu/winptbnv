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
    [HarmonyPatch(typeof(Floater_Parent))]
    internal class OverrideFloater_Parent
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(Floater_Parent.CalculateTheBasicParameters))]
        static bool CalculateTheBasicParametersPrefix(Floater_Parent __instance)
        {
            PluginLogger.LogInfo("TODO: OverrideFloater_Parent.CalculateTheBasicParametersPrefix");
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Floater_Parent.refreshFloatCurve))]
        static bool refreshFloatCurvePrefix(Floater_Parent __instance)
        {
            PluginLogger.LogInfo("TODO: OverrideFloater_Parent.refreshFloatCurvePrefix");
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Floater_Parent.newDamage))]
        static bool newDamagePrefix(Floater_Parent __instance)
        {
            PluginLogger.LogInfo("TODO: OverrideFloater_Parent.newDamagePrefix");
            return true;
        }
    }
}

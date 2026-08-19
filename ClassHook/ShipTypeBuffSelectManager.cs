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

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(ShipTypeBuffSelectManager))]
    internal class OverrideShipTypeBuffSelectManager
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(ShipTypeBuffSelectManager.Post))]
        static bool PostPrefix(ShipTypeBuffSelectManager __instance, ref string __result)
        {
            // Implementation for the Post method prefix
            __result =
                "{\"status\":\"OK\",\"ship_types\":[\"UB\",\"CS\",\"DD\",\"CL\",\"CA\",\"BM\",\"BC\",\"BB\"]}";
            return false;
        }
    }
}

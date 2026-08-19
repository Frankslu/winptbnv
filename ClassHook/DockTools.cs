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
    [HarmonyPatch(typeof(DockTools))]
    internal class OverrideDockTools
    {
        [HarmonyPrefix]
        [HarmonyPatch("CheckOverlap")]
        static bool CheckOverlapPrefix(ref bool __result)
        {
            __result = false;
            return false;
        }
    }
}

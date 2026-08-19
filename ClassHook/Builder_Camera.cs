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
    [HarmonyPatch(typeof(Builder_Camera))]
    internal class OverrideBuilder_Camera
    {
        [HarmonyPrefix]
        [HarmonyPatch("Build")]
        static bool BuildPrefix(Builder_Camera __instance, ref bool active)
        {
            active = true;
            return true;
        }
    }
}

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
    [HarmonyPatch(typeof(MainWeaponTrajectory))]
    internal class OverrideMainWeaponTrajectory
    {
        [HarmonyPrefix]
        [HarmonyPatch("OnCollisionEnter")]
        static bool OnCollisionEnterPrefix(MainWeaponTrajectory __instance, Collision collision)
        {
            PluginLogger.LogInfo("TODO: OverrideMainWeaponTrajectory.OnCollisionEnterPrefix");
            return true;
        }
    }
}

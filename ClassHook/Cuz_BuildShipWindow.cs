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
    [HarmonyPatch(typeof(Cuz_BuildShipWindow))]
    internal class OverrideCuz_BuildShipWindow
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(Cuz_BuildShipWindow.SelectDesignUI))]
        static bool SelectDesignUIPrefix(Cuz_BuildShipWindow __instance)
        {
            if (__instance.ILM != null)
            {
                __instance.BuildButtonText.text = __instance.ILM.content[114];
                __instance.Built_ToAcceptSceneButtonText.text = __instance.ILM.content[114];
                return false;
            }
            __instance.BuildButtonText.text = "建造";
            __instance.Built_ToAcceptSceneButtonText.text = "建造";
            return false;
        }
    }
}

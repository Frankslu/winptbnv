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
    [HarmonyPatch(typeof(BattleEditorManagerINStart))]
    internal class OverrideBattleEditorManagerINStart
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(BattleEditorManagerINStart.LoadWebMapFileIndex))]
        static bool LoadWebMapFileIndexPrefix(BattleEditorManagerINStart __instance)
        {
            foreach (object obj in __instance.webMapModelParent)
            {
                UnityEngine.Object.Destroy(((Transform)obj).gameObject);
            }
            __instance.playPanelDownButton.SetActive(false);
            return false;
        }
    }
}

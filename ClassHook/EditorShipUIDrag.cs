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
    [HarmonyPatch(typeof(EditorShipUIDrag))]
    internal class OverrideEditorShipUIDrag
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(EditorShipUIDrag.LoadShip))]
        static bool LoadShipPrefix(EditorShipUIDrag __instance)
        {
            string text =
                Application.persistentDataPath
                + "/Ship/"
                + __instance.gameObject.GetComponentInChildren<Text>().text
                + ".xml";
            __instance.manager.enableShip.Add(__instance.GetMd5(File.ReadAllBytes(text)));
            __instance
                .manager.playerInfo.GetComponent<ShipAuthenticationManager>()
                .ShipMD5s.Add(__instance.GetMd5(File.ReadAllBytes(text)));
            return true;
        }
    }
}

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
            string shipName = __instance.gameObject.GetComponentInChildren<Text>().text;
            bool designMode = __instance.manager.editorShipOrDesign == "design";
            string directory = designMode
                ? Path.Combine(
                    Application.persistentDataPath,
                    "Design" + __instance.manager.playerInfo.ID
                )
                : Path.Combine(Application.persistentDataPath, "Ship");
            string path = Path.Combine(directory, shipName + ".xml");
            string md5 = __instance.GetMd5(File.ReadAllBytes(path));

            if (designMode)
            {
                List<string> shipMd5s = __instance
                    .manager.playerInfo.GetComponent<ShipAuthenticationManager>()
                    .ShipMD5s;
                if (!shipMd5s.Contains(md5))
                {
                    shipMd5s.Add(md5);
                }
            }
            else if (!__instance.manager.enableShip.Contains(md5))
            {
                __instance.manager.enableShip.Add(md5);
            }
            return true;
        }
    }
}

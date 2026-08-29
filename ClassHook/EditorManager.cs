using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using PTBnv.Utils;
using UnityEngine;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(EditorManager))]
    internal static class OverrideEditorManager
    {
        private static Dictionary<string, string> localShipIds;

        [HarmonyPrefix]
        [HarmonyPatch(nameof(EditorManager.Post))]
        private static bool PostPrefix(string url, ref string __result)
        {
            if (!url.EndsWith("/upload/check/", StringComparison.Ordinal))
            {
                return true;
            }

            localShipIds = new Dictionary<string, string>();
            JArray ships = new JArray();
            string shipDirectory = Application.persistentDataPath + "/Ship";
            if (Directory.Exists(shipDirectory))
            {
                string[] files = Directory.GetFiles(shipDirectory, "*.xml");
                for (int i = 0; i < files.Length; i++)
                {
                    string shipName = Path.GetFileNameWithoutExtension(files[i]);
                    string shipId = i.ToString();
                    localShipIds[shipName] = shipId;
                    ships.Add(
                        new JObject { ["name"] = shipName, ["id"] = new string('0', 32) + shipId }
                    );
                }
            }
            else
            {
                Debug.LogWarning("Ship folder not found: " + shipDirectory);
            }

            __result = new JObject { ["status"] = "Success", ["ships"] = ships }.ToString();
            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch("Start")]
        private static void StartPostfix(EditorManager __instance)
        {
            if (localShipIds == null)
            {
                return;
            }

            __instance.Field("shipName2shipIDDic").Set(localShipIds);
            localShipIds = null;
        }
    }
}

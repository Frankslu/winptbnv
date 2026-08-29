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
    [HarmonyPatch(typeof(ShipplantManager))]
    internal class OverrideShipplantManager
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(ShipplantManager.GetShipPlantList))]
        static bool GetShipPlantListPrefix(ShipplantManager __instance)
        {
            try
            {
                if (__instance.PlayerInfo != null)
                {
                    __instance.NowTimeStamp = (
                        DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, 0)
                    ).TotalSeconds;
                    for (int i = 0; i < __instance.Models.Length; i++)
                    {
                        __instance.PlantStates[i] = i == 0 ? "Waiting" : "Lock";
                        __instance.StartTime[i] = 0.0;
                        __instance.EndTime[i] = 0.0;
                        __instance.ShipName[i] = "";
                    }
                    __instance.RefreshShipPlantListInMainCanvas();
                    __instance.OpenShipPlantPanel();
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Error in GetShipPlantList: {e.Message}");
            }
            return false;
        }
    }
}

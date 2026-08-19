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
    [HarmonyPatch(typeof(ShipAppliqueManager))]
    internal class OverrideShipAppliqueManager
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(ShipAppliqueManager.GetAppliqueCount))]
        static bool GetAppliqueCount(ShipAppliqueManager __instance)
        {
            if (__instance.AppliqueInfoPanel != null)
            {
                __instance.AppliqueInfoPanel.SetActive(false);
            }
            if (__instance.NewAppliequePanel != null)
            {
                __instance.NewAppliequePanel.SetActive(true);
            }
            for (int i = 0; i < __instance.AppliqueUIs.Length; i++)
            {
                ShipAppliqueManager.AppliqueUI appliqueUI = __instance.AppliqueUIs[i];
                appliqueUI.UI.SetActive(true);
                appliqueUI.HaveCount = 114514;
                var RefreshAppliqueUICountMethod = __instance
                    .GetType()
                    .Method(
                        "RefreshAppliqueUICount",
                        new Type[] { typeof(ShipAppliqueManager.AppliqueUI) }
                    );
                RefreshAppliqueUICountMethod.Invoke(__instance, new object[] { appliqueUI });
            }
            return false;
        }
    }
}

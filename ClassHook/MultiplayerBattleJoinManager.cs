using System.Collections;
using System.IO;
using HarmonyLib;
using PTBnv.Utils;
using UnityEngine;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(MultiplayerBattleJoinManager))]
    internal static class OverrideMultiplayerBattleJoinManager
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(MultiplayerBattleJoinManager.getShipTech))]
        private static bool GetShipTechPrefix(MultiplayerBattleJoinManager __instance)
        {
            string flagShipName = (string)
                __instance.Method("GetFlagShipName").Invoke(__instance, null);
            if (!File.Exists(Application.persistentDataPath + "/Ship/" + flagShipName + ".xml"))
            {
                __instance.Paner_Aft.SetActive(false);
                __instance.Ship404.SetActive(true);
                return false;
            }

            __instance.techTips.gameObject.SetActive(false);
            __instance.haveTech = true;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(MultiplayerBattleJoinManager.GetItemCount))]
        private static bool GetItemCountPrefix(MultiplayerBattleJoinManager __instance)
        {
            __instance.ItemCount6 = 114;
            __instance.ItemCount7 = 514;
            __instance.ItemCount8 = 1919;
            __instance.ItemCount9 = 810;
            __instance.ItemCount10 = 114;
            __instance.ItemCount11 = 514;
            __instance.ItemCount12 = 1919;
            __instance.ItemCount13 = 810;
            __instance.ItemCount14 = 114;
            __instance.ItemCount15 = 514;
            __instance.ItemCount16 = 1919;
            __instance.ItemCount17 = 810;
            __instance.ItemCount27 = 114;
            __instance.StartCoroutine(GetBattleIncomeActiveLocal(__instance));
            return false;
        }

        private static IEnumerator GetBattleIncomeActiveLocal(MultiplayerBattleJoinManager instance)
        {
            instance.battleIncomeTips.transform.parent.gameObject.SetActive(false);
            instance.battleIncomeMenu.transform.parent.gameObject.SetActive(false);
            yield break;
        }
    }
}

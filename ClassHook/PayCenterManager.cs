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
    [HarmonyPatch(typeof(PayCenterManager))]
    internal class OverridePayCenterManager
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(PayCenterManager.OpenDonateTips))]
        static bool OpenDonateTipsPrefix(PayCenterManager __instance)
        {
            __instance.ChildDonateTips.SetActive(false);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PayCenterManager.RefreshFirstBuy))]
        static bool RefreshFirstBuyPrefix(PayCenterManager __instance)
        {
            if (__instance.PlayerInfo == null)
            {
                goto FINISH;
            }
            __instance.PlayerInfo.shipyardLevel = 15;
            if (__instance.FirstBuy != null && __instance.FirstBuy.Length >= 2)
            {
                __instance.FirstBuy[0] = true;
                __instance.FirstBuy[1] = true;
            }
            if (__instance.RealMoneyDoubleTips != null)
            {
                if (
                    __instance.RealMoneyDoubleTips.Length != 0
                    && __instance.RealMoneyDoubleTips[0] != null
                )
                {
                    __instance.RealMoneyDoubleTips[0].SetActive(true);
                }
                if (
                    __instance.RealMoneyDoubleTips.Length > 1
                    && __instance.RealMoneyDoubleTips[1] != null
                )
                {
                    __instance.RealMoneyDoubleTips[1].SetActive(true);
                }
            }
            if (__instance.RealMoneyRewardTips != null)
            {
                if (
                    __instance.RealMoneyRewardTips.Length != 0
                    && __instance.RealMoneyRewardTips[0] != null
                )
                {
                    __instance.RealMoneyRewardTips[0].SetActive(false);
                }
                if (
                    __instance.RealMoneyRewardTips.Length > 1
                    && __instance.RealMoneyRewardTips[1] != null
                )
                {
                    __instance.RealMoneyRewardTips[1].SetActive(false);
                }
            }
            if (__instance.weekPackage != null)
            {
                __instance.weekPackage.SetActive(true);
            }
            if (__instance.dockUseVoucher != null)
            {
                __instance.dockUseVoucher.SetActive(true);
            }
            if (__instance.NewPlayerPackage1 != null)
            {
                __instance.NewPlayerPackage1.SetActive(true);
            }
            if (__instance.NewPlayerPackage2 != null)
            {
                __instance.NewPlayerPackage2.SetActive(true);
            }
            if (
                __instance.shipYardLevelMoney != null
                && __instance.shipYardLevelMoney.transform.parent != null
            )
            {
                __instance.shipYardLevelMoney.transform.parent.gameObject.SetActive(true);
            }
            if (
                __instance.shipYardLevelVoucher != null
                && __instance.shipYardLevelVoucher.transform.parent != null
            )
            {
                __instance.shipYardLevelVoucher.transform.parent.gameObject.SetActive(true);
            }
            var getShipYardPriceMethod = typeof(PayCenterManager).Method(
                "getShipYardPrice",
                new Type[] { typeof(bool), typeof(int) }
            );
            int shipYardPrice = (int)
                getShipYardPriceMethod.Invoke(
                    __instance,
                    new object[] { true, __instance.PlayerInfo.shipyardLevel }
                );
            int shipYardPrice2 = (int)
                getShipYardPriceMethod.Invoke(
                    __instance,
                    new object[] { false, __instance.PlayerInfo.shipyardLevel }
                );
            int num = __instance.PlayerInfo.shipyardLevel + 1;
            if (__instance.shipYardPriceMoney != null)
            {
                __instance.shipYardPriceMoney.text = " × " + shipYardPrice;
            }
            if (__instance.shipYardLevelMoney != null)
            {
                __instance.shipYardLevelMoney.text = "升级造船厂\nLevel " + num;
            }
            if (__instance.shipYardCountMoney != null)
            {
                __instance.shipYardCountMoney.text =
                    "将造船厂工艺水平\n提升至"
                    + (1500 + __instance.PlayerInfo.shipyardLevel * 100)
                    + "零件";
            }
            if (__instance.shipYardPriceVoucher != null)
            {
                __instance.shipYardPriceVoucher.text = " × " + shipYardPrice2;
            }
            if (__instance.shipYardLevelVoucher != null)
            {
                __instance.shipYardLevelVoucher.text = "升级造船厂\nLevel " + num;
            }
            if (__instance.shipYardCountVoucher != null)
            {
                __instance.shipYardCountVoucher.text =
                    "将造船厂工艺水平\n提升至"
                    + (1500 + __instance.PlayerInfo.shipyardLevel * 100)
                    + "零件";
            }
            if (__instance.moneyVipRemain != null)
            {
                __instance.moneyVipRemain.text =
                    "剩余<color=#FFBA26><size=40> 114514 </size></color>天";
            }
            if (__instance.adDesignerBuyButton != null)
            {
                __instance.adDesignerBuyButton.SetActive(true);
            }

            FINISH:
            return false;
        }
    }
}

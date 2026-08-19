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
    [HarmonyPatch(typeof(PlayerInfo))]
    internal class OverridePlayerInfo
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerInfo.Login))]
        static bool LoginPrefix(PlayerInfo __instance)
        {
            __instance.money = 20000000;
            __instance.realMoney = 20000000;
            __instance.WishingPoint = 0;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerInfo.FreshMoney))]
        static bool FreshMoneyPrefix(PlayerInfo __instance)
        {
            __instance.money = 20000000;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerInfo.FreshRealMoney))]
        static bool FreshRealMoneyPrefix(PlayerInfo __instance)
        {
            __instance.money = 20000000;
            __instance.realMoney = 20000000;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerInfo.FreshWishPoint))]
        static bool FreshWishPointPrefix(PlayerInfo __instance)
        {
            __instance.WishingPoint = 114514;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerInfo.FreshVIPTTL))]
        static bool FreshVIPTTLPrefix(ref bool __result)
        {
            __result = true;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerInfo.ForceFreshOnline))]
        static bool ForceFreshOnlinePrefix()
        {
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(PlayerInfo.GetNewTaskProgress))]
        static bool GetNewTaskProgressPrefix(PlayerInfo __instance)
        {
            __instance.newTaskProgress = "8";
            return false; // 返回 false 以跳过原方法
        }

        [HarmonyPrefix]
        [HarmonyPatch("Update")]
        static bool UpdatePrefix(PlayerInfo __instance)
        {
            __instance.ZunGuiDeFuFeiLaoYeTimeToLive = 114514.0f;
            __instance.isZunGuiDeFuFeiLaoYe = true;
            return false;
        }
    }

    [HarmonyPatch]
    internal class PlayerInfo_getMoney_Patch
    {
        static MethodBase TargetMethod()
        {
            const string typeName = "PlayerInfo+<getMoney>d__64";

            try
            {
                var t = typeName.TypeByName();
                var m = t.Method("MoveNext");
                return m;
            }
            catch (Exception e)
            {
                PluginLogger.LogError($"Error finding target method: {e}");
                throw;
            }
        }

        static bool Prefix(object __instance, ref bool __result)
        {
            var stateField = __instance.Field("<>1__state");
            var thisField = __instance.Field("<>4__this");
            var state = stateField.Get<int>();
            var __this = thisField.Get<PlayerInfo>();
            stateField.Set(-1);

            if (state == 0)
            {
                __this.money = 20000000;
                __result = false;
            }
            else
            {
                __result = false;
            }

            return false;
        }
    }

    [HarmonyPatch]
    internal class PlayerInfo_getRealMoney_Patch
    {
        static MethodBase TargetMethod()
        {
            const string typeName = "PlayerInfo+<getRealMoney>d__66";

            try
            {
                var t = typeName.TypeByName();
                var m = t.Method("MoveNext");
                return m;
            }
            catch (Exception e)
            {
                PluginLogger.LogError($"Error finding target method: {e}");
                throw;
            }
        }

        static bool Prefix(object __instance, ref bool __result)
        {
            var stateField = __instance.Field("<>1__state");
            var thisField = __instance.Field("<>4__this");
            var state = stateField.Get<int>();
            var __this = thisField.Get<PlayerInfo>();
            stateField.Set(-1);

            if (state == 0)
            {
                __this.realMoney = 114514;
                __result = false;
            }
            else
            {
                __result = false;
            }

            return false;
        }
    }

    [HarmonyPatch]
    internal class PlayerInfo_getWishPoint_Patch
    {
        static MethodBase TargetMethod()
        {
            const string typeName = "PlayerInfo+<getWishPoint>d__68";

            try
            {
                var t = typeName.TypeByName();
                var m = t.Method("MoveNext");
                return m;
            }
            catch (Exception e)
            {
                PluginLogger.LogError($"Error finding target method: {e}");
                throw;
            }
        }

        static bool Prefix(object __instance, ref bool __result)
        {
            var stateField = __instance.Field("<>1__state");
            var thisField = __instance.Field("<>4__this");
            var state = stateField.Get<int>();
            var __this = thisField.Get<PlayerInfo>();
            stateField.Set(-1);

            if (state == 0)
            {
                __this.WishingPoint = 1919810;
                __result = false;
            }
            else
            {
                __result = false;
            }

            return false;
        }
    }
}

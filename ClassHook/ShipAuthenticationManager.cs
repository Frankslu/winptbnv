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
    [HarmonyPatch(typeof(ShipAuthenticationManager))]
    internal class OverrideShipAuthenticationManager
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(ShipAuthenticationManager.GetShipMd5List))]
        static bool GetShipMd5ListPrefix(ShipAuthenticationManager __instance)
        {
            __instance.ShipMD5s = new List<string>();
            __instance.ShipMD5s.Add("2f78f6d58bf736de624cd4b15646c264");
            __instance.FinishLoadShip = true;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(ShipAuthenticationManager.checkXMLCopyright))]
        static bool checkXMLCopyrightPrefix(ShipAuthenticationManager __instance, ref bool __result)
        {
            __result = false;
            return false;
        }
    }

    [HarmonyPatch]
    internal static class ShipAuthenticationManager_RegisterDevice_Patch
    {
        static MethodBase TargetMethod()
        {
            const string typeName = "ShipAuthenticationManager+<RegisterDevice>d__13";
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
            var __this = thisField.Get<ShipAuthenticationManager>();
            stateField.Set(-1);

            if (state == 0)
            {
                var playerInfo = __this.Field("playerInfo").Get<PlayerInfo>();
                if (
                    !Directory.Exists(
                        Application.persistentDataPath + "/Design" + playerInfo.ID + "/"
                    )
                )
                {
                    if (Directory.Exists(Application.persistentDataPath + "/Design/"))
                    {
                        Directory.Move(
                            Application.persistentDataPath + "/Design/",
                            Application.persistentDataPath + "/Design" + playerInfo.ID + "/"
                        );
                    }
                    else
                    {
                        Directory.CreateDirectory(
                            Application.persistentDataPath + "/Design" + playerInfo.ID + "/"
                        );
                    }
                }
                __this.GetShipMd5List();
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
    internal static class ShipAuthenticationManager_PostEnumerator_Patch
    {
        static MethodBase TargetMethod()
        {
            const string typeName = "ShipAuthenticationManager+<PostEnumerator>d__16";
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
            var __this = thisField.Get<ShipAuthenticationManager>();
            stateField.Set(-1);

            var url = __instance.Field("url").Get<string>();

            if (string.IsNullOrEmpty(url))
            {
                PluginLogger.LogError("URL is null");
                throw new ExceptionWithPos("URL is null");
            }
            else if (
                url.EndsWith("/design/md5s/create/", StringComparison.Ordinal)
                || url.EndsWith("/design/device/create/", StringComparison.Ordinal)
            )
            {
                if (state == 0)
                {
                    __this.PostResult = "{}";
                    __result = false;
                }
                else
                {
                    __result = false;
                }
            }
            else
            {
                PluginLogger.LogError($"Unexpected URL: {url}");
                throw new ExceptionWithPos($"Unexpected URL: {url}");
            }
            return false;
        }
    }
}

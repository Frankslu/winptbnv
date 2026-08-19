using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PTBnv.Utils;
using UnityEngine;
using UnityEngine.Scripting;

namespace PTBnv.ClassHook
{
    [HarmonyPatch]
    internal static class Client_Connectserver_Patch
    {
        static MethodBase TargetMethod()
        {
            try
            {
                var type = "client".TypeByName();
                var method = type.Method("Connectserver");
                return method;
            }
            catch (Exception e)
            {
                PluginLogger.LogError($"未找到client.Connectserver方法: {e}");
                throw;
            }
        }

        static bool Prefix(ref bool __result)
        {
            __result = true;
            return false;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using PTBnv.Utils;
using UnityEngine;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(StartSceneManager))]
    internal class StartSceneManagerPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch("UrlIsExist", new Type[] { typeof(string) })]
        static bool UrlIsExistPrefix(string url, ref bool __result)
        {
            PluginLogger.LogInfo(
                $"StartSceneManager.UrlIsExist called with URL: {url}, returning true"
            );
            __result = true;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(StartSceneManager.ChangeShip))]
        static bool ChangeShipPrefix(StartSceneManager __instance)
        {
            PluginLogger.LogInfo("StartSceneManager.ChangeShip called");
            PluginLogger.LogInfo($"{__instance.playerInfo.newTaskProgress}");
            //var allObjects = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>();

            //foreach (var obj in allObjects)
            //{
            //    // 只看 Assembly-CSharp 里的类
            //    if (obj.GetType().Assembly.GetName().Name == "Assembly-CSharp")
            //    {
            //        PluginLogger.LogInfo($"{obj.GetType().Name} on {obj.gameObject.name}");
            //    }
            //}
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(StartSceneManager.ChangeShip))]
        static void ChangeShipPostfix(StartSceneManager __instance)
        {
            PluginLogger.LogInfo("StartSceneManager.ChangeShip completed");
        }
    }

    //[HarmonyPatch]
    //internal static class StartSceneManager_LoadShipIenumeratoe_Patch
    //{
    //    static int callnum = 0;
    //    static int finishnum = 0;
    //    static MethodBase TargetMethod()
    //    {
    //        const string typeName = "StartSceneManager+<LoadShipIenumeratoe>d__63";

    //        try
    //        {
    //            var t = typeName.TypeByName();
    //            var m = t.Method("MoveNext");
    //            return m;
    //        }
    //        catch (Exception e)
    //        {
    //            PluginLogger.LogError($"Error finding target method: {e}");
    //            throw;
    //        }
    //    }

    //    static bool Prefix(ref bool __result)
    //    {
    //        //打印调用栈
    //        PluginLogger.LogInfo($"StartSceneManager.LoadShipIenumeratoe called, callnum: {++callnum}");
    //        //__result = false;
    //        return true;
    //    }

    //    static void Postfix(ref bool __result)
    //    {
    //        PluginLogger.LogInfo($"StartSceneManager.LoadShipIenumeratoe completed, callnum: {++finishnum}, result: {__result}");
    //    }
    //    static void Finalizer(Exception __exception)
    //    {
    //        if (__exception != null)
    //            PluginLogger.LogError($"[MoveNext] threw: {__exception}");
    //    }
    //}
}

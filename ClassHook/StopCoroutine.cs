using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using PTBnv.Utils;
using UnityEngine;

namespace PTBnv.ClassHook
{
    //[HarmonyPatch(typeof(MonoBehaviour), nameof(MonoBehaviour.StopAllCoroutines))]
    //static class StopAllCoroutinesPatch
    //{
    //    static bool Prefix(MonoBehaviour __instance)
    //    {
    //        PluginLogger.LogInfo($"StopAllCoroutines called on {__instance.GetType().Name} ({__instance.gameObject.name})");
    //        return true;  // 让原方法继续执行
    //    }
    //}
}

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
    [HarmonyPatch(typeof(Scene_Loader_Pro))]
    internal class OverrideScene_Loader_Pro
    {
        [HarmonyPrefix]
        [HarmonyPatch("Update")]
        static bool UpdatePrefix(Scene_Loader_Pro __instance)
        {
            var asyncField = __instance.Field("async");
            var nowProcessFeild = __instance.Field("nowProcess");
            var nowProcess = nowProcessFeild.Get<int>();

            AsyncOperation async = null;
            try
            {
                async = asyncField.Get<AsyncOperation>();
            }
            catch (ExceptionWithPos)
            {
                return false;
            }
            async.allowSceneActivation = true;
            int num;
            if (async.progress < 0.9f)
            {
                num = (int)(async.progress * 100f);
            }
            else
            {
                num = 100;
            }
            if (nowProcess < num)
            {
                __instance.Field("nowProcess").Set(nowProcess + 1);
            }
            if (__instance.processBar != null)
            {
                __instance.processBar.value = (float)nowProcess / 100f;
            }
            if (__instance.procrssText != null)
            {
                var ILMField = __instance.Field("ILM");
                InternationalLanguageManager ILM = null;
                try
                {
                    ILM = __instance.Field("ILM").Get<InternationalLanguageManager>();
                    __instance.procrssText.text = ILM.content[7] + "\n";
                }
                catch (ExceptionWithPos)
                {
                    __instance.procrssText.text = "Fuck Lei Qingyang";
                }
            }

            return false;
        }
    }
}

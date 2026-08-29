using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Remoting.Contexts;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using PTBnv.Utils;
using UnityEngine;
using UnityEngine.Scripting;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(InternationalLanguageManager))]
    internal class OverrideInternationalLanguageManager
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(InternationalLanguageManager.LeadinLanguage))]
        static bool LeadinLanguagePrefix(InternationalLanguageManager __instance)
        {
            TextAsset library =
                Resources.Load("InternationalLanguageLibrary", typeof(TextAsset)) as TextAsset;
            if (library == null)
            {
                PluginLogger.LogWarning(
                    "InternationalLanguageLibrary was not found; using the game's default language loader."
                );
                return true;
            }

            string[] array = library.text.Split(new char[] { "\r"[0] });
            for (int i = 1; i < array.Length; i++)
            {
                if (array[i].Contains(","))
                {
                    string[] array2 = array[i].Split(new char[] { ',' });
                    __instance.content.Add(array2[1]);
                }
            }
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(InternationalLanguageManager.loadLanguage))]
        static bool loadLanguagePrefix(
            InternationalLanguageManager __instance,
            ref InternationalLanguageManager.Language __result
        )
        {
            __result = InternationalLanguageManager.Language.English;
            return false;
        }
    }
}

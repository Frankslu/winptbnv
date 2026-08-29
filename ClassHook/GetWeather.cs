using System;
using System.Collections;
using HarmonyLib;
using PTBnv.Utils;
using UnityEngine;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(GetWeather))]
    internal static class OverrideGetWeather
    {
        [HarmonyPrefix]
        [HarmonyPatch("GetTime")]
        private static bool GetTimePrefix(GetWeather __instance, ref IEnumerator __result)
        {
            __result = GetTimeLocal(__instance);
            return false;
        }

        private static IEnumerator GetTimeLocal(GetWeather instance)
        {
            DateTime now = DateTime.Now;
            instance.TimeString = now.ToString("yyyy;MM;dd;HH;mm;ss");
            instance.Field("year").Set(now.Year);
            instance.Field("mounth").Set(now.Month);
            instance.Field("day").Set(now.Day);
            instance.Field("hour").Set(now.Hour);
            instance.Field("min").Set(now.Minute);
            instance.Field("sec").Set(now.Second);
            instance.nowyear = now.Year;
            instance.nowmounth = now.Month;
            instance.nowday = now.Day;
            instance.nowhour = now.Hour;
            instance.nowmin = now.Minute;
            instance.nowsec = now.Second;
            yield break;
        }
    }
}

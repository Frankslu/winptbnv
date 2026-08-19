using System;
using System.IO;
using System.Reflection;
using System.Security.Policy;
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
    internal class DailyMissionManager_getMissionIE_Patch
    {
        static MethodBase TargetMethod()
        {
            const string typeName = "DailyMissionManager+<getMissionIE>d__32";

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
            return true;
        }
    }

    [HarmonyPatch]
    internal static class DailyMissionManager_PostEnumerator_Patch
    {
        static MethodBase TargetMethod()
        {
            const string typeName = "DailyMissionManager+<PostEnumerator>d__40";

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
            var __this = thisField.Get<DailyMissionManager>();
            stateField.Set(-1);
            var url = __instance.Field("url").Get<string>();

            if (string.IsNullOrEmpty(url))
            {
                PluginLogger.LogError("URL is null");
                Environment.Exit(1);
            }
            else if (url.TrimEnd('/').EndsWith("/task/query", StringComparison.Ordinal))
            {
                if (state == 0)
                {
                    JObject jobject = new JObject();
                    jobject["status"] = "Success";
                    jobject["day_score"] = "114";
                    jobject["week_score"] = "514";
                    jobject["day_reward"] = "0";
                    jobject["week_reward"] = "0";
                    JArray jarray = new JArray();
                    int num = __this.MissionUI.Length;
                    for (int i = 0; i < num; i++)
                    {
                        JObject jobject2 = new JObject();
                        jobject2["id"] = (i + 1).ToString();
                        jobject2["now"] = "100";
                        jobject2["max"] = "100";
                        jobject2["status"] = "2";
                        jarray.Add(jobject2);
                    }
                    jobject["tasks"] = jarray;
                    __this.PostResult = jobject.ToString(Formatting.None);
                    __result = false;
                    return false;
                }
                else
                {
                    __result = false;
                }
            }
            else
            {
                PluginLogger.LogError("Unknown URL");
                Environment.Exit(1);
            }

            return false;
        }
    }
}

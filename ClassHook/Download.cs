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
    [HarmonyPatch]
    internal static class DownloadLoginInfo_DownloadIEnumerator_Patch
    {
        static MethodBase TargetMethod()
        {
            const string typeName = "DownloadLoginInfo+<DownloadIEnumerator>d__49";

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

        // Prefix 返回 false == 替换原方法
        static bool Prefix(object __instance, ref bool __result)
        {
            var host = __instance.Field("<>4__this").Get();
            var __this =
                host as DownloadLoginInfo
                ?? throw new ExceptionWithPos(
                    "Host is not DownloadLoginInfo: " + host.GetType().FullName
                );

            var stateField = __instance.Field("<>1__state");
            var currentField = __instance.Field("<>2__current");
            var state = (Int32)stateField.Get();
            stateField.Set(-1);

            if (state == 0)
            {
                DateTime now = DateTime.Now;
                __this.WeatherAndClock.nowyear = (float)now.Year;
                __this.WeatherAndClock.nowmounth = (float)now.Month;
                __this.WeatherAndClock.nowday = (float)now.Day;
                __this.WeatherAndClock.nowhour = (float)now.Hour;
                __this.WeatherAndClock.nowmin = (float)now.Minute;
                __this.WeatherAndClock.nowsec = (float)now.Second;
                __this.WeatherAndClock.enabled = true;
                __this.WeatherAndClock.Weather = "Unknown";

                __this.LoginProgress = 0.3f;
                Coroutine coroutine = __this.StartCoroutine(__this.WaitForLoading());
                currentField.Set(coroutine);
                stateField.Set(1);
                __result = true;
            }
            else if (state == 1)
            {
                __this.PlayerInfo.GameVersion = __this.nowVersion;
                __this.lastVersion = __this.nowVersion;
                __this.SettingFile.Test = false;
                __this.SettingFile.LoadSettingFile();

                __this.LoginProgress = 0.6f;
                Coroutine coroutine = __this.StartCoroutine(__this.WaitForLoading());
                currentField.Set(coroutine);
                stateField.Set(2);
                __result = true;
            }
            else if (state == 2)
            {
                __this.PlayerInfo.adTest = false;

                __this.StartCoroutine(__this.AutoCheckLogin());
                __this.LoginProgress = 1f;
                Coroutine coroutine = __this.StartCoroutine(__this.WaitForLoading());
                currentField.Set(coroutine);
                stateField.Set(3);
                __result = true;
            }
            else if (state == 3)
            {
                __this.ContentText.text = __this.ILM.content[24];
                __this.Logo.SetActive(false);
                __this.FixButton.SetActive(true);
                __this.LogOutButton.SetActive(true);
                // __this.Welcome.SetActive(true);
                __this.LoadingDone();

                __result = false;
            }
            else
            {
                __result = false;
            }

            return false;
        }
    }

    [HarmonyPatch(typeof(DownloadLoginInfo))]
    public static class OverrideDownloadLoginInfo
    {
        [HarmonyPrefix]
        [HarmonyPatch("Start")]
        static bool StartPrefix(DownloadLoginInfo __instance)
        {
            __instance.password_field.contentType = InputField.ContentType.Standard;
            __instance.password_field.inputType = InputField.InputType.Standard;
            string jsonContent = File.ReadAllText(
                Application.persistentDataPath + "/Account/OffLineAccount.json"
            );
            JObject obj = JObject.Parse(jsonContent);
            string nickname = obj["nickname"].ToString();
            string uid = obj["user_id"].ToString();
            //__instance.name_field.text = nickname;
            //__instance.password_field.text = uid;

            var window = GameObject.Find("Canvas").transform.Find("Window（login）");
            Text accountText = window.GetChild(2).GetComponent<Text>();
            UnityEngine.Object.Destroy(accountText.GetComponent<InternationalLanguageText>());
            accountText.text = "昵称";
            Text pswdText = window.GetChild(4).GetComponent<Text>();
            UnityEngine.Object.Destroy(pswdText.GetComponent<InternationalLanguageText>());
            pswdText.text = "UID";

            InputField nicknameField = window.GetChild(1).GetComponent<InputField>();
            InputField uidField = window.GetChild(3).GetComponent<InputField>();
            nicknameField.text = nickname;
            uidField.text = uid;

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(DownloadLoginInfo.SplitTimeString))]
        static bool SplitTimeStringPrefix(DownloadLoginInfo __instance)
        {
            DateTime now = DateTime.Now;
            __instance.WeatherAndClock.nowyear = (float)now.Year;
            __instance.WeatherAndClock.nowmounth = (float)now.Month;
            __instance.WeatherAndClock.nowday = (float)now.Day;
            __instance.WeatherAndClock.nowhour = (float)now.Hour;
            __instance.WeatherAndClock.nowmin = (float)now.Minute;
            __instance.WeatherAndClock.nowsec = (float)now.Second;
            __instance.WeatherAndClock.enabled = true;
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(DownloadLoginInfo.Post))]
        static bool PostPrefix(DownloadLoginInfo __instance, ref string __result, string url)
        {
            if (!string.IsNullOrEmpty(url))
            {
                if (url.TrimEnd('/').EndsWith("/login", StringComparison.Ordinal))
                {
                    string json = File.ReadAllText(
                        Application.persistentDataPath + "/Account/OffLineAccount.json"
                    );
                    JObject obj = JObject.Parse(json);

                    var window = GameObject.Find("Canvas").transform.Find("Window（login）");
                    InputField nicknameField = window.GetChild(1).GetComponent<InputField>();
                    InputField uidField = window.GetChild(3).GetComponent<InputField>();
                    obj["nickname"] = nicknameField.text;
                    obj["user_id"] = uidField.text;
                    File.WriteAllText(
                        Application.persistentDataPath + "/Account/OffLineAccount.json",
                        obj.ToString()
                    );
                    __result = obj.ToString();
                    return false;
                }
            }
            throw new ExceptionWithPos($"Unexpected URL in DownloadLoginInfo.Post: {url}");
        }
    }
}

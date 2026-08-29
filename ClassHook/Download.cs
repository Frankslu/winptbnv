using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    [HarmonyPatch(typeof(DownloadLoginInfo))]
    public static class OverrideDownloadLoginInfo
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(DownloadLoginInfo.DownloadIEnumerator))]
        private static bool DownloadIEnumeratorPrefix(
            DownloadLoginInfo __instance,
            ref IEnumerator __result
        )
        {
            __result = DownloadIEnumeratorLocal(__instance);
            return false;
        }

        private static IEnumerator DownloadIEnumeratorLocal(DownloadLoginInfo instance)
        {
            PluginLogger.LogInfo("Starting DownloadLoginInfoPatch.DownloadIEnumeratorLocal");
            DateTime now = DateTime.Now;
            instance.WeatherAndClock.nowyear = now.Year;
            instance.WeatherAndClock.nowmounth = now.Month;
            instance.WeatherAndClock.nowday = now.Day;
            instance.WeatherAndClock.nowhour = now.Hour;
            instance.WeatherAndClock.nowmin = now.Minute;
            instance.WeatherAndClock.nowsec = now.Second;
            instance.WeatherAndClock.enabled = true;
            instance.WeatherAndClock.Weather = "Unknown";

            instance.LoginProgress = 0.3f;
            yield return instance.StartCoroutine(instance.WaitForLoading());

            instance.PlayerInfo.GameVersion = instance.nowVersion;
            instance.lastVersion = instance.nowVersion;
            instance.SettingFile.Test = false;
            instance.SettingFile.LoadSettingFile();

            instance.LoginProgress = 0.7f;
            yield return instance.StartCoroutine(instance.WaitForLoading());

            instance.PlayerInfo.adTest = false;
            if (File.Exists(GetOfflineAccountPath()))
            {
                instance.StartCoroutine(instance.AutoCheckLogin());
                instance.LoginProgress = 1f;
                yield return instance.StartCoroutine(instance.WaitForLoading());
            }
            else
            {
                instance.LoginProgress = 1f;
                yield return instance.StartCoroutine(instance.WaitForLoading());
                CreateOfflineAccountFile();
                instance.LoginWindow.SetActive(true);
            }

            yield return new WaitForSecondsRealtime(0.5f);
            instance.ContentText.text = instance.ILM.content[24];
            instance.Logo.SetActive(false);
            instance.FixButton.SetActive(true);
            instance.LogOutButton.SetActive(true);
            instance.LoadingDone();
        }

        [HarmonyPostfix]
        [HarmonyPatch("Start")]
        static void StartPostfix(DownloadLoginInfo __instance)
        {
            __instance.password_field.contentType = InputField.ContentType.Standard;
            __instance.password_field.inputType = InputField.InputType.Standard;
            var window = GameObject.Find("Canvas").transform.Find("Window（login）");
            Text accountText = window.GetChild(2).GetComponent<Text>();
            UnityEngine.Object.Destroy(accountText.GetComponent<InternationalLanguageText>());
            accountText.text = "昵称";
            Text pswdText = window.GetChild(4).GetComponent<Text>();
            UnityEngine.Object.Destroy(pswdText.GetComponent<InternationalLanguageText>());
            pswdText.text = "UID";

            if (File.Exists(GetOfflineAccountPath()))
            {
                JObject obj = JObject.Parse(File.ReadAllText(GetOfflineAccountPath()));
                InputField nicknameField = window.GetChild(1).GetComponent<InputField>();
                InputField uidField = window.GetChild(3).GetComponent<InputField>();
                nicknameField.text = obj["nickname"].ToString();
                uidField.text = obj["user_id"].ToString();
            }

            Text versionText = GameObject
                .Find("Canvas")
                .transform.Find("VersionText")
                .GetComponent<Text>();
            versionText.text = "Lemon.260823";

            Transform canvas = GameObject.Find("Canvas")?.transform;
            Transform ADwindow = canvas?.Find("Window(AdvancedTestVersion)");
            Text errorTitleText = ADwindow.GetChild(2).GetComponent<Text>();
            Text buttonText = ADwindow.GetChild(3).GetChild(0).GetComponent<Text>();

            RemoveInternationalLanguageTexts(errorTitleText);
            RemoveInternationalLanguageTexts(buttonText);
            errorTitleText.text =
                "您的昵称或 uid 填写错误。昵称不能为空，uid不能为空且必须为十进制数字";
            buttonText.text = "返回修改";
        }

        private static void RemoveInternationalLanguageTexts(Text text)
        {
            if (text == null)
                return;

            foreach (Component languageText in text.GetComponents<InternationalLanguageText>())
            {
                if (languageText is Behaviour behaviour)
                    behaviour.enabled = false;

                UnityEngine.Object.Destroy(languageText);
            }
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
                    string json = File.ReadAllText(GetOfflineAccountPath());
                    JObject obj = JObject.Parse(json);

                    var window = GameObject.Find("Canvas").transform.Find("Window（login）");
                    InputField nicknameField = window.GetChild(1).GetComponent<InputField>();
                    InputField uidField = window.GetChild(3).GetComponent<InputField>();
                    string nickname = nicknameField.text ?? "";
                    string userId = uidField.text ?? "";
                    bool validUserId =
                        userId.Length > 0
                        && userId.All(character => character >= '0' && character <= '9');
                    if (string.IsNullOrWhiteSpace(nickname) || !validUserId)
                    {
                        obj["status"] = "Error";
                        obj["Error"] = "PasswordWrong";
                    }
                    else
                    {
                        obj["status"] = "Success";
                        obj.Remove("Error");
                    }

                    obj["nickname"] = nickname;
                    obj["user_id"] = userId;
                    File.WriteAllText(GetOfflineAccountPath(), obj.ToString());
                    __result = obj.ToString();
                    return false;
                }
            }
            throw new ExceptionWithPos($"Unexpected URL in DownloadLoginInfo.Post: {url}");
        }

        internal static string GetOfflineAccountPath()
        {
            return Path.Combine(Application.persistentDataPath, "Account", "OffLineAccount.json");
        }

        internal static void CreateOfflineAccountFile()
        {
            string accountPath = GetOfflineAccountPath();
            Directory.CreateDirectory(Path.GetDirectoryName(accountPath));

            JObject account = new JObject
            {
                ["status"] = "Success",
                ["user_id"] = "",
                ["nickname"] = "",
                ["img"] = "0",
                ["fleetAuth"] = "1",
                ["ttl"] = "9999999999",
                ["host"] = "http://114514/",
                ["fleetId"] = "1",
                ["fleetName"] = "离线舰队",
                ["daily_sign"] = "114",
                ["sign_count"] = "114",
                ["station"] = "True",
                ["expedition_count"] = "0",
                ["wish"] = "0",
                ["level_score"] = "0",
                ["timestamp"] = "0",
                ["humagear_power"] = "0",
                ["reconnect_limit"] = "0",
                ["weekly_sign"] = "0000000",
                ["mail_count"] = "0",
                ["design_vip"] = "True",
                ["linkPackage"] = "True",
                ["spy_seaplane"] = "True",
                ["fighter_seaplane"] = "True",
                ["bomber_seaplane"] = "True",
                ["rebar"] = "True",
                ["airfix"] = "True",
                ["ad_hull"] = "True",
                ["chat_ban"] = "False",
                ["bot_ban"] = "False",
                ["black_list"] = new JArray(),
                ["new_task"] = "8",
                ["new_task_type"] = "0",
                ["existed"] = "1",
                ["user"] = "offline",
                ["identity"] = "activated",
                ["is_test"] = "False",
            };

            File.WriteAllText(accountPath, account.ToString());
        }

        private static IEnumerator AutoCheckLoginLocal(DownloadLoginInfo instance)
        {
            Dictionary<string, string> dictionary = new Dictionary<string, string>();
            string result = DownloadLoginInfo.Post(instance.LoginURL, dictionary);
            JObject account = JObject.Parse(result);
            string status = account["status"].ToString();

            yield return instance.StartCoroutine(instance.WaitForLoading());
            yield return new WaitForSecondsRealtime(0.5f);

            if (status == "Error")
            {
                string error = account["Error"].ToString();
                if (error == "PasswordWrong")
                {
                    instance.FixButton.SetActive(true);
                    instance.LogOutButton.SetActive(true);
                    instance.LoginWindow.SetActive(false);
                    instance.ErrorAdvancedTest.SetActive(true);
                    instance.LoadingDone();
                }
            }
            else if (status == "Success")
            {
                instance.ReadLoginInfo(account, true);
                instance.PlayerInfo.adTest = false;
            }
            else
            {
                Debug.LogError("出现未知登录错误，其包内容为" + result);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(DownloadLoginInfo.AutoCheckLogin))]
        private static bool AutoCheckLoginPrefix(
            DownloadLoginInfo __instance,
            ref IEnumerator __result
        )
        {
            __result = AutoCheckLoginLocal(__instance);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(DownloadLoginInfo.CheckLogin))]
        private static bool CheckLoginPrefix(DownloadLoginInfo __instance)
        {
            string result = DownloadLoginInfo.Post(
                __instance.LoginURL,
                new Dictionary<string, string>()
            );
            JObject account = JObject.Parse(result);
            string status = account["status"].ToString();

            if (status == "Error" && account["Error"].ToString() == "PasswordWrong")
            {
                __instance.LoginWindow.SetActive(false);
                __instance.ErrorAdvancedTest.SetActive(true);
                return false;
            }

            if (status == "Success")
            {
                __instance.ReadLoginInfo(account, false);
                __instance.PlayerInfo.adTest = false;
                return false;
            }

            Debug.LogError("出现未知登录错误，其包内容为" + result);
            return false;
        }
    }
}

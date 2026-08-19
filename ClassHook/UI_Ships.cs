using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Policy;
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
    [HarmonyPatch(typeof(UI_Ships))]
    internal class OverrideUI_Ships
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(UI_Ships.CreatDesignFolder))]
        static bool CreatDesignFolderPrefix(
            UI_Ships __instance,
            string path,
            PlayerInfo ___playerinfo
        )
        {
            if (!Directory.Exists(path))
            {
                MonoBehaviour.print("旧存档文件夹不存在，创建文件夹");
                Directory.CreateDirectory(path);
                foreach (UnityEngine.Object @object in Resources.LoadAll("Saves"))
                {
                    XmlDocument xmlDocument = new XmlDocument();
                    xmlDocument.LoadXml(@object.ToString());
                    xmlDocument.Save(
                        string.Concat(
                            new string[]
                            {
                                Application.persistentDataPath,
                                "/Design",
                                ___playerinfo.ID,
                                "/",
                                @object.name,
                                ".xml",
                            }
                        )
                    );
                }
                foreach (FileInfo fileInfo in new DirectoryInfo(path).GetFiles())
                {
                    string filename = string.Concat(
                        new string[]
                        {
                            Application.persistentDataPath,
                            "/Design",
                            ___playerinfo.ID,
                            "/",
                            fileInfo.Name,
                        }
                    );
                    XmlDocument xmlDocument2 = new XmlDocument();
                    xmlDocument2.Load(filename);
                    XmlNodeList childNodes = xmlDocument2.SelectSingleNode("root").ChildNodes;
                }
                ___playerinfo.GetComponent<ShipAuthenticationManager>().RegisterNewDevice();
            }
            return false;
        }
    }

    [HarmonyPatch]
    internal class UI_Ships_PostEnumerator_Patch
    {
        static MethodBase TargetMethod()
        {
            const string typeName = "UI_Ships+<PostEnumerator>d__60";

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
            var __this = thisField.Get<UI_Ships>();
            stateField.Set(-1);
            /// upload / check /
            var url = __instance.Field("url").Get<string>();
            if (string.IsNullOrEmpty(url))
            {
                PluginLogger.LogError("URL is null");
                Environment.Exit(1);
            }
            else if (url.EndsWith("/upload/check/", StringComparison.Ordinal))
            {
                if (state == 0)
                {
                    List<string> list = new List<string>();
                    string text = Application.persistentDataPath + "/Ship";
                    if (Directory.Exists(text))
                    {
                        foreach (FileInfo fileInfo in new DirectoryInfo(text).GetFiles("*.xml"))
                        {
                            list.Add(fileInfo.Name.Replace(".xml", ""));
                        }
                    }
                    JArray jarray = new JArray();
                    foreach (string value in list)
                    {
                        JObject jobject = new JObject();
                        jobject["name"] = value;
                        jobject["is_money_ship"] = "0";
                        jobject["busy"] = "false";
                        jobject["daily_first_win"] = "0";
                        jarray.Add(jobject);
                    }
                    JObject jobject2 = new JObject();
                    jobject2["status"] = "OK";
                    jobject2["ships"] = jarray;
                    __this.PostResult = jobject2.ToString(
                        Newtonsoft.Json.Formatting.None,
                        Array.Empty<JsonConverter>()
                    );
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
                Environment.Exit(1);
            }

            return false;
        }
    }
}

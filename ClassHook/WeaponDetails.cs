using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml.Linq;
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
    [HarmonyPatch(typeof(WeaponDetails))]
    internal class OverrideWeaponDetails
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(WeaponDetails.Post))]
        static bool PostPrefix(string url, ref string __result)
        {
            if (url.Contains("/belonging/weapon_skin/"))
            {
                JObject data = new JObject
                {
                    ["unlock_weapon_skin_ids"] = new JArray(), // 空数组
                    ["all_weapon_skin_ids"] = new JArray(), // 空数组
                };
            }
            else if (url.Contains("/tech/weapon_additions/"))
            {
                JObject jobject = new JObject
                {
                    ["reload"] = 1.0,
                    ["rotate"] = 1.0,
                    ["accuracy"] = 1.0,
                    ["piercing"] = 1.0,
                };
                __result = JsonConvert.SerializeObject(jobject);
            }
            else
            {
                var a = (JObject)JsonConvert.DeserializeObject("");
            }
            return false;
        }
    }
}

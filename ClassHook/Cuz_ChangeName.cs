using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml;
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
    [HarmonyPatch(typeof(Cuz_ChangeName))]
    internal class OverrideCuz_ChangeName
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(Cuz_ChangeName.onClick))]
        static bool onClickPrefix(Cuz_ChangeName __instance)
        {
            __instance.Placeholder = __instance.transform.Find("Placeholder").GetComponent<Text>();
            __instance.InputText = __instance.transform.GetComponent<InputField>();
            __instance.InfoWindow = GameObject
                .Find("Canvas_Menu")
                .transform.Find("info(rename)")
                .gameObject;
            if (GameObject.Find("PlayerInfo") != null)
            {
                __instance.PlayerInfo = GameObject.Find("PlayerInfo").GetComponent<PlayerInfo>();
            }
            if (__instance.InputText.text == "")
            {
                __instance.setMask(false);
                return false;
            }
            if (__instance.InputText.text == __instance.Placeholder.text)
            {
                __instance.InputText.text = "";
                __instance.setMask(false);
                return false;
            }

            // 直接使用原始输入，不做任何过滤
            string text4 = __instance.InputText.text;
            string text6 = __instance.Placeholder.text;
            string str =
                Application.persistentDataPath + "/Design" + __instance.PlayerInfo.ID + "/";
            string text7 = str + text6 + ".xml";
            string text8 = str + text4 + ".xml";
            string text9 = Application.persistentDataPath + "/DesignThumbnail/" + text6 + ".jpg";
            string text10 = Application.persistentDataPath + "/DesignThumbnail/" + text4 + ".jpg";

            if (File.Exists(text8))
            {
                __instance.InfoWindow.SetActive(true);
                GameObject.Find("CustomizationShipPanel").transform.SetSiblingIndex(0);
                __instance.InputText.text = "";
            }
            else if (!File.Exists(text8))
            {
                if (File.Exists(text10))
                {
                    File.Delete(text10);
                }
                XmlDocument xmlDocument = new XmlDocument();
                xmlDocument.Load(text7);
                foreach (object obj in xmlDocument.SelectSingleNode("root").ChildNodes)
                {
                    XmlElement xmlElement = (XmlElement)obj;
                    if (xmlElement.Name == "ShipInfo")
                    {
                        xmlElement.SetAttribute("ShipName", text4);
                    }
                }
                xmlDocument.Save(text8);
                File.Delete(text7);
                if (File.Exists(text9))
                {
                    File.Copy(text9, text10);
                    File.Delete(text9);
                }
                GameObject.Find("UIManager").GetComponent<UI_Ships>().Reload();
            }
            __instance.setMask(false);
            return false;
        }
    }
}

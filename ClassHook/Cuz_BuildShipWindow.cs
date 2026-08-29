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
    [HarmonyPatch(typeof(Cuz_BuildShipWindow))]
    internal class OverrideCuz_BuildShipWindow
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(Cuz_BuildShipWindow.SelectDesignUI))]
        static bool SelectDesignUIPrefix(Cuz_BuildShipWindow __instance)
        {
            if (__instance.ILM != null)
            {
                __instance.BuildButtonText.text = __instance.ILM.content[114];
                __instance.Built_ToAcceptSceneButtonText.text = __instance.ILM.content[114];
                return false;
            }
            __instance.BuildButtonText.text = "建造";
            __instance.Built_ToAcceptSceneButtonText.text = "建造";
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Cuz_BuildShipWindow.CountStartOnClick))]
        static bool CountStartOnClickPrefix(Cuz_BuildShipWindow __instance)
        {
            string shipName = __instance.ShipName;
            string userId = __instance.UserInfo.ID;
            string shipPath = Application.persistentDataPath + "/Design" + userId + "/";
            string imagePath = Application.persistentDataPath + "/DesignThumbnail/";
            string designFile = shipPath + shipName + ".xml";

            __instance.ShipPath = shipPath;
            __instance.ImgPath = imagePath;
            __instance.acceptButton.SetActive(false);
            __instance.cancelButton.SetActive(false);

            if (!File.Exists(designFile))
            {
                __instance.BuidFailText.text = __instance.ILM.content[122];
                __instance.BuildFailWindow.SetActive(true);
                __instance.BuyMoneyButton.SetActive(false);
                __instance.gameObject.SetActive(false);
                return false;
            }

            __instance.confirmID = shipName;
            __instance.confirmName = shipName;
            __instance.Text.text =
                __instance.ILM.content[114]
                + " : "
                + shipName
                + "\n"
                + __instance.ILM.content[128].Replace("[needMoney]", "0")
                + "\n"
                + __instance
                    .ILM.content[129]
                    .Replace("[needHour]", "0")
                    .Replace("[needMin]", "0")
                    .Replace("[needSec]", "0");
            __instance.acceptButton.SetActive(true);
            __instance.cancelButton.SetActive(true);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Cuz_BuildShipWindow.Build))]
        static bool BuildPrefix(
            Cuz_BuildShipWindow __instance,
            string buildShipName,
            string buildShipID
        )
        {
            string sourceShip = __instance.ShipPath + buildShipName + ".xml";
            string shipDirectory = Application.persistentDataPath + "/Ship/";
            string destinationShip = shipDirectory + buildShipName + ".xml";

            if (File.Exists(sourceShip))
            {
                Directory.CreateDirectory(shipDirectory);
                File.Copy(sourceShip, destinationShip, true);

                string sourceThumbnail = __instance.ImgPath + buildShipName + ".jpg";
                string thumbnailDirectory = Application.persistentDataPath + "/ShipThumbnail/";
                string destinationThumbnail = thumbnailDirectory + buildShipName + ".jpg";
                if (File.Exists(sourceThumbnail))
                {
                    Directory.CreateDirectory(thumbnailDirectory);
                    File.Copy(sourceThumbnail, destinationThumbnail, true);
                }
                Debug.LogError($"舰船 {buildShipName} 已经造好");
            }

            __instance.gameObject.SetActive(false);
            __instance.BackButton.onClick.Invoke();
            __instance.EnterShipPlantButton.onClick.Invoke();
            GameObject.Find("Canvas").transform.Find("主界面").gameObject.SetActive(false);
            return false;
        }
    }
}

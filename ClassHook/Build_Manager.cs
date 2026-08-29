using System;
using System.Collections;
using System.Collections.Generic;
using System.Dynamic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Xml;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using PTBnv.Utils;
using UnityEngine;
using UnityEngine.PostProcessing;
using UnityEngine.UI;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(Build_Manager))]
    internal class OverrideBuild_Manager
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(Build_Manager.GetTechTree))]
        static bool GetTechTreePrefix(Build_Manager __instance)
        {
            __instance.weaponAuthorizatio = new List<string>();
            for (int i = 0; i <= 103; i++)
            {
                __instance.weaponAuthorizatio.Add("1100" + i.ToString("D3"));
            }
            __instance.WM.teahOnly.isOn = (
                int.Parse(__instance.playerInfo.ID) % 2 == 0
                && int.Parse(__instance.playerInfo.ID) > 125000
            );
            __instance.WM.filter();
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Build_Manager.Post))]
        static bool PostPrefix(Build_Manager __instance, string url, ref string __result)
        {
            if (url.EndsWith("/mod/list/", StringComparison.Ordinal))
            {
                __result = "{\"mod_list\":[]}";
            }
            else if (url.EndsWith("/component/add/", StringComparison.Ordinal))
            {
                goto Unkown;
            }
            else if (url.EndsWith("/design/md5s/create/", StringComparison.Ordinal))
            {
                return false;
            }
            else if (url.EndsWith("/tech/unlock_nodes/", StringComparison.Ordinal))
            {
                goto Unkown;
            }
            else if (url.EndsWith("/user/info/", StringComparison.Ordinal))
            {
                string json = File.ReadAllText(
                    Path.Combine(Application.persistentDataPath, "Account", "OffLineAccount.json")
                );
                __result = json;
            }
            return false;
            Unkown:
            PluginLogger.LogError($"Unknown URL: {url}");
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Build_Manager.CheckSuspended))]
        static bool CheckSuspendedPrefix(Build_Manager __instance)
        {
            __instance.DevelopAuthority = true;
            __instance.ship = GameObject.FindGameObjectWithTag("Core");
            __instance.parttotalcounts = 0;
            __instance.rebarTotalCounts = 0;

            foreach (Transform child in __instance.ship.transform)
            {
                if (
                    child.gameObject.activeInHierarchy
                    && child.name != "SelectCameraCore"
                    && child.name != "WaterLine"
                    && child.name != "ShipLine(Clone)"
                    && child.name != "ShipPaint"
                    && child.name != "Applique"
                    && child.name != "ShipRebar(Clone)"
                    && child.name != "RebarGroup"
                    && child.name != "AirfixGO(Clone)"
                    && child.name != "ArmorBoard(Clone)"
                    && child.name != "PartMod(Clone)"
                    && child.name != "ShipADHull(Clone)"
                )
                {
                    __instance.parttotalcounts++;
                }
                else if (child.name == "ArmorBoard(Clone)")
                {
                    ArmorBoardGO armorBoard = child.GetComponent<ArmorBoardGO>();
                    __instance.parttotalcounts += (int)(armorBoard.Size.x * armorBoard.Size.y);
                }
            }

            __instance.partCounts.text = " " + __instance.parttotalcounts;
            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch("CountPartIenumerator")]
        static void CountPartIenumeratorPostfix(Build_Manager __instance, ref IEnumerator __result)
        {
            __result = CountPartIenumeratorLocal(__instance, __result);
        }

        private static IEnumerator CountPartIenumeratorLocal(
            Build_Manager instance,
            IEnumerator original
        )
        {
            while (original != null && original.MoveNext())
            {
                yield return original.Current;
            }

            if (instance.OverlapPartA != null && instance.OverlapPartB != null)
            {
                instance.overlapPartTips.text = string.Concat(
                    instance.ILM.content[956],
                    instance.OverlapPartA.GetComponent<PartAttribute>().partName,
                    instance.OverlapPartA.transform.localPosition,
                    "\n",
                    instance.ILM.content[957],
                    instance.OverlapPartB.GetComponent<PartAttribute>().partName,
                    instance.OverlapPartB.transform.localPosition
                );
            }

            if (!instance.ChimneyOverlapGO.activeSelf)
            {
                yield break;
            }

            instance.ChimneyOverlapGO.SetActive(false);
            int warningCount = Math.Max(0, instance.Field("WarningCount").Get<int>() - 1);
            int errorCount = instance.Field("ErrorCount").Get<int>();
            instance.Field("WarningCount").Set(warningCount);
            instance.HideConsole.SetActive(errorCount + warningCount != 0);
            instance.WarningImg.color =
                warningCount == 0 ? new Color(0.596f, 0.596f, 0.596f) : new Color(1f, 0.8353f, 0f);
            instance.WarningText.text = warningCount.ToString();

            if (errorCount > 0)
            {
                instance.ExitTips.text =
                    instance.ILM.content[648] + "\n" + instance.ILM.content[498];
            }
            else if (warningCount > 0)
            {
                instance.ExitTips.text =
                    instance.ILM.content[649] + "\n" + instance.ILM.content[498];
            }
            else
            {
                instance.ExitTips.text = instance.ILM.content[498];
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Build_Manager), "AwakeAndLoadShip")]
        static bool AwakeAndLoadShipPrefix(Build_Manager __instance, ref IEnumerator __result)
        {
            __result = NovyjLoad(__instance);
            return false;
        }

        // Build_Manager
        // Token: 0x060003F6 RID: 1014 RVA: 0x00008C2F File Offset: 0x00006E2F
        static IEnumerator NovyjLoad(Build_Manager __instance)
        {
            Camera MainCamera = Camera.main;
            if (GameObject.FindGameObjectWithTag("InternationalLanguageManager") != null)
            {
                __instance.ILM = GameObject
                    .FindGameObjectWithTag("InternationalLanguageManager")
                    .GetComponent<InternationalLanguageManager>();
            }
            if (GameObject.Find("PlayerInfo") != null)
            {
                __instance.playerInfo = GameObject.Find("PlayerInfo").GetComponent<PlayerInfo>();
                __instance
                    .Field("DESmanager")
                    .Set(__instance.playerInfo.GetComponent<DESManager>());
                __instance.playerInfoID = __instance.playerInfo.ID;
                __instance.DevelopAuthority = __instance.playerInfo.DevelopFleet;
                __instance.ShipLineAuthorizatio = __instance.playerInfo.ShipLineAuthorization;
                __instance.ShipRebarAuthorizatio = __instance.playerInfo.ShipRebarAuthorization;
                __instance.ShuiZhenAuthorizatio = __instance.playerInfo.ShuiZhenAuthorization;
                __instance.ShuiZhanAuthorizatio = __instance.playerInfo.ShuiZhanAuthorization;
                __instance.ShuiGongAuthorizatio = __instance.playerInfo.ShuiGongAuthorization;
                __instance.adDesignerAuthorizatio = __instance.playerInfo.AdDesignerAuthorization;
                __instance.adHullAuthorizatio = __instance.playerInfo.AdHullAuthorization;
                __instance.AirfixAuthorizatio = __instance.playerInfo.AirfixAuthorization;
                //__instance.host = __instance.playerInfo.host;
                __instance.playerInfo.ForceFreshOnline();
                if (__instance.adDesignerAuthorizatio)
                {
                    __instance.ShipLineAuthorizatio = true;
                    __instance.ShipRebarAuthorizatio = true;
                    __instance.adHullAuthorizatio = true;
                    __instance.AirfixAuthorizatio = true;
                }
                __instance.PartCountTips.text = string.Concat(
                    new string[]
                    {
                        __instance.ILM.content[625],
                        "\n",
                        __instance.ILM.content[626],
                        "\n",
                        __instance.ILM.content[627],
                        "\n",
                        __instance
                            .ILM.content[628]
                            .Replace(
                                "[partCount]",
                                (__instance.playerInfo.shipyardLevel * 100 + 1400).ToString()
                            ),
                        "\n",
                        __instance.ILM.content[1061],
                    }
                );
                __instance.GetTechTree();
            }
            else
            {
                __instance.PartCountTips.text = string.Concat(
                    new string[]
                    {
                        __instance.ILM.content[625],
                        "\n",
                        __instance.ILM.content[626],
                        "\n",
                        __instance.ILM.content[627],
                        "\n",
                        __instance.ILM.content[628].Replace("[partCount]", "1500"),
                        "\n",
                        __instance.ILM.content[1061],
                    }
                );
                __instance.weaponAuthorizatio = new List<string>();
            }
            if (
                GameObject.Find("MainCanvas") != null
                && GameObject.Find("SettingFile") != null
                && GameObject.Find("SettingFile").GetComponent<LoadSetting>().Quality == "Low"
            )
            {
                GameObject
                    .Find("MainCanvas")
                    .transform.Find("Panel_Menu")
                    .Find("Button_CloseShadow")
                    .GetComponent<Button>()
                    .onClick.Invoke();
            }
            if (__instance.LowQuality)
            {
                Camera.main.transform.Find("Directional light").gameObject.SetActive(false);
                MainCamera.GetComponent<PostProcessingBehaviour>().enabled = false;
                __instance
                    .panelInfo.transform.parent.Find("Panel_Menu")
                    .Find("Button_OpenShadow")
                    .gameObject.SetActive(false);
                __instance
                    .panelInfo.transform.parent.Find("Panel_Menu")
                    .Find("Button_CloseShadow")
                    .gameObject.SetActive(false);
            }
            if (
                Application.platform == RuntimePlatform.WindowsPlayer
                || Application.platform == RuntimePlatform.WindowsEditor
            )
            {
                UnityEngine.Object.Destroy(__instance.Error_MODPlanformError);
            }
            bool HaveRebar = false;
            bool HaveAirfix = false;
            __instance.Field("engineCount").Set(0);
            __instance.Field("hp").Set(1000);
            __instance.Field("cuzMessager").Set(GameObject.Find("CuzMessager"));
            __instance.Field("runMessager").Set(GameObject.Find("RunMessager"));
            if (GameObject.Find("BuildMessager") != null)
            {
                GameObject buildMessager = GameObject.Find("BuildMessager");
                __instance.Field("buildMessager").Set(buildMessager);
                __instance
                    .Field("firstEnter")
                    .Set(buildMessager.GetComponent<Build_Messager>().isFirstEnter);
            }
            __instance.partCounts.text = " ";
            if (GameObject.Find("BuildMessager") != null)
            {
                if (
                    __instance
                        .Field("buildMessager")
                        .Get<GameObject>()
                        .GetComponent<Build_Messager>()
                        .PrefabsNumber == 1
                )
                {
                    __instance.parentObject = __instance.shipPrefabs1;
                }
                else
                {
                    __instance.parentObject = __instance.shipPrefabs0;
                }
            }
            if (GameObject.Find("CuzMessager") != null)
            {
                string shipName = __instance
                    .Field("cuzMessager")
                    .Get<GameObject>()
                    .GetComponent<Cuz_Massager>()
                    .shipName;
                string text3;
                //Debug.LogWarning($"走的有CM的线路");
                text3 = Path.Combine(
                    Application.persistentDataPath,
                    "Design" + __instance.playerInfoID,
                    shipName + ".xml"
                );
                bool chimneyUseOfficalShall = __instance
                    .Field("cuzMessager")
                    .Get<GameObject>()
                    .GetComponent<Cuz_Massager>()
                    .EasyDesign;
                string DESKey = "";
                string id = "";
                if (chimneyUseOfficalShall)
                {
                    text3 = Path.Combine(
                        Application.persistentDataPath,
                        "Temp",
                        "EasyDesign",
                        shipName + ".xml"
                    );
                    id = "UB_DF";
                }
                __instance.shipName = shipName;
                XmlDocument xmlDocument2 = new XmlDocument();
                xmlDocument2.Load(text3);
                XmlNodeList childNodes2 = xmlDocument2.SelectSingleNode("root").ChildNodes;
                new FileInfo(
                    Path.Combine(
                        Application.persistentDataPath,
                        "Design" + __instance.playerInfoID,
                        shipName + ".xml"
                    )
                );
                Vector3 chimneyEngineRoomCount = Vector3.zero;
                bool XMLWasModifiedWith3rdPartyApplications = false;
                string DESKey2 = "";
                foreach (object obj23 in childNodes2)
                {
                    XmlElement xmlElement19 = (XmlElement)obj23;
                    if (xmlElement19.Name == "CheakCode")
                    {
                        string attribute22 = xmlElement19.GetAttribute("Designer");
                        //这里有修改，存了ID
                        OriginalDesignerID = attribute22;
                        string attribute23 = xmlElement19.GetAttribute("DesignTime");
                        int num5 = 2016 + __instance.playerInfo.GetComponent<DESManager>().XiangDay;
                        if (attribute22 != "UnKown")
                        {
                            num5 =
                                int.Parse(attribute22)
                                + __instance.playerInfo.GetComponent<DESManager>().XiangDay;
                        }
                        string text4 = (long.Parse(attribute23) + (long)num5).ToString("D8");
                        DESKey2 = text4.Substring(text4.Length - 8);
                    }
                    if (xmlElement19.Name == "CopyWriting")
                    {
                        __instance.CopyWriting = xmlElement19.GetAttribute("Text");
                    }
                    if (xmlElement19.Name == "Collaborators")
                    {
                        foreach (object obj24 in xmlElement19.ChildNodes)
                        {
                            XmlElement xmlElement20 = (XmlElement)obj24;
                            if (xmlElement20.Name == "Collaborator")
                            {
                                __instance.Collaborators.Add(xmlElement20.GetAttribute("Id"));
                            }
                        }
                    }
                    if (xmlElement19.Name == "ShipType")
                    {
                        DESKey = xmlElement19.GetAttribute("type");
                        chimneyEngineRoomCount.x = float.Parse(
                            xmlElement19.GetAttribute("bridgePosX")
                        );
                        chimneyEngineRoomCount.z = float.Parse(
                            xmlElement19.GetAttribute("bridgePosZ")
                        );
                    }
                    if (xmlElement19.Name == "ShipCard")
                    {
                        float num6 = 0f;
                        float num7 = 0f;
                        foreach (object obj25 in xmlElement19.ChildNodes)
                        {
                            XmlElement xmlElement21 = (XmlElement)obj25;
                            if (xmlElement21.Name == "MainWeapon")
                            {
                                num6 = float.Parse(xmlElement21.GetAttribute("Value"));
                            }
                            if (xmlElement21.Name == "Displacement")
                            {
                                num7 = 27f * float.Parse(xmlElement21.GetAttribute("Value"));
                            }
                            if (xmlElement21.Name == "Designer")
                            {
                                OriginalDesignerName = xmlElement21.GetAttribute("Value");
                            }
                        }
                        if (num6 == 0f)
                        {
                            id = "UB_DF";
                        }
                        else if (num6 <= 155f)
                        {
                            if (num7 < 6000f)
                            {
                                id = "DD_DF";
                            }
                            else if (num7 < 15000f)
                            {
                                id = "CL_DF";
                            }
                            else
                            {
                                id = "CS_DF";
                            }
                        }
                        else if (num6 <= 203f)
                        {
                            id = "CA_DF";
                        }
                        else if (num6 <= 330f)
                        {
                            if (num7 < 15000f)
                            {
                                id = "BM_DF";
                            }
                            else
                            {
                                id = "BC_DF";
                            }
                        }
                        else if (num7 < 15000f)
                        {
                            id = "BM_DF";
                        }
                        else
                        {
                            id = "BB_DF";
                        }
                    }
                }
                byte[] data = File.ReadAllBytes(text3);
                string md = __instance.GetMd5(data);
                foreach (
                    string text5 in __instance
                        .playerInfo.GetComponent<ShipAuthenticationManager>()
                        .ShipMD5s
                )
                {
                    if (md == text5)
                    {
                        XMLWasModifiedWith3rdPartyApplications = false;
                        break;
                    }
                }
                foreach (object obj26 in childNodes2)
                {
                    XmlElement partinfo = (XmlElement)obj26;
                    yield return new WaitForFixedUpdate();
                    if (partinfo.Name == "ShipInfo")
                    {
                        __instance
                            .Field("parent")
                            .Set(
                                UnityEngine.Object.Instantiate<GameObject>(__instance.parentObject)
                            );
                        Vector3 zero31 = Vector3.zero;
                        zero31.x = float.Parse(partinfo.GetAttribute("CorePosX"));
                        zero31.y = float.Parse(partinfo.GetAttribute("CorePosY"));
                        zero31.z = float.Parse(partinfo.GetAttribute("CorePosZ"));
                        __instance.Field("parent").Get<GameObject>().transform.position = zero31;
                        __instance
                            .Field("totalX")
                            .Set(float.Parse(partinfo.GetAttribute("TotalX")));
                        yield return new WaitForFixedUpdate();
                        MainCamera.GetComponent<FoucusCamera>().enabled = true;
                        MainCamera.GetComponent<Touch_DockCamera>().enabled = true;
                    }
                    if (partinfo.Name == "parts")
                    {
                        float PartCount = (float)partinfo.ChildNodes.Count;
                        float i = 0f;
                        foreach (object obj27 in partinfo.ChildNodes)
                        {
                            XmlElement part = (XmlElement)obj27;
                            float num2 = i;
                            i = num2 + 1f;
                            __instance.Progress.text = (i / PartCount * 90f).ToString("F2") + "%";
                            if (part.Name == "part")
                            {
                                string id2 = part.GetAttribute("Id");
                                if (id2 == "-1" || id2 == "-1" || id2 == "-1")
                                {
                                    continue;
                                }
                                if (id2 == "110000300")
                                {
                                    id2 = "110004500";
                                }
                                else if (id2 == "110000330")
                                {
                                    id2 = "110004530";
                                }
                                string path2 = "Prefabs/DockModel/" + id2;
                                if (part.GetAttribute("Name") == "" && !chimneyUseOfficalShall)
                                {
                                    __instance.Error_3rdPartyApplications.SetActive(false);
                                }
                                Vector3 scale = Vector3.zero;
                                Vector3 rot = Vector3.zero;
                                Vector3 pos = Vector3.one;
                                Color col = Color.gray;
                                int weaponMinRotate = 180;
                                int weaponMaxRotate = -180;
                                float weaponCorePosY = 0f;
                                bool chimneyUseOfficalShall2 = true;
                                Vector3 chimneyEngineRoomCount2 = Vector3.zero;
                                foreach (object obj28 in part.ChildNodes)
                                {
                                    XmlElement xmlElement22 = (XmlElement)obj28;
                                    if (xmlElement22.Name == "Rotation")
                                    {
                                        rot.z = (float)(
                                            (int)float.Parse(xmlElement22.GetAttribute("RotZ"))
                                        );
                                        rot.y = (float)(
                                            (int)float.Parse(xmlElement22.GetAttribute("RotY"))
                                        );
                                        rot.x = (float)(
                                            (int)float.Parse(xmlElement22.GetAttribute("RotX"))
                                        );
                                        rot.x = (float)((int)((rot.x + 360f + 45f) / 90f) % 4 * 90);
                                        rot.y = (float)((int)((rot.y + 360f + 45f) / 90f) % 4 * 90);
                                        rot.z = (float)((int)((rot.z + 360f + 45f) / 90f) % 4 * 90);
                                    }
                                    else if (xmlElement22.Name == "position")
                                    {
                                        scale.z = float.Parse(xmlElement22.GetAttribute("posZ"));
                                        scale.y = float.Parse(xmlElement22.GetAttribute("posY"));
                                        scale.x = float.Parse(xmlElement22.GetAttribute("posX"));
                                        scale.x =
                                            (float)((int)((double)((scale.x + 10000f) * 2f) + 0.5))
                                                / 2f
                                            - 10000f;
                                        scale.y =
                                            (float)((int)((double)((scale.y + 10000f) * 2f) + 0.5))
                                                / 2f
                                            - 10000f;
                                        scale.z =
                                            (float)((int)((double)((scale.z + 10000f) * 2f) + 0.5))
                                                / 2f
                                            - 10000f;
                                    }
                                    else if (xmlElement22.Name == "Color")
                                    {
                                        col.r = float.Parse(xmlElement22.GetAttribute("ColorR"));
                                        col.g = float.Parse(xmlElement22.GetAttribute("ColorG"));
                                        col.b = float.Parse(xmlElement22.GetAttribute("ColorB"));
                                        //这里修改了颜色逻辑
                                        if (col.r > 1 && col.r < 255)
                                        {
                                            if (col.r < 10)
                                            {
                                                col.a = ((int)col.r) / 10f;
                                                col.r = col.r - 10 * col.a;
                                            }
                                            else if (col.r < 20)
                                            {
                                                col.a = ((int)col.r - 10) / 10f;
                                                col.r = 256f;
                                            }
                                        }
                                    }
                                    else if (xmlElement22.Name == "adScale")
                                    {
                                        pos.x = float.Parse(xmlElement22.GetAttribute("ScaX"));
                                        pos.y = float.Parse(xmlElement22.GetAttribute("ScaY"));
                                        pos.z = float.Parse(xmlElement22.GetAttribute("ScaZ"));
                                    }
                                    else if (xmlElement22.Name == "WeaponAimArea")
                                    {
                                        weaponMinRotate = int.Parse(
                                            xmlElement22.GetAttribute("positive_c")
                                        );
                                        weaponMaxRotate = int.Parse(
                                            xmlElement22.GetAttribute("reverse_c")
                                        );
                                    }
                                    else if (xmlElement22.Name == "appearance")
                                    {
                                        chimneyUseOfficalShall2 = (
                                            xmlElement22.GetAttribute("official") == "1"
                                        );
                                    }
                                    else if (xmlElement22.Name == "turbine")
                                    {
                                        chimneyEngineRoomCount2.x = (float)
                                            int.Parse(xmlElement22.GetAttribute("countX"));
                                        chimneyEngineRoomCount2.z = (float)
                                            int.Parse(xmlElement22.GetAttribute("countY"));
                                    }
                                    else if (xmlElement22.Name == "WeaponCore")
                                    {
                                        weaponCorePosY = float.Parse(
                                            xmlElement22.GetAttribute("CorePosY")
                                        );
                                    }
                                }
                                GameObject gameObject4;
                                if (!__instance.Field("immediateLoadDesign").Get<bool>())
                                {
                                    ResourceRequest rr = Resources.LoadAsync<GameObject>(path2);
                                    yield return rr;
                                    GameObject prefab =
                                        rr.asset as GameObject
                                        ?? throw new InvalidOperationException(
                                            $"Resource '{path2}' is not a GameObject."
                                        );
                                    gameObject4 = UnityEngine.Object.Instantiate<GameObject>(
                                        prefab
                                    );
                                    rr = null;
                                }
                                else
                                {
                                    GameObject prefab =
                                        Resources.Load(path2) as GameObject
                                        ?? throw new InvalidOperationException(
                                            $"Resource '{path2}' is not a GameObject."
                                        );
                                    gameObject4 = UnityEngine.Object.Instantiate<GameObject>(
                                        prefab
                                    );
                                }
                                gameObject4.transform.parent = __instance
                                    .Field("parent")
                                    .Get<GameObject>()
                                    .transform;
                                gameObject4.transform.localPosition = scale;
                                gameObject4.transform.localEulerAngles = rot;
                                int num8 = int.Parse(id2);
                                if (id2 == "121" && part.GetAttribute("Name") == "Dock")
                                {
                                    gameObject4.transform.localPosition +=
                                        gameObject4.transform.up * 0.5f;
                                }
                                if (id2 == "121" || num8 >= 110000000 && num8 < 160000000)
                                {
                                    gameObject4.transform.localScale = pos;
                                }
                                if (num8 >= 130000000 && num8 < 140000000)
                                {
                                    gameObject4
                                        .GetComponent<ChimneyAttributes>()
                                        .LoadChimney(
                                            chimneyUseOfficalShall2,
                                            chimneyEngineRoomCount2
                                        );
                                }
                                else if (
                                    (num8 >= 110000000 && num8 < 111000000)
                                    || (num8 >= 113000000 && num8 < 114000000)
                                )
                                {
                                    if (gameObject4.GetComponent<WeaponRotateAttibute>() != null)
                                    {
                                        WeaponRotateAttibute component8 =
                                            gameObject4.GetComponent<WeaponRotateAttibute>();
                                        component8.maxRotate_constraint = weaponMinRotate;
                                        component8.minRotate_constraint = weaponMaxRotate;
                                        component8.weaponCorePosY = weaponCorePosY;
                                    }
                                    foreach (object obj29 in part.ChildNodes)
                                    {
                                        XmlElement xmlElement23 = (XmlElement)obj29;
                                        if (xmlElement23.Name == "painters")
                                        {
                                            foreach (object obj30 in xmlElement23.ChildNodes)
                                            {
                                                XmlElement xmlElement24 = (XmlElement)obj30;
                                                string attribute24 = xmlElement24.GetAttribute(
                                                    "name"
                                                );
                                                string attribute25 = xmlElement24.GetAttribute(
                                                    "texID"
                                                );
                                                Vector3 zero32 = Vector3.zero;
                                                zero32.x = float.Parse(
                                                    xmlElement24.GetAttribute("posX")
                                                );
                                                zero32.y = float.Parse(
                                                    xmlElement24.GetAttribute("posY")
                                                );
                                                zero32.z = float.Parse(
                                                    xmlElement24.GetAttribute("posZ")
                                                );
                                                Vector3 zero33 = Vector3.zero;
                                                zero33.x = float.Parse(
                                                    xmlElement24.GetAttribute("rotX")
                                                );
                                                zero33.y = float.Parse(
                                                    xmlElement24.GetAttribute("rotY")
                                                );
                                                zero33.z = float.Parse(
                                                    xmlElement24.GetAttribute("rotZ")
                                                );
                                                Vector2 zero34 = Vector2.zero;
                                                zero34.x = float.Parse(
                                                    xmlElement24.GetAttribute("height")
                                                );
                                                zero34.y = float.Parse(
                                                    xmlElement24.GetAttribute("width")
                                                );
                                                string from3 = "game";
                                                try
                                                {
                                                    from3 = xmlElement24.GetAttribute("from");
                                                }
                                                catch { }
                                                __instance.ShipPainterManager.LoadPainter(
                                                    attribute24,
                                                    zero32,
                                                    zero33,
                                                    attribute25,
                                                    zero34,
                                                    from3,
                                                    gameObject4.transform
                                                );
                                            }
                                        }
                                        if (xmlElement23.Name == "mods")
                                        {
                                            bool flag2 = false;
                                            List<string> list7 = new List<string>();
                                            List<string> list8 = new List<string>();
                                            List<string> list9 = new List<string>();
                                            List<string> list10 = new List<string>();
                                            foreach (object obj31 in xmlElement23.ChildNodes)
                                            {
                                                XmlElement xmlElement25 = (XmlElement)obj31;
                                                flag2 = true;
                                                string attribute26 = xmlElement25.GetAttribute(
                                                    "modID"
                                                );
                                                if (xmlElement25.GetAttribute("modType") == "Test")
                                                {
                                                    list7.Add(attribute26);
                                                }
                                                else
                                                {
                                                    list8.Add(attribute26);
                                                }
                                            }
                                            if (list7.Count > 0)
                                            {
                                                //这里删了东西，是关于联网获取mod列表的
                                                foreach (object obj32 in xmlElement23.ChildNodes)
                                                {
                                                    XmlElement xmlElement26 = (XmlElement)obj32;
                                                    string attribute27 = xmlElement26.GetAttribute(
                                                        "modID"
                                                    );
                                                    if (
                                                        xmlElement26.GetAttribute("modType")
                                                        == "Test"
                                                    )
                                                    {
                                                        Vector3 zero35 = Vector3.zero;
                                                        zero35.x = float.Parse(
                                                            xmlElement26.GetAttribute("posX")
                                                        );
                                                        zero35.y = float.Parse(
                                                            xmlElement26.GetAttribute("posY")
                                                        );
                                                        zero35.z = float.Parse(
                                                            xmlElement26.GetAttribute("posZ")
                                                        );
                                                        Vector3 zero36 = Vector3.zero;
                                                        zero36.x = float.Parse(
                                                            xmlElement26.GetAttribute("rotX")
                                                        );
                                                        zero36.y = float.Parse(
                                                            xmlElement26.GetAttribute("rotY")
                                                        );
                                                        zero36.z = float.Parse(
                                                            xmlElement26.GetAttribute("rotZ")
                                                        );
                                                        Color white6 = Color.white;
                                                        white6.r = float.Parse(
                                                            xmlElement26.GetAttribute("colR")
                                                        );
                                                        white6.g = float.Parse(
                                                            xmlElement26.GetAttribute("colG")
                                                        );
                                                        white6.b = float.Parse(
                                                            xmlElement26.GetAttribute("colB")
                                                        );
                                                        PartModGO component9 = UnityEngine
                                                            .Object.Instantiate<GameObject>(
                                                                __instance.modGOPrefab,
                                                                gameObject4.transform
                                                            )
                                                            .GetComponent<PartModGO>();
                                                        component9.modID = attribute27;
                                                        component9.modType = "Test";
                                                        component9.manager =
                                                            __instance.dockModManager;
                                                        component9.shaftYaw = !(
                                                            xmlElement26.GetAttribute("shaftType")
                                                            == "Pitch"
                                                        );
                                                        component9.MainRenderer.material.color =
                                                            white6;
                                                        component9.transform.localPosition = zero35;
                                                        component9.transform.localEulerAngles =
                                                            zero36;
                                                        component9.loadSaveAndCheck(true);
                                                    }
                                                }
                                            }
                                            if (list8.Count > 0)
                                            {
                                                //这里删了东西，是关于联网获取mod列表的
                                                foreach (object obj33 in xmlElement23.ChildNodes)
                                                {
                                                    XmlElement xmlElement27 = (XmlElement)obj33;
                                                    string attribute28 = xmlElement27.GetAttribute(
                                                        "modID"
                                                    );
                                                    if (
                                                        xmlElement27.GetAttribute("modType")
                                                        == "Public"
                                                    )
                                                    {
                                                        Vector3 zero37 = Vector3.zero;
                                                        zero37.x = float.Parse(
                                                            xmlElement27.GetAttribute("posX")
                                                        );
                                                        zero37.y = float.Parse(
                                                            xmlElement27.GetAttribute("posY")
                                                        );
                                                        zero37.z = float.Parse(
                                                            xmlElement27.GetAttribute("posZ")
                                                        );
                                                        Vector3 zero38 = Vector3.zero;
                                                        zero38.x = float.Parse(
                                                            xmlElement27.GetAttribute("rotX")
                                                        );
                                                        zero38.y = float.Parse(
                                                            xmlElement27.GetAttribute("rotY")
                                                        );
                                                        zero38.z = float.Parse(
                                                            xmlElement27.GetAttribute("rotZ")
                                                        );
                                                        Color white7 = Color.white;
                                                        white7.r = float.Parse(
                                                            xmlElement27.GetAttribute("colR")
                                                        );
                                                        white7.g = float.Parse(
                                                            xmlElement27.GetAttribute("colG")
                                                        );
                                                        white7.b = float.Parse(
                                                            xmlElement27.GetAttribute("colB")
                                                        );
                                                        PartModGO component10 = UnityEngine
                                                            .Object.Instantiate<GameObject>(
                                                                __instance.modGOPrefab,
                                                                gameObject4.transform
                                                            )
                                                            .GetComponent<PartModGO>();
                                                        component10.modID = attribute28;
                                                        component10.modType = "Public";
                                                        component10.manager =
                                                            __instance.dockModManager;
                                                        component10.shaftYaw = !(
                                                            xmlElement27.GetAttribute("shaftType")
                                                            == "Pitch"
                                                        );
                                                        component10.MainRenderer.material.color =
                                                            white7;
                                                        component10.transform.localPosition =
                                                            zero37;
                                                        component10.transform.localEulerAngles =
                                                            zero38;
                                                        component10.loadSaveAndCheck(true);
                                                    }
                                                }
                                            }
                                            if (
                                                Application.platform
                                                    != RuntimePlatform.WindowsPlayer
                                                && Application.platform
                                                    != RuntimePlatform.WindowsEditor
                                                && flag2
                                            )
                                            {
                                                __instance.Error_MODPlanformError.SetActive(true);
                                            }
                                        }
                                    }
                                }
                                Renderer component11 = gameObject4.GetComponent<Renderer>();
                                component11.material.color = col;
                                if (!__instance.LowQuality)
                                {
                                    component11.material.shader = Shader.Find(
                                        "VacuumShaders/The Amazing Wireframe/Standard"
                                    );
                                    if (col.a != 1f)
                                    {
                                        component11.material.shader = Diffuse;
                                    }
                                }
                                if (
                                    __instance.HDLineBox
                                    && int.Parse(id2) >= 110000000
                                    && gameObject4.GetComponent<LODSwitcher>() != null
                                )
                                {
                                    gameObject4.GetComponent<LODSwitcher>().enabled = false;
                                    gameObject4.GetComponent<MeshFilter>().mesh = gameObject4
                                        .GetComponent<LODSwitcher>()
                                        .lodMeshes[0];
                                }
                                id2 = null;
                                scale = default(Vector3);
                                rot = default(Vector3);
                                pos = default(Vector3);
                                col = default(Color);
                                chimneyEngineRoomCount2 = default(Vector3);
                            }
                            part = null;
                        }
                        yield return new WaitForSeconds(0.2f);
                        Debug.LogWarning("完成读取");
                    }
                    if (partinfo.Name == "lines")
                    {
                        bool flag7 = false;
                        foreach (object obj34 in partinfo.ChildNodes)
                        {
                            XmlElement xmlElement28 = (XmlElement)obj34;
                            flag7 = true;
                            string attribute29 = xmlElement28.GetAttribute("name");
                            Vector3 zero39 = Vector3.zero;
                            zero39.x = float.Parse(xmlElement28.GetAttribute("startX"));
                            zero39.y = float.Parse(xmlElement28.GetAttribute("startY"));
                            zero39.z = float.Parse(xmlElement28.GetAttribute("startZ"));
                            Vector3 zero40 = Vector3.zero;
                            zero40.x = float.Parse(xmlElement28.GetAttribute("endX"));
                            zero40.y = float.Parse(xmlElement28.GetAttribute("endY"));
                            zero40.z = float.Parse(xmlElement28.GetAttribute("endZ"));
                            float height4 = float.Parse(xmlElement28.GetAttribute("height"));
                            float width3 = float.Parse(xmlElement28.GetAttribute("width"));
                            if (zero39 != Vector3.zero || zero40 != Vector3.zero)
                            {
                                __instance.shipLineManager.LoadLine(
                                    attribute29,
                                    zero39,
                                    zero40,
                                    height4,
                                    width3
                                );
                            }
                        }
                        if (!__instance.ShipLineAuthorizatio && flag7)
                        {
                            __instance.Error_DontHaveShipLineAuthorizatio.SetActive(true);
                        }
                    }
                    else if (partinfo.Name == "lines2")
                    {
                        bool chimneyUseOfficalShall2 = false;
                        foreach (object obj35 in partinfo.ChildNodes)
                        {
                            XmlElement xmlElement29 = (XmlElement)obj35;
                            string attribute30 = xmlElement29.GetAttribute("name");
                            Vector3 zero41 = Vector3.zero;
                            zero41.x = float.Parse(xmlElement29.GetAttribute("startX"));
                            zero41.y = float.Parse(xmlElement29.GetAttribute("startY"));
                            zero41.z = float.Parse(xmlElement29.GetAttribute("startZ"));
                            Vector3 zero42 = Vector3.zero;
                            zero42.x = float.Parse(xmlElement29.GetAttribute("endX"));
                            zero42.y = float.Parse(xmlElement29.GetAttribute("endY"));
                            zero42.z = float.Parse(xmlElement29.GetAttribute("endZ"));
                            float height5 = float.Parse(xmlElement29.GetAttribute("height"));
                            float width4 = float.Parse(xmlElement29.GetAttribute("width"));
                            if (zero41 != Vector3.zero || zero42 != Vector3.zero)
                            {
                                ShipLineModel LM = __instance.shipLineManager.LoadLine(
                                    attribute30,
                                    zero41,
                                    zero42,
                                    height5,
                                    width4
                                );
                                foreach (object obj36 in xmlElement29.ChildNodes)
                                {
                                    XmlElement part = (XmlElement)obj36;
                                    if (!__instance.Field("immediateLoadDesign").Get<bool>())
                                    {
                                        yield return null;
                                    }
                                    if (part.Name == "signalFlag")
                                    {
                                        LM.LoadFlag(
                                            float.Parse(part.GetAttribute("pos")),
                                            part.GetAttribute("type")
                                        );
                                    }
                                    part = null;
                                }
                                LM = null;
                            }
                        }
                        if (!__instance.ShipLineAuthorizatio && chimneyUseOfficalShall2)
                        {
                            __instance.Error_DontHaveShipLineAuthorizatio.SetActive(true);
                        }
                    }
                    else if (partinfo.Name == "CheakCode")
                    {
                        __instance.Designer = partinfo.GetAttribute("Designer");
                        OriginalDesignerID = __instance.Designer;
                    }
                    if (partinfo.Name == "painters")
                    {
                        bool flag8 = false;
                        foreach (object obj37 in partinfo.ChildNodes)
                        {
                            XmlElement xmlElement30 = (XmlElement)obj37;
                            flag8 = true;
                            string attribute31 = xmlElement30.GetAttribute("name");
                            string attribute32 = xmlElement30.GetAttribute("texID");
                            Vector3 zero43 = Vector3.zero;
                            zero43.x = float.Parse(xmlElement30.GetAttribute("posX"));
                            zero43.y = float.Parse(xmlElement30.GetAttribute("posY"));
                            zero43.z = float.Parse(xmlElement30.GetAttribute("posZ"));
                            Vector3 zero44 = Vector3.zero;
                            zero44.x = float.Parse(xmlElement30.GetAttribute("rotX"));
                            zero44.y = float.Parse(xmlElement30.GetAttribute("rotY"));
                            zero44.z = float.Parse(xmlElement30.GetAttribute("rotZ"));
                            Vector2 zero45 = Vector2.zero;
                            zero45.x = float.Parse(xmlElement30.GetAttribute("height"));
                            zero45.y = float.Parse(xmlElement30.GetAttribute("width"));
                            string from4 = "game";
                            try
                            {
                                from4 = xmlElement30.GetAttribute("from");
                            }
                            catch { }
                            __instance.ShipPainterManager.LoadPainter(
                                attribute31,
                                zero43,
                                zero44,
                                attribute32,
                                zero45,
                                from4,
                                null
                            );
                        }
                        if (
                            !__instance.playerInfo.isZunGuiDeFuFeiLaoYe
                            && __instance.adDesignerAuthorizatio
                            && flag8
                        )
                        {
                            __instance.Error_DontHaveShipPainterAuthorizatio.SetActive(false);
                        }
                    }
                    if (partinfo.Name == "appliques")
                    {
                        __instance.ShipAppliqueManager.GetAppliqueCount();
                        foreach (object obj38 in partinfo.ChildNodes)
                        {
                            XmlElement xmlElement31 = (XmlElement)obj38;
                            string attribute33 = xmlElement31.GetAttribute("name");
                            string attribute34 = xmlElement31.GetAttribute("AppliqueID");
                            Vector3 zero46 = Vector3.zero;
                            zero46.x = float.Parse(xmlElement31.GetAttribute("posX"));
                            zero46.y = float.Parse(xmlElement31.GetAttribute("posY"));
                            zero46.z = float.Parse(xmlElement31.GetAttribute("posZ"));
                            Vector3 zero47 = Vector3.zero;
                            zero47.x = float.Parse(xmlElement31.GetAttribute("rotX"));
                            zero47.y = float.Parse(xmlElement31.GetAttribute("rotY"));
                            zero47.z = float.Parse(xmlElement31.GetAttribute("rotZ"));
                            float num9 = float.Parse(xmlElement31.GetAttribute("size"));
                            try
                            {
                                __instance.ShipAppliqueManager.LoadApplique(
                                    attribute34,
                                    zero46,
                                    zero47,
                                    num9,
                                    attribute33,
                                    true
                                );
                            }
                            catch
                            {
                                Debug.LogError("存在一枚异常的贴花" + attribute34 + "，已自动移除");
                            }
                        }
                        __instance.ShipAppliqueManager.AppliqueInfoPanel.SetActive(true);
                        __instance.ShipAppliqueManager.NewAppliequePanel.SetActive(false);
                    }
                    if (partinfo.Name == "rebars")
                    {
                        float i = 0f;
                        float PartCount = (float)partinfo.ChildNodes.Count;
                        foreach (object obj39 in partinfo.ChildNodes)
                        {
                            XmlElement part = (XmlElement)obj39;
                            HaveRebar = true;
                            float num2 = i;
                            i = num2 + 1f;
                            __instance.Progress.text =
                                (i / PartCount * 10f + 90f).ToString("F2") + "%";
                            if (!__instance.Field("immediateLoadDesign").Get<bool>())
                            {
                                yield return null;
                            }
                            if (part.Name == "group")
                            {
                                string attribute35 = part.GetAttribute("name");
                                Vector3 zero48 = Vector3.zero;
                                zero48.x = float.Parse(part.GetAttribute("posX"));
                                zero48.y = float.Parse(part.GetAttribute("posY"));
                                zero48.z = float.Parse(part.GetAttribute("posZ"));
                                Vector3 zero49 = Vector3.zero;
                                zero49.x = float.Parse(part.GetAttribute("rotX"));
                                zero49.y = float.Parse(part.GetAttribute("rotY"));
                                zero49.z = float.Parse(part.GetAttribute("rotZ"));
                                int id4 = int.Parse(part.GetAttribute("id"));
                                __instance.ShipRebarManager.LoadGroup(
                                    attribute35,
                                    zero48,
                                    zero49,
                                    id4
                                );
                            }
                            else
                            {
                                string attribute36 = part.GetAttribute("name");
                                Vector3 zero50 = Vector3.zero;
                                zero50.x = float.Parse(part.GetAttribute("posX"));
                                zero50.y = float.Parse(part.GetAttribute("posY"));
                                zero50.z = float.Parse(part.GetAttribute("posZ"));
                                Vector3 zero51 = Vector3.zero;
                                zero51.x = float.Parse(part.GetAttribute("rotX"));
                                zero51.y = float.Parse(part.GetAttribute("rotY"));
                                zero51.z = float.Parse(part.GetAttribute("rotZ"));
                                Vector3 zero52 = Vector3.zero;
                                zero52.x = float.Parse(part.GetAttribute("childrotX"));
                                zero52.y = float.Parse(part.GetAttribute("childrotY"));
                                zero52.z = float.Parse(part.GetAttribute("childrotZ"));
                                Color white8 = Color.white;
                                white8.r = float.Parse(part.GetAttribute("colorR"));
                                white8.g = float.Parse(part.GetAttribute("colorG"));
                                white8.b = float.Parse(part.GetAttribute("colorB"));
                                float d_start2 = float.Parse(part.GetAttribute("diameterStart"));
                                float d_end2 = float.Parse(part.GetAttribute("diameterEnd"));
                                int count3 = int.Parse(part.GetAttribute("lineCount"));
                                float height6 = float.Parse(part.GetAttribute("height"));
                                float variant2 = 0f;
                                if (part.GetAttribute("variant") != "")
                                {
                                    variant2 = float.Parse(part.GetAttribute("variant"));
                                }
                                float hallowOut2 = 0f;
                                if (part.GetAttribute("hallowOut") != "")
                                {
                                    hallowOut2 = float.Parse(part.GetAttribute("hallowOut"));
                                }
                                int groupID2 = -1;
                                if (part.GetAttribute("group") != "")
                                {
                                    groupID2 = int.Parse(part.GetAttribute("group"));
                                }
                                __instance.ShipRebarManager.LoadRebar(
                                    attribute36,
                                    zero50,
                                    zero51,
                                    zero52,
                                    white8,
                                    count3,
                                    height6,
                                    d_start2,
                                    d_end2,
                                    variant2,
                                    hallowOut2,
                                    groupID2
                                );
                            }
                            part = null;
                        }
                        if (!__instance.ShipRebarAuthorizatio && HaveRebar)
                        {
                            __instance.Error_DontHaveShipRebarAuthorizatio.SetActive(true);
                        }
                    }
                    if (partinfo.Name == "airfixs")
                    {
                        foreach (object obj40 in partinfo.ChildNodes)
                        {
                            XmlElement xmlElement32 = (XmlElement)obj40;
                            HaveAirfix = true;
                            string attribute37 = xmlElement32.GetAttribute("name");
                            Vector3 zero53 = Vector3.zero;
                            zero53.x = float.Parse(xmlElement32.GetAttribute("posX"));
                            zero53.y = float.Parse(xmlElement32.GetAttribute("posY"));
                            zero53.z = float.Parse(xmlElement32.GetAttribute("posZ"));
                            Vector3 zero54 = Vector3.zero;
                            zero54.x = float.Parse(xmlElement32.GetAttribute("rotX"));
                            zero54.y = float.Parse(xmlElement32.GetAttribute("rotY"));
                            zero54.z = float.Parse(xmlElement32.GetAttribute("rotZ"));
                            Vector3 zero55 = Vector3.zero;
                            zero55.x = float.Parse(xmlElement32.GetAttribute("scaleX"));
                            zero55.y = float.Parse(xmlElement32.GetAttribute("scaleY"));
                            zero55.z = float.Parse(xmlElement32.GetAttribute("scaleZ"));
                            Color white9 = Color.white;
                            white9.r = float.Parse(xmlElement32.GetAttribute("colR"));
                            white9.g = float.Parse(xmlElement32.GetAttribute("colG"));
                            white9.b = float.Parse(xmlElement32.GetAttribute("colB"));
                            float thickness2 = float.Parse(xmlElement32.GetAttribute("thickness"));
                            List<Vector3> list11 = new List<Vector3>();
                            foreach (object obj41 in xmlElement32.ChildNodes)
                            {
                                XmlElement xmlElement33 = (XmlElement)obj41;
                                Vector3 zero56 = Vector3.zero;
                                zero56.x = float.Parse(xmlElement33.GetAttribute("x"));
                                zero56.y = float.Parse(xmlElement33.GetAttribute("y"));
                                zero56.z = float.Parse(xmlElement33.GetAttribute("z"));
                                list11.Add(zero56);
                            }
                            GameObject gameObject5 = __instance.airfixManager.CreatAirfix(
                                list11,
                                thickness2,
                                zero55.x,
                                zero55.y,
                                zero55.z,
                                white9,
                                attribute37,
                                true
                            );
                            gameObject5.transform.localPosition = zero53;
                            gameObject5.transform.localEulerAngles = zero54;
                        }
                        if (!__instance.AirfixAuthorizatio && HaveAirfix)
                        {
                            __instance.Error_DontHaveAirfixAuthorizatio.SetActive(true);
                        }
                    }
                    if (partinfo.Name == "armorboards")
                    {
                        foreach (object obj42 in partinfo.ChildNodes)
                        {
                            XmlElement xmlElement34 = (XmlElement)obj42;
                            string attribute38 = xmlElement34.GetAttribute("name");
                            try
                            {
                                Vector3 zero57 = Vector3.zero;
                                if (xmlElement34.GetAttribute("posX") != "")
                                {
                                    zero57.x = float.Parse(xmlElement34.GetAttribute("posX"));
                                    zero57.y = float.Parse(xmlElement34.GetAttribute("posY"));
                                    zero57.z = float.Parse(xmlElement34.GetAttribute("posZ"));
                                }
                                else
                                {
                                    zero57.x = float.Parse(
                                        __instance
                                            .Field("DESmanager")
                                            .Get<DESManager>()
                                            .DecryptDES(
                                                xmlElement34.GetAttribute("posXen"),
                                                DESKey2
                                            )
                                    );
                                    zero57.y = float.Parse(
                                        __instance
                                            .Field("DESmanager")
                                            .Get<DESManager>()
                                            .DecryptDES(
                                                xmlElement34.GetAttribute("posYen"),
                                                DESKey2
                                            )
                                    );
                                    zero57.z = float.Parse(
                                        __instance
                                            .Field("DESmanager")
                                            .Get<DESManager>()
                                            .DecryptDES(
                                                xmlElement34.GetAttribute("posZen"),
                                                DESKey2
                                            )
                                    );
                                }
                                Vector3 zero58 = Vector3.zero;
                                if (xmlElement34.GetAttribute("rotX") != "")
                                {
                                    zero58.x = float.Parse(xmlElement34.GetAttribute("rotX"));
                                    zero58.y = float.Parse(xmlElement34.GetAttribute("rotY"));
                                    zero58.z = float.Parse(xmlElement34.GetAttribute("rotZ"));
                                }
                                else
                                {
                                    zero58.x = float.Parse(
                                        __instance
                                            .Field("DESmanager")
                                            .Get<DESManager>()
                                            .DecryptDES(
                                                xmlElement34.GetAttribute("rotXen"),
                                                DESKey2
                                            )
                                    );
                                    zero58.y = float.Parse(
                                        __instance
                                            .Field("DESmanager")
                                            .Get<DESManager>()
                                            .DecryptDES(
                                                xmlElement34.GetAttribute("rotYen"),
                                                DESKey2
                                            )
                                    );
                                    zero58.z = float.Parse(
                                        __instance
                                            .Field("DESmanager")
                                            .Get<DESManager>()
                                            .DecryptDES(
                                                xmlElement34.GetAttribute("rotZen"),
                                                DESKey2
                                            )
                                    );
                                }
                                Vector3 zero59 = Vector3.zero;
                                zero59.x = float.Parse(xmlElement34.GetAttribute("sizeX"));
                                zero59.y = float.Parse(xmlElement34.GetAttribute("sizeY"));
                                zero59.z = float.Parse(xmlElement34.GetAttribute("sizeZ"));
                                Color white10 = Color.white;
                                white10.r = float.Parse(xmlElement34.GetAttribute("colR"));
                                white10.g = float.Parse(xmlElement34.GetAttribute("colG"));
                                white10.b = float.Parse(xmlElement34.GetAttribute("colB"));
                                __instance.ArmorBoardManager.LoadArmorBoard(
                                    zero57,
                                    zero58,
                                    zero59,
                                    white10,
                                    attribute38
                                );
                            }
                            catch
                            {
                                Debug.LogError(
                                    "装甲板" + attribute38 + "的信息疑似被篡改，无法读取"
                                );
                            }
                        }
                    }
                    if (partinfo.Name == "seaspyplanes")
                    {
                        bool flag9 = false;
                        bool flag10 = false;
                        bool flag11 = false;
                        foreach (object obj43 in partinfo.ChildNodes)
                        {
                            XmlElement xmlElement35 = (XmlElement)obj43;
                            string attribute39 = xmlElement35.GetAttribute("id");
                            int count4 = int.Parse(xmlElement35.GetAttribute("count"));
                            foreach (
                                Transform transform2 in __instance.SpySeaPlaneParent.parent.GetComponentsInChildren<Transform>(
                                    true
                                )
                            )
                            {
                                if (
                                    transform2.name == "NewPlane"
                                    && transform2.Find(attribute39) != null
                                )
                                {
                                    HangarMenuModel component12 = transform2
                                        .Find(attribute39)
                                        .GetComponent<HangarMenuModel>();
                                    __instance.hangarManager.addPlane(
                                        component12,
                                        transform2.parent,
                                        count4
                                    );
                                    if (
                                        component12.attribute.type
                                        == PlaneAttribute.planeType.spyWaterPlane
                                    )
                                    {
                                        flag9 = true;
                                    }
                                    else if (
                                        component12.attribute.type
                                        == PlaneAttribute.planeType.waterBomber
                                    )
                                    {
                                        flag10 = true;
                                    }
                                    else if (
                                        component12.attribute.type
                                        == PlaneAttribute.planeType.waterFighter
                                    )
                                    {
                                        flag11 = true;
                                    }
                                }
                            }
                        }
                        if (!__instance.ShuiZhenAuthorizatio && flag9)
                        {
                            __instance.Error_DontHaveShuiZhenAuthorizatio.SetActive(true);
                        }
                        if (!__instance.ShuiGongAuthorizatio && flag10)
                        {
                            __instance.Error_DontHaveShuiGongAuthorizatio.SetActive(true);
                        }
                        if (!__instance.ShuiZhanAuthorizatio && flag11)
                        {
                            __instance.Error_DontHaveShuiZhanAuthorizatio.SetActive(true);
                        }
                    }
                    if (partinfo.Name == "mods")
                    {
                        bool flag12 = false;
                        List<string> list12 = new List<string>();
                        List<string> list13 = new List<string>();
                        List<string> list14 = new List<string>();
                        List<string> list15 = new List<string>();
                        foreach (object obj44 in partinfo.ChildNodes)
                        {
                            XmlElement xmlElement36 = (XmlElement)obj44;
                            flag12 = true;
                            string attribute40 = xmlElement36.GetAttribute("modID");
                            if (xmlElement36.GetAttribute("modType") == "Test")
                            {
                                list12.Add(attribute40);
                            }
                            else
                            {
                                list13.Add(attribute40);
                            }
                        }
                        if (list12.Count > 0)
                        {
                            //这里删了东西，是关于联网获取mod列表的
                            foreach (object obj45 in partinfo.ChildNodes)
                            {
                                XmlElement xmlElement37 = (XmlElement)obj45;
                                string attribute41 = xmlElement37.GetAttribute("modID");
                                if (xmlElement37.GetAttribute("modType") == "Test")
                                {
                                    Vector3 zero60 = Vector3.zero;
                                    zero60.x = float.Parse(xmlElement37.GetAttribute("posX"));
                                    zero60.y = float.Parse(xmlElement37.GetAttribute("posY"));
                                    zero60.z = float.Parse(xmlElement37.GetAttribute("posZ"));
                                    Vector3 zero61 = Vector3.zero;
                                    zero61.x = float.Parse(xmlElement37.GetAttribute("rotX"));
                                    zero61.y = float.Parse(xmlElement37.GetAttribute("rotY"));
                                    zero61.z = float.Parse(xmlElement37.GetAttribute("rotZ"));
                                    Color white11 = Color.white;
                                    white11.r = float.Parse(xmlElement37.GetAttribute("colR"));
                                    white11.g = float.Parse(xmlElement37.GetAttribute("colG"));
                                    white11.b = float.Parse(xmlElement37.GetAttribute("colB"));
                                    PartModGO component13 = UnityEngine
                                        .Object.Instantiate<GameObject>(
                                            __instance.modGOPrefab,
                                            __instance.Field("parent").Get<GameObject>().transform
                                        )
                                        .GetComponent<PartModGO>();
                                    component13.modID = attribute41;
                                    component13.modType = "Test";
                                    component13.manager = __instance.dockModManager;
                                    component13.shaftYaw = true;
                                    component13.MainRenderer.material.color = white11;
                                    component13.transform.localPosition = zero60;
                                    component13.transform.localEulerAngles = zero61;
                                    component13.loadSaveAndCheck(true);
                                }
                            }
                        }
                        if (list13.Count > 0)
                        {
                            //这里删了东西，是关于联网获取mod列表的
                            foreach (object obj46 in partinfo.ChildNodes)
                            {
                                XmlElement xmlElement38 = (XmlElement)obj46;
                                string attribute42 = xmlElement38.GetAttribute("modID");
                                if (xmlElement38.GetAttribute("modType") == "Public")
                                {
                                    Vector3 zero62 = Vector3.zero;
                                    zero62.x = float.Parse(xmlElement38.GetAttribute("posX"));
                                    zero62.y = float.Parse(xmlElement38.GetAttribute("posY"));
                                    zero62.z = float.Parse(xmlElement38.GetAttribute("posZ"));
                                    Vector3 zero63 = Vector3.zero;
                                    zero63.x = float.Parse(xmlElement38.GetAttribute("rotX"));
                                    zero63.y = float.Parse(xmlElement38.GetAttribute("rotY"));
                                    zero63.z = float.Parse(xmlElement38.GetAttribute("rotZ"));
                                    Color white12 = Color.white;
                                    white12.r = float.Parse(xmlElement38.GetAttribute("colR"));
                                    white12.g = float.Parse(xmlElement38.GetAttribute("colG"));
                                    white12.b = float.Parse(xmlElement38.GetAttribute("colB"));
                                    PartModGO component14 = UnityEngine
                                        .Object.Instantiate<GameObject>(
                                            __instance.modGOPrefab,
                                            __instance.Field("parent").Get<GameObject>().transform
                                        )
                                        .GetComponent<PartModGO>();
                                    component14.modID = attribute42;
                                    component14.modType = "Public";
                                    component14.manager = __instance.dockModManager;
                                    component14.shaftYaw = true;
                                    component14.MainRenderer.material.color = white12;
                                    component14.transform.localPosition = zero62;
                                    component14.transform.localEulerAngles = zero63;
                                    component14.loadSaveAndCheck(true);
                                }
                            }
                        }
                        if (
                            Application.platform != RuntimePlatform.WindowsPlayer
                            && Application.platform != RuntimePlatform.WindowsEditor
                            && flag12
                        )
                        {
                            __instance.Error_MODPlanformError.SetActive(true);
                        }
                    }
                    if (partinfo.Name == "adHull")
                    {
                        bool flag17 = false;
                        DockADHullManager component15 =
                            __instance.GetComponent<DockADHullManager>();
                        foreach (object obj47 in partinfo.ChildNodes)
                        {
                            XmlElement xmlElement39 = (XmlElement)obj47;
                            flag17 = true;
                            if (component15.SADH == null)
                            {
                                GameObject gameObject6 = UnityEngine.Object.Instantiate<GameObject>(
                                    component15.ShipADHullPrefab,
                                    __instance.Field("parent").Get<GameObject>().transform
                                );
                                Vector3 zero64 = Vector3.zero;
                                zero64.x = float.Parse(partinfo.GetAttribute("posX"));
                                zero64.y = float.Parse(partinfo.GetAttribute("posY"));
                                zero64.z = float.Parse(partinfo.GetAttribute("posZ"));
                                component15.hullCenterPosX.text = zero64.x.ToString();
                                component15.hullCenterPosY.text = zero64.y.ToString();
                                component15.hullCenterPosZ.text = zero64.z.ToString();
                                gameObject6.transform.localPosition = zero64;
                                gameObject6.transform.localEulerAngles = Vector3.zero;
                                component15.SADH = gameObject6.GetComponent<ShipADHull>();
                                component15.SADH.showHullType = __instance
                                    .Field("LS")
                                    .Get<LoadSetting>()
                                    .dockHullShowType;
                                component15.waterLineSlider.value = float.Parse(
                                    partinfo.GetAttribute("waterLineHeight")
                                );
                                component15.changeShipHullWaterLine(false);
                                int value7 = 0;
                                if (int.TryParse(partinfo.GetAttribute("dock"), out value7))
                                {
                                    component15.DockMatDropDown.value = value7;
                                }
                                else
                                {
                                    component15.DockMatDropDown.value = 0;
                                }
                                int value8 = 0;
                                try
                                {
                                    if (int.TryParse(partinfo.GetAttribute("rail"), out value8))
                                    {
                                        component15.railDropDown.value = value8;
                                    }
                                    else
                                    {
                                        component15.railDropDown.value = 0;
                                    }
                                }
                                catch
                                {
                                    component15.railDropDown.value = 0;
                                }
                                component15.SADH.hullMaterial =
                                    UnityEngine.Object.Instantiate<Material>(
                                        component15.SADH.defaultMaterial
                                    );
                                component15.SADH.waterLineMaterial =
                                    UnityEngine.Object.Instantiate<Material>(
                                        component15.SADH.defaultMaterial
                                    );
                                Color gray3 = Color.gray;
                                gray3.r = float.Parse(partinfo.GetAttribute("hullColorR"));
                                gray3.g = float.Parse(partinfo.GetAttribute("hullColorG"));
                                gray3.b = float.Parse(partinfo.GetAttribute("hullColorB"));
                                component15.changeHullColorSlider_Up_R.value = gray3.r * 255f;
                                component15.changeHullColorSlider_Up_G.value = gray3.g * 255f;
                                component15.changeHullColorSlider_Up_B.value = gray3.b * 255f;
                                Color gray4 = Color.gray;
                                gray4.r = float.Parse(partinfo.GetAttribute("waterLineColorR"));
                                gray4.g = float.Parse(partinfo.GetAttribute("waterLineColorG"));
                                gray4.b = float.Parse(partinfo.GetAttribute("waterLineColorB"));
                                component15.changeHullColorSlider_Low_R.value = gray4.r * 255f;
                                component15.changeHullColorSlider_Low_G.value = gray4.g * 255f;
                                component15.changeHullColorSlider_Low_B.value = gray4.b * 255f;
                                component15.SADH.refreColor();
                            }
                            List<Vector2> list16 = new List<Vector2>();
                            foreach (object obj48 in xmlElement39.ChildNodes)
                            {
                                XmlElement xmlElement40 = (XmlElement)obj48;
                                Vector2 one2 = Vector2.one;
                                one2.x = float.Parse(xmlElement40.GetAttribute("x"));
                                one2.y = float.Parse(xmlElement40.GetAttribute("y"));
                                list16.Add(one2);
                            }
                            float pos3 = float.Parse(xmlElement39.GetAttribute("pos"));
                            string attribute43 = xmlElement39.GetAttribute("name");
                            string attribute44 = xmlElement39.GetAttribute("dock");
                            string railType2 = "0";
                            try
                            {
                                railType2 = xmlElement39.GetAttribute("rail");
                            }
                            catch { }
                            component15.loadSlice(
                                attribute43,
                                component15.SADH.loadSlice(pos3, list16, attribute44, railType2)
                            );
                        }
                        if (flag17)
                        {
                            if (__instance.adHullAuthorizatio || __instance.adDesignerAuthorizatio)
                            {
                                component15.SADH.refreshWaterLine();
                            }
                            else
                            {
                                component15.RemoveAllADHull();
                                __instance.Error_DontHaveADHullAuthorizatio.SetActive(true);
                            }
                        }
                    }
                    partinfo = null;
                }
                if (
                    XMLWasModifiedWith3rdPartyApplications
                    && !__instance.DevelopAuthority
                    && !chimneyUseOfficalShall
                )
                {
                    __instance.Error_3rdPartyApplications.SetActive(false);
                }
                if (DESKey == "")
                {
                    Debug.Log(id);
                    __instance
                        .Field("shipTypeBuffSelectManager")
                        .Get<ShipTypeBuffSelectManager>()
                        .selectShipType(ShipTypeBuffDataBase.string2classDic[id]);
                    __instance
                        .Field("shipTypeBuffSelectManager")
                        .Get<ShipTypeBuffSelectManager>()
                        .autoSelectType = true;
                    __instance
                        .Field("shipTypeBuffSelectManager")
                        .Get<ShipTypeBuffSelectManager>()
                        .autoSelectBridge = true;
                    __instance
                        .Field("shipTypeBuffSelectManager")
                        .Get<ShipTypeBuffSelectManager>()
                        .RefreshBridge();
                }
                else if (DESKey == "auto")
                {
                    __instance
                        .Field("shipTypeBuffSelectManager")
                        .Get<ShipTypeBuffSelectManager>()
                        .selectShipType(ShipTypeBuffDataBase.string2classDic[id]);
                    __instance
                        .Field("shipTypeBuffSelectManager")
                        .Get<ShipTypeBuffSelectManager>()
                        .autoSelectType = true;
                    if (chimneyEngineRoomCount.x > 5000f)
                    {
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .autoSelectBridge = true;
                    }
                    else
                    {
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .bridgePosX = chimneyEngineRoomCount.x;
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .bridgePosZ = chimneyEngineRoomCount.z;
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .autoSelectBridge = false;
                    }
                }
                else
                {
                    __instance
                        .Field("shipTypeBuffSelectManager")
                        .Get<ShipTypeBuffSelectManager>()
                        .selectShipType(ShipTypeBuffDataBase.string2classDic[DESKey]);
                    __instance
                        .Field("shipTypeBuffSelectManager")
                        .Get<ShipTypeBuffSelectManager>()
                        .autoSelectType = false;
                    if (chimneyEngineRoomCount.x > 5000f)
                    {
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .autoSelectBridge = true;
                    }
                    else
                    {
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .bridgePosX = chimneyEngineRoomCount.x;
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .bridgePosZ = chimneyEngineRoomCount.z;
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .autoSelectBridge = false;
                    }
                }
                __instance
                    .Field("shipTypeBuffSelectManager")
                    .Get<ShipTypeBuffSelectManager>()
                    .RefreshBridge();
                DESKey = null;
                id = null;
                chimneyEngineRoomCount = default(Vector3);
                DESKey2 = null;
            }
            else if (GameObject.Find("CuzMessager") == null)
            {
                Debug.LogWarning($"走的没CM的线路");
                if (__instance.Field("firstEnter").Get<bool>())
                {
                    string DESKey2 = __instance
                        .Field("buildMessager")
                        .Get<GameObject>()
                        .GetComponent<Build_Messager>()
                        .useTemplateID;
                    if (DESKey2 != "")
                    {
                        __instance.parentObject = __instance.shipPrefabs0;
                    }
                    GameObject temple = UnityEngine.Object.Instantiate<GameObject>(
                        __instance.parentObject
                    );
                    temple.transform.position = new Vector3(0f, 0f, 0f);
                    if (__instance.Field("buildMessager").Get<GameObject>() != null)
                    {
                        temple.name = __instance
                            .Field("buildMessager")
                            .Get<GameObject>()
                            .GetComponent<Build_Messager>()
                            .shipName;
                    }
                    __instance
                        .Field("buildMessager")
                        .Get<GameObject>()
                        .GetComponent<Build_Messager>()
                        .isFirstEnter = false;
                    if (!__instance.LowQuality)
                    {
                        foreach (Transform obj49 in temple.transform)
                        {
                            obj49.GetComponent<Renderer>().material.shader = Shader.Find(
                                "VacuumShaders/The Amazing Wireframe/Standard"
                            );
                        }
                    }
                    yield return new WaitForFixedUpdate();
                    MainCamera.GetComponent<FoucusCamera>().enabled = true;
                    MainCamera.GetComponent<Touch_DockCamera>().enabled = true;
                    if (DESKey2 != "")
                    {
                        __instance.Field("parent").Set(temple);
                        bool lowQuality = __instance.GetComponent<Build_Manager>().LowQuality;
                        string text6 = Path.Combine(
                            Application.persistentDataPath,
                            "Temp",
                            "FreePart",
                            DESKey2 + ".xml"
                        );
                        if (File.Exists(text6) && DESKey2.Length == 64)
                        {
                            Debug.Log("存在");
                            string a = DESKey2.Substring(32, 32);
                            byte[] data2 = File.ReadAllBytes(text6);
                            string md2 = __instance.GetMd5(data2);
                            string text7 = "";
                            if (a == md2)
                            {
                                Debug.Log("文件未被篡改");
                                XmlDocument xmlDocument3 = new XmlDocument();
                                xmlDocument3.Load(text6);
                                foreach (
                                    object obj50 in xmlDocument3.SelectSingleNode("root").ChildNodes
                                )
                                {
                                    XmlElement xmlElement41 = (XmlElement)obj50;
                                    if (xmlElement41.Name == "ShipInfo")
                                    {
                                        text7 = xmlElement41.GetAttribute("Designer");
                                        __instance.Collaborators.Add(text7);
                                    }
                                    else
                                    {
                                        if (xmlElement41.Name == "parts")
                                        {
                                            IEnumerator enumerator4 =
                                                xmlElement41.ChildNodes.GetEnumerator();
                                            {
                                                while (enumerator4.MoveNext())
                                                {
                                                    object obj51 = enumerator4.Current;
                                                    XmlElement xmlElement42 = (XmlElement)obj51;
                                                    if (xmlElement42.Name == "part")
                                                    {
                                                        string text8 = xmlElement42.GetAttribute(
                                                            "Id"
                                                        );
                                                        if (text8 == "100000000")
                                                        {
                                                            text8 = "1";
                                                        }
                                                        else if (text8 == "110000300")
                                                        {
                                                            text8 = "110004500";
                                                        }
                                                        else if (text8 == "110000330")
                                                        {
                                                            text8 = "110004530";
                                                        }
                                                        else if (text8 == "114000100")
                                                        {
                                                            text8 = "1";
                                                        }
                                                        string path3 = "Prefabs/DockModel/" + text8;
                                                        Vector3 zero65 = Vector3.zero;
                                                        Vector3 zero66 = Vector3.zero;
                                                        zero66.z = (float)(
                                                            (int)
                                                                float.Parse(
                                                                    xmlElement42.GetAttribute(
                                                                        "RotZ"
                                                                    )
                                                                )
                                                        );
                                                        zero66.y = (float)(
                                                            (int)
                                                                float.Parse(
                                                                    xmlElement42.GetAttribute(
                                                                        "RotY"
                                                                    )
                                                                )
                                                        );
                                                        zero66.x = (float)(
                                                            (int)
                                                                float.Parse(
                                                                    xmlElement42.GetAttribute(
                                                                        "RotX"
                                                                    )
                                                                )
                                                        );
                                                        zero66.x = (float)(
                                                            (int)((zero66.x + 360f + 45f) / 90f)
                                                            % 4
                                                            * 90
                                                        );
                                                        zero66.y = (float)(
                                                            (int)((zero66.y + 360f + 45f) / 90f)
                                                            % 4
                                                            * 90
                                                        );
                                                        zero66.z = (float)(
                                                            (int)((zero66.z + 360f + 45f) / 90f)
                                                            % 4
                                                            * 90
                                                        );
                                                        zero65.z = float.Parse(
                                                            xmlElement42.GetAttribute("PosZ")
                                                        );
                                                        zero65.y = float.Parse(
                                                            xmlElement42.GetAttribute("PosY")
                                                        );
                                                        zero65.x = float.Parse(
                                                            xmlElement42.GetAttribute("PosX")
                                                        );
                                                        zero65.x =
                                                            (float)(
                                                                (int)(
                                                                    (double)(
                                                                        (zero65.x + 10000f) * 2f
                                                                    ) + 0.5
                                                                )
                                                            ) / 2f
                                                            - 10000f;
                                                        zero65.y =
                                                            (float)(
                                                                (int)(
                                                                    (double)(
                                                                        (zero65.y + 10000f) * 2f
                                                                    ) + 0.5
                                                                )
                                                            ) / 2f
                                                            - 10000f;
                                                        zero65.z =
                                                            (float)(
                                                                (int)(
                                                                    (double)(
                                                                        (zero65.z + 10000f) * 2f
                                                                    ) + 0.5
                                                                )
                                                            ) / 2f
                                                            - 10000f;
                                                        GameObject prefab =
                                                            Resources.Load(path3) as GameObject
                                                            ?? throw new InvalidOperationException(
                                                                $"Resource '{path3}' is not a GameObject."
                                                            );
                                                        GameObject gameObject7 =
                                                            UnityEngine.Object.Instantiate<GameObject>(
                                                                prefab
                                                            );
                                                        gameObject7.transform.SetParent(
                                                            __instance
                                                                .Field("parent")
                                                                .Get<GameObject>()
                                                                .transform,
                                                            true
                                                        );
                                                        gameObject7.transform.position =
                                                            zero65
                                                            + __instance
                                                                .Field("parent")
                                                                .Get<GameObject>()
                                                                .transform.position;
                                                        gameObject7.transform.localEulerAngles =
                                                            zero66;
                                                        if (!lowQuality)
                                                        {
                                                            gameObject7
                                                                .GetComponent<Renderer>()
                                                                .material.shader = Shader.Find(
                                                                "VacuumShaders/The Amazing Wireframe/Standard"
                                                            );
                                                        }
                                                    }
                                                }
                                                continue;
                                            }
                                        }
                                    }
                                }
                            }
                            else
                            {
                                Debug.Log("文件被篡改");
                            }
                        }
                        else
                        {
                            Debug.Log("文件不存在");
                        }
                    }
                    DESKey2 = null;
                    temple = null;
                }
                else
                {
                    string DESKey2 = "";
                    string id = "";
                    Vector3 chimneyEngineRoomCount = Vector3.zero;
                    string filename = Path.Combine(
                        Application.persistentDataPath,
                        "Design" + __instance.playerInfoID,
                        __instance.dafaultShipName + ".xml"
                    );
                    __instance.shipName = __instance.dafaultShipName;
                    XmlDocument xmlDocument4 = new XmlDocument();
                    xmlDocument4.Load(filename);
                    XmlNodeList childNodes3 = xmlDocument4.SelectSingleNode("root").ChildNodes;
                    new FileInfo(filename);
                    bool flag18 = false;
                    string DESKey = "";
                    foreach (object obj57 in childNodes3)
                    {
                        XmlElement xmlElement47 = (XmlElement)obj57;
                        if (xmlElement47.Name == "CheakCode")
                        {
                            string attribute48 = xmlElement47.GetAttribute("Designer");
                            string attribute49 = xmlElement47.GetAttribute("DesignTime");
                            int num10 =
                                2016 + __instance.playerInfo.GetComponent<DESManager>().XiangDay;
                            if (attribute48 != "UnKown")
                            {
                                num10 =
                                    int.Parse(attribute48)
                                    + __instance.playerInfo.GetComponent<DESManager>().XiangDay;
                            }
                            string text9 = (long.Parse(attribute49) + (long)num10).ToString("D8");
                            DESKey = text9.Substring(text9.Length - 8);
                        }
                        if (xmlElement47.Name == "CopyWriting")
                        {
                            __instance.CopyWriting = xmlElement47.GetAttribute("Text");
                        }
                        if (xmlElement47.Name == "Collaborators")
                        {
                            foreach (object obj58 in xmlElement47.ChildNodes)
                            {
                                XmlElement xmlElement48 = (XmlElement)obj58;
                                if (xmlElement48.Name == "Collaborator")
                                {
                                    __instance.Collaborators.Add(xmlElement48.GetAttribute("Id"));
                                }
                            }
                        }
                    }
                    if (flag18)
                    {
                        bool developAuthority = __instance.DevelopAuthority;
                    }
                    foreach (object obj59 in childNodes3)
                    {
                        XmlElement partinfo = (XmlElement)obj59;
                        yield return new WaitForFixedUpdate();
                        if (partinfo.Name == "ShipInfo")
                        {
                            __instance
                                .Field("parent")
                                .Set(
                                    UnityEngine.Object.Instantiate<GameObject>(
                                        __instance.parentObject
                                    )
                                );
                            Vector3 zero77 = Vector3.zero;
                            zero77.x = float.Parse(partinfo.GetAttribute("CorePosX"));
                            zero77.y = float.Parse(partinfo.GetAttribute("CorePosY"));
                            zero77.z = float.Parse(partinfo.GetAttribute("CorePosZ"));
                            __instance.Field("parent").Get<GameObject>().transform.position =
                                zero77;
                            __instance
                                .Field("totalX")
                                .Set(float.Parse(partinfo.GetAttribute("TotalX")));
                            yield return new WaitForFixedUpdate();
                            MainCamera.GetComponent<FoucusCamera>().enabled = true;
                            MainCamera.GetComponent<Touch_DockCamera>().enabled = true;
                            float num11 = 0f;
                            float num12 = 0f;
                            foreach (object obj60 in partinfo.ChildNodes)
                            {
                                XmlElement xmlElement49 = (XmlElement)obj60;
                                if (xmlElement49.Name == "MainWeapon")
                                {
                                    num11 = float.Parse(xmlElement49.GetAttribute("Value"));
                                }
                                if (xmlElement49.Name == "Displacement")
                                {
                                    num12 = 27f * float.Parse(xmlElement49.GetAttribute("Value"));
                                }
                            }
                            if (num11 == 0f)
                            {
                                id = "UB_DF";
                            }
                            else if (num11 <= 155f)
                            {
                                if (num12 < 6000f)
                                {
                                    id = "DD_DF";
                                }
                                else if (num12 < 15000f)
                                {
                                    id = "CL_DF";
                                }
                                else
                                {
                                    id = "CS_DF";
                                }
                            }
                            else if (num11 <= 203f)
                            {
                                id = "CA_DF";
                            }
                            else if (num11 <= 330f)
                            {
                                if (num12 < 15000f)
                                {
                                    id = "BM_DF";
                                }
                                else
                                {
                                    id = "BC_DF";
                                }
                            }
                            else if (num12 < 15000f)
                            {
                                id = "BM_DF";
                            }
                            else
                            {
                                id = "BB_DF";
                            }
                        }
                        if (partinfo.Name == "ShipType")
                        {
                            DESKey2 = partinfo.GetAttribute("type");
                            chimneyEngineRoomCount.x = float.Parse(
                                partinfo.GetAttribute("bridgePosX")
                            );
                            chimneyEngineRoomCount.z = float.Parse(
                                partinfo.GetAttribute("bridgePosZ")
                            );
                        }
                        if (partinfo.Name == "parts")
                        {
                            float PartCount = (float)partinfo.ChildNodes.Count;
                            float i = 0f;
                            foreach (object obj61 in partinfo.ChildNodes)
                            {
                                XmlElement part = (XmlElement)obj61;
                                float num2 = i;
                                i = num2 + 1f;
                                __instance.Progress.text =
                                    (i / PartCount * 90f).ToString("F2") + "%";
                                if (part.Name == "part")
                                {
                                    string id2 = part.GetAttribute("Id");
                                    if (id2 == "-1" || id2 == "-1" || id2 == "-1")
                                    {
                                        continue;
                                    }
                                    if (id2 == "110000300")
                                    {
                                        id2 = "110004500";
                                    }
                                    else if (id2 == "110000330")
                                    {
                                        id2 = "110004530";
                                    }
                                    string path4 = "Prefabs/DockModel/" + id2;
                                    Vector3 chimneyEngineRoomCount2 = Vector3.zero;
                                    Vector3 pos = Vector3.zero;
                                    Vector3 rot = Vector3.one;
                                    Color col = Color.gray;
                                    int weaponMaxRotate = 180;
                                    int weaponMinRotate = -180;
                                    float weaponCorePosY = 0f;
                                    bool XMLWasModifiedWith3rdPartyApplications = false;
                                    Vector3 scale = Vector3.zero;
                                    foreach (object obj62 in part.ChildNodes)
                                    {
                                        XmlElement xmlElement50 = (XmlElement)obj62;
                                        if (xmlElement50.Name == "Rotation")
                                        {
                                            pos.z = (float)(
                                                (int)float.Parse(xmlElement50.GetAttribute("RotZ"))
                                            );
                                            pos.y = (float)(
                                                (int)float.Parse(xmlElement50.GetAttribute("RotY"))
                                            );
                                            pos.x = (float)(
                                                (int)float.Parse(xmlElement50.GetAttribute("RotX"))
                                            );
                                            pos.x = (float)(
                                                (int)((pos.x + 360f + 45f) / 90f) % 4 * 90
                                            );
                                            pos.y = (float)(
                                                (int)((pos.y + 360f + 45f) / 90f) % 4 * 90
                                            );
                                            pos.z = (float)(
                                                (int)((pos.z + 360f + 45f) / 90f) % 4 * 90
                                            );
                                        }
                                        else if (xmlElement50.Name == "position")
                                        {
                                            chimneyEngineRoomCount2.z = float.Parse(
                                                xmlElement50.GetAttribute("posZ")
                                            );
                                            chimneyEngineRoomCount2.y = float.Parse(
                                                xmlElement50.GetAttribute("posY")
                                            );
                                            chimneyEngineRoomCount2.x = float.Parse(
                                                xmlElement50.GetAttribute("posX")
                                            );
                                            chimneyEngineRoomCount2.x =
                                                (float)(
                                                    (int)(
                                                        (double)(
                                                            (chimneyEngineRoomCount2.x + 10000f)
                                                            * 2f
                                                        ) + 0.5
                                                    )
                                                ) / 2f
                                                - 10000f;
                                            chimneyEngineRoomCount2.y =
                                                (float)(
                                                    (int)(
                                                        (double)(
                                                            (chimneyEngineRoomCount2.y + 10000f)
                                                            * 2f
                                                        ) + 0.5
                                                    )
                                                ) / 2f
                                                - 10000f;
                                            chimneyEngineRoomCount2.z =
                                                (float)(
                                                    (int)(
                                                        (double)(
                                                            (chimneyEngineRoomCount2.z + 10000f)
                                                            * 2f
                                                        ) + 0.5
                                                    )
                                                ) / 2f
                                                - 10000f;
                                        }
                                        else if (xmlElement50.Name == "Color")
                                        {
                                            col.r = float.Parse(
                                                xmlElement50.GetAttribute("ColorR")
                                            );
                                            col.g = float.Parse(
                                                xmlElement50.GetAttribute("ColorG")
                                            );
                                            col.b = float.Parse(
                                                xmlElement50.GetAttribute("ColorB")
                                            );
                                            //这里修改了颜色
                                            if (col.r > 1 && col.r < 255)
                                            {
                                                if (col.r < 10)
                                                {
                                                    col.a = ((int)col.r) / 10f;
                                                    col.r = col.r - 10 * col.a;
                                                }
                                                else if (col.r < 20)
                                                {
                                                    col.a = ((int)col.r - 10) / 10f;
                                                    col.r = 256f;
                                                }
                                            }
                                        }
                                        else if (xmlElement50.Name == "adScale")
                                        {
                                            rot.x = float.Parse(xmlElement50.GetAttribute("ScaX"));
                                            rot.y = float.Parse(xmlElement50.GetAttribute("ScaY"));
                                            rot.z = float.Parse(xmlElement50.GetAttribute("ScaZ"));
                                        }
                                        else if (xmlElement50.Name == "WeaponAimArea")
                                        {
                                            weaponMaxRotate = int.Parse(
                                                xmlElement50.GetAttribute("positive_c")
                                            );
                                            weaponMinRotate = int.Parse(
                                                xmlElement50.GetAttribute("reverse_c")
                                            );
                                        }
                                        else if (xmlElement50.Name == "appearance")
                                        {
                                            XMLWasModifiedWith3rdPartyApplications = (
                                                xmlElement50.GetAttribute("official") == "1"
                                            );
                                        }
                                        else if (xmlElement50.Name == "turbine")
                                        {
                                            scale.x = (float)
                                                int.Parse(xmlElement50.GetAttribute("countX"));
                                            scale.z = (float)
                                                int.Parse(xmlElement50.GetAttribute("countY"));
                                        }
                                        else if (xmlElement50.Name == "WeaponCore")
                                        {
                                            weaponCorePosY = float.Parse(
                                                xmlElement50.GetAttribute("CorePosY")
                                            );
                                        }
                                    }
                                    GameObject gameObject10;
                                    if (!__instance.Field("immediateLoadDesign").Get<bool>())
                                    {
                                        ResourceRequest rr = Resources.LoadAsync<GameObject>(path4);
                                        yield return rr;
                                        GameObject prefab =
                                            rr.asset as GameObject
                                            ?? throw new InvalidOperationException(
                                                $"Resource '{path4}' is not a GameObject."
                                            );
                                        gameObject10 = UnityEngine.Object.Instantiate<GameObject>(
                                            prefab
                                        );
                                        rr = null;
                                    }
                                    else
                                    {
                                        GameObject prefab =
                                            Resources.Load(path4) as GameObject
                                            ?? throw new InvalidOperationException(
                                                $"Resource '{path4}' is not a GameObject."
                                            );
                                        gameObject10 = UnityEngine.Object.Instantiate<GameObject>(
                                            prefab
                                        );
                                    }
                                    gameObject10.transform.parent = __instance
                                        .Field("parent")
                                        .Get<GameObject>()
                                        .transform;
                                    gameObject10.transform.localPosition = chimneyEngineRoomCount2;
                                    gameObject10.transform.localEulerAngles = pos;
                                    int num13 = int.Parse(id2);
                                    if (id2 == "121" && part.GetAttribute("Name") == "Dock")
                                    {
                                        gameObject10.transform.localPosition +=
                                            gameObject10.transform.up * 0.5f;
                                    }
                                    if (id2 == "121" || num13 >= 110000000 && num13 < 160000000)
                                    {
                                        gameObject10.transform.localScale = rot;
                                    }
                                    if (num13 >= 130000000 && num13 < 140000000)
                                    {
                                        gameObject10
                                            .GetComponent<ChimneyAttributes>()
                                            .LoadChimney(
                                                XMLWasModifiedWith3rdPartyApplications,
                                                scale
                                            );
                                    }
                                    else if (
                                        (num13 >= 110000000 && num13 < 111000000)
                                        || (num13 >= 113000000 && num13 < 114000000)
                                    )
                                    {
                                        if (
                                            gameObject10.GetComponent<WeaponRotateAttibute>()
                                            != null
                                        )
                                        {
                                            WeaponRotateAttibute component17 =
                                                gameObject10.GetComponent<WeaponRotateAttibute>();
                                            component17.maxRotate_constraint = weaponMaxRotate;
                                            component17.minRotate_constraint = weaponMinRotate;
                                            component17.weaponCorePosY = weaponCorePosY;
                                        }
                                        foreach (object obj63 in part.ChildNodes)
                                        {
                                            XmlElement xmlElement51 = (XmlElement)obj63;
                                            if (xmlElement51.Name == "painters")
                                            {
                                                foreach (object obj64 in xmlElement51.ChildNodes)
                                                {
                                                    XmlElement xmlElement52 = (XmlElement)obj64;
                                                    string attribute50 = xmlElement52.GetAttribute(
                                                        "name"
                                                    );
                                                    string attribute51 = xmlElement52.GetAttribute(
                                                        "texID"
                                                    );
                                                    Vector3 zero78 = Vector3.zero;
                                                    zero78.x = float.Parse(
                                                        xmlElement52.GetAttribute("posX")
                                                    );
                                                    zero78.y = float.Parse(
                                                        xmlElement52.GetAttribute("posY")
                                                    );
                                                    zero78.z = float.Parse(
                                                        xmlElement52.GetAttribute("posZ")
                                                    );
                                                    Vector3 zero79 = Vector3.zero;
                                                    zero79.x = float.Parse(
                                                        xmlElement52.GetAttribute("rotX")
                                                    );
                                                    zero79.y = float.Parse(
                                                        xmlElement52.GetAttribute("rotY")
                                                    );
                                                    zero79.z = float.Parse(
                                                        xmlElement52.GetAttribute("rotZ")
                                                    );
                                                    Vector2 zero80 = Vector2.zero;
                                                    zero80.x = float.Parse(
                                                        xmlElement52.GetAttribute("height")
                                                    );
                                                    zero80.y = float.Parse(
                                                        xmlElement52.GetAttribute("width")
                                                    );
                                                    string from5 = "game";
                                                    try
                                                    {
                                                        from5 = xmlElement52.GetAttribute("from");
                                                    }
                                                    catch { }
                                                    __instance.ShipPainterManager.LoadPainter(
                                                        attribute50,
                                                        zero78,
                                                        zero79,
                                                        attribute51,
                                                        zero80,
                                                        from5,
                                                        gameObject10.transform
                                                    );
                                                    Debug.Log(attribute50);
                                                }
                                            }
                                        }
                                    }
                                    Renderer component18 = gameObject10.GetComponent<Renderer>();
                                    component18.material.color = col;
                                    if (!__instance.LowQuality)
                                    {
                                        component18.material.shader = Shader.Find(
                                            "VacuumShaders/The Amazing Wireframe/Standard"
                                        );
                                        if (col.a != 1f)
                                        {
                                            component18.material.shader = Diffuse;
                                        }
                                    }
                                    if (
                                        __instance.HDLineBox
                                        && int.Parse(id2) >= 110000000
                                        && gameObject10.GetComponent<LODSwitcher>() != null
                                    )
                                    {
                                        gameObject10.GetComponent<LODSwitcher>().enabled = false;
                                        gameObject10.GetComponent<MeshFilter>().mesh = gameObject10
                                            .GetComponent<LODSwitcher>()
                                            .lodMeshes[0];
                                    }
                                    id2 = null;
                                    chimneyEngineRoomCount2 = default(Vector3);
                                    pos = default(Vector3);
                                    rot = default(Vector3);
                                    col = default(Color);
                                    scale = default(Vector3);
                                }
                                part = null;
                            }
                            yield return new WaitForSeconds(0.2f);
                            Debug.LogWarning("完成读取");
                        }
                    }
                    if (DESKey2 == "")
                    {
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .selectShipType(ShipTypeBuffDataBase.string2classDic[id]);
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .autoSelectType = true;
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .autoSelectBridge = true;
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .RefreshBridge();
                    }
                    else if (DESKey2 == "auto")
                    {
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .selectShipType(ShipTypeBuffDataBase.string2classDic[id]);
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .autoSelectType = true;
                        if (chimneyEngineRoomCount.x > 5000f)
                        {
                            __instance
                                .Field("shipTypeBuffSelectManager")
                                .Get<ShipTypeBuffSelectManager>()
                                .autoSelectBridge = true;
                        }
                        else
                        {
                            __instance
                                .Field("shipTypeBuffSelectManager")
                                .Get<ShipTypeBuffSelectManager>()
                                .bridgePosX = chimneyEngineRoomCount.x;
                            __instance
                                .Field("shipTypeBuffSelectManager")
                                .Get<ShipTypeBuffSelectManager>()
                                .bridgePosZ = chimneyEngineRoomCount.z;
                            __instance
                                .Field("shipTypeBuffSelectManager")
                                .Get<ShipTypeBuffSelectManager>()
                                .autoSelectBridge = false;
                        }
                    }
                    else
                    {
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .selectShipType(ShipTypeBuffDataBase.string2classDic[DESKey2]);
                        __instance
                            .Field("shipTypeBuffSelectManager")
                            .Get<ShipTypeBuffSelectManager>()
                            .autoSelectType = false;
                        if (chimneyEngineRoomCount.x > 5000f)
                        {
                            __instance
                                .Field("shipTypeBuffSelectManager")
                                .Get<ShipTypeBuffSelectManager>()
                                .autoSelectBridge = true;
                        }
                        else
                        {
                            __instance
                                .Field("shipTypeBuffSelectManager")
                                .Get<ShipTypeBuffSelectManager>()
                                .bridgePosX = chimneyEngineRoomCount.x;
                            __instance
                                .Field("shipTypeBuffSelectManager")
                                .Get<ShipTypeBuffSelectManager>()
                                .bridgePosZ = chimneyEngineRoomCount.z;
                            __instance
                                .Field("shipTypeBuffSelectManager")
                                .Get<ShipTypeBuffSelectManager>()
                                .autoSelectBridge = false;
                        }
                    }
                    __instance
                        .Field("shipTypeBuffSelectManager")
                        .Get<ShipTypeBuffSelectManager>()
                        .RefreshBridge();
                    DESKey2 = null;
                    id = null;
                    chimneyEngineRoomCount = default(Vector3);
                    DESKey = null;
                }
            }

            __instance.ship = GameObject.FindGameObjectWithTag("Core");
            foreach (
                WeaponRotateAttibute weaponRotateAttibute in __instance.ship.GetComponentsInChildren<WeaponRotateAttibute>()
            )
            {
                weaponRotateAttibute.ShowAimAreaLine();
                weaponRotateAttibute.CloseAimAreaLine();
            }
            if (!HaveRebar)
            {
                float PartCount = 90f;
                while (PartCount < 100f)
                {
                    if (!__instance.Field("immediateLoadDesign").Get<bool>())
                    {
                        yield return null;
                    }
                    PartCount += UnityEngine.Random.Range(0.8f, 2f) * 0.2f;
                    if (PartCount > 100f)
                    {
                        PartCount = 100f;
                    }
                    __instance.Progress.text = PartCount.ToString("F2") + "%";
                }
            }
            __instance.Progress.text = 100.ToString("F2") + "%";
            yield return null;
            yield return new WaitForSeconds(0.1f);
            Debug.LogWarning("寻找船只");
            Debug.LogWarning("计算零件数量");
            __instance.CountPart(1);
            __instance.ShipRebarManager.RefreshGroupNameDic();
            __instance.hangarManager.CountPlaneAndPrice();
            yield return new WaitForSeconds(0.1f);
            Debug.LogWarning("创建信使");
            if (GameObject.Find("StoreMessager") == null)
            {
                if (GameObject.Find("CuzMessager") != null)
                {
                    __instance.ship.name = __instance
                        .Field("cuzMessager")
                        .Get<GameObject>()
                        .GetComponent<Cuz_Massager>()
                        .shipName;
                }
                else if (__instance.Field("buildMessager").Get<GameObject>() != null)
                {
                    __instance.ship.name = __instance
                        .Field("buildMessager")
                        .Get<GameObject>()
                        .GetComponent<Build_Messager>()
                        .shipName;
                    const string cuzMessagerPath = "Prefabs/SystemPrefabs/CuzMessager";
                    GameObject cuzMessagerPrefab =
                        Resources.Load(cuzMessagerPath) as GameObject
                        ?? throw new InvalidOperationException(
                            $"Resource '{cuzMessagerPath}' is not a GameObject."
                        );
                    __instance
                        .Field("cuzMessager")
                        .Set(UnityEngine.Object.Instantiate<GameObject>(cuzMessagerPrefab));
                    __instance.Field("cuzMessager").Get<GameObject>().name = "CuzMessager";
                    __instance
                        .Field("cuzMessager")
                        .Get<GameObject>()
                        .GetComponent<DontDestroy>()
                        .dontDestroyOnClick();
                    __instance
                        .Field("cuzMessager")
                        .Get<GameObject>()
                        .GetComponent<Cuz_Massager>()
                        .shipName = __instance.ship.name;
                    __instance
                        .Field("cuzMessager")
                        .Get<GameObject>()
                        .GetComponent<Cuz_Massager>()
                        .EasyDesign = false;
                    UnityEngine.Object.Destroy(GameObject.Find("BuildMessager"));
                }
                else
                {
                    __instance.ship.name = __instance.dafaultShipName;
                    const string cuzMessagerPath = "Prefabs/SystemPrefabs/CuzMessager";
                    GameObject cuzMessagerPrefab =
                        Resources.Load(cuzMessagerPath) as GameObject
                        ?? throw new InvalidOperationException(
                            $"Resource '{cuzMessagerPath}' is not a GameObject."
                        );
                    __instance
                        .Field("cuzMessager")
                        .Set(UnityEngine.Object.Instantiate<GameObject>(cuzMessagerPrefab));
                    __instance.Field("cuzMessager").Get<GameObject>().name = "CuzMessager";
                    __instance
                        .Field("cuzMessager")
                        .Get<GameObject>()
                        .GetComponent<DontDestroy>()
                        .dontDestroyOnClick();
                    __instance
                        .Field("cuzMessager")
                        .Get<GameObject>()
                        .GetComponent<Cuz_Massager>()
                        .shipName = __instance.ship.name;
                }
            }
            else
            {
                GameObject.FindGameObjectWithTag("MainCanvas").SetActive(false);
                __instance.StoreCanvas.SetActive(true);
            }
            __instance.shipName = __instance.ship.name;
            yield return null;
            yield return new WaitForSeconds(0.1f);
            Debug.LogWarning("打开摄像机");
            MainCamera.enabled = true;
            yield return null;
            yield return new WaitForSeconds(0.1f);
            Debug.LogWarning("设置天空盒");
            if (Application.platform == RuntimePlatform.WindowsPlayer)
            {
                if (Directory.Exists(Application.dataPath + "/Mods/DesignBackground"))
                {
                    Debug.LogWarning("有文件夹");
                    if (true)
                    {
                        Material dockSkybox = new Material(Shader.Find("Skybox/6 Sided"));
                        __instance.DockSkybox = dockSkybox;
                        if (File.Exists(Application.dataPath + "/Mods/DesignBackground/front.png"))
                        {
                            WWW FrontWWW = new WWW(
                                "file://"
                                    + Application.dataPath
                                    + "/Mods/DesignBackground/front.png"
                            );
                            yield return FrontWWW;
                            __instance.DockSkybox.SetTexture("_LeftTex", FrontWWW.texture);
                            FrontWWW = null;
                        }
                        if (File.Exists(Application.dataPath + "/Mods/DesignBackground/back.png"))
                        {
                            WWW FrontWWW = new WWW(
                                "file://" + Application.dataPath + "/Mods/DesignBackground/back.png"
                            );
                            yield return FrontWWW;
                            __instance.DockSkybox.SetTexture("_RightTex", FrontWWW.texture);
                            FrontWWW = null;
                        }
                        if (File.Exists(Application.dataPath + "/Mods/DesignBackground/left.png"))
                        {
                            WWW FrontWWW = new WWW(
                                "file://" + Application.dataPath + "/Mods/DesignBackground/left.png"
                            );
                            yield return FrontWWW;
                            __instance.DockSkybox.SetTexture("_FrontTex", FrontWWW.texture);
                            FrontWWW = null;
                        }
                        if (File.Exists(Application.dataPath + "/Mods/DesignBackground/right.png"))
                        {
                            WWW FrontWWW = new WWW(
                                "file://"
                                    + Application.dataPath
                                    + "/Mods/DesignBackground/right.png"
                            );
                            yield return FrontWWW;
                            __instance.DockSkybox.SetTexture("_BackTex", FrontWWW.texture);
                            FrontWWW = null;
                        }
                        if (File.Exists(Application.dataPath + "/Mods/DesignBackground/up.png"))
                        {
                            WWW FrontWWW = new WWW(
                                "file://" + Application.dataPath + "/Mods/DesignBackground/up.png"
                            );
                            yield return FrontWWW;
                            __instance.DockSkybox.SetTexture("_UpTex", FrontWWW.texture);
                            FrontWWW = null;
                        }
                        if (File.Exists(Application.dataPath + "/Mods/DesignBackground/down.png"))
                        {
                            WWW FrontWWW = new WWW(
                                "file://" + Application.dataPath + "/Mods/DesignBackground/down.png"
                            );
                            yield return FrontWWW;
                            __instance.DockSkybox.SetTexture("_DownTex", FrontWWW.texture);
                            FrontWWW = null;
                        }
                        if (File.Exists(Application.dataPath + "/Mods/DesignBackground/front.jpg"))
                        {
                            WWW FrontWWW = new WWW(
                                "file://"
                                    + Application.dataPath
                                    + "/Mods/DesignBackground/front.jpg"
                            );
                            yield return FrontWWW;
                            __instance.DockSkybox.SetTexture("_LeftTex", FrontWWW.texture);
                            FrontWWW = null;
                        }
                        if (File.Exists(Application.dataPath + "/Mods/DesignBackground/back.jpg"))
                        {
                            WWW FrontWWW = new WWW(
                                "file://" + Application.dataPath + "/Mods/DesignBackground/back.jpg"
                            );
                            yield return FrontWWW;
                            __instance.DockSkybox.SetTexture("_RightTex", FrontWWW.texture);
                            FrontWWW = null;
                        }
                        if (File.Exists(Application.dataPath + "/Mods/DesignBackground/left.jpg"))
                        {
                            WWW FrontWWW = new WWW(
                                "file://" + Application.dataPath + "/Mods/DesignBackground/left.jpg"
                            );
                            yield return FrontWWW;
                            __instance.DockSkybox.SetTexture("_FrontTex", FrontWWW.texture);
                            FrontWWW = null;
                        }
                        if (File.Exists(Application.dataPath + "/Mods/DesignBackground/right.jpg"))
                        {
                            WWW FrontWWW = new WWW(
                                "file://"
                                    + Application.dataPath
                                    + "/Mods/DesignBackground/right.jpg"
                            );
                            yield return FrontWWW;
                            __instance.DockSkybox.SetTexture("_BackTex", FrontWWW.texture);
                            FrontWWW = null;
                        }
                        if (File.Exists(Application.dataPath + "/Mods/DesignBackground/up.jpg"))
                        {
                            WWW FrontWWW = new WWW(
                                "file://" + Application.dataPath + "/Mods/DesignBackground/up.jpg"
                            );
                            yield return FrontWWW;
                            __instance.DockSkybox.SetTexture("_UpTex", FrontWWW.texture);
                            FrontWWW = null;
                        }
                        if (File.Exists(Application.dataPath + "/Mods/DesignBackground/down.jpg"))
                        {
                            WWW FrontWWW = new WWW(
                                "file://" + Application.dataPath + "/Mods/DesignBackground/down.jpg"
                            );
                            yield return FrontWWW;
                            __instance.DockSkybox.SetTexture("_DownTex", FrontWWW.texture);
                            FrontWWW = null;
                        }
                        RenderSettings.skybox = __instance.DockSkybox;
                    }
                    else if (__instance.playerInfo != null)
                    {
                        __instance.Error_BGNotVIP.SetActive(true);
                    }
                }
                else
                {
                    Debug.Log("无Mod文件夹");
                }
            }
            yield return null;
            yield return new WaitForSeconds(0.1f);
            if (__instance.partLineWidth != 1f)
            {
                __instance.ShowPartLineBox(true, true);
            }
            Debug.LogWarning("关闭加载页面");
            __instance.Loading_BG.gameObject.SetActive(false);
            yield return null;
            yield return new WaitForSeconds(0.1f);
            Debug.LogWarning("移除锁帧");
            __instance.Field("LS").Get<LoadSetting>().SwitchFPS(true);

            yield break;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Build_Manager.SaveShip))]
        public static bool SaveShipPrefix(
            string SaveType,
            Build_Manager __instance,
            ref DESManager ___DESmanager,
            ref float ___NeedMagazine,
            ref int ___Magazine,
            ref GameObject ___runMessager,
            ref GameObject ___buildMessager,
            ref GameObject ___backMessager,
            ref GameObject ___parent,
            ref GameObject ___cuzMessager,
            ref float ___amount,
            ref float ___sumX,
            ref float ___sumY,
            ref float ___sumZ,
            ref float ___totalX,
            ref float ___size,
            ref int ___hp,
            ref bool ___firstEnter,
            ref int ___engineCount,
            ref int ___timer,
            ref GameObject ___canvas,
            ref int ___WarningCount,
            ref int ___ErrorCount,
            ref ShipTypeBuffSelectManager ___shipTypeBuffSelectManager,
            ref LoadSetting ___LS,
            ref bool ___immediateLoadDesign,
            ref Coroutine ___CountPartC,
            ref float ___RealX,
            ref float ___RealZ,
            ref float ___RealHeight,
            ref Material ___magazinZoneMat
        )
        {
            __instance.HideADDecoration(true);

            if (SaveType == "Start" || SaveType == "Run")
            {
                __instance.Canvas_Loading.SetActive(false);
            }
            __instance.SaveTimer = 0f;
            if (___cuzMessager != null)
            {
                ___cuzMessager.GetComponent<Cuz_Massager>().EasyDesign = false;
            }
            GameObject.Find("PrintScreenManager").GetComponent<PrintScreenWhenSave>().PrintScreen();
            __instance.ReflashShipInfo(true);
            __instance.ship = GameObject.FindGameObjectWithTag("Core");
            GameObject.Find("SelectCameraCore").transform.parent = null;
            __instance.WaterLine.transform.parent = null;
            if (GameObject.Find("YellowLineCube") != null)
            {
                UnityEngine.Object.Destroy(GameObject.Find("YellowLineCube"));
            }
            List<GameObject> list = new List<GameObject>();
            foreach (Transform transform in __instance.ship.transform)
            {
                list.Add(transform.gameObject);
            }
            Debug.LogWarning("列表长度" + list.Count);
            XmlDocument xmlDocument = new XmlDocument();
            XmlElement xmlElement = xmlDocument.CreateElement("root");
            XmlElement xmlElement2 = xmlDocument.CreateElement("ShipInfo");
            XmlElement xmlElement3 = xmlDocument.CreateElement("parts");
            int num = 0;
            float num2 = 0f;
            Vector3 vector = default(Vector3);
            vector = new Vector3(0f, 0f, 0f);
            float num3 = 0f;
            ___hp = 0;
            xmlElement2.SetAttribute("ShipName", __instance.shipName);
            xmlElement2.SetAttribute(
                "CorePosX",
                string.Concat(__instance.ship.transform.position.x)
            );
            xmlElement2.SetAttribute(
                "CorePosY",
                string.Concat(__instance.ship.transform.position.y)
            );
            xmlElement2.SetAttribute(
                "CorePosZ",
                string.Concat(__instance.ship.transform.position.z)
            );
            ___sumX = 0f;
            ___sumY = 0f;
            ___sumZ = 0f;
            ___amount = 0f;
            ___size = 0f;
            __instance.posX = -100000f;
            __instance.negX = 100000f;
            __instance.posY = -100000f;
            __instance.negY = 100000f;
            __instance.posZ = -100000f;
            __instance.negZ = 100000f;
            __instance.SI_HP = 0f;
            int num4 = 0;
            List<float> list2 = new List<float>();
            Debug.LogWarning("开始foreach");
            foreach (GameObject gameObject in list)
            {
                if (
                    gameObject.gameObject.activeSelf
                    && gameObject.gameObject.name != "SelectCameraCore"
                    && gameObject.gameObject.name != "WaterLine"
                    && gameObject.gameObject.name != "ShipLine(Clone)"
                    && gameObject.name != "ShipPaint"
                    && gameObject.name != "Applique"
                    && gameObject.name != "ShipRebar(Clone)"
                    && gameObject.name != "RebarGroup"
                    && gameObject.name != "AirfixGO(Clone)"
                    && gameObject.name != "ArmorBoard(Clone)"
                    && gameObject.name != "PartMod(Clone)"
                    && gameObject.name != "ShipADHull(Clone)"
                )
                {
                    XmlElement xmlElement4 = xmlDocument.CreateElement("part");
                    PartAttribute component = gameObject.GetComponent<PartAttribute>();
                    Floater_Child component2 = gameObject.GetComponent<Floater_Child>();
                    xmlElement4.SetAttribute("Id", string.Concat(component.id));
                    xmlElement4.SetAttribute("Name", string.Concat(component.attribute));
                    xmlElement4.SetAttribute("weight", string.Concat(component2.weight));
                    xmlElement4.SetAttribute("buoyancy", string.Concat(component2.buoyancy));
                    XmlElement xmlElement5 = xmlDocument.CreateElement("position");
                    XmlElement xmlElement6 = xmlDocument.CreateElement("scale");
                    xmlElement6.SetAttribute(
                        "ScaX",
                        string.Concat(gameObject.gameObject.transform.localScale.x)
                    );
                    xmlElement6.SetAttribute(
                        "ScaY",
                        string.Concat(gameObject.gameObject.transform.localScale.y)
                    );
                    xmlElement6.SetAttribute(
                        "ScaZ",
                        string.Concat(gameObject.gameObject.transform.localScale.z)
                    );
                    if (
                        component.id == 121
                        || component.id >= 110000000 && component.id < 160000000
                    )
                    {
                        XmlElement xmlElement7 = xmlDocument.CreateElement("adScale");
                        XmlElement xmlElement8 = xmlElement7;
                        string name = "ScaX";
                        Vector3 localScale = gameObject.gameObject.transform.localScale;
                        xmlElement8.SetAttribute(name, localScale.x.ToString("F1") ?? "");
                        XmlElement xmlElement9 = xmlElement7;
                        string name2 = "ScaY";
                        localScale = gameObject.gameObject.transform.localScale;
                        xmlElement9.SetAttribute(name2, localScale.y.ToString("F1") ?? "");
                        XmlElement xmlElement10 = xmlElement7;
                        string name3 = "ScaZ";
                        localScale = gameObject.gameObject.transform.localScale;
                        xmlElement10.SetAttribute(name3, localScale.z.ToString("F1") ?? "");
                        xmlElement4.AppendChild(xmlElement7);
                    }
                    if (
                        component.id >= 130000000
                        && component.id < 140000000
                        && gameObject.GetComponent<ChimneyAttributes>() != null
                    )
                    {
                        ChimneyAttributes component3 = gameObject.GetComponent<ChimneyAttributes>();
                        XmlElement xmlElement11 = xmlDocument.CreateElement("appearance");
                        if (component3.showShall)
                        {
                            xmlElement11.SetAttribute("official", "1");
                        }
                        else
                        {
                            xmlElement11.SetAttribute("official", "0");
                        }
                        xmlElement4.AppendChild(xmlElement11);
                        XmlElement xmlElement12 = xmlDocument.CreateElement("turbine");
                        xmlElement12.SetAttribute(
                            "countX",
                            string.Concat(component3.turbineCount.x)
                        );
                        xmlElement12.SetAttribute(
                            "countY",
                            string.Concat(component3.turbineCount.z)
                        );
                        xmlElement4.AppendChild(xmlElement12);
                    }
                    if (
                        (
                            (component.id >= 110000000 && component.id < 111000000)
                            || (component.id >= 113000000 && component.id < 114000000)
                        )
                        && gameObject.GetComponent<WeaponRotateAttibute>() != null
                    )
                    {
                        XmlElement xmlElement13 = xmlDocument.CreateElement("WeaponAimArea");
                        WeaponRotateAttibute component4 =
                            gameObject.GetComponent<WeaponRotateAttibute>();
                        component4.ShowAimAreaLine();
                        component4.CloseAimAreaLine();
                        float num5 = (float)
                            Mathf.Min(component4.maxRotate_constraint, component4.maxRotate);
                        float num6 = (float)
                            Mathf.Max(component4.minRotate_constraint, component4.minRotate);
                        xmlElement13.SetAttribute("positive", string.Concat(num5));
                        xmlElement13.SetAttribute("reverse", string.Concat(num6));
                        xmlElement13.SetAttribute(
                            "positive_c",
                            string.Concat(component4.maxRotate_constraint)
                        );
                        xmlElement13.SetAttribute(
                            "reverse_c",
                            string.Concat(component4.minRotate_constraint)
                        );
                        xmlElement4.AppendChild(xmlElement13);
                        XmlElement xmlElement14 = xmlDocument.CreateElement("WeaponCore");
                        xmlElement14.SetAttribute(
                            "CorePosY",
                            string.Concat(component4.weaponCorePosY)
                        );
                        xmlElement4.AppendChild(xmlElement14);
                        List<ShipPainterModel> list3 = new List<ShipPainterModel>();
                        foreach (Transform transform2 in component.transform)
                        {
                            if (transform2.GetComponent<ShipPainterGO>() != null)
                            {
                                list3.Add(transform2.GetComponent<ShipPainterGO>().model);
                            }
                        }
                        if (list3.Count > 0)
                        {
                            XmlElement xmlElement15 = xmlDocument.CreateElement("painters");
                            foreach (ShipPainterModel shipPainterModel in list3)
                            {
                                if (shipPainterModel.shaft != null)
                                {
                                    XmlElement xmlElement16 = xmlDocument.CreateElement("painter");
                                    xmlElement16.SetAttribute("name", shipPainterModel.PaintName);
                                    xmlElement16.SetAttribute(
                                        "posX",
                                        shipPainterModel.Pos.x.ToString()
                                    );
                                    xmlElement16.SetAttribute(
                                        "posY",
                                        shipPainterModel.Pos.y.ToString()
                                    );
                                    xmlElement16.SetAttribute(
                                        "posZ",
                                        shipPainterModel.Pos.z.ToString()
                                    );
                                    xmlElement16.SetAttribute(
                                        "rotX",
                                        shipPainterModel.Rot.x.ToString()
                                    );
                                    xmlElement16.SetAttribute(
                                        "rotY",
                                        shipPainterModel.Rot.y.ToString()
                                    );
                                    xmlElement16.SetAttribute(
                                        "rotZ",
                                        shipPainterModel.Rot.z.ToString()
                                    );
                                    xmlElement16.SetAttribute(
                                        "height",
                                        shipPainterModel.height.ToString()
                                    );
                                    xmlElement16.SetAttribute(
                                        "width",
                                        shipPainterModel.width.ToString()
                                    );
                                    xmlElement16.SetAttribute("texID", shipPainterModel.TexID);
                                    xmlElement16.SetAttribute("from", shipPainterModel.from);
                                    xmlElement15.AppendChild(xmlElement16);
                                }
                            }
                            xmlElement4.AppendChild(xmlElement15);
                        }
                        List<ModModel> list4 = new List<ModModel>();
                        foreach (Transform transform3 in component.transform)
                        {
                            if (transform3.GetComponent<PartModGO>() != null)
                            {
                                list4.Add(transform3.GetComponent<PartModGO>().MM);
                            }
                        }
                        if (list4.Count > 0)
                        {
                            XmlElement xmlElement17 = xmlDocument.CreateElement("mods");
                            Debug.LogWarning("mod开始");
                            foreach (ModModel modModel in list4)
                            {
                                XmlElement xmlElement18 = xmlDocument.CreateElement("mod");
                                xmlElement18.SetAttribute("name", modModel.modName.text);
                                XmlElement xmlElement19 = xmlElement18;
                                string name4 = "posX";
                                Vector3 vector2 = modModel.mod.transform.localPosition;
                                xmlElement19.SetAttribute(name4, vector2.x.ToString());
                                XmlElement xmlElement20 = xmlElement18;
                                string name5 = "posY";
                                vector2 = modModel.mod.transform.localPosition;
                                xmlElement20.SetAttribute(name5, vector2.y.ToString());
                                XmlElement xmlElement21 = xmlElement18;
                                string name6 = "posZ";
                                vector2 = modModel.mod.transform.localPosition;
                                xmlElement21.SetAttribute(name6, vector2.z.ToString());
                                XmlElement xmlElement22 = xmlElement18;
                                string name7 = "rotX";
                                vector2 = modModel.mod.transform.localEulerAngles;
                                xmlElement22.SetAttribute(name7, vector2.x.ToString());
                                XmlElement xmlElement23 = xmlElement18;
                                string name8 = "rotY";
                                vector2 = modModel.mod.transform.localEulerAngles;
                                xmlElement23.SetAttribute(name8, vector2.y.ToString());
                                XmlElement xmlElement24 = xmlElement18;
                                string name9 = "rotZ";
                                vector2 = modModel.mod.transform.localEulerAngles;
                                xmlElement24.SetAttribute(name9, vector2.z.ToString());
                                xmlElement18.SetAttribute("colR", modModel.modColor.r.ToString());
                                xmlElement18.SetAttribute("colG", modModel.modColor.g.ToString());
                                xmlElement18.SetAttribute("colB", modModel.modColor.b.ToString());
                                xmlElement18.SetAttribute("modID", modModel.modID);
                                if (modModel.isTest)
                                {
                                    xmlElement18.SetAttribute("modType", "Test");
                                }
                                else
                                {
                                    xmlElement18.SetAttribute("modType", "Public");
                                }
                                if (modModel.shaftYaw)
                                {
                                    xmlElement18.SetAttribute("shaftType", "Yaw");
                                }
                                else
                                {
                                    xmlElement18.SetAttribute("shaftType", "Pitch");
                                }
                                xmlElement17.AppendChild(xmlElement18);
                            }
                            xmlElement4.AppendChild(xmlElement17);
                            Debug.LogWarning("mod结束");
                        }
                    }
                    //修改了位置和角度保存，现在位置精度0.05，角度5度
                    Vector3 localPosition = gameObject.transform.localPosition;
                    string text = (
                        (float)((int)((double)((localPosition.x + 10000f) * 20f) + 0.5)) / 20f
                        - 10000f
                    ).ToString();
                    string text2 = (
                        (float)((int)((double)((localPosition.y + 10000f) * 20f) + 0.5)) / 20f
                        - 10000f
                    ).ToString();
                    string text3 = (
                        (float)((int)((double)((localPosition.z + 10000f) * 20f) + 0.5)) / 20f
                        - 10000f
                    ).ToString();
                    xmlElement5.SetAttribute("posX", text ?? "");
                    xmlElement5.SetAttribute("posY", text2 ?? "");
                    xmlElement5.SetAttribute("posZ", text3 ?? "");
                    list2.Add(localPosition.y);
                    list2.Add(localPosition.y);
                    XmlElement xmlElement25 = xmlDocument.CreateElement("Rotation");
                    Vector3 eulerAngles = gameObject.gameObject.transform.eulerAngles;
                    string text4 = ((int)((eulerAngles.x + 360f + 2.5f) / 5f) % 72 * 5).ToString();
                    string text5 = ((int)((eulerAngles.y + 360f + 2.5f) / 5f) % 72 * 5).ToString();
                    string text6 = ((int)((eulerAngles.z + 360f + 2.5f) / 5f) % 72 * 5).ToString();
                    xmlElement25.SetAttribute("RotX", text4 ?? "");
                    xmlElement25.SetAttribute("RotY", text5 ?? "");
                    xmlElement25.SetAttribute("RotZ", text6 ?? "");

                    //此处修改了颜色保存
                    XmlElement xmlElement26 = xmlDocument.CreateElement("Color");
                    Color PartColor = gameObject.gameObject.GetComponent<Renderer>().material.color;
                    xmlElement26.SetAttribute(
                        "ColorR",
                        string.Concat(EncodeR(PartColor.r, PartColor.a))
                    );
                    xmlElement26.SetAttribute("ColorG", string.Concat(PartColor.g));
                    xmlElement26.SetAttribute("ColorB", string.Concat(PartColor.b));
                    if (
                        component.id >= 130000000
                        && component.id < 140000000
                        && gameObject.GetComponent<ChimneyAttributes>() != null
                    )
                    {
                        ChimneyAttributes component5 = gameObject.GetComponent<ChimneyAttributes>();
                        float num7 =
                            component5.turbineCount.x
                            * component5.turbineCount.z
                            * component5.turbineMass
                            / 27f
                            * 125f;
                        num3 += component2.weight + num7;
                        vector +=
                            (component2.weight + num7) * gameObject.transform.localPosition
                            - component5.turbineSize.y * Vector3.up;
                    }
                    else
                    {
                        num3 += component2.weight;
                        vector += component2.weight * gameObject.transform.localPosition;
                    }
                    num2 += component2.buoyancy;
                    num++;
                    ___size = (float)(component.scaleX * component.scaleY * component.scaleZ);
                    ___amount += ___size;
                    ___sumX += gameObject.transform.localPosition.x * ___size;
                    ___sumY += gameObject.transform.localPosition.y * ___size;
                    ___sumZ += gameObject.transform.localPosition.z * ___size;
                    Vector3 vector3 =
                        new Vector3(
                            Mathf.Abs(gameObject.transform.right.x),
                            Mathf.Abs(gameObject.transform.right.y),
                            Mathf.Abs(gameObject.transform.right.z)
                        ) * (float)component.scaleX
                        + new Vector3(
                            Mathf.Abs(gameObject.transform.up.x),
                            Mathf.Abs(gameObject.transform.up.y),
                            Mathf.Abs(gameObject.transform.up.z)
                        ) * (float)component.scaleY
                        + new Vector3(
                            Mathf.Abs(gameObject.transform.forward.x),
                            Mathf.Abs(gameObject.transform.forward.y),
                            Mathf.Abs(gameObject.transform.forward.z)
                        ) * (float)component.scaleZ;
                    if (gameObject.transform.position.x + vector3.x / 2f >= __instance.posX)
                    {
                        __instance.posX = gameObject.transform.position.x + vector3.x / 2f;
                    }
                    if (gameObject.transform.position.x - vector3.x / 2f <= __instance.negX)
                    {
                        __instance.negX = gameObject.transform.position.x - vector3.x / 2f;
                    }
                    if (gameObject.transform.position.y + vector3.y / 2f >= __instance.posY)
                    {
                        __instance.posY = gameObject.transform.position.y + vector3.y / 2f;
                    }
                    if (gameObject.transform.position.y - vector3.y / 2f <= __instance.negY)
                    {
                        __instance.negY = gameObject.transform.position.y - vector3.y / 2f;
                    }
                    if (gameObject.transform.position.z + vector3.z / 2f >= __instance.posZ)
                    {
                        __instance.posZ = gameObject.transform.position.z + vector3.z / 2f;
                    }
                    if (gameObject.transform.position.z - vector3.z / 2f <= __instance.negZ)
                    {
                        __instance.negZ = gameObject.transform.position.z - vector3.z / 2f;
                    }
                    xmlElement4.AppendChild(xmlElement25);
                    xmlElement4.AppendChild(xmlElement5);
                    xmlElement4.AppendChild(xmlElement6);
                    xmlElement4.AppendChild(xmlElement26);
                    xmlElement3.AppendChild(xmlElement4);
                    xmlElement.AppendChild(xmlElement2);
                    xmlElement.AppendChild(xmlElement3);
                    xmlDocument.AppendChild(xmlElement);
                    __instance.SI_HP += (float)component.hp;
                    if (gameObject.GetComponent<ChimneyAttributes>() != null)
                    {
                        ChimneyAttributes component6 = gameObject.GetComponent<ChimneyAttributes>();
                        component6.ResfeshRealPower();
                        __instance.SI_HP += component6.realPower;
                        num4++;
                    }
                }
                else if (gameObject.name == "ArmorBoard(Clone)")
                {
                    ArmorBoardGO component7 = gameObject.gameObject.GetComponent<ArmorBoardGO>();
                    num += (int)(component7.Size.x * component7.Size.y);
                    num3 +=
                        component7.RealSize.x
                        * component7.RealSize.y
                        * component7.RealSize.z
                        / 27f
                        * 125f
                        * 7.81f;
                    num2 +=
                        component7.RealSize.x
                        * component7.RealSize.y
                        * component7.RealSize.z
                        / 27f
                        * 125f;
                    vector +=
                        component7.RealSize.x
                        * component7.RealSize.y
                        * component7.RealSize.z
                        / 27f
                        * 125f
                        * 7.81f
                        * gameObject.transform.localPosition;
                }
            }
            if (num4 == 1 && __instance.SI_HP > 100000f)
            {
                //__instance.SI_HP = __instance.SI_HP;
            }
            else
            {
                __instance.SI_HP = (float)(
                    (int)(Mathf.Log(__instance.SI_HP / 100000f + 1f, 2f) * 100000f)
                );
            }
            int num8 =
                __instance.Collaborators.Count * __instance.salfIndex1
                + __instance.salfIndex2
                + num * __instance.salfIndex3;
            xmlElement2.SetAttribute("HP", string.Concat(__instance.SI_HP));
            xmlElement2.SetAttribute("CP", string.Concat(num8));
            xmlElement2.SetAttribute("MeanPosX", string.Concat(___sumX / ___amount));
            xmlElement2.SetAttribute("MeanPosY", string.Concat(___sumY / ___amount));
            xmlElement2.SetAttribute("MeanPosZ", string.Concat(___sumZ / ___amount));
            xmlElement2.SetAttribute("TotalX", string.Concat(__instance.posX - __instance.negX));
            xmlElement2.SetAttribute("TotalY", string.Concat(__instance.posY - __instance.negY));
            xmlElement2.SetAttribute("TotalZ", string.Concat(__instance.posZ - __instance.negZ));
            list2.Sort();
            int count = list2.Count;
            xmlElement2.SetAttribute(
                "PosY",
                string.Concat(__instance.posY - __instance.ship.transform.position.y)
            );
            xmlElement2.SetAttribute(
                "NegY",
                string.Concat(__instance.negY - __instance.ship.transform.position.y)
            );
            vector /= num3;
            Debug.Log("最终重心在" + vector);
            xmlElement2.SetAttribute("PartAmount", string.Concat(num));
            xmlElement2.SetAttribute("CMX", string.Concat(vector.x));
            xmlElement2.SetAttribute("CMY", string.Concat(vector.y));
            xmlElement2.SetAttribute("CMZ", string.Concat(vector.z));
            xmlElement2.SetAttribute("weight", string.Concat(num3));
            xmlElement2.SetAttribute("TotalBuoyancy", string.Concat(num2));
            XmlElement xmlElement27 = xmlDocument.CreateElement("ShipType");
            ShipTypeBuffSelectManager component8 =
                __instance.GetComponent<ShipTypeBuffSelectManager>();
            if (
                component8.localUseType == null
                || !ShipTypeBuffDataBase.class2stringDic.ContainsKey(component8.localUseType)
            )
            {
                component8.autoSetShipType(true);
            }
            string text7 = ShipTypeBuffDataBase.class2stringDic[component8.localUseType];
            string text8 = (component8.bridgeEfficiency * 100f).ToString("F1");
            string s = text7 + text8 + num8.ToString() + __instance.CheckCodePassWord;
            string md = __instance.GetMd5(Encoding.Default.GetBytes(s));
            if (component8.autoSelectType)
            {
                xmlElement27.SetAttribute("type", "auto");
            }
            else
            {
                xmlElement27.SetAttribute("type", text7);
            }
            xmlElement27.SetAttribute("efficiency", text8);
            if (component8.autoSelectBridge)
            {
                xmlElement27.SetAttribute("bridgePosX", "10000");
                xmlElement27.SetAttribute("bridgePosZ", "10000");
            }
            else
            {
                xmlElement27.SetAttribute("bridgePosX", component8.bridgePos.x.ToString() ?? "");
                xmlElement27.SetAttribute("bridgePosZ", component8.bridgePos.z.ToString() ?? "");
            }
            xmlElement27.SetAttribute("checkCode", md);
            xmlElement.AppendChild(xmlElement27);
            XmlElement xmlElement28 = xmlDocument.CreateElement("ShipCard");
            XmlElement xmlElement29 = xmlDocument.CreateElement("ShipName");
            XmlElement xmlElement30 = xmlDocument.CreateElement("Designer");
            XmlElement xmlElement31 = xmlDocument.CreateElement("Displacement");
            XmlElement xmlElement32 = xmlDocument.CreateElement("Volume");
            XmlElement xmlElement33 = xmlDocument.CreateElement("Length");
            XmlElement xmlElement34 = xmlDocument.CreateElement("Width");
            XmlElement xmlElement35 = xmlDocument.CreateElement("Height");
            XmlElement xmlElement36 = xmlDocument.CreateElement("Draft");
            XmlElement xmlElement37 = xmlDocument.CreateElement("HP");
            XmlElement xmlElement38 = xmlDocument.CreateElement("Drag");
            XmlElement xmlElement39 = xmlDocument.CreateElement("MassCenterX");
            XmlElement xmlElement40 = xmlDocument.CreateElement("MassCenterZ");
            XmlElement xmlElement41 = xmlDocument.CreateElement("MainWeapon");
            XmlElement xmlElement42 = xmlDocument.CreateElement("Range");
            XmlElement xmlElement43 = xmlDocument.CreateElement("MainArmor");
            XmlElement xmlElement44 = xmlDocument.CreateElement("AA");
            XmlElement xmlElement45 = xmlDocument.CreateElement("___Magazine");
            XmlElement xmlElement46 = xmlDocument.CreateElement("___NeedMagazine");
            XmlElement xmlElement47 = xmlDocument.CreateElement("Plane");
            XmlElement xmlElement48 = xmlDocument.CreateElement("SpendMoney");
            XmlElement xmlElement49 = xmlDocument.CreateElement("SpendTime");
            xmlElement29.SetAttribute("Value", __instance.SI_ShipName);
            xmlElement30.SetAttribute("Value", OriginalDesignerName);
            xmlElement31.SetAttribute("Value", __instance.SI_Displacement.ToString());
            xmlElement32.SetAttribute("Value", __instance.SI_shipVolume.ToString());
            xmlElement33.SetAttribute("Value", ___RealX.ToString());
            xmlElement34.SetAttribute("Value", ___RealZ.ToString());
            xmlElement35.SetAttribute("Value", ___RealHeight.ToString());
            xmlElement36.SetAttribute("Value", __instance.SI_shipDraft.ToString("F2"));
            xmlElement37.SetAttribute("Value", __instance.SI_HP.ToString());
            xmlElement38.SetAttribute("Value", __instance.SI_Drag.ToString("F2"));
            xmlElement39.SetAttribute("Value", __instance.SI_MassCenterX.ToString("F3"));
            xmlElement40.SetAttribute("Value", __instance.SI_MassCenterZ.ToString("F3"));
            xmlElement41.SetAttribute("Value", __instance.SI_MainWeapon.ToString());
            xmlElement42.SetAttribute("Value", __instance.SI_Range.ToString());
            xmlElement44.SetAttribute("Value", __instance.SI_AAWeapon.ToString());
            xmlElement43.SetAttribute("Value", __instance.SI_MainArmor.ToString("F0"));
            xmlElement45.SetAttribute("Value", ___Magazine.ToString());
            xmlElement46.SetAttribute("Value", Math.Ceiling((double)___NeedMagazine).ToString());
            xmlElement47.SetAttribute(
                "Value",
                (
                    __instance.hangarManager.useHangar.ToString()
                    + " / "
                    + __instance.Hangar.ToString()
                ).ToString()
            );
            xmlElement48.SetAttribute("Value", __instance.SI_SpendMoney.ToString());
            xmlElement49.SetAttribute("Value", __instance.SI_SpendTime.ToString());
            xmlElement28.AppendChild(xmlElement29);
            xmlElement28.AppendChild(xmlElement30);
            xmlElement28.AppendChild(xmlElement31);
            xmlElement28.AppendChild(xmlElement32);
            xmlElement28.AppendChild(xmlElement33);
            xmlElement28.AppendChild(xmlElement34);
            xmlElement28.AppendChild(xmlElement35);
            xmlElement28.AppendChild(xmlElement36);
            xmlElement28.AppendChild(xmlElement37);
            xmlElement28.AppendChild(xmlElement38);
            xmlElement28.AppendChild(xmlElement39);
            xmlElement28.AppendChild(xmlElement40);
            xmlElement28.AppendChild(xmlElement41);
            xmlElement28.AppendChild(xmlElement42);
            xmlElement28.AppendChild(xmlElement43);
            xmlElement28.AppendChild(xmlElement45);
            xmlElement28.AppendChild(xmlElement46);
            xmlElement28.AppendChild(xmlElement48);
            xmlElement28.AppendChild(xmlElement49);
            xmlElement28.AppendChild(xmlElement44);
            xmlElement28.AppendChild(xmlElement47);
            xmlElement.AppendChild(xmlElement28);
            string timeStamp = Convert
                .ToInt64((DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, 0)).TotalSeconds)
                .ToString();
            XmlElement xmlElement50 = xmlDocument.CreateElement("CheakCode");
            string text9;
            if (__instance.Designer == "UnKown")
            {
                Debug.Log("船只原作者不详，进行签名");
                text9 = "UnKown";
                if (__instance.playerInfo != null)
                {
                    text9 = __instance.playerInfoID;
                }
            }
            else
            {
                //这里有修改！把存自己的id改成了存原作者id
                text9 = OriginalDesignerID;
            }
            xmlElement50.SetAttribute("Designer", text9);
            xmlElement50.SetAttribute("DesignTime", timeStamp);
            string md2 = __instance.GetMd5(
                Encoding.Default.GetBytes(text9 + __instance.CheckCodePassWord + timeStamp)
            );
            xmlElement50.SetAttribute("Code", md2);
            xmlElement2.SetAttribute(
                "SecurityCode",
                __instance.GetMd5(
                    Encoding.Default.GetBytes(
                        string.Concat(
                            new object[]
                            {
                                text9,
                                num.ToString(),
                                num8,
                                __instance.CheckCodePassWord,
                            }
                        )
                    )
                ) ?? ""
            );
            xmlElement.AppendChild(xmlElement50);
            int num9 = 2016 + __instance.playerInfo.GetComponent<DESManager>().XiangDay;
            if (text9 != "UnKown")
            {
                num9 = int.Parse(text9) + __instance.playerInfo.GetComponent<DESManager>().XiangDay;
            }
            string text10 = (long.Parse(timeStamp) + (long)num9).ToString("D8");
            string key = text10.Substring(text10.Length - 8);
            XmlElement xmlElement51 = xmlDocument.CreateElement("CopyWriting");
            xmlElement51.SetAttribute("Text", __instance.CopyWriting);
            xmlElement.AppendChild(xmlElement51);
            xmlDocument.AppendChild(xmlElement);
            XmlElement xmlElement52 = xmlDocument.CreateElement("Collaborators");
            foreach (string value in __instance.Collaborators)
            {
                XmlElement xmlElement53 = xmlDocument.CreateElement("Collaborator");
                xmlElement53.SetAttribute("Id", value);
                xmlElement52.AppendChild(xmlElement53);
            }
            xmlElement.AppendChild(xmlElement52);
            if (__instance.playerInfo.ShipLineAuthorization || __instance.adDesignerAuthorizatio)
            {
                XmlElement xmlElement54 = xmlDocument.CreateElement("lines2");
                foreach (
                    ShipLineModel shipLineModel in __instance.ShipLineParent.GetComponentsInChildren<ShipLineModel>()
                )
                {
                    XmlElement xmlElement55 = xmlDocument.CreateElement("line2");
                    xmlElement55.SetAttribute("name", shipLineModel.LineName);
                    xmlElement55.SetAttribute("startX", shipLineModel.StartPos.x.ToString());
                    xmlElement55.SetAttribute("startY", shipLineModel.StartPos.y.ToString());
                    xmlElement55.SetAttribute("startZ", shipLineModel.StartPos.z.ToString());
                    xmlElement55.SetAttribute("endX", shipLineModel.EndPos.x.ToString());
                    xmlElement55.SetAttribute("endY", shipLineModel.EndPos.y.ToString());
                    xmlElement55.SetAttribute("endZ", shipLineModel.EndPos.z.ToString());
                    xmlElement55.SetAttribute("height", shipLineModel.LineHeight.ToString());
                    xmlElement55.SetAttribute("width", shipLineModel.LineWidth.ToString());
                    foreach (flagModel flagModel in shipLineModel.flagModel)
                    {
                        XmlElement xmlElement56 = xmlDocument.CreateElement("signalFlag");
                        xmlElement56.SetAttribute("pos", flagModel.FlagPos.ToString());
                        xmlElement56.SetAttribute("type", flagModel.FlagType);
                        xmlElement55.AppendChild(xmlElement56);
                    }
                    xmlElement54.AppendChild(xmlElement55);
                }
                xmlElement.AppendChild(xmlElement54);
            }
            XmlElement xmlElement57 = xmlDocument.CreateElement("painters");
            foreach (
                ShipPainterModel shipPainterModel2 in __instance.ShipPainterParent.GetComponentsInChildren<ShipPainterModel>()
            )
            {
                if (shipPainterModel2.shaft == null)
                {
                    XmlElement xmlElement58 = xmlDocument.CreateElement("painter");
                    xmlElement58.SetAttribute("name", shipPainterModel2.PaintName);
                    xmlElement58.SetAttribute("posX", shipPainterModel2.Pos.x.ToString());
                    xmlElement58.SetAttribute("posY", shipPainterModel2.Pos.y.ToString());
                    xmlElement58.SetAttribute("posZ", shipPainterModel2.Pos.z.ToString());
                    xmlElement58.SetAttribute("rotX", shipPainterModel2.Rot.x.ToString());
                    xmlElement58.SetAttribute("rotY", shipPainterModel2.Rot.y.ToString());
                    xmlElement58.SetAttribute("rotZ", shipPainterModel2.Rot.z.ToString());
                    xmlElement58.SetAttribute("height", shipPainterModel2.height.ToString());
                    xmlElement58.SetAttribute("width", shipPainterModel2.width.ToString());
                    xmlElement58.SetAttribute("texID", shipPainterModel2.TexID);
                    xmlElement58.SetAttribute("from", shipPainterModel2.from);
                    xmlElement57.AppendChild(xmlElement58);
                }
            }
            xmlElement.AppendChild(xmlElement57);
            XmlElement xmlElement59 = xmlDocument.CreateElement("appliques");
            foreach (
                ShipAppliqueModel shipAppliqueModel in __instance.ShipAppliqueParent.GetComponentsInChildren<ShipAppliqueModel>()
            )
            {
                XmlElement xmlElement60 = xmlDocument.CreateElement("applique");
                xmlElement60.SetAttribute("name", shipAppliqueModel.appliqueName.text);
                XmlElement xmlElement61 = xmlElement60;
                string name10 = "posX";
                Vector3 vector4 = shipAppliqueModel.applique.transform.localPosition;
                xmlElement61.SetAttribute(name10, vector4.x.ToString("F2"));
                XmlElement xmlElement62 = xmlElement60;
                string name11 = "posY";
                vector4 = shipAppliqueModel.applique.transform.localPosition;
                xmlElement62.SetAttribute(name11, vector4.y.ToString("F2"));
                XmlElement xmlElement63 = xmlElement60;
                string name12 = "posZ";
                vector4 = shipAppliqueModel.applique.transform.localPosition;
                xmlElement63.SetAttribute(name12, vector4.z.ToString("F2"));
                XmlElement xmlElement64 = xmlElement60;
                string name13 = "rotX";
                vector4 = shipAppliqueModel.applique.transform.localEulerAngles;
                xmlElement64.SetAttribute(name13, vector4.x.ToString("F2"));
                XmlElement xmlElement65 = xmlElement60;
                string name14 = "rotY";
                vector4 = shipAppliqueModel.applique.transform.localEulerAngles;
                xmlElement65.SetAttribute(name14, vector4.y.ToString("F2"));
                XmlElement xmlElement66 = xmlElement60;
                string name15 = "rotZ";
                vector4 = shipAppliqueModel.applique.transform.localEulerAngles;
                xmlElement66.SetAttribute(name15, vector4.z.ToString("F2"));
                XmlElement xmlElement67 = xmlElement60;
                string name16 = "___size";
                vector4 = shipAppliqueModel.applique.transform.localScale;
                xmlElement67.SetAttribute(name16, vector4.x.ToString());
                xmlElement60.SetAttribute(
                    "AppliqueID",
                    shipAppliqueModel.applique.GetComponent<ShipAppliqueGO>().ID
                );
                xmlElement59.AppendChild(xmlElement60);
            }
            xmlElement.AppendChild(xmlElement59);
            if (__instance.playerInfo.ShipRebarAuthorization || __instance.adDesignerAuthorizatio)
            {
                XmlElement xmlElement68 = xmlDocument.CreateElement("rebars");
                foreach (
                    ShipRedarGroupModel shipRedarGroupModel in __instance.ShipRebarParent.GetComponentsInChildren<ShipRedarGroupModel>()
                )
                {
                    XmlElement xmlElement69 = xmlDocument.CreateElement("group");
                    xmlElement69.SetAttribute("name", shipRedarGroupModel.groupName);
                    xmlElement69.SetAttribute("posX", shipRedarGroupModel.groupPos.x.ToString());
                    xmlElement69.SetAttribute("posY", shipRedarGroupModel.groupPos.y.ToString());
                    xmlElement69.SetAttribute("posZ", shipRedarGroupModel.groupPos.z.ToString());
                    xmlElement69.SetAttribute("rotX", shipRedarGroupModel.groupRot.x.ToString());
                    xmlElement69.SetAttribute("rotY", shipRedarGroupModel.groupRot.y.ToString());
                    xmlElement69.SetAttribute("rotZ", shipRedarGroupModel.groupRot.z.ToString());
                    xmlElement69.SetAttribute("id", shipRedarGroupModel.groupID.ToString());
                    xmlElement68.AppendChild(xmlElement69);
                }
                foreach (
                    ShipRedarModel shipRedarModel in __instance.ShipRebarParent.GetComponentsInChildren<ShipRedarModel>(
                        true
                    )
                )
                {
                    XmlElement xmlElement70 = xmlDocument.CreateElement("rebar");
                    xmlElement70.SetAttribute("name", shipRedarModel.RebarName);
                    XmlElement xmlElement71 = xmlElement70;
                    string name17 = "posX";
                    Vector3 vector5 = shipRedarModel.redarGO.transform.localPosition;
                    xmlElement71.SetAttribute(name17, vector5.x.ToString());
                    XmlElement xmlElement72 = xmlElement70;
                    string name18 = "posY";
                    vector5 = shipRedarModel.redarGO.transform.localPosition;
                    xmlElement72.SetAttribute(name18, vector5.y.ToString());
                    XmlElement xmlElement73 = xmlElement70;
                    string name19 = "posZ";
                    vector5 = shipRedarModel.redarGO.transform.localPosition;
                    xmlElement73.SetAttribute(name19, vector5.z.ToString());
                    XmlElement xmlElement74 = xmlElement70;
                    string name20 = "rotX";
                    vector5 = shipRedarModel.redarGO.transform.localEulerAngles;
                    xmlElement74.SetAttribute(name20, vector5.x.ToString());
                    XmlElement xmlElement75 = xmlElement70;
                    string name21 = "rotY";
                    vector5 = shipRedarModel.redarGO.transform.localEulerAngles;
                    xmlElement75.SetAttribute(name21, vector5.y.ToString());
                    XmlElement xmlElement76 = xmlElement70;
                    string name22 = "rotZ";
                    vector5 = shipRedarModel.redarGO.transform.localEulerAngles;
                    xmlElement76.SetAttribute(name22, vector5.z.ToString());
                    xmlElement70.SetAttribute(
                        "childrotX",
                        Math.Round(
                                (double)
                                    (
                                        shipRedarModel
                                            .redarGO
                                            .AuxiliaryGO
                                            .transform
                                            .localEulerAngles
                                        - Vector3.forward * 45f
                                    ).x,
                                5
                            )
                            .ToString()
                    );
                    xmlElement70.SetAttribute(
                        "childrotY",
                        Math.Round(
                                (double)
                                    (
                                        shipRedarModel
                                            .redarGO
                                            .AuxiliaryGO
                                            .transform
                                            .localEulerAngles
                                        - Vector3.forward * 45f
                                    ).y,
                                5
                            )
                            .ToString()
                    );
                    xmlElement70.SetAttribute(
                        "childrotZ",
                        Math.Round(
                                (double)
                                    (
                                        shipRedarModel
                                            .redarGO
                                            .AuxiliaryGO
                                            .transform
                                            .localEulerAngles
                                        - Vector3.forward * 45f
                                    ).z,
                                5
                            )
                            .ToString()
                    );
                    xmlElement70.SetAttribute(
                        "lineCount",
                        shipRedarModel.CountSlider.value.ToString()
                    );
                    xmlElement70.SetAttribute(
                        "diameterStart",
                        shipRedarModel.D_StartSlider.value.ToString()
                    );
                    xmlElement70.SetAttribute(
                        "diameterEnd",
                        shipRedarModel.D_EndSlider.value.ToString()
                    );
                    xmlElement70.SetAttribute(
                        "height",
                        shipRedarModel.LengthSlider.value.ToString()
                    );
                    xmlElement70.SetAttribute(
                        "colorR",
                        shipRedarModel.ColorRSlider.value.ToString()
                    );
                    xmlElement70.SetAttribute(
                        "colorG",
                        shipRedarModel.ColorGSlider.value.ToString()
                    );
                    xmlElement70.SetAttribute(
                        "colorB",
                        shipRedarModel.ColorBSlider.value.ToString()
                    );
                    if (shipRedarModel.CountSlider.value > 2f)
                    {
                        xmlElement70.SetAttribute(
                            "variant",
                            shipRedarModel.VariantSlider.value.ToString()
                        );
                    }
                    else
                    {
                        xmlElement70.SetAttribute("variant", "0");
                    }
                    xmlElement70.SetAttribute("group", shipRedarModel.groupID.ToString());
                    xmlElement70.SetAttribute(
                        "hallowOut",
                        shipRedarModel.HallowOutSlider.value.ToString()
                    );
                    xmlElement68.AppendChild(xmlElement70);
                }
                xmlElement.AppendChild(xmlElement68);
            }
            if (__instance.playerInfo.AirfixAuthorization || __instance.adDesignerAuthorizatio)
            {
                XmlElement xmlElement77 = xmlDocument.CreateElement("airfixs");
                foreach (AirfixGO airfixGO in __instance.ship.GetComponentsInChildren<AirfixGO>())
                {
                    XmlElement xmlElement78 = xmlDocument.CreateElement("airfix");
                    xmlElement78.SetAttribute("name", airfixGO.airfixName);
                    XmlElement xmlElement79 = xmlElement78;
                    string name23 = "posX";
                    Vector3 vector6 = airfixGO.transform.localPosition;
                    xmlElement79.SetAttribute(name23, vector6.x.ToString("F3"));
                    XmlElement xmlElement80 = xmlElement78;
                    string name24 = "posY";
                    vector6 = airfixGO.transform.localPosition;
                    xmlElement80.SetAttribute(name24, vector6.y.ToString("F3"));
                    XmlElement xmlElement81 = xmlElement78;
                    string name25 = "posZ";
                    vector6 = airfixGO.transform.localPosition;
                    xmlElement81.SetAttribute(name25, vector6.z.ToString("F3"));
                    XmlElement xmlElement82 = xmlElement78;
                    string name26 = "rotX";
                    vector6 = airfixGO.transform.localEulerAngles;
                    xmlElement82.SetAttribute(name26, vector6.x.ToString("F3"));
                    XmlElement xmlElement83 = xmlElement78;
                    string name27 = "rotY";
                    vector6 = airfixGO.transform.localEulerAngles;
                    xmlElement83.SetAttribute(name27, vector6.y.ToString("F3"));
                    XmlElement xmlElement84 = xmlElement78;
                    string name28 = "rotZ";
                    vector6 = airfixGO.transform.localEulerAngles;
                    xmlElement84.SetAttribute(name28, vector6.z.ToString("F3"));
                    xmlElement78.SetAttribute("thickness", airfixGO.thickness.ToString("F2"));
                    xmlElement78.SetAttribute("scaleX", airfixGO.scaleX.ToString("F2"));
                    xmlElement78.SetAttribute("scaleY", airfixGO.scaleY.ToString("F2"));
                    xmlElement78.SetAttribute("scaleZ", airfixGO.scaleZ.ToString("F2"));
                    xmlElement78.SetAttribute("group", "0");
                    xmlElement78.SetAttribute("colR", airfixGO.col.r.ToString());
                    xmlElement78.SetAttribute("colG", airfixGO.col.g.ToString());
                    xmlElement78.SetAttribute("colB", airfixGO.col.b.ToString());
                    foreach (Vector3 vector7 in airfixGO.pointsList)
                    {
                        XmlElement xmlElement85 = xmlDocument.CreateElement("point");
                        XmlElement xmlElement86 = xmlElement85;
                        string name29 = "x";
                        float num10 = vector7.x;
                        xmlElement86.SetAttribute(name29, num10.ToString("F3"));
                        XmlElement xmlElement87 = xmlElement85;
                        string name30 = "y";
                        num10 = vector7.y;
                        xmlElement87.SetAttribute(name30, num10.ToString("F3"));
                        XmlElement xmlElement88 = xmlElement85;
                        string name31 = "z";
                        num10 = vector7.z;
                        xmlElement88.SetAttribute(name31, num10.ToString("F3"));
                        xmlElement78.AppendChild(xmlElement85);
                    }
                    xmlElement77.AppendChild(xmlElement78);
                }
                xmlElement.AppendChild(xmlElement77);
            }
            XmlElement xmlElement89 = xmlDocument.CreateElement("armorboards");
            foreach (
                ArmorBoardModel armorBoardModel in __instance.ArmorBoardParent.GetComponentsInChildren<ArmorBoardModel>()
            )
            {
                XmlElement xmlElement90 = xmlDocument.CreateElement("armorboard");
                xmlElement90.SetAttribute("name", armorBoardModel.ArmorBoardName.text);
                xmlElement90.SetAttribute(
                    "sizeX",
                    armorBoardModel.ArmorBoardGO.RealSize.x.ToString("F0")
                );
                xmlElement90.SetAttribute(
                    "sizeY",
                    armorBoardModel.ArmorBoardGO.RealSize.y.ToString("F0")
                );
                xmlElement90.SetAttribute(
                    "sizeZ",
                    armorBoardModel.ArmorBoardGO.RealSize.z.ToString()
                );

                //这里修改了装甲板保存
                Vector3 pos = armorBoardModel.ArmorBoard.transform.localPosition;
                Vector3 rot = armorBoardModel.ArmorBoard.transform.localEulerAngles;
                xmlElement90.SetAttribute("posX", pos.x.ToString());
                xmlElement90.SetAttribute("posY", pos.y.ToString());
                xmlElement90.SetAttribute("posZ", pos.z.ToString());
                xmlElement90.SetAttribute("rotX", rot.x.ToString());
                xmlElement90.SetAttribute("rotY", rot.y.ToString());
                xmlElement90.SetAttribute("rotZ", rot.z.ToString());

                xmlElement90.SetAttribute(
                    "colR",
                    string.Concat(
                        EncodeR(
                            armorBoardModel.ArmorBoardGO.BoardColor.r,
                            armorBoardModel.ArmorBoardGO.BoardColor.a
                        )
                    )
                );
                xmlElement90.SetAttribute(
                    "colG",
                    armorBoardModel.ArmorBoardGO.BoardColor.g.ToString()
                );
                xmlElement90.SetAttribute(
                    "colB",
                    armorBoardModel.ArmorBoardGO.BoardColor.b.ToString()
                );
                xmlElement90.SetAttribute(
                    "count",
                    (
                        armorBoardModel.ArmorBoardGO.RealSize.x
                        * armorBoardModel.ArmorBoardGO.RealSize.y
                        / 9f
                    ).ToString("F0")
                );
                xmlElement90.SetAttribute(
                    "time",
                    (
                        armorBoardModel.ArmorBoardGO.RealSize.x
                        * armorBoardModel.ArmorBoardGO.RealSize.y
                        * armorBoardModel.ArmorBoardGO.RealSize.z
                        / 9f
                        * 10f
                    ).ToString("F0")
                );
                xmlElement90.SetAttribute(
                    "cost",
                    (
                        armorBoardModel.ArmorBoardGO.RealSize.x
                        * armorBoardModel.ArmorBoardGO.RealSize.y
                        * armorBoardModel.ArmorBoardGO.RealSize.z
                        / 9f
                        * 1000f
                    ).ToString("F0")
                );
                xmlElement89.AppendChild(xmlElement90);
            }
            xmlElement.AppendChild(xmlElement89);
            int num11 = __instance.Hangar;
            XmlElement xmlElement97 = xmlDocument.CreateElement("seaspyplanes");
            foreach (
                HangarModel hangarModel in __instance.SpySeaPlaneParent.parent.GetComponentsInChildren<HangarModel>()
            )
            {
                if (num11 <= 0)
                {
                    break;
                }
                if (
                    (
                        hangarModel.planeAttitude.type != HangarMenuModel.planeType.spyWaterPlane
                        || __instance.ShuiZhenAuthorizatio
                    )
                    && (
                        hangarModel.planeAttitude.type != HangarMenuModel.planeType.waterFighter
                        || __instance.ShuiZhanAuthorizatio
                    )
                    && (
                        hangarModel.planeAttitude.type != HangarMenuModel.planeType.waterBomber
                        || __instance.ShuiGongAuthorizatio
                    )
                )
                {
                    XmlElement xmlElement98 = xmlDocument.CreateElement("seaspyplane");
                    xmlElement98.SetAttribute(
                        "id",
                        hangarModel.planeAttitude.attribute.id.ToString()
                    );
                    if (hangarModel.useHangar < num11)
                    {
                        xmlElement98.SetAttribute("count", hangarModel.Count.ToString());
                        num11 -= hangarModel.Count;
                    }
                    else
                    {
                        int num12 = num11 / hangarModel.planeAttitude.count;
                        num11 -= num12;
                        xmlElement98.SetAttribute("count", num12.ToString());
                    }
                    xmlElement97.AppendChild(xmlElement98);
                }
            }
            xmlElement.AppendChild(xmlElement97);
            XmlElement xmlElement99 = xmlDocument.CreateElement("mods");
            Debug.Log("第二次模组之前");
            foreach (ModModel modModel2 in __instance.ModParent.GetComponentsInChildren<ModModel>())
            {
                Debug.Log("第二次模组保存");
                if (modModel2.shaft == null)
                {
                    if (modModel2.mod == null)
                        continue;
                    XmlElement xmlElement100 = xmlDocument.CreateElement("mod");
                    xmlElement100.SetAttribute("name", modModel2.modName.text);
                    XmlElement xmlElement101 = xmlElement100;
                    string name38 = "posX";
                    Vector3 vector9 = modModel2.mod.transform.localPosition;
                    xmlElement101.SetAttribute(name38, vector9.x.ToString());
                    XmlElement xmlElement102 = xmlElement100;
                    string name39 = "posY";
                    vector9 = modModel2.mod.transform.localPosition;
                    xmlElement102.SetAttribute(name39, vector9.y.ToString());
                    XmlElement xmlElement103 = xmlElement100;
                    string name40 = "posZ";
                    vector9 = modModel2.mod.transform.localPosition;
                    xmlElement103.SetAttribute(name40, vector9.z.ToString());
                    XmlElement xmlElement104 = xmlElement100;
                    string name41 = "rotX";
                    vector9 = modModel2.mod.transform.localEulerAngles;
                    xmlElement104.SetAttribute(name41, vector9.x.ToString());
                    XmlElement xmlElement105 = xmlElement100;
                    string name42 = "rotY";
                    vector9 = modModel2.mod.transform.localEulerAngles;
                    xmlElement105.SetAttribute(name42, vector9.y.ToString());
                    XmlElement xmlElement106 = xmlElement100;
                    string name43 = "rotZ";
                    vector9 = modModel2.mod.transform.localEulerAngles;
                    xmlElement106.SetAttribute(name43, vector9.z.ToString());
                    xmlElement100.SetAttribute("colR", modModel2.modColor.r.ToString());
                    xmlElement100.SetAttribute("colG", modModel2.modColor.g.ToString());
                    xmlElement100.SetAttribute("colB", modModel2.modColor.b.ToString());
                    xmlElement100.SetAttribute("modID", modModel2.modID);
                    if (modModel2.isTest)
                    {
                        xmlElement100.SetAttribute("modType", "Test");
                    }
                    else
                    {
                        xmlElement100.SetAttribute("modType", "Public");
                    }
                    xmlElement100.SetAttribute("shaftType", "Null");
                    xmlElement99.AppendChild(xmlElement100);
                }
            }
            xmlElement.AppendChild(xmlElement99);
            if (__instance.adHullAuthorizatio || __instance.adDesignerAuthorizatio)
            {
                DockADHullManager component9 = __instance.GetComponent<DockADHullManager>();
                if (component9.SADH != null)
                {
                    XmlElement xmlElement107 = xmlDocument.CreateElement("adHull");
                    XmlElement xmlElement108 = xmlElement107;
                    string name44 = "posX";
                    Vector3 localPosition2 = component9.SADH.transform.localPosition;
                    xmlElement108.SetAttribute(name44, localPosition2.x.ToString());
                    XmlElement xmlElement109 = xmlElement107;
                    string name45 = "posY";
                    localPosition2 = component9.SADH.transform.localPosition;
                    xmlElement109.SetAttribute(name45, localPosition2.y.ToString());
                    XmlElement xmlElement110 = xmlElement107;
                    string name46 = "posZ";
                    localPosition2 = component9.SADH.transform.localPosition;
                    xmlElement110.SetAttribute(name46, localPosition2.z.ToString());
                    XmlElement xmlElement111 = xmlElement107;
                    string name47 = "dock";
                    xmlElement111.SetAttribute(name47, component9.DockMatDropDown.value.ToString());
                    XmlElement xmlElement112 = xmlElement107;
                    string name48 = "rail";
                    xmlElement112.SetAttribute(name48, component9.railDropDown.value.ToString());
                    xmlElement107.SetAttribute(
                        "waterLineHeight",
                        component9.SADH.waterLineHeight.ToString()
                    );
                    xmlElement107.SetAttribute(
                        "hullColorR",
                        component9.SADH.hullColor.r.ToString()
                    );
                    xmlElement107.SetAttribute(
                        "hullColorG",
                        component9.SADH.hullColor.g.ToString()
                    );
                    xmlElement107.SetAttribute(
                        "hullColorB",
                        component9.SADH.hullColor.b.ToString()
                    );
                    xmlElement107.SetAttribute(
                        "waterLineColorR",
                        component9.SADH.waterColor.r.ToString()
                    );
                    xmlElement107.SetAttribute(
                        "waterLineColorG",
                        component9.SADH.waterColor.g.ToString()
                    );
                    xmlElement107.SetAttribute(
                        "waterLineColorB",
                        component9.SADH.waterColor.b.ToString()
                    );
                    foreach (
                        ADHullGO adhullGO in component9.SADH.GetComponentsInChildren<ADHullGO>()
                    )
                    {
                        XmlElement xmlElement113 = xmlDocument.CreateElement("slice");
                        xmlElement113.SetAttribute(
                            "name",
                            component9
                                .SliceUIModelParent.GetChild(
                                    adhullGO.transform.GetSiblingIndex() + 2
                                )
                                .GetComponent<ADHullUI>()
                                .sliceName.text
                        );
                        XmlElement xmlElement114 = xmlElement113;
                        string name49 = "pos";
                        localPosition2 = adhullGO.transform.localPosition;
                        xmlElement114.SetAttribute(name49, localPosition2.x.ToString());
                        xmlElement113.SetAttribute("dock", adhullGO.localDockType);
                        xmlElement113.SetAttribute("rail", adhullGO.localRailType);
                        foreach (Vector2 vector10 in adhullGO.Points)
                        {
                            XmlElement xmlElement115 = xmlDocument.CreateElement("point");
                            XmlElement xmlElement116 = xmlElement115;
                            string name50 = "x";
                            float num13 = vector10.x;
                            xmlElement116.SetAttribute(name50, num13.ToString());
                            XmlElement xmlElement117 = xmlElement115;
                            string name51 = "y";
                            num13 = vector10.y;
                            xmlElement117.SetAttribute(name51, num13.ToString());
                            xmlElement113.AppendChild(xmlElement115);
                        }
                        xmlElement107.AppendChild(xmlElement113);
                    }
                    xmlElement.AppendChild(xmlElement107);
                }
            }
            string designDirectory = Path.Combine(Application.persistentDataPath, "Design");
            string designPath = Path.Combine(
                Application.persistentDataPath,
                "Design" + __instance.playerInfoID,
                __instance.shipName + ".xml"
            );
            if (!Directory.Exists(designDirectory))
            {
                Directory.CreateDirectory(designDirectory);
                if (File.Exists(designPath))
                {
                    File.Delete(designPath);
                }
                xmlDocument.Save(designPath);
                MonoBehaviour.print("saved!");
            }
            else
            {
                if (File.Exists(designPath))
                {
                    File.Delete(designPath);
                }
                xmlDocument.Save(designPath);
                MonoBehaviour.print("saved!");
            }
            if (__instance.playerInfo != null)
            {
                __instance.playerInfo.GetComponent<ShipAuthenticationManager>().GetShipMd5List();
            }
            __instance.StartCoroutine(ChangeSceneAfterScreenShoot(SaveType, __instance));
            return false;
        }

        private static IEnumerator ChangeSceneAfterScreenShoot(
            string SaveType,
            Build_Manager __instance
        )
        {
            PrintScreenWhenSave PSWS = GameObject
                .Find("PrintScreenManager")
                .GetComponent<PrintScreenWhenSave>();
            while (PSWS.working)
            {
                yield return null;
            }
            if (SaveType == "Start")
            {
                __instance.destroyAllTemples_Start.clearTemples();
                __instance.LoadStart_Start.OnClick();
            }
            else if (SaveType == "Run")
            {
                __instance.dackDestroy_Run.OnClickDestroy();
                __instance.dontDestroy_Run.dontDestroyOnClick();
                __instance.LoadsettingFile_Run.LoadSettingFile();
                __instance.LoadStart_Run.OnClick();
            }
            yield break;
        }

        static float EncodeR(float r, float a)
        {
            if (a == 1f)
                return r;
            int n = Mathf.RoundToInt(a * 10);
            if (r == 256f)
                return n + 10f;
            else
                return n + Mathf.Min(r, 0.9999f);
        }

        private static Shader Diffuse = Shader.Find("Legacy Shaders/Transparent/Diffuse");

        static string OriginalDesignerName;
        static string OriginalDesignerID;
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Xml;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using PTBnv.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace PTBnv.ClassHook
{
    internal static class LocalCustomPartStore
    {
        private const string PartsFolder = "Temp/FreePart";
        private const string ThumbnailFolder = "Temp/FreePartThumbnail";
        private static readonly char[] InvalidPartIdChars = { '/', '\\', ':' };
        private static readonly XmlReaderSettings PartInfoReaderSettings = new XmlReaderSettings
        {
            IgnoreComments = true,
            IgnoreProcessingInstructions = true,
            IgnoreWhitespace = true,
        };

        internal sealed class PartInfo
        {
            public string Id;
            public string Name;
            public string Designer;
            public string Uid;
            public bool Private;
            public bool Rebar;
            public bool Ship;
        }

        internal static readonly string PartsPath =
            Path.Combine(Application.persistentDataPath, PartsFolder)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        private static readonly string ThumbnailsPath = Path.Combine(
            Application.persistentDataPath,
            ThumbnailFolder
        );

        public static bool TryGetPath(string id, out string path)
        {
            path = null;
            if (string.IsNullOrEmpty(id) || id.IndexOfAny(InvalidPartIdChars) >= 0)
            {
                PluginLogger.LogError($"Invalid PartID:{id}");
                return false;
            }

            path = Path.Combine(
                PartsPath,
                id.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) ? id : id + ".xml"
            );
            return true;
        }

        public static bool TryRead(string file, out XmlDocument document)
        {
            document = null;
            try
            {
                document = new XmlDocument();
                document.Load(file);
                XmlElement shipInfo = document.SelectSingleNode("root/ShipInfo") as XmlElement;
                if (shipInfo == null || string.IsNullOrEmpty(shipInfo.GetAttribute("PartName")))
                {
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("解析本地零件 XML 失败: " + file + "\n" + ex.Message);
                return false;
            }
        }

        public static bool TryReadInfo(string file, out PartInfo info)
        {
            info = null;
            try
            {
                string partName = null;
                string shipInfoShipName = null;
                string partDesigner = null;
                string privateValue = null;
                string shipNickname = null;
                string checkCodeDesigner = null;
                bool rebar = false;
                bool ship = false;
                bool firstRootChild = true;
                bool normalPartFastPath = false;

                using (XmlReader reader = XmlReader.Create(file, PartInfoReaderSettings))
                {
                    bool readNext = true;
                    while (!reader.EOF)
                    {
                        if (readNext && !reader.Read())
                        {
                            break;
                        }
                        readNext = true;

                        if (reader.NodeType != XmlNodeType.Element || reader.Depth != 1)
                        {
                            continue;
                        }

                        if (firstRootChild)
                        {
                            firstRootChild = false;
                            normalPartFastPath =
                                reader.Name == "ShipInfo"
                                && !string.IsNullOrEmpty(reader.GetAttribute("PartName"))
                                && string.IsNullOrEmpty(reader.GetAttribute("ShipName"));
                        }

                        if (reader.Name == "ShipInfo")
                        {
                            partName = reader.GetAttribute("PartName");
                            shipInfoShipName = reader.GetAttribute("ShipName");
                            partDesigner = reader.GetAttribute("Designer");
                            privateValue = reader.GetAttribute("LocalPrivate");
                        }
                        else if (reader.Name == "ShipCard")
                        {
                            ship = true;
                            ReadShipCard(reader, out shipNickname, out checkCodeDesigner);
                        }
                        else if (reader.Name == "CheakCode")
                        {
                            checkCodeDesigner = reader.GetAttribute("Designer");
                        }
                        else if (reader.Name == "rebars")
                        {
                            rebar = ContainsRebar(reader);
                            if (normalPartFastPath)
                            {
                                break;
                            }
                        }

                        reader.Skip();
                        readNext = false;
                    }
                }

                string name = ship ? shipInfoShipName : partName;
                string designer = ship ? shipNickname : partDesigner;
                string uid = ship ? checkCodeDesigner : partDesigner;
                if (
                    string.IsNullOrEmpty(name)
                    || string.IsNullOrEmpty(designer)
                    || string.IsNullOrEmpty(uid)
                )
                {
                    PluginLogger.LogError($"解析本地零件 XML 失败：{file}");
                    return false;
                }
                info = CreatePartInfo(file, name, designer, uid, privateValue, rebar, ship);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("解析本地零件 XML 失败: " + file + "\n" + ex.Message);
                return false;
            }
        }

        private static bool ContainsRebar(XmlReader reader)
        {
            if (reader.IsEmptyElement)
            {
                return false;
            }

            using (XmlReader rebarsReader = reader.ReadSubtree())
            {
                while (rebarsReader.Read())
                {
                    if (
                        rebarsReader.NodeType == XmlNodeType.Element
                        && rebarsReader.Depth == 1
                        && rebarsReader.Name == "rebar"
                    )
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static void ReadShipCard(
            XmlReader reader,
            out string shipDesigner,
            out string shipUid
        )
        {
            shipDesigner = null;
            shipUid = null;
            using (XmlReader shipCardReader = reader.ReadSubtree())
            {
                while (shipCardReader.Read())
                {
                    if (shipCardReader.NodeType != XmlNodeType.Element || shipCardReader.Depth != 1)
                    {
                        continue;
                    }
                    if (shipCardReader.Name == "Designer")
                    {
                        shipDesigner = shipCardReader.GetAttribute("Value");
                    }
                    else if (shipCardReader.Name == "CheakCode")
                    {
                        shipUid = shipCardReader.GetAttribute("Designer");
                    }
                }
            }
        }

        private static PartInfo CreatePartInfo(
            string file,
            string partName,
            string designer,
            string uid,
            string privateValue,
            bool rebar,
            bool ship
        )
        {
            return new PartInfo
            {
                Id = Path.GetFileNameWithoutExtension(file),
                Name = partName,
                Designer = designer,
                Uid = uid,
                Private = string.Equals(privateValue, "true", StringComparison.OrdinalIgnoreCase),
                Rebar = rebar,
                Ship = ship,
            };
        }

        public static string NormalizeQuery(string query)
        {
            return (query ?? "").Trim();
        }

        public static string SetPrivate(string id, bool value)
        {
            string path;
            if (!TryGetPath(id, out path) || !File.Exists(path))
            {
                return "LocalPartNotFound";
            }

            XmlDocument document;
            if (!TryRead(path, out document))
            {
                return "InvalidLocalPart";
            }
            XmlElement shipInfo = document.SelectSingleNode("root/ShipInfo") as XmlElement;
            shipInfo.SetAttribute("LocalPrivate", value ? "true" : "false");
            SaveXml(document, path);
            return null;
        }

        public static bool Delete(string id)
        {
            string path;
            if (!TryGetPath(id, out path) || !File.Exists(path))
            {
                return false;
            }
            File.Delete(path);
            string thumbnail = Path.Combine(
                ThumbnailsPath,
                Path.GetFileNameWithoutExtension(path) + ".jpg"
            );
            if (File.Exists(thumbnail))
            {
                File.Delete(thumbnail);
            }
            return true;
        }

        private static void SaveXml(XmlDocument document, string path)
        {
            string temporary = path + ".tmp";
            document.Save(temporary);
            if (File.Exists(path))
            {
                File.Replace(temporary, path, null);
            }
            else
            {
                File.Move(temporary, path);
            }
        }
    }

    [HarmonyPatch(typeof(CustomPartManager))]
    internal static class OverrideCustomPartManager
    {
        private const float ListLoadFrameBudgetMilliseconds = 100f;

        private static readonly Dictionary<CustomPartManager, int> ListLoadVersions =
            new Dictionary<CustomPartManager, int>();

        private static readonly Dictionary<CustomPartManager, string> LastListTypes =
            new Dictionary<CustomPartManager, string>();

        private static readonly AccessTools.FieldRef<CustomPartManager, int> DownloadPartCountRef =
            AccessTools.FieldRefAccess<CustomPartManager, int>("DownloadPartCount");

        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.Post))]
        private static bool PostPrefix(
            string url,
            Dictionary<string, string> dic,
            ref string __result
        )
        {
            string endpoint = (url ?? "").TrimEnd('/');
            string partId = GetValue(dic, "cid");
            if (endpoint.EndsWith("/component/add", StringComparison.OrdinalIgnoreCase))
            {
                __result = SuccessJson();
            }
            else if (endpoint.EndsWith("/component/price", StringComparison.OrdinalIgnoreCase))
            {
                __result = new JObject { ["status"] = "Success", ["price"] = "0" }.ToString();
            }
            else if (endpoint.EndsWith("/component/type", StringComparison.OrdinalIgnoreCase))
            {
                string error = LocalCustomPartStore.SetPrivate(
                    partId,
                    string.Equals(
                        GetValue(dic, "type"),
                        "private",
                        StringComparison.OrdinalIgnoreCase
                    )
                );
                __result = error == null ? SuccessJson() : ErrorJson(error);
            }
            else if (endpoint.EndsWith("/component/delete", StringComparison.OrdinalIgnoreCase))
            {
                __result = LocalCustomPartStore.Delete(partId)
                    ? SuccessJson()
                    : ErrorJson("LocalPartNotFound");
            }
            else
            {
                __result = ErrorJson("UnsupportedOfflineEndpoint");
            }
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch("UploadPart")]
        private static bool UploadPartPrefix(
            CustomPartManager __instance,
            string PartID,
            ref IEnumerator __result
        )
        {
            __result = LocalUpload(__instance, PartID);
            return false;
        }

        private static IEnumerator LocalUpload(CustomPartManager instance, string partId)
        {
            instance.BarPanel.SetActive(true);
            MethodInfo textureMethod = AccessTools.Method(typeof(CustomPartManager), "getTexture");
            if (textureMethod != null)
            {
                IEnumerator texture =
                    textureMethod.Invoke(instance, new object[] { partId }) as IEnumerator;
                if (texture != null)
                {
                    yield return texture;
                }
            }

            bool privatePart = instance.PartType != null && instance.PartType.value != 0;
            if (LocalCustomPartStore.SetPrivate(partId, privatePart) != null)
            {
                Debug.LogError("本地零件 XML 不存在或格式错误: " + partId);
            }

            yield return new WaitForSeconds(0.2f);
            instance.BarPanel.SetActive(false);
            instance.CustomPartUploadSuccess.SetActive(true);
            instance.NewCustomPartPanel.SetActive(false);
            instance.CancelSelectNewPart();
            instance.GetCustomPartList("Self");
        }

        [HarmonyPrefix]
        [HarmonyPatch("DownloadPart")]
        private static bool DownloadPartPrefix(
            CustomPartManager __instance,
            string PartID,
            ref IEnumerator __result
        )
        {
            __result = LocalDownload(__instance, PartID);
            return false;
        }

        private static IEnumerator LocalDownload(CustomPartManager instance, string partId)
        {
            instance.BarPanel.SetActive(true);
            string path;
            if (!LocalCustomPartStore.TryGetPath(partId, out path) || !File.Exists(path))
            {
                Debug.LogError("本地零件 XML 不存在: " + partId);
                instance.BarPanel.SetActive(false);
                yield break;
            }

            yield return null;
            instance.BarPanel.SetActive(false);
            DownloadPartCountRef(instance)++;
            instance.LoadCustomPart(partId);
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.CancelBuildCustomPart))]
        private static bool CancelBuildCustomPartPrefix(CustomPartManager __instance)
        {
            __instance.StartCoroutine(CancelBuildCustomPartLocal(__instance));
            return false;
        }

        private static IEnumerator CancelBuildCustomPartLocal(CustomPartManager instance)
        {
            Transform modelParent = instance.CustomPartModelParent;
            modelParent.gameObject.SetActive(false);
            instance.StopGetListIE();

            foreach (Transform model in modelParent)
            {
                UnityEngine.Object.Destroy(model.gameObject);
            }

            instance.CustonPartCanvas.SetActive(false);
            instance.NewCustomPartPanel.SetActive(false);
            instance.NewCustomPartObject.SetActive(false);

            foreach (Transform child in instance.NewCustomPartObject.transform)
            {
                if (child.name != "SelectNewCustomPartCamera")
                {
                    UnityEngine.Object.Destroy(child.gameObject);
                }
            }

            instance.MainCanvas.SetActive(true);

            // Destroy is deferred until the end of the frame. Keep the list hidden until its old
            // entries are gone, then let the existing time-budgeted loader rebuild it incrementally.
            yield return null;

            modelParent.gameObject.SetActive(true);
            string listType;
            if (!LastListTypes.TryGetValue(instance, out listType))
            {
                listType = "Public";
            }
            instance.GetCustomPartList(listType);
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.StopGetListIE))]
        private static void StopGetListIEPrefix(CustomPartManager __instance)
        {
            int version;
            ListLoadVersions.TryGetValue(__instance, out version);
            ListLoadVersions[__instance] = version + 1;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.DestroySelfPart))]
        private static bool DestroySelfPartPrefix(
            CustomPartManager __instance,
            CustomPartModel ___selectModeinEditMode
        )
        {
            if (___selectModeinEditMode == null)
            {
                Debug.LogError("未选择要删除的本地零件");
                return false;
            }

            if (!LocalCustomPartStore.Delete(___selectModeinEditMode.PartID))
            {
                Debug.LogWarning("本地零件 XML 不存在: " + ___selectModeinEditMode.PartID);
            }

            __instance.GetCustomPartList("Self");
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.PlayerID2NickName))]
        private static bool PlayerID2NickNamePrefix(
            CustomPartManager __instance,
            string ID,
            ref string __result
        )
        {
            __result = __instance.PlayerInfo != null && ID != "UnKown" ? ID : "未知";
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.GetCustomPartList))]
        private static bool GetCustomPartListPrefix(
            CustomPartManager __instance,
            string Type,
            ref Coroutine ___getListIE
        )
        {
            LastListTypes[__instance] = Type;
            foreach (Transform model in __instance.CustomPartModelParent)
            {
                UnityEngine.Object.Destroy(model.gameObject);
            }

            __instance.StopGetListIE();
            if (__instance.PlayerInfo == null)
            {
                return false;
            }

            int version;
            ListLoadVersions.TryGetValue(__instance, out version);
            ___getListIE = __instance.StartCoroutine(
                GetCustomPartListLocal(__instance, Type, version)
            );
            return false;
        }

        private static IEnumerator GetCustomPartListLocal(
            CustomPartManager instance,
            string type,
            int version
        )
        {
            // Let the list panel and its loading state render before disk work begins.
            yield return null;

            Directory.CreateDirectory(LocalCustomPartStore.PartsPath);
            float batchStartedAt = Time.realtimeSinceStartup;
            bool self = string.Equals(type, "Self", StringComparison.OrdinalIgnoreCase);
            bool queryMode = string.Equals(type, "Query", StringComparison.OrdinalIgnoreCase);
            string rawQuery = instance.QueryPartInputField.text ?? "";
            string query = LocalCustomPartStore.NormalizeQuery(rawQuery);
            bool includeShips = queryMode && query.StartsWith("Ship", StringComparison.Ordinal);
            string shipQuery =
                includeShips && query.StartsWith("Ship ", StringComparison.Ordinal)
                    ? query.Substring("Ship ".Length).Trim()
                    : "";

            foreach (
                string file in Directory.EnumerateFiles(
                    LocalCustomPartStore.PartsPath,
                    "*.xml",
                    SearchOption.TopDirectoryOnly
                )
            )
            {
                int currentVersion;
                if (
                    !ListLoadVersions.TryGetValue(instance, out currentVersion)
                    || currentVersion != version
                )
                {
                    yield break;
                }

                LocalCustomPartStore.PartInfo info;
                if (
                    !string.Equals(
                        Path.GetFileName(file),
                        "Temp.xml",
                        StringComparison.OrdinalIgnoreCase
                    )
                    && LocalCustomPartStore.TryReadInfo(file, out info)
                    && (self || !info.Private)
                    && (
                        !self
                        || string.Equals(info.Uid, instance.PlayerInfo.ID, StringComparison.Ordinal)
                    )
                    && IsListItemMatch(info, queryMode, includeShips, query, shipQuery)
                )
                {
                    GameObject model = UnityEngine.Object.Instantiate(
                        instance.CustomPartPrefabs,
                        instance.CustomPartModelParent
                    );
                    CustomPartModel customPartModel = model.GetComponent<CustomPartModel>();
                    customPartModel.PartID = info.Id;
                    customPartModel.Initialise(
                        info.Name,
                        info.Designer,
                        "0",
                        info.Private,
                        info.Rebar
                    );
                }

                if (
                    (Time.realtimeSinceStartup - batchStartedAt) * 1000f
                    >= ListLoadFrameBudgetMilliseconds
                )
                {
                    yield return null;
                    batchStartedAt = Time.realtimeSinceStartup;
                }
            }
        }

        private static bool IsListItemMatch(
            LocalCustomPartStore.PartInfo info,
            bool queryMode,
            bool includeShips,
            string partQuery,
            string shipQuery
        )
        {
            if (!info.Ship)
            {
                return !queryMode || IsSearchMatch(info, partQuery);
            }

            return includeShips
                && (string.IsNullOrEmpty(shipQuery) || IsSearchMatch(info, shipQuery));
        }

        private static bool IsSearchMatch(LocalCustomPartStore.PartInfo info, string query)
        {
            return string.IsNullOrEmpty(query)
                || info.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || info.Designer.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || info.Uid.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.LoadCustomPart))]
        private static bool LoadCustomPartPrefix(
            CustomPartManager __instance,
            string LoadPartID,
            InternationalLanguageManager ___ILM
        )
        {
            __instance.StopGetListIE();
            bool lowQuality = __instance.GetComponent<Build_Manager>().LowQuality;
            __instance.MainCanvas.SetActive(false);
            __instance.CustonPartCanvas.SetActive(true);
            __instance.SelectNewPartUI.SetActive(false);
            __instance.UseCustomPartUI.SetActive(true);
            __instance.PosX = 0f;
            __instance.PosY = 0f;
            __instance.PosZ = 0f;
            __instance.NewCustomPartPanel.transform.eulerAngles = Vector3.zero;
            __instance.NewCustomPartObject.transform.eulerAngles = Vector3.zero;
            __instance.BuildPartButton("");
            string text;
            if (!LocalCustomPartStore.TryGetPath(LoadPartID, out text) || !File.Exists(text))
            {
                Debug.LogError("零件 XML 不存在: " + LoadPartID);
                return false;
            }
            XmlDocument xmlDocument = new XmlDocument();
            xmlDocument.Load(text);
            XmlNode xmlNode7 = xmlDocument.SelectSingleNode("root");
            if (xmlNode7 == null)
            {
                Debug.LogError("XML 格式错误：缺少 root 节点");
                return false;
            }
            string text7 = "";
            DESManager desmanager = UnityEngine.Object.FindObjectOfType<DESManager>();
            if (desmanager != null)
            {
                XmlNode xmlNode8 = xmlDocument.SelectSingleNode("root/CheakCode");
                if (xmlNode8 != null)
                {
                    XmlElement xmlElement = xmlNode8 as XmlElement;
                    string attribute = xmlElement.GetAttribute("Designer");
                    string attribute2 = xmlElement.GetAttribute("DesignTime");
                    int num = 2016 + desmanager.XiangDay;
                    if (attribute != "UnKown")
                    {
                        if (!int.TryParse(attribute, out num))
                        {
                            num = 2016 + desmanager.XiangDay;
                        }
                        else
                        {
                            num += desmanager.XiangDay;
                        }
                    }
                    long num2;
                    if (long.TryParse(attribute2, out num2))
                    {
                        string text8 = (num2 + (long)num).ToString("D8");
                        text7 = text8.Substring(text8.Length - 8);
                    }
                    else
                    {
                        Debug.LogWarning("DesignTime 解析失败: " + attribute2);
                    }
                }
                else
                {
                    Debug.LogWarning("未找到 CheakCode 节点，可能为新版零件，使用空密钥");
                }
            }
            else
            {
                Debug.LogError("DESManager 未找到，加密装甲板将无法正确加载");
            }
            Func<XmlElement, string, float, float> func = delegate(
                XmlElement elem,
                string attr,
                float defaultValue
            )
            {
                string attribute6 = elem.GetAttribute(attr);
                if (string.IsNullOrEmpty(attribute6))
                {
                    return defaultValue;
                }
                float result;
                if (!float.TryParse(attribute6, out result))
                {
                    return defaultValue;
                }
                return result;
            };
            __instance.NewCustomPartPanel.SetActive(true);
            __instance.NewCustomPartObject.SetActive(true);
            foreach (object obj in xmlNode7.ChildNodes)
            {
                XmlElement xmlElement2 = ((XmlNode)obj) as XmlElement;
                if (xmlElement2 != null)
                {
                    if (xmlElement2.Name == "ShipInfo")
                    {
                        string text9 = xmlElement2.GetAttribute("PartName");
                        string text10 = xmlElement2.GetAttribute("PartIntroduce");
                        string text11 = xmlElement2.GetAttribute("PartMoney");
                        string text12 = xmlElement2.GetAttribute("PartTime");
                        string text13 = xmlElement2.GetAttribute("Designer");
                        if (string.IsNullOrEmpty(text9))
                        {
                            XmlNode xmlNode9 = xmlDocument.SelectSingleNode("root/ShipCard");
                            if (xmlNode9 != null)
                            {
                                XmlNode xmlNode10 = xmlNode9.SelectSingleNode("ShipName");
                                if (xmlNode10 != null)
                                {
                                    XmlAttribute xmlAttribute7 = xmlNode10.Attributes["Value"];
                                    text9 = (
                                        ((xmlAttribute7 != null) ? xmlAttribute7.Value : null) ?? ""
                                    );
                                }
                                XmlNode xmlNode11 = xmlNode9.SelectSingleNode("Designer");
                                if (xmlNode11 != null)
                                {
                                    XmlAttribute xmlAttribute8 = xmlNode11.Attributes["Value"];
                                    text13 = (
                                        ((xmlAttribute8 != null) ? xmlAttribute8.Value : null) ?? ""
                                    );
                                }
                            }
                        }
                        text9 = string.IsNullOrEmpty(text9) ? "未知零件" : text9;
                        text13 = string.IsNullOrEmpty(text13) ? "UnKown" : text13;
                        text10 = string.IsNullOrEmpty(text10) ? "" : text10;
                        text11 = string.IsNullOrEmpty(text11) ? "0" : text11;
                        text12 = string.IsNullOrEmpty(text12) ? "0" : text12;
                        __instance.LoadPartNameText.text = text9;
                        __instance.LoadPartIntroduceText.text = text10;
                        __instance
                            .LoadPartIntroduceText.transform.parent.gameObject.GetComponent<VerticalLayoutGroup>()
                            .childAlignment = TextAnchor.UpperCenter;
                        __instance.LoadPartDesignerText.text = __instance.PlayerID2NickName(text13);
                        __instance.LoadPartCostText.text = string.Concat(
                            text11,
                            ___ILM.content[695],
                            "  ",
                            (float.Parse(text12) / 60f).ToString("f0"),
                            ___ILM.content[696]
                        );
                        __instance.CurrentDesigner = text13;
                        if (text13 != "UnKown")
                        {
                            int num3;
                            if (int.TryParse(text13, out num3))
                            {
                                __instance.LoadPartDesignerIDText.text = "#" + num3.ToString("D8");
                            }
                            else
                            {
                                __instance.LoadPartDesignerIDText.text = "#" + text13;
                            }
                        }
                        else
                        {
                            __instance.LoadPartDesignerIDText.text = "#UnKown";
                        }
                        float num4 = func(xmlElement2, "PartSizeX", 1f);
                        float num5 = func(xmlElement2, "PartSizeY", 1f);
                        float num6 = func(xmlElement2, "PartSizeZ", 1f);
                        if (num4 <= 0f)
                        {
                            num4 = 1f;
                        }
                        if (num5 <= 0f)
                        {
                            num5 = 1f;
                        }
                        if (num6 <= 0f)
                        {
                            num6 = 1f;
                        }
                        __instance.NewCustomPartPanel.transform.localScale = new Vector3(
                            num4,
                            num5,
                            num6
                        );
                    }
                    else if (xmlElement2.Name == "parts")
                    {
                        foreach (object obj2 in xmlElement2.ChildNodes)
                        {
                            XmlElement xmlElement3 = ((XmlNode)obj2) as XmlElement;
                            if (xmlElement3 != null && !(xmlElement3.Name != "part"))
                            {
                                string text14 = xmlElement3.GetAttribute("Id");
                                if (text14 == "100000000")
                                {
                                    text14 = "1";
                                }
                                else if (text14 == "110000300")
                                {
                                    text14 = "110004500";
                                }
                                else if (text14 == "110000330")
                                {
                                    text14 = "110004530";
                                }
                                else if (text14 == "114000100")
                                {
                                    text14 = "1";
                                }
                                string path = "Prefabs/DockModel/" + text14;
                                Vector3 zero = Vector3.zero;
                                Vector3 zero2 = Vector3.zero;
                                XmlNode xmlNode12 = xmlElement3.SelectSingleNode("position");
                                XmlNode xmlNode13 = xmlElement3.SelectSingleNode("Rotation");
                                if (xmlNode12 != null)
                                {
                                    XmlElement arg = xmlNode12 as XmlElement;
                                    zero.x = func(arg, "posX", 0f);
                                    zero.y = func(arg, "posY", 0f);
                                    zero.z = func(arg, "posZ", 0f);
                                }
                                if (xmlNode13 != null)
                                {
                                    XmlElement arg2 = xmlNode13 as XmlElement;
                                    zero2.x = func(arg2, "RotX", 0f);
                                    zero2.y = func(arg2, "RotY", 0f);
                                    zero2.z = func(arg2, "RotZ", 0f);
                                }
                                if (xmlNode12 == null)
                                {
                                    zero.x = func(xmlElement3, "PosX", 0f);
                                    zero.y = func(xmlElement3, "PosY", 0f);
                                    zero.z = func(xmlElement3, "PosZ", 0f);
                                }
                                if (xmlNode13 == null)
                                {
                                    zero2.x = func(xmlElement3, "RotX", 0f);
                                    zero2.y = func(xmlElement3, "RotY", 0f);
                                    zero2.z = func(xmlElement3, "RotZ", 0f);
                                }
                                zero2.x = (float)((int)((zero2.x + 360f + 45f) / 90f) % 4 * 90);
                                zero2.y = (float)((int)((zero2.y + 360f + 45f) / 90f) % 4 * 90);
                                zero2.z = (float)((int)((zero2.z + 360f + 45f) / 90f) % 4 * 90);
                                zero.x =
                                    (float)((int)((double)((zero.x + 10000f) * 2f) + 0.5)) / 2f
                                    - 10000f;
                                zero.y =
                                    (float)((int)((double)((zero.y + 10000f) * 2f) + 0.5)) / 2f
                                    - 10000f;
                                zero.z =
                                    (float)((int)((double)((zero.z + 10000f) * 2f) + 0.5)) / 2f
                                    - 10000f;
                                GameObject gameObject = (GameObject)
                                    UnityEngine.Object.Instantiate(Resources.Load(path));
                                gameObject.transform.SetParent(
                                    __instance.NewCustomPartObject.transform,
                                    true
                                );
                                gameObject.transform.position =
                                    zero + __instance.NewCustomPartObject.transform.position;
                                gameObject.transform.localEulerAngles = zero2;
                                Renderer component = gameObject.GetComponent<Renderer>();
                                if (component != null)
                                {
                                    if (!lowQuality)
                                    {
                                        component.material.shader = Shader.Find(
                                            "VacuumShaders/The Amazing Wireframe/Standard"
                                        );
                                    }
                                    component.material.color = ReadColor(
                                        xmlElement3,
                                        component.material.color
                                    );
                                }
                            }
                        }
                    }
                    else if (xmlElement2.Name == "rebars")
                    {
                        foreach (object obj3 in xmlElement2.ChildNodes)
                        {
                            XmlElement xmlElement4 = ((XmlNode)obj3) as XmlElement;
                            if (xmlElement4 != null)
                            {
                                string attribute3 = xmlElement4.GetAttribute("name");
                                Vector3 zero3 = Vector3.zero;
                                Vector3 zero4 = Vector3.zero;
                                Vector3 zero5 = Vector3.zero;
                                zero3.x = func(xmlElement4, "posX", 0f);
                                zero3.y = func(xmlElement4, "posY", 0f);
                                zero3.z = func(xmlElement4, "posZ", 0f);
                                zero4.x = func(xmlElement4, "rotX", 0f);
                                zero4.y = func(xmlElement4, "rotY", 0f);
                                zero4.z = func(xmlElement4, "rotZ", 0f);
                                zero5.x = func(xmlElement4, "childrotX", 0f);
                                zero5.y = func(xmlElement4, "childrotY", 0f);
                                zero5.z = func(xmlElement4, "childrotZ", 0f);
                                float diameterStart = func(xmlElement4, "diameterStart", 0f);
                                float diameterEnd = func(xmlElement4, "diameterEnd", 0f);
                                int lineCount = 0;
                                int.TryParse(xmlElement4.GetAttribute("lineCount"), out lineCount);
                                float height = func(xmlElement4, "height", 0f);
                                float variant = func(xmlElement4, "variant", 0f);
                                float hallowOut = func(xmlElement4, "hallowOut", 0f);
                                GameObject gameObject2 = (GameObject)
                                    UnityEngine.Object.Instantiate(
                                        Resources.Load("Prefabs/DockModel/ShipRebar")
                                    );
                                ShipRedarGO component2 = gameObject2.GetComponent<ShipRedarGO>();
                                gameObject2.transform.SetParent(
                                    __instance.NewCustomPartObject.transform
                                );
                                gameObject2.transform.localPosition = zero3;
                                gameObject2.transform.localEulerAngles = zero4;
                                foreach (object obj4 in gameObject2.transform)
                                {
                                    Transform transform = (Transform)obj4;
                                    transform.localEulerAngles = zero5;
                                    transform.Rotate(Vector3.forward * 45f);
                                }
                                component2.diameterStart = diameterStart;
                                component2.diameterEnd = diameterEnd;
                                component2.lineCount = lineCount;
                                component2.Height = height;
                                component2.Variant = variant;
                                component2.HallowOut = hallowOut;
                                component2.color = ReadColor(xmlElement4, component2.color);
                                component2.RefreshGO();
                                gameObject2.name = attribute3;
                            }
                        }
                    }
                    else if (xmlElement2.Name == "airfix")
                    {
                        foreach (object obj5 in xmlElement2.ChildNodes)
                        {
                            XmlElement xmlElement5 = ((XmlNode)obj5) as XmlElement;
                            if (xmlElement5 != null)
                            {
                                string attribute4 = xmlElement5.GetAttribute("name");
                                Vector3 zero6 = Vector3.zero;
                                Vector3 zero7 = Vector3.zero;
                                Vector3 one = Vector3.one;
                                zero6.x = func(xmlElement5, "posX", 0f);
                                zero6.y = func(xmlElement5, "posY", 0f);
                                zero6.z = func(xmlElement5, "posZ", 0f);
                                zero7.x = func(xmlElement5, "rotX", 0f);
                                zero7.y = func(xmlElement5, "rotY", 0f);
                                zero7.z = func(xmlElement5, "rotZ", 0f);
                                one.x = func(xmlElement5, "scaleX", 1f);
                                one.y = func(xmlElement5, "scaleY", 1f);
                                one.z = func(xmlElement5, "scaleZ", 1f);
                                float thickness = func(xmlElement5, "thickness", 0f);
                                GameObject gameObject3 = (GameObject)
                                    UnityEngine.Object.Instantiate(
                                        Resources.Load("Prefabs/DockModel/AirfixGO")
                                    );
                                AirfixGO component3 = gameObject3.GetComponent<AirfixGO>();
                                gameObject3.transform.SetParent(
                                    __instance.NewCustomPartObject.transform
                                );
                                gameObject3.transform.localPosition = zero6;
                                gameObject3.transform.localEulerAngles = zero7;
                                component3.thickness = thickness;
                                component3.scaleX = one.x;
                                component3.scaleY = one.y;
                                component3.scaleZ = one.z;
                                List<Vector3> list = new List<Vector3>();
                                foreach (object obj6 in xmlElement5.ChildNodes)
                                {
                                    XmlElement xmlElement6 = ((XmlNode)obj6) as XmlElement;
                                    if (xmlElement6 != null)
                                    {
                                        Vector3 zero8 = Vector3.zero;
                                        zero8.x = func(xmlElement6, "x", 0f);
                                        zero8.y = func(xmlElement6, "y", 0f);
                                        zero8.z = func(xmlElement6, "z", 0f);
                                        list.Add(zero8);
                                    }
                                }
                                component3.pointsList = list;
                                component3.airfixName = attribute4;
                                component3.name = attribute4;
                                component3.RefreshMesh(true);
                            }
                        }
                    }
                    else if (xmlElement2.Name == "armorboards")
                    {
                        foreach (object obj7 in xmlElement2.ChildNodes)
                        {
                            XmlElement xmlElement7 = ((XmlNode)obj7) as XmlElement;
                            if (xmlElement7 != null)
                            {
                                string attribute5 = xmlElement7.GetAttribute("name");
                                Vector3 zero9 = Vector3.zero;
                                Vector3 zero10 = Vector3.zero;
                                Vector3 one2 = Vector3.one;
                                if (
                                    xmlElement7.HasAttribute("posXen")
                                    && !string.IsNullOrEmpty(text7)
                                    && desmanager != null
                                )
                                {
                                    try
                                    {
                                        string text15 = desmanager.DecryptDES(
                                            xmlElement7.GetAttribute("posXen"),
                                            text7
                                        );
                                        string text16 = desmanager.DecryptDES(
                                            xmlElement7.GetAttribute("posYen"),
                                            text7
                                        );
                                        string text17 = desmanager.DecryptDES(
                                            xmlElement7.GetAttribute("posZen"),
                                            text7
                                        );
                                        string text18 = desmanager.DecryptDES(
                                            xmlElement7.GetAttribute("rotXen"),
                                            text7
                                        );
                                        string text19 = desmanager.DecryptDES(
                                            xmlElement7.GetAttribute("rotYen"),
                                            text7
                                        );
                                        string text20 = desmanager.DecryptDES(
                                            xmlElement7.GetAttribute("rotZen"),
                                            text7
                                        );
                                        if (!float.TryParse(text15, out zero9.x))
                                        {
                                            Debug.LogWarning("posX 解密后解析失败: " + text15);
                                        }
                                        if (!float.TryParse(text16, out zero9.y))
                                        {
                                            Debug.LogWarning("posY 解密后解析失败: " + text16);
                                        }
                                        if (!float.TryParse(text17, out zero9.z))
                                        {
                                            Debug.LogWarning("posZ 解密后解析失败: " + text17);
                                        }
                                        if (!float.TryParse(text18, out zero10.x))
                                        {
                                            Debug.LogWarning("rotX 解密后解析失败: " + text18);
                                        }
                                        if (!float.TryParse(text19, out zero10.y))
                                        {
                                            Debug.LogWarning("rotY 解密后解析失败: " + text19);
                                        }
                                        if (!float.TryParse(text20, out zero10.z))
                                        {
                                            Debug.LogWarning("rotZ 解密后解析失败: " + text20);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        Debug.LogError("装甲板解密异常: " + ex.Message);
                                    }
                                }
                                else
                                {
                                    zero9.x = func(xmlElement7, "posX", 0f);
                                    zero9.y = func(xmlElement7, "posY", 0f);
                                    zero9.z = func(xmlElement7, "posZ", 0f);
                                    zero10.x = func(xmlElement7, "rotX", 0f);
                                    zero10.y = func(xmlElement7, "rotY", 0f);
                                    zero10.z = func(xmlElement7, "rotZ", 0f);
                                }
                                one2.x = func(xmlElement7, "sizeX", 1f);
                                one2.y = func(xmlElement7, "sizeY", 1f);
                                one2.z = func(xmlElement7, "sizeZ", 0.1f);
                                if (one2.z <= 0f)
                                {
                                    one2.z = 0.1f;
                                }
                                GameObject gameObject4 = (GameObject)
                                    UnityEngine.Object.Instantiate(
                                        Resources.Load("Prefabs/DockModel/ArmorBoard")
                                    );
                                ArmorBoardGO component4 = gameObject4.GetComponent<ArmorBoardGO>();
                                gameObject4.transform.SetParent(
                                    __instance.NewCustomPartObject.transform
                                );
                                gameObject4.transform.localPosition = zero9;
                                gameObject4.transform.localEulerAngles = zero10;
                                component4.RealSize = one2;
                                component4.Size = new Vector3(
                                    one2.x / 3f,
                                    one2.y / 3f,
                                    Mathf.Max(0.1f, one2.z / 3f)
                                );
                                component4.BoardColor = ReadColor(xmlElement7, Color.gray);
                                component4.RefreshSize();
                                gameObject4.name = attribute5;
                            }
                        }
                    }
                }
            }
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.StartSelectNewPart))]
        private static bool StartSelectNewPartPrefix(CustomPartManager __instance)
        {
            if (
                __instance.BuildManager.ShipRebarManager.ModelParent.GetComponentInChildren<ShipRedarGroupModel>()
                != null
            )
            {
                __instance.ErrorHaveRebarGroup.SetActive(true);
            }
            __instance.MainCanvas.SetActive(false);
            __instance.CustonPartCanvas.SetActive(true);
            __instance.SelectNewPartUI.SetActive(true);
            __instance.UseCustomPartUI.SetActive(false);
            __instance.ScaleX = 5;
            __instance.ScaleY = 5;
            __instance.ScaleZ = 5;
            __instance.PosX = 0f;
            __instance.PosY = 0f;
            __instance.PosZ = 0f;
            __instance.NewCustomPartPanel.SetActive(true);
            __instance.NewCustomPartPanel.transform.position = __instance.Ship.transform.position;
            __instance.NewCustomPartPanel.transform.localScale = new Vector3(5f, 5f, 5f);
            __instance.PartNameText.text = "";
            __instance.PartIntroduceText.text = "";
            __instance.RefreshSelectNewPart();
            return false;
        }

        [HarmonyTranspiler]
        [HarmonyPatch(nameof(CustomPartManager.SaveSelectNewPart))]
        private static IEnumerable<CodeInstruction> SaveSelectNewPartTranspiler(
            IEnumerable<CodeInstruction> instructions
        )
        {
            int partRotationFormats = 0;
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == System.Reflection.Emit.OpCodes.Ldstr)
                {
                    string format = instruction.operand as string;
                    if (format == "F1")
                    {
                        instruction.operand = "F3";
                    }
                    else if (format == "F0" && partRotationFormats++ < 3)
                    {
                        instruction.operand = "F2";
                    }
                    else if (format == "F2" || format == "F3")
                    {
                        instruction.operand = "F6";
                    }
                }
                yield return instruction;
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(CustomPartManager.SaveSelectNewPart))]
        private static void SaveSelectNewPartPostfix(CustomPartManager __instance)
        {
            string temporaryPath = Path.Combine(LocalCustomPartStore.PartsPath, "Temp.xml");
            if (!File.Exists(temporaryPath))
            {
                return;
            }

            string loginName = __instance.PlayerInfo == null ? "" : __instance.PlayerInfo.LoginName;
            string partId =
                __instance.GetMd5(Encoding.UTF8.GetBytes(loginName))
                + __instance.GetMd5(File.ReadAllBytes(temporaryPath));
            string path;
            if (!LocalCustomPartStore.TryGetPath(partId, out path) || !File.Exists(path))
            {
                return;
            }

            try
            {
                XmlDocument document = new XmlDocument();
                document.Load(path);
                SavePartColors(document, __instance);
                document.Save(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("保存自定义零件颜色失败: " + ex.Message);
            }
        }

        private static void SavePartColors(XmlDocument document, CustomPartManager instance)
        {
            Transform ship = instance.Ship == null ? null : instance.Ship.transform;
            if (ship == null)
            {
                return;
            }

            List<Transform> parts = new List<Transform>();
            List<ShipRedarGO> rebars = new List<ShipRedarGO>();
            List<ArmorBoardGO> armorBoards = new List<ArmorBoardGO>();
            foreach (Transform transform in ship)
            {
                if (!IsInsidePartSelection(transform, instance))
                {
                    continue;
                }

                PartAttribute part = transform.GetComponent<PartAttribute>();
                if (part != null)
                {
                    parts.Add(transform);
                    continue;
                }

                ShipRedarGO rebar = transform.GetComponent<ShipRedarGO>();
                if (rebar != null)
                {
                    rebars.Add(rebar);
                    continue;
                }

                ArmorBoardGO armorBoard = transform.GetComponent<ArmorBoardGO>();
                if (armorBoard != null)
                {
                    armorBoards.Add(armorBoard);
                }
            }

            SavePartColors(document.SelectNodes("root/parts/part"), parts);
            SaveColors(document.SelectNodes("root/rebars/rebar"), rebars, rebar => rebar.color);
            SaveColors(
                document.SelectNodes("root/armorboards/armorboard"),
                armorBoards,
                armorBoard => armorBoard.BoardColor
            );
        }

        private static bool IsInsidePartSelection(Transform transform, CustomPartManager instance)
        {
            float halfX = instance.ScaleX / 2f;
            float halfY = instance.ScaleY / 2f;
            float halfZ = instance.ScaleZ / 2f;
            Vector3 position = transform.localPosition;
            return transform.gameObject.activeInHierarchy
                && Mathf.Abs(position.x - instance.PosX) <= halfX
                && Mathf.Abs(position.y - instance.PosY) <= halfY
                && Mathf.Abs(position.z - instance.PosZ) <= halfZ;
        }

        private static void SavePartColors(XmlNodeList nodes, List<Transform> parts)
        {
            if (nodes == null)
            {
                return;
            }
            int count = Math.Min(nodes.Count, parts.Count);
            for (int i = 0; i < count; i++)
            {
                Renderer renderer = parts[i].GetComponent<Renderer>();
                if (renderer != null)
                {
                    SaveColor((XmlElement)nodes[i], renderer.material.color);
                }
            }
        }

        private static void SaveColors<T>(
            XmlNodeList nodes,
            IList<T> items,
            Func<T, Color> getColor
        )
        {
            if (nodes == null)
            {
                return;
            }
            int count = Math.Min(nodes.Count, items.Count);
            for (int i = 0; i < count; i++)
            {
                SaveColor((XmlElement)nodes[i], getColor(items[i]));
            }
        }

        private static void SaveColor(XmlElement element, Color color)
        {
            element.SetAttribute("colR", color.r.ToString());
            element.SetAttribute("colG", color.g.ToString());
            element.SetAttribute("colB", color.b.ToString());
            element.SetAttribute("colA", color.a.ToString());
        }

        private static Color ReadColor(XmlElement element, Color defaultColor)
        {
            if (element == null || !element.HasAttribute("colR"))
            {
                return defaultColor;
            }

            Color color = defaultColor;
            float value;
            if (float.TryParse(element.GetAttribute("colR"), out value))
            {
                color.r = value;
            }
            if (float.TryParse(element.GetAttribute("colG"), out value))
            {
                color.g = value;
            }
            if (float.TryParse(element.GetAttribute("colB"), out value))
            {
                color.b = value;
            }
            if (float.TryParse(element.GetAttribute("colA"), out value))
            {
                color.a = value;
            }
            return color;
        }

        private static string GetValue(Dictionary<string, string> values, string key)
        {
            string value;
            return values != null && values.TryGetValue(key, out value) ? value : "";
        }

        private static string SuccessJson()
        {
            return new JObject { ["status"] = "Success" }.ToString();
        }

        private static string ErrorJson(string error)
        {
            return new JObject { ["status"] = "Error", ["Error"] = error }.ToString();
        }
    }
}

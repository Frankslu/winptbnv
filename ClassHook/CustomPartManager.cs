using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using PTBnv.Utils;
using UnityEngine;

namespace PTBnv.ClassHook
{
    internal static class LocalCustomPartStore
    {
        private const string PartsFolder = "Temp/FreePart";
        private const string ThumbnailFolder = "Temp/FreePartThumbnail";

        internal sealed class PartInfo
        {
            public string Id;
            public string Name;
            public string Designer;
            public bool Private;
            public bool Rebar;
        }

        private static string PartsPath
        {
            get { return Path.Combine(Application.persistentDataPath, PartsFolder); }
        }

        private static string ThumbnailsPath
        {
            get { return Path.Combine(Application.persistentDataPath, ThumbnailFolder); }
        }

        public static bool TryGetPath(string id, out string path)
        {
            path = null;
            if (string.IsNullOrEmpty(id) || id.IndexOfAny(new[] { '/', '\\', ':' }) >= 0)
            {
                return false;
            }

            string fileName = id.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
                ? id
                : id + ".xml";
            if (Path.GetFileName(fileName) != fileName)
            {
                return false;
            }

            Directory.CreateDirectory(PartsPath);
            string root = Path.GetFullPath(PartsPath) + Path.DirectorySeparatorChar;
            path = Path.GetFullPath(Path.Combine(PartsPath, fileName));
            return path.StartsWith(root, StringComparison.OrdinalIgnoreCase);
        }

        public static bool TryRead(string file, out PartInfo info, out XmlDocument document)
        {
            info = null;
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

                info = new PartInfo
                {
                    Id = Path.GetFileNameWithoutExtension(file),
                    Name = shipInfo.GetAttribute("PartName"),
                    Designer = string.IsNullOrEmpty(shipInfo.GetAttribute("Designer"))
                        ? "UnKown"
                        : shipInfo.GetAttribute("Designer"),
                    Private = string.Equals(
                        shipInfo.GetAttribute("LocalPrivate"),
                        "true",
                        StringComparison.OrdinalIgnoreCase
                    ),
                    Rebar = document.SelectSingleNode("root/rebars/rebar") != null,
                };
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("解析本地零件 XML 失败: " + file + "\n" + ex.Message);
                return false;
            }
        }

        public static string BuildListJson(string type, string query)
        {
            Directory.CreateDirectory(PartsPath);
            bool self = string.Equals(type, "Self", StringComparison.OrdinalIgnoreCase);
            bool queryMode = string.Equals(type, "Query", StringComparison.OrdinalIgnoreCase);
            string normalizedQuery = NormalizeQuery(query);
            JArray components = new JArray();

            foreach (
                string file in Directory.GetFiles(PartsPath, "*.xml", SearchOption.TopDirectoryOnly)
            )
            {
                if (
                    string.Equals(
                        Path.GetFileName(file),
                        "Temp.xml",
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    continue;
                }

                PartInfo info;
                XmlDocument ignored;
                if (!TryRead(file, out info, out ignored))
                {
                    continue;
                }
                if (!self && info.Private)
                {
                    continue;
                }
                if (
                    queryMode
                    && !string.IsNullOrEmpty(normalizedQuery)
                    && info.Name.IndexOf(normalizedQuery, StringComparison.OrdinalIgnoreCase) < 0
                    && info.Designer.IndexOf(normalizedQuery, StringComparison.OrdinalIgnoreCase)
                        < 0
                )
                {
                    continue;
                }

                components.Add(
                    new JObject
                    {
                        ["id"] = info.Id,
                        ["name"] = info.Name,
                        ["nickname"] = info.Designer,
                        ["down_times"] = "0",
                        ["type"] = info.Private ? "private" : "public",
                        ["rebar"] = info.Rebar ? "True" : "False",
                    }
                );
            }

            return new JObject { ["status"] = "Success", ["components"] = components }.ToString();
        }

        public static string NormalizeQuery(string query)
        {
            if (string.IsNullOrEmpty(query))
            {
                return "";
            }
            return query
                .Replace(",", "")
                .Replace("，", "")
                .Replace("。", "")
                .Replace(".", "")
                .Replace("|", "")
                .Replace("&", "")
                .Replace("的", "")
                .Replace("Ship", "")
                .Replace("ship", "")
                .Trim();
        }

        public static string SetPrivate(string id, bool value)
        {
            string path;
            if (!TryGetPath(id, out path) || !File.Exists(path))
            {
                return "LocalPartNotFound";
            }

            PartInfo info;
            XmlDocument document;
            if (!TryRead(path, out info, out document))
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

        public static string ReadDesigner(string id)
        {
            string path;
            if (!TryGetPath(id, out path) || !File.Exists(path))
            {
                return null;
            }
            PartInfo info;
            XmlDocument document;
            return TryRead(path, out info, out document) ? info.Designer : null;
        }

        public static bool SetPrivateFromUpload(string id, bool value)
        {
            return SetPrivate(id, value) == null;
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
        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.Post))]
        private static bool PostPrefix(
            string url,
            Dictionary<string, string> dic,
            ref string __result
        )
        {
            string endpoint = (url ?? "").TrimEnd('/');
            string cid = GetValue(dic, "cid");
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
                    cid,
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
                __result = LocalCustomPartStore.Delete(cid)
                    ? SuccessJson()
                    : ErrorJson("LocalPartNotFound");
            }
            else if (endpoint.EndsWith("/user/info", StringComparison.OrdinalIgnoreCase))
            {
                string designer =
                    LocalCustomPartStore.ReadDesigner(GetValue(dic, "id")) ?? GetValue(dic, "id");
                __result = new JObject
                {
                    ["status"] = "Success",
                    ["nickname"] = designer ?? "未知",
                }.ToString();
            }
            else
            {
                __result = ErrorJson("UnsupportedOfflineEndpoint");
            }
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.PostEnumerator))]
        private static bool PostEnumeratorPrefix(
            CustomPartManager __instance,
            string url,
            Dictionary<string, string> dic,
            ref IEnumerator<WWW> __result
        )
        {
            __result = LocalPostEnumerator(__instance, url, dic);
            return false;
        }

        private static IEnumerator<WWW> LocalPostEnumerator(
            CustomPartManager instance,
            string url,
            Dictionary<string, string> dic
        )
        {
            string endpoint = (url ?? "").TrimEnd('/');
            if (endpoint.EndsWith("/component/list", StringComparison.OrdinalIgnoreCase))
            {
                instance.PostResult = LocalCustomPartStore.BuildListJson(
                    GetValue(dic, "personal") == "1" ? "Self" : "Query",
                    GetValue(dic, "name")
                );
            }
            else
            {
                instance.PostResult = ErrorJson("UnsupportedOfflineEndpoint");
            }
            yield break;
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
            if (!LocalCustomPartStore.SetPrivateFromUpload(partId, privatePart))
            {
                Debug.LogError("本地零件 XML 不存在或格式错误: " + partId);
            }
            instance.BarPanel.SetActive(false);
            instance.CustomPartUploadSuccess.SetActive(true);
            instance.NewCustomPartPanel.SetActive(false);
            instance.CancelSelectNewPart();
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
            instance.LoadCustomPart(partId);
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.LoadCustomPart))]
        private static bool LoadCustomPartPrefix(CustomPartManager __instance, string LoadPartID)
        {
            if (LoadingGuard.Active)
            {
                return true;
            }

            string path;
            if (!LocalCustomPartStore.TryGetPath(LoadPartID, out path) || !File.Exists(path))
            {
                Debug.LogError("本地零件 XML 不存在: " + LoadPartID);
                return false;
            }

            // Reuse the game's existing model parser while bypassing its old
            // 64-character filename and remote MD5-download gate.
            string temporaryPath;
            string temporaryId = CreateLegacyLoadFile(__instance, path, out temporaryPath);
            if (temporaryId == null)
            {
                Debug.LogError("本地零件 XML 格式错误: " + LoadPartID);
                return false;
            }
            try
            {
                LoadingGuard.Active = true;
                AccessTools
                    .Method(typeof(CustomPartManager), nameof(CustomPartManager.LoadCustomPart))
                    .Invoke(__instance, new object[] { temporaryId });
            }
            catch (Exception ex)
            {
                string message = ex.InnerException == null ? ex.Message : ex.InnerException.Message;
                Debug.LogError("加载本地零件失败: " + LoadPartID + "\n" + message);
            }
            finally
            {
                LoadingGuard.Active = false;
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
            return false;
        }

        private static string CreateLegacyLoadFile(
            CustomPartManager instance,
            string sourcePath,
            out string temporaryPath
        )
        {
            temporaryPath = null;
            try
            {
                XmlDocument document = new XmlDocument();
                document.Load(sourcePath);
                XmlElement root = document.SelectSingleNode("root") as XmlElement;
                XmlElement shipInfo = document.SelectSingleNode("root/ShipInfo") as XmlElement;
                if (root == null || shipInfo == null)
                {
                    return null;
                }

                SetDefault(shipInfo, "PartName", "未知零件");
                SetDefault(shipInfo, "PartIntroduce", "");
                SetDefault(shipInfo, "PartMoney", "0");
                SetDefault(shipInfo, "PartTime", "0");
                SetDefault(shipInfo, "PartSizeX", "1");
                SetDefault(shipInfo, "PartSizeY", "1");
                SetDefault(shipInfo, "PartSizeZ", "1");
                SetDefault(shipInfo, "Designer", "UnKown");

                foreach (XmlElement part in document.SelectNodes("root/parts/part"))
                {
                    CopyNested(part, "position", "posX", "posY", "posZ");
                    CopyNested(part, "Rotation", "RotX", "RotY", "RotZ");
                    SetDefault(part, "PosX", "0");
                    SetDefault(part, "PosY", "0");
                    SetDefault(part, "PosZ", "0");
                    SetDefault(part, "RotX", "0");
                    SetDefault(part, "RotY", "0");
                    SetDefault(part, "RotZ", "0");
                }
                foreach (XmlElement rebar in document.SelectNodes("root/rebars/rebar"))
                {
                    SetDefault(rebar, "name", "Rebar");
                    SetDefault(rebar, "posX", "0");
                    SetDefault(rebar, "posY", "0");
                    SetDefault(rebar, "posZ", "0");
                    SetDefault(rebar, "rotX", "0");
                    SetDefault(rebar, "rotY", "0");
                    SetDefault(rebar, "rotZ", "0");
                    SetDefault(rebar, "childrotX", "0");
                    SetDefault(rebar, "childrotY", "0");
                    SetDefault(rebar, "childrotZ", "0");
                    SetDefault(rebar, "diameterStart", "0.1");
                    SetDefault(rebar, "diameterEnd", "0.1");
                    SetDefault(rebar, "lineCount", "1");
                    SetDefault(rebar, "height", "1");
                    SetDefault(rebar, "variant", "0");
                    SetDefault(rebar, "hallowOut", "0");
                }
                foreach (XmlElement airfix in document.SelectNodes("root/airfixs/airfix"))
                {
                    SetDefault(airfix, "name", "Airfix");
                    SetDefault(airfix, "posX", "0");
                    SetDefault(airfix, "posY", "0");
                    SetDefault(airfix, "posZ", "0");
                    SetDefault(airfix, "rotX", "0");
                    SetDefault(airfix, "rotY", "0");
                    SetDefault(airfix, "rotZ", "0");
                    SetDefault(airfix, "scaleX", "1");
                    SetDefault(airfix, "scaleY", "1");
                    SetDefault(airfix, "scaleZ", "1");
                    SetDefault(airfix, "thickness", "0.1");
                    foreach (XmlElement point in airfix.SelectNodes("point"))
                    {
                        SetDefault(point, "x", "0");
                        SetDefault(point, "y", "0");
                        SetDefault(point, "z", "0");
                    }
                }
                foreach (XmlElement board in document.SelectNodes("root/armorboards/armorboard"))
                {
                    SetDefault(board, "name", "ArmorBoard");
                    SetDefault(board, "sizeX", "1");
                    SetDefault(board, "sizeY", "1");
                    SetDefault(board, "sizeZ", "1");
                    SetDefault(board, "posX", "0");
                    SetDefault(board, "posY", "0");
                    SetDefault(board, "posZ", "0");
                    SetDefault(board, "rotX", "0");
                    SetDefault(board, "rotY", "0");
                    SetDefault(board, "rotZ", "0");
                }

                string stagingId =
                    Guid.NewGuid().ToString("N") + "00000000000000000000000000000000";
                if (!LocalCustomPartStore.TryGetPath(stagingId, out temporaryPath))
                {
                    return null;
                }
                document.Save(temporaryPath);
                string finalId =
                    Guid.NewGuid().ToString("N")
                    + instance.GetMd5(File.ReadAllBytes(temporaryPath));
                string finalPath;
                LocalCustomPartStore.TryGetPath(finalId, out finalPath);
                File.Move(temporaryPath, finalPath);
                temporaryPath = finalPath;
                return finalId;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("预处理本地零件 XML 失败: " + ex.Message);
                return null;
            }
        }

        private static void CopyNested(
            XmlElement parent,
            string childName,
            string x,
            string y,
            string z
        )
        {
            XmlElement child = parent.SelectSingleNode(childName) as XmlElement;
            if (child == null)
            {
                return;
            }
            SetDefault(parent, x, child.GetAttribute(x));
            SetDefault(parent, y, child.GetAttribute(y));
            SetDefault(parent, z, child.GetAttribute(z));
        }

        private static void SetDefault(XmlElement element, string name, string value)
        {
            if (!element.HasAttribute(name) && !string.IsNullOrEmpty(value))
            {
                element.SetAttribute(name, value);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.PlayerID2NickName))]
        private static bool PlayerID2NickNamePrefix(string ID, ref string __result)
        {
            __result = ID == "UnKown" ? "未知" : ID;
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
        [HarmonyPatch(nameof(CustomPartManager.AcceptBuildCustomPart))]
        private static IEnumerable<CodeInstruction> AcceptBuildCustomPartTranspiler(
            IEnumerable<CodeInstruction> instructions
        )
        {
            foreach (CodeInstruction instruction in instructions)
            {
                if (
                    instruction.opcode == System.Reflection.Emit.OpCodes.Ldstr
                    && instruction.operand is string value
                    && value == "F3"
                )
                {
                    instruction.operand = "F6";
                }
                yield return instruction;
            }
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

        private static class LoadingGuard
        {
            public static bool Active;
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartManager.SaveSelectNewPart))]
        private static bool SaveSelectNewPartPrefix()
        {
            PluginLogger.LogInfo("Start Saving");
            return true;
        }
    }
}

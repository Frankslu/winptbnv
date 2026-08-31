using System.Collections;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(CustomPartModel))]
    internal static class OverrideCustomPartModel
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(CustomPartModel.OnClick))]
        private static bool OnClickPrefix(
            CustomPartModel __instance,
            ref CustomPartManager ___manager,
            ref Build_Manager ___buildManager
        )
        {
            if (___buildManager == null)
            {
                ___buildManager = GameObject.Find("BuildManager").GetComponent<Build_Manager>();
            }
            if (___manager == null)
            {
                ___manager = ___buildManager.GetComponent<CustomPartManager>();
            }
            if (___manager.selfEditMode)
            {
                foreach (object obj in ___manager.CustomPartModelParent)
                {
                    ((Transform)obj).Find("Select").gameObject.SetActive(false);
                }
                __instance.transform.Find("Select").gameObject.SetActive(true);
                ___manager.selectModeinEditMode = __instance;
                // ___manager.SelfPartEditPanel.Find("Delete(public)").gameObject.SetActive(!__instance.PartPrivate);
                ___manager.SelfPartEditPanel.Find("Delete(private)").gameObject.SetActive(true);
                ___manager
                    .SelfPartEditPanel.Find("Change(ToPrivare)")
                    .gameObject.SetActive(!__instance.PartPrivate);
                ___manager
                    .SelfPartEditPanel.Find("Change(ToPublic)")
                    .gameObject.SetActive(__instance.PartPrivate);
                return false;
            }
            ___manager.LoadCustomPart(__instance.PartID);
            ___manager.selectPartIsPrivatePart = __instance.PartPrivate;
            ___buildManager.GetComponent<Build_Manager>().SwitchResolution(true);
            Camera.main.GetComponent<Builder_Camera>().changeOnlyCamera();
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch("InitialiseIEnumerator")]
        private static bool InitialiseIEnumeratorPrefix(
            CustomPartModel __instance,
            string PartName,
            string PartDesigner,
            string PartCount,
            ref IEnumerator __result
        )
        {
            __result = InitialiseLocal(__instance, PartName, PartDesigner, PartCount);
            return false;
        }

        private static IEnumerator InitialiseLocal(
            CustomPartModel instance,
            string partName,
            string designer,
            string count
        )
        {
            instance.needDownLoadImage = 2;
            instance.PartNameText.text = partName;
            instance.PartCountText.text = "被采用" + (count == "-10" ? "0" : count) + "次";
            instance.PartDesignerText.text = designer;

            string id = instance.PartID;
            if (string.IsNullOrEmpty(id) || id.IndexOfAny(new[] { '/', '\\', ':' }) >= 0)
            {
                yield break;
            }
            string imagePath = Path.Combine(
                Application.persistentDataPath,
                "Temp/FreePartThumbnail",
                id + ".jpg"
            );
            if (!File.Exists(imagePath))
            {
                yield break;
            }

            byte[] data = File.ReadAllBytes(imagePath);
            Texture2D texture = new Texture2D(128, 128);
            if (ImageConversion.LoadImage(texture, data))
            {
                instance.PartImg.sprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f)
                );
            }
            yield break;
        }
    }
}

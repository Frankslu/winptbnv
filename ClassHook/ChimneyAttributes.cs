using HarmonyLib;
using UnityEngine;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(ChimneyAttributes))]
    internal static class OverrideChimneyAttributes
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(ChimneyAttributes.ShowShall))]
        private static void ShowShallPostfix(ChimneyAttributes __instance, bool type)
        {
            if (type)
            {
                return;
            }

            Transform flue = __instance.transform.Find("Flue");
            Transform meshCollider = __instance.transform.Find("MeshCollider");
            if (flue == null || meshCollider == null)
            {
                return;
            }

            MeshCollider collider = meshCollider.GetComponent<MeshCollider>();
            MeshFilter meshFilter = __instance.GetComponent<MeshFilter>();
            if (collider != null && meshFilter != null)
            {
                collider.sharedMesh = meshFilter.mesh;
            }

            flue.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(ChimneyAttributes.ResfeshRealPower))]
        private static bool ResfeshRealPowerPrefix(ChimneyAttributes __instance)
        {
            if (__instance.turbineCount.x != 0f || __instance.turbineCount.z != 0f)
            {
                return true;
            }

            __instance.realPower =
                __instance.GetComponent<EngineManager>().housePower
                * __instance.defaultTurbineCount.x
                * __instance.defaultTurbineCount.z
                * 0.25f;
            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(ChimneyAttributes.CreatEngineRoomInRun))]
        private static void CreatEngineRoomInRunPostfix(ChimneyAttributes __instance)
        {
            Transform parent = __instance.transform.parent;
            if (parent == null)
            {
                return;
            }

            foreach (
                ChimneyEngineRoom engineRoom in parent.GetComponentsInChildren<ChimneyEngineRoom>()
            )
            {
                if (engineRoom.CA != __instance)
                {
                    continue;
                }

                MeshRenderer renderer = engineRoom.GetComponent<MeshRenderer>();
                if (renderer != null)
                {
                    renderer.enabled = false;
                }
            }
        }
    }
}

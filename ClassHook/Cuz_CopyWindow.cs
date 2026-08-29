using HarmonyLib;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(Cuz_CopyWindow))]
    internal static class OverrideCuz_CopyWindow
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(Cuz_CopyWindow.Post))]
        private static bool PostPrefix(Cuz_CopyWindow __instance, string url, ref string __result)
        {
            return false;
        }
    }
}

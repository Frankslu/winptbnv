using System.Collections;
using System.Reflection;
using HarmonyLib;
using PTBnv.Utils;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(BlukDeleteTools))]
    internal static class OverrideBlukDeleteTools
    {
        private static readonly MethodInfo AcceptIEMethod = AccessTools.Method(
            typeof(BlukDeleteTools),
            "AcceptIE"
        );

        [HarmonyPrefix]
        [HarmonyPatch(nameof(BlukDeleteTools.AcceptDelete))]
        private static bool AcceptDeletePrefix(BlukDeleteTools __instance)
        {
            if (AcceptIEMethod == null)
            {
                PluginLogger.LogError("BlukDeleteTools.AcceptIE method was not found.");
                return true;
            }

            IEnumerator original = AcceptIEMethod.Invoke(__instance, null) as IEnumerator;
            if (original == null)
            {
                PluginLogger.LogError("BlukDeleteTools.AcceptIE did not return an IEnumerator.");
                return true;
            }

            FieldInfo checkOKField = AccessTools.Field(original.GetType(), "<CheckOK>5__10");
            if (checkOKField == null)
            {
                PluginLogger.LogError("BlukDeleteTools.AcceptIE CheckOK field was not found.");
                return true;
            }

            __instance.StartCoroutine(AcceptIELocal(original, checkOKField));
            return false;
        }

        private static IEnumerator AcceptIELocal(IEnumerator original, FieldInfo checkOKField)
        {
            while (original.MoveNext())
            {
                // TODO: Use other method to remove suspend check
                // The suspension scan completes immediately before its second yield.
                checkOKField.SetValue(original, true);
                yield return original.Current;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using PTBnv.Utils;
using UnityEngine;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(Chat))]
    internal class OverrideChat
    {
        private static bool isRecoveringFromError;

        [HarmonyPrefix]
        [HarmonyPatch("Update")]
        static bool UpdatePrefix()
        {
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch("Connect")]
        static bool ConnectPrefix()
        {
            return isRecoveringFromError;
        }

        [HarmonyPrefix]
        [HarmonyPatch("OnError")]
        static bool OnErrorPrefix(Chat __instance)
        {
            isRecoveringFromError = true;
            try
            {
                __instance.Method("antiInit").Invoke(__instance, null);
                __instance.Method("init").Invoke(__instance, null);
                __instance.Connect();
            }
            finally
            {
                isRecoveringFromError = false;
            }

            return false;
        }
    }
}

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
            return false;
        }
    }
}

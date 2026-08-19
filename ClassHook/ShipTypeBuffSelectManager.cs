using System;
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
    [HarmonyPatch(typeof(ShipTypeBuffSelectManager))]
    internal class OverrideShipTypeBuffSelectManager
    {
        private const string AllShipTypes =
            "[\"UB_DF\",\"CS_DF\",\"CS_MP\",\"DD_DF\",\"DD_MW\",\"DD_TR\",\"DD_MD\",\"DD_MT\","
            + "\"CL_DF\",\"CL_MW\",\"CL_TR\",\"CL_AA\",\"CL_MD\",\"CL_MT\","
            + "\"CA_DF\",\"CA_MW\",\"CA_TR\",\"CA_AA\",\"CA_CR\",\"CA_LG\",\"CA_MD\",\"CA_MT\",\"CA_PT\",\"CA_MP\","
            + "\"BM_DF\",\"BM_MW\",\"BM_AA\",\"BM_PT\","
            + "\"BC_DF\",\"BC_MW\",\"BC_TR\",\"BC_AA\",\"BC_MT\",\"BC_PT\",\"BC_SW\",\"BC_CRI\",\"BC_CRII\","
            + "\"BB_DF\",\"BB_MW\",\"BB_TR\",\"BB_AA\",\"BB_MT\",\"BB_PT\",\"BB_SW\",\"BB_CRI\",\"BB_CRII\",\"BB_MWII\",\"BB_PD\"]";

        [HarmonyPrefix]
        [HarmonyPatch(nameof(ShipTypeBuffSelectManager.Post))]
        static bool PostPrefix(string url, ref string __result)
        {
            string endpoint = url.TrimEnd('/').ToLowerInvariant();
            if (endpoint.EndsWith("/build/user_ship_type"))
                __result = "{\"status\":\"Success\",\"ship_types\":" + AllShipTypes + "}";
            else if (
                endpoint.EndsWith("/belonging/permission/exchange")
                || endpoint.EndsWith("/belonging/buy")
            )
                __result = "{\"status\":\"Success\"}";
            else
                __result = "{\"status\":\"Error\",\"Error\":\"UnsupportedOfflineEndpoint\"}";
            return false;
        }
    }
}

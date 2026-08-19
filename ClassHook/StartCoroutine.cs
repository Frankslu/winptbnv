using System;
using System.Collections;
using System.Collections.Generic;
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
    //[HarmonyPatch]
    //internal static class SetupCoroutine_InvokeMoveNext_Patch
    //{
    //    static MethodBase TargetMethod()
    //    {
    //        const string typeName = "UnityEngine.SetupCoroutine";
    //        const string methodName = "InvokeMoveNext";
    //        try
    //        {
    //            var unityEngineAssembly = typeof(Debug).Assembly;
    //            var t = unityEngineAssembly.GetType(typeName)
    //                ?? throw new Exception($"Type {typeName} not found");
    //            var m = t.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static)
    //                ?? throw new Exception($"Method {methodName} not found in {typeName}");
    //            Debug.Log($"Found target method: {m.DeclaringType.FullName}.{m.Name}");
    //            return m;
    //        }
    //        catch (Exception e)
    //        {
    //            Debug.LogError($"Error finding target method: {e}");
    //            throw;
    //        }
    //    }
    //    static bool Prefix(IEnumerator enumerator, out (string EnumName, string OuterClass) __state)
    //    {
    //        __state = (EnumName: "null", OuterClass: "null");
    //        if (enumerator == null) return true;

    //        Type actualType = enumerator.GetType();
    //        string assemblyName = actualType.Assembly.GetName().Name;

    //        // 只打印 Assembly-CSharp.dll 中的 Enumerator
    //        if (assemblyName != "Assembly-CSharp") return true;
    //        Debug.Log($"InvokeMoveNext Start: {actualType.FullName} in {actualType.DeclaringType.FullName}");
    //        __state.OuterClass = actualType.DeclaringType.FullName;
    //        __state.EnumName = actualType.Name;
    //        LogAllObjects();
    //        return true;
    //    }

    //    static void Postfix((string EnumName, string OuterClass) __state)
    //    {
    //        if (__state.EnumName == "null") return;
    //        Debug.Log($"InvokeMoveNext End: {__state.EnumName} in {__state.OuterClass}");
    //    }

    //    private static void LogAllObjects()
    //    {
    //        var allObjects = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>();

    //        using (StreamWriter writer = new StreamWriter("D:\\PTBTest\\Objects.log", false)) // false = 覆盖写入
    //        {
    //            writer.WriteLine($"=== Assembly-CSharp Objects Log ===");
    //            writer.WriteLine($"Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
    //            writer.WriteLine($"Total MonoBehaviours: {allObjects.Length}");
    //            writer.WriteLine();

    //            int count = 0;
    //            foreach (var obj in allObjects)
    //            {
    //                if (obj.GetType().Assembly.GetName().Name == "Assembly-CSharp")
    //                {
    //                    writer.WriteLine($"{obj.GetType().Name} on {obj.gameObject.name}");
    //                    count++;
    //                }
    //            }

    //            writer.WriteLine();
    //            writer.WriteLine($"Assembly-CSharp objects count: {count}");
    //        }
    //    }
    //}
}

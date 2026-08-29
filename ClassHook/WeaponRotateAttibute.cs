using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PTBnv.Utils;
using UnityEngine;
using UnityEngine.Scripting;

namespace PTBnv.ClassHook
{
    // [HarmonyPatch(typeof(WeaponRotateAttibute))]
    // internal class OverrideWeaponRotateAttibute
    // {
    //     [HarmonyPatch(nameof(BlukDeleteTools.AcceptDelete))]
    // }
    // [HarmonyPatch(typeof(WeaponRotateAttibute))]
    // internal class OverrideWeaponRotateAttibute
    // {
    //    [HarmonyPrefix]
    //    [HarmonyPatch(nameof(WeaponRotateAttibute.Start))]
    //    static bool StartPrefix(WeaponRotateAttibute __instance)
    //    {
    //        var TorpedoField = __instance.Field("Torpedo");
    //        GameObject gameObject = (GameObject)Resources.Load("Prefabs/RunModel/" + __instance.GetComponent<PartAttribute>().id);
    //        __instance.bulletDiameter = gameObject.GetComponent<MainWeapon>().bulletDiameter;
    //        TorpedoField.Set(__instance.GetComponent<PartAttribute>().attribute == PartAttribute.category.Torpedo);
    //        return false;
    //    }

    //    [HarmonyPrefix]
    //    [HarmonyPatch(nameof(WeaponRotateAttibute.RefreshAimAreaLine))]
    //    static bool RefreshAimAreaLinePrefix(WeaponRotateAttibute __instance)
    //    {
    //        var TorpedoField = __instance.Field("Torpedo");
    //        var checkGunbarrelOverlapMethod = __instance.Method("checkGunbarrelOverlap");
    //        var checkGunbarrelWeaponOverlapMethod = __instance.Method("checkGunbarrelWeaponOverlap");

    //        __instance.weaponAimAreaLine.SetActive(true);
    //        __instance.circleRotate = false;
    //        __instance.maxRotate = 0;
    //        __instance.minRotate = 0;
    //        float num = 0f;
    //        float num2 = 0.1f;
    //        List<MainWeaponGunBarrel> list = new List<MainWeaponGunBarrel>();
    //        GameObject gameObject = (GameObject)Resources.Load("Prefabs/RunModel/" + __instance.GetComponent<PartAttribute>().id);
    //        MainWeapon component = gameObject.GetComponent<MainWeapon>();
    //        Vector3 localPosition = component.Yaw.transform.localPosition;
    //        foreach (MainWeaponGunBarrel item in gameObject.GetComponentsInChildren<MainWeaponGunBarrel>())
    //        {
    //            list.Add(item);
    //        }
    //        if (list.Count % 2 == 0)
    //        {
    //            Vector3 vector = (list[list.Count / 2 - 1].transform.position + list[list.Count / 2].transform.position) / 2f;
    //            num2 = Vector3.Distance(vector, component.transform.position);
    //            num = vector.y - component.transform.position.y;
    //        }
    //        else
    //        {
    //            num2 = Vector3.Distance(list[list.Count / 2].transform.position, component.Yaw.transform.position);
    //            num = list[list.Count / 2].transform.position.y - component.transform.position.y;
    //        }
    //        float d = Vector3.Distance(list[0].transform.position, component.Yaw.transform.position) * 1.01f;
    //        bool flag = false;
    //        if (!TorpedoField.Get<bool>())
    //        {
    //            foreach (WeaponRotateAttibute weaponRotateAttibute in __instance.transform.parent.GetComponentsInChildren<WeaponRotateAttibute>())
    //            {
    //                if (weaponRotateAttibute != __instance && !weaponRotateAttibute.Field("Torpedo").Get<bool>() &&
    //                    Mathf.Abs(weaponRotateAttibute.transform.localPosition.x - __instance.transform.localPosition.x) < (float)(Mathf.Max(__instance.bulletDiameter, weaponRotateAttibute.maxRotate) + 25) / 200f &&
    //                    Mathf.Abs(weaponRotateAttibute.transform.localPosition.z - __instance.transform.localPosition.z) < (float)(Mathf.Max(__instance.bulletDiameter, weaponRotateAttibute.maxRotate) + 25) / 200f)
    //                {
    //                    flag = true;
    //                }
    //            }
    //        }
    //        if (!flag && __instance.GetComponent<PartAttribute>().id != 110006100)
    //        {
    //            __instance.AreaPoint = new List<Vector3>();
    //            while (__instance.minRotate > -180)
    //            {
    //                Vector3 vector2 = Vector3.up * num2 * 0f / 6f + __instance.transform.right * num2 * Mathf.Sin((float)(__instance.minRotate + 90) * 0.017453292f) + __instance.transform.forward * num2 * Mathf.Cos((float)(__instance.minRotate + 90) * 0.017453292f);
    //                Vector3 vector3 = Vector3.up * num2 * 1f / 6f + __instance.transform.right * num2 * Mathf.Sin((float)(__instance.minRotate + 90) * 0.017453292f) + __instance.transform.forward * num2 * Mathf.Cos((float)(__instance.minRotate + 90) * 0.017453292f);
    //                Vector3 vector4 = Vector3.up * num2 * 2f / 6f + __instance.transform.right * num2 * Mathf.Sin((float)(__instance.minRotate + 90) * 0.017453292f) + __instance.transform.forward * num2 * Mathf.Cos((float)(__instance.minRotate + 90) * 0.017453292f);
    //                Vector3 vector5 = Vector3.up * num2 * 1f / 12f + __instance.transform.right * num2 * Mathf.Sin((float)(__instance.minRotate + 90) * 0.017453292f) + __instance.transform.forward * num2 * Mathf.Cos((float)(__instance.minRotate + 90) * 0.017453292f);
    //                if (TorpedoField.Get<bool>())
    //                {
    //                    var flag1 = (bool)checkGunbarrelOverlapMethod.Invoke(__instance, new object[] { vector2.normalized, num2, num, localPosition });
    //                    if (!flag1)
    //                    {
    //                        __instance.minRotate -= 5;
    //                        goto IL_671;
    //                    }
    //                }
    //                else if ((!(bool)checkGunbarrelOverlapMethod.Invoke(__instance, new object[] { vector2.normalized, num2, num, localPosition }) ||
    //                    !(bool)checkGunbarrelOverlapMethod.Invoke(__instance, new object[] { vector3.normalized, num2, num, localPosition }) ||
    //                    !(bool)checkGunbarrelOverlapMethod.Invoke(__instance, new object[] { vector4.normalized, num2, num, localPosition }))
    //                    && (!(bool)checkGunbarrelWeaponOverlapMethod.Invoke(__instance, new object[] { vector2.normalized, num2, num, localPosition }) ||
    //                    !(bool)checkGunbarrelWeaponOverlapMethod.Invoke(__instance, new object[] { vector5.normalized, num2, num, localPosition })))
    //                {
    //                    __instance.minRotate -= 5;
    //                    goto IL_671;
    //                }
    //            IL_A18:
    //                while (__instance.maxRotate <= 180)
    //                {
    //                    Vector3 vector6 = Vector3.up * num2 * 0f / 6f + __instance.transform.right * num2 * Mathf.Sin((float)(__instance.maxRotate + 90) * 0.017453292f) + __instance.transform.forward * num2 * Mathf.Cos((float)(__instance.maxRotate + 90) * 0.017453292f);
    //                    Vector3 vector7 = Vector3.up * num2 * 1f / 6f + __instance.transform.right * num2 * Mathf.Sin((float)(__instance.maxRotate + 90) * 0.017453292f) + __instance.transform.forward * num2 * Mathf.Cos((float)(__instance.maxRotate + 90) * 0.017453292f);
    //                    Vector3 vector8 = Vector3.up * num2 * 2f / 6f + __instance.transform.right * num2 * Mathf.Sin((float)(__instance.maxRotate + 90) * 0.017453292f) + __instance.transform.forward * num2 * Mathf.Cos((float)(__instance.maxRotate + 90) * 0.017453292f);
    //                    Vector3 vector9 = Vector3.up * num2 * 1f / 12f + __instance.transform.right * num2 * Mathf.Sin((float)(__instance.maxRotate + 90) * 0.017453292f) + __instance.transform.forward * num2 * Mathf.Cos((float)(__instance.maxRotate + 90) * 0.017453292f);
    //                    if (TorpedoField.Get<bool>())
    //                    {
    //                        if ((bool)checkGunbarrelOverlapMethod.Invoke(__instance, new object[] { vector6.normalized, num2, num, localPosition }))
    //                        {
    //                            break;
    //                        }
    //                        __instance.maxRotate += 5;
    //                    }
    //                    else
    //                    {
    //                        if (((bool)checkGunbarrelOverlapMethod.Invoke(__instance, new object[] { vector6.normalized, num2, num, localPosition }) &&
    //                            (bool)checkGunbarrelOverlapMethod.Invoke(__instance, new object[] { vector7.normalized, num2, num, localPosition }) &&
    //                            (bool)checkGunbarrelOverlapMethod.Invoke(__instance, new object[] { vector8.normalized, num2, num, localPosition })) ||
    //                            ((bool)checkGunbarrelWeaponOverlapMethod.Invoke(__instance, new object[] { vector6.normalized, num2, num, localPosition }) &&
    //                            (bool)checkGunbarrelWeaponOverlapMethod.Invoke(__instance, new object[] { vector9.normalized, num2, num, localPosition })))
    //                        {
    //                            break;
    //                        }
    //                        __instance.maxRotate += 5;
    //                    }
    //                    if (__instance.maxRotate <= __instance.maxRotate_constraint + 5)
    //                    {
    //                        __instance.AreaPoint.Add(__instance.transform.right * d * Mathf.Sin((float)(__instance.maxRotate + 85) * 0.017453292f) + __instance.transform.forward * d * Mathf.Cos((float)(__instance.maxRotate + 85) * 0.017453292f));
    //                    }
    //                }
    //                if (__instance.maxRotate == 185)
    //                {
    //                    __instance.maxRotate = 180;
    //                    if (__instance.minRotate == -180)
    //                    {
    //                        __instance.circleRotate = true;
    //                    }
    //                }
    //                if (!__instance.circleRotate)
    //                {
    //                    __instance.maxRotate -= 5;
    //                    if (__instance.maxRotate < 5)
    //                    {
    //                        __instance.maxRotate = 5;
    //                    }
    //                    __instance.minRotate += 5;
    //                    if (__instance.minRotate > -5)
    //                    {
    //                        __instance.minRotate = -5;
    //                        goto IL_ACD;
    //                    }
    //                    goto IL_ACD;
    //                }
    //                else
    //                {
    //                    if (__instance.maxRotate_constraint == 180 && __instance.minRotate_constraint == -180)
    //                    {
    //                        __instance.AreaPoint.Add(__instance.AreaPoint[0]);
    //                        goto IL_ACD;
    //                    }
    //                    goto IL_ACD;
    //                }
    //            IL_671:
    //                if (__instance.minRotate >= __instance.minRotate_constraint - 5)
    //                {
    //                    __instance.AreaPoint.Insert(0, __instance.transform.right * d * Mathf.Sin((float)(__instance.minRotate + 95) * 0.017453292f) + __instance.transform.forward * d * Mathf.Cos((float)(__instance.minRotate + 95) * 0.017453292f));
    //                }
    //            }
    //            goto IL_A18;
    //        }
    //        __instance.maxRotate = 5;
    //        __instance.minRotate = -5;
    //        __instance.AreaPoint = new List<Vector3>();
    //        __instance.AreaPoint.Insert(0, __instance.transform.right * d * Mathf.Sin(1.6580628f) + __instance.transform.forward * d * Mathf.Cos(1.6580628f));
    //        __instance.AreaPoint.Insert(0, __instance.transform.right * d * Mathf.Sin(1.5707964f) + __instance.transform.forward * d * Mathf.Cos(1.5707964f));
    //        __instance.AreaPoint.Insert(0, __instance.transform.right * d * Mathf.Sin(1.4835298f) + __instance.transform.forward * d * Mathf.Cos(1.4835298f));
    //    IL_ACD:
    //        if (__instance.line != null)
    //        {
    //            __instance.line.positionCount = __instance.AreaPoint.Count;
    //            int num3 = 0;
    //            foreach (Vector3 position in __instance.AreaPoint)
    //            {
    //                __instance.line.SetPosition(num3, position);
    //                num3++;
    //            }
    //        }
    //        __instance.weaponAimAreaLine.transform.localPosition = Vector3.up * num + gameObject.GetComponent<MainWeapon>().Yaw.transform.localPosition;
    //        __instance.line.startWidth = num2 * 0.08f;
    //        __instance.line.endWidth = num2 * 0.08f;
    //        return false;
    //    }
    // }
}

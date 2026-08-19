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
    [HarmonyPatch(typeof(WeaponMenu))]
    internal class OverrideWeaponMenu
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(WeaponMenu.filter))]
        static bool filterPrefix(WeaponMenu __instance)
        {
            var boolTeahOnlyField = __instance.Field("boolTeahOnly");
            var boolMain_WeaponField = __instance.Field("boolMain_Weapon");
            var boolSecondary_weaponField = __instance.Field("boolSecondary_weapon");
            var boolMissileField = __instance.Field("boolMissile");
            var boolAAField = __instance.Field("boolAA");
            var boolTorpedoField = __instance.Field("boolTorpedo");
            var boolOthersField = __instance.Field("boolOthers");
            var boolage_of_windField = __instance.Field("boolage_of_wind");
            var boolWorldWar_OneField = __instance.Field("boolWorldWar_One");
            var boolWorldWar_twoField = __instance.Field("boolWorldWar_two");
            var boolModernField = __instance.Field("boolModern");
            var boolFantasyField = __instance.Field("boolFantasy");
            var boolChinaField = __instance.Field("boolChina");
            var boolJapanField = __instance.Field("boolJapan");
            var boolUSAField = __instance.Field("boolUSA");
            var boolSoviet_UnionField = __instance.Field("boolSoviet_Union");
            var boolBritainField = __instance.Field("boolBritain");
            var boolFranceField = __instance.Field("boolFrance");
            var boolGermanyField = __instance.Field("boolGermany");
            var boolItalyField = __instance.Field("boolItaly");
            var boolAsiaField = __instance.Field("boolAsia");
            var boolEuropeanField = __instance.Field("boolEuropean");
            var acountField = __instance.Field("acount");

            boolTeahOnlyField.Set(__instance.teahOnly.isOn);
            boolMain_WeaponField.Set(__instance.Main_Weapon.isOn);
            boolSecondary_weaponField.Set(__instance.Secondary_weapon.isOn);
            boolAAField.Set(__instance.AA.isOn);
            boolMissileField.Set(__instance.Missile.isOn);
            boolTorpedoField.Set(__instance.Torpedo.isOn);
            boolOthersField.Set(__instance.Others.isOn);
            boolage_of_windField.Set(__instance.age_of_wind.isOn);
            boolWorldWar_OneField.Set(__instance.WorldWar_One.isOn);
            boolWorldWar_twoField.Set(__instance.WorldWar_two.isOn);
            boolModernField.Set(__instance.Modern.isOn);
            boolFantasyField.Set(__instance.Fantasy.isOn);
            boolChinaField.Set(__instance.China.isOn);
            boolJapanField.Set(__instance.Japan.isOn);
            boolUSAField.Set(__instance.USA.isOn);
            boolSoviet_UnionField.Set(__instance.Soviet_Union.isOn);
            boolBritainField.Set(__instance.Britain.isOn);
            boolFranceField.Set(__instance.France.isOn);
            boolGermanyField.Set(__instance.Germany.isOn);
            boolItalyField.Set(__instance.Italy.isOn);
            boolAsiaField.Set(__instance.Asia.isOn);
            boolEuropeanField.Set(__instance.European.isOn);
            acountField.Set(0);

            foreach (
                WeaponsMenuAttribute weaponsMenuAttribute in __instance.transform.GetComponentsInChildren<WeaponsMenuAttribute>(
                    true
                )
            )
            {
                weaponsMenuAttribute.gameObject.SetActive(true);
                if (
                    !boolMain_WeaponField.Get<bool>()
                    && weaponsMenuAttribute.Category == WeaponsMenuAttribute.category.Main_Weapon
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolSecondary_weaponField.Get<bool>()
                    && weaponsMenuAttribute.Category
                        == WeaponsMenuAttribute.category.Secondary_weapon
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolAAField.Get<bool>()
                    && weaponsMenuAttribute.Category == WeaponsMenuAttribute.category.AA
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolTorpedoField.Get<bool>()
                    && weaponsMenuAttribute.Category == WeaponsMenuAttribute.category.Torpedo
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolMissileField.Get<bool>()
                    && weaponsMenuAttribute.Category == WeaponsMenuAttribute.category.Missile
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolOthersField.Get<bool>()
                    && weaponsMenuAttribute.Category == WeaponsMenuAttribute.category.Others
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolage_of_windField.Get<bool>()
                    && weaponsMenuAttribute.Age == WeaponsMenuAttribute.age.age_of_wind
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolWorldWar_OneField.Get<bool>()
                    && weaponsMenuAttribute.Age == WeaponsMenuAttribute.age.WorldWar_One
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolWorldWar_twoField.Get<bool>()
                    && weaponsMenuAttribute.Age == WeaponsMenuAttribute.age.WorldWar_two
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolModernField.Get<bool>()
                    && weaponsMenuAttribute.Age == WeaponsMenuAttribute.age.Modern
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolFantasyField.Get<bool>()
                    && weaponsMenuAttribute.Age == WeaponsMenuAttribute.age.Fantasy
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolChinaField.Get<bool>()
                    && weaponsMenuAttribute.Country == WeaponsMenuAttribute.country.China
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolJapanField.Get<bool>()
                    && weaponsMenuAttribute.Country == WeaponsMenuAttribute.country.Japan
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolUSAField.Get<bool>()
                    && weaponsMenuAttribute.Country == WeaponsMenuAttribute.country.USA
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolSoviet_UnionField.Get<bool>()
                    && weaponsMenuAttribute.Country == WeaponsMenuAttribute.country.Soviet_Union
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolGermanyField.Get<bool>()
                    && weaponsMenuAttribute.Country == WeaponsMenuAttribute.country.Germany
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolBritainField.Get<bool>()
                    && weaponsMenuAttribute.Country == WeaponsMenuAttribute.country.Britain
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolItalyField.Get<bool>()
                    && weaponsMenuAttribute.Country == WeaponsMenuAttribute.country.Italy
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolFranceField.Get<bool>()
                    && weaponsMenuAttribute.Country == WeaponsMenuAttribute.country.France
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolAsiaField.Get<bool>()
                    && weaponsMenuAttribute.Country == WeaponsMenuAttribute.country.Asia
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (
                    !boolEuropeanField.Get<bool>()
                    && weaponsMenuAttribute.Country == WeaponsMenuAttribute.country.European
                )
                {
                    weaponsMenuAttribute.gameObject.SetActive(false);
                }
                if (boolTeahOnlyField.Get<bool>())
                {
                    string text = weaponsMenuAttribute.name.Substring(0, 7);
                    if (text == "1100045")
                    {
                        text = "1100003";
                    }
                    else if (text == "1100029")
                    {
                        text = "1100025";
                    }
                    if (!__instance.BM.weaponAuthorizatio.Contains(text))
                    {
                        weaponsMenuAttribute.gameObject.SetActive(false);
                    }
                }
                if (weaponsMenuAttribute.Category == WeaponsMenuAttribute.category.Missile)
                {
                    weaponsMenuAttribute.gameObject.SetActive(true);
                }
                if (weaponsMenuAttribute.gameObject.activeInHierarchy)
                {
                    var acount = acountField.Get<int>();
                    acountField.Set(acount + 1);
                }
            }
            return false;
        }
    }
}

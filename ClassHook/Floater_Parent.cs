using System;
using System.Collections.Generic;
using HarmonyLib;
using PTBnv.Utils;
using UnityEngine;

namespace PTBnv.ClassHook
{
    [HarmonyPatch(typeof(Floater_Parent))]
    internal static class OverrideFloater_Parent
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(Floater_Parent.CalculateTheBasicParameters))]
        private static void CalculateTheBasicParametersPostfix(Floater_Parent __instance)
        {
            if (__instance.massCloud != null)
            {
                foreach (Floater_Parent.massBall massBall in __instance.massCloud)
                {
                    Vector3 position = massBall.pos;
                    massBall.pos = new Vector3(
                        (float)Math.Round(position.x, 1),
                        (float)Math.Round(position.y, 1),
                        (float)Math.Round(position.z, 1)
                    );
                }
            }

            if (__instance.CAs == null)
            {
                return;
            }

            foreach (ChimneyAttributes chimney in __instance.CAs)
            {
                if (chimney != null)
                {
                    chimney.battle_Overlap = false;
                }
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Floater_Parent.refreshFloatCurve))]
        private static void RefreshFloatCurvePrefix(
            Floater_Parent __instance,
            out RefreshFloatCurveState __state
        )
        {
            __state = new RefreshFloatCurveState();

            if (__instance.CAs == null)
            {
                return;
            }

            foreach (ChimneyAttributes chimney in __instance.CAs)
            {
                if (chimney == null)
                {
                    continue;
                }

                __state.Chimneys.Add(
                    new ChimneyState
                    {
                        Chimney = chimney,
                        AboveWater = chimney.battle_AboveWater,
                        RightDirection = chimney.battle_rightDirection,
                        Overlap = chimney.battle_Overlap,
                        WrongShaft = chimney.battle_WrongShaft,
                    }
                );
                chimney.battle_AboveWater = true;
                chimney.battle_rightDirection = true;
                chimney.battle_Overlap = false;
                chimney.battle_WrongShaft = false;
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(Floater_Parent.refreshFloatCurve))]
        private static void RefreshFloatCurvePostfix(
            Floater_Parent __instance,
            RefreshFloatCurveState __state
        )
        {
            foreach (ChimneyState state in __state.Chimneys)
            {
                if (state.Chimney == null)
                {
                    continue;
                }

                state.Chimney.battle_AboveWater = state.AboveWater;
                state.Chimney.battle_rightDirection = state.RightDirection;
                state.Chimney.battle_Overlap = state.Overlap;
                state.Chimney.battle_WrongShaft = state.WrongShaft;
            }
        }

        private sealed class RefreshFloatCurveState
        {
            internal readonly List<ChimneyState> Chimneys = new List<ChimneyState>();
        }

        private struct ChimneyState
        {
            internal ChimneyAttributes Chimney;
            internal bool AboveWater;
            internal bool RightDirection;
            internal bool Overlap;
            internal bool WrongShaft;
        }
    }
}

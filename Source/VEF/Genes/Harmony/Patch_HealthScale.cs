using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using VEF;
using VEF.AestheticScaling;

namespace VEF.Genes
{
    /// <summary>
    /// This patch gets called an ungodly number of times. Absolutely anything here is expensive as heck.
    /// </summary>
    [HarmonyPatch(typeof(Pawn), "HealthScale", MethodType.Getter)]
    public static class VanillaExpandedFramework_Pawn_HealthScale
    {
		public static void Postfix(ref float __result, Pawn __instance)
		{
			__result *= __instance.ComputedScalingData().healthMultiplier;
		}
    }
}

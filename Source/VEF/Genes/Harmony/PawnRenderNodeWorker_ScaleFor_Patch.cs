using Verse;
using HarmonyLib;
using UnityEngine;
using VEF.AestheticScaling;

namespace VEF.Genes
{
	[HarmonyPatch(typeof(PawnRenderNodeWorker), nameof(PawnRenderNodeWorker.ScaleFor))]
	public static class VanillaExpandedFramework_PawnRenderNodeWorker_ScaleFor_Patch
	{
		public static void Postfix(ref Vector3 __result, PawnRenderNode node, ref PawnDrawParms parms)
		{
			var pawn = parms.pawn;
			if (pawn == null) return;
			var cache = pawn.ScalingData();
			if (cache.scalesRender is false) return;

			if (cache.isHumanlike)
			{
				if (node is PawnRenderNode_Body)
				{
					__result.x *= cache.vCosmeticScale.x;
					__result.z *= cache.vCosmeticScale.z;
				}
				else if (node is PawnRenderNode_Head)
				{
					__result.x *= cache.headRenderSize;
					__result.z *= cache.headRenderSize;
				}
			}
			else
			{
				__result.x *= cache.vCosmeticScale.x;
				__result.z *= cache.vCosmeticScale.z;
			}
		}
	}
}

using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using static VEF.Buildings.VanillaExpandedFramework_MainTabWindow_Research_DrawResearchBenchFacilityRequirement_Lambda_Patch;

namespace VEF.Buildings;

[HarmonyPatch(typeof(MainTabWindow_Research), "FindBenchFulfillingMostRequirements")]
[HarmonyPatchCategory(VEF_HarmonyCategories.LateHarmonyPatchCategory)]
public static class MainTabWindow_Research_FindBenchFulfillingMostRequirements_Patch
{
	private static bool Prepare(MethodBase baseMethod)
	{
		if (baseMethod is not null)
		{
			return true;
		}

		return VanillaExpandedFramework_MainTabWindow_Research_DrawResearchBenchFacilityRequirement_Lambda_Patch.IsPatchActive;
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instr)
	{
		var matcher = new CodeMatcher(instr);

		matcher.MatchStartForward(CodeMatch.LoadsField(typeof(Thing).DeclaredField(nameof(Thing.def))), CodeMatch.IsLdarg(1), CodeMatch.Branches()).ThrowIfInvalid("MainTabWindow_Research.FindBenchFulfillingMostRequirements: bench def comparison not found");

		return InsertEquivalentDefLoad(matcher, 3, CodeInstruction.Call(() => EquivalentBenchDef));
	}
}

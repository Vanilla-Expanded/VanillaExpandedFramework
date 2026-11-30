using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
using static VEF.Buildings.VanillaExpandedFramework_MainTabWindow_Research_DrawResearchBenchFacilityRequirement_Lambda_Patch;

namespace VEF.Buildings;

[HarmonyPatch]
[HarmonyPatchCategory(VEF_HarmonyCategories.LateHarmonyPatchCategory)]
public static class VanillaExpandedFramework_MainTabWindow_Research_GetResearchBenchRequirementsScore_ActiveLambda_Patch
{
	private static bool Prepare(MethodBase baseMethod)
	{
		if (baseMethod is not null)
		{
			return true;
		}

		return VanillaExpandedFramework_MainTabWindow_Research_DrawResearchBenchFacilityRequirement_Lambda_Patch.IsPatchActive;
	}

	private static MethodBase TargetMethod()
	{
		return typeof(MainTabWindow_Research)
			.FirstInner(x => x.DeclaredField("benchComp") is not null)
			.FirstMethod(x =>
				x.Name.Contains("<GetResearchBenchRequirementsScore>") &&
				x.ReturnType == typeof(bool) &&
				x.GetParameters().Length == 1 &&
				x.GetParameters()[0].ParameterType == typeof(Thing)) ?? throw new InvalidOperationException("Compiler-generated lambda of MainTabWindow_Research.GetResearchBenchRequirementsScore not found");
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instr)
	{
		var matcher = new CodeMatcher(instr);

		matcher.MatchStartForward(
			CodeMatch.LoadsField(typeof(Thing).DeclaredField(nameof(Thing.def))),
			CodeMatch.IsLdarg(0),
			new CodeMatch(OpCodes.Ldfld),
			new CodeMatch(OpCodes.Ldfld),
			CodeMatch.IsLdarg(0),
			new CodeMatch(OpCodes.Ldfld),
			new CodeMatch(OpCodes.Ldfld),
			CodeMatch.Calls(typeof(List<ThingDef>).DeclaredIndexerGetter([typeof(int)])),
			CodeMatch.Branches()
		).ThrowIfInvalid("MainTabWindow_Research.GetResearchBenchRequirementsScore: facility def comparison not found");

		return InsertEquivalentDefLoad(matcher, 9, CodeInstruction.Call(() => EquivalentFacilityDef));
	}
}

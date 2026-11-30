using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
using static VEF.Buildings.VanillaExpandedFramework_MainTabWindow_Research_DrawResearchBenchFacilityRequirement_Lambda_Patch;

namespace VEF.Buildings;

[HarmonyPatch]
[HarmonyPatchCategory(VEF_HarmonyCategories.LateHarmonyPatchCategory)]
public static class VanillaExpandedFramework_MainTabWindow_Research_DrawResearchBenchFacilityRequirement_Lambda_Patch
{
	private static bool? isPatchActive;
	public static bool IsPatchActive => isPatchActive ??= DefDatabase<ThingDef>.AllDefs.Any(def => def.GetModExtension<ResearchBuildingExtension>() is { } extension && (!extension.equivalentBenches.NullOrEmpty() || !extension.equivalentFacilities.NullOrEmpty()));

	private static bool Prepare(MethodBase baseMethod)
	{
		if (baseMethod is not null)
		{
			return true;
		}

		return IsPatchActive;
	}

	private static MethodBase TargetMethod()
	{
		return typeof(MainTabWindow_Research)
			.FirstInner(x => x.DeclaredField("requiredFacility") is not null)
			.FirstMethod(x =>
				x.Name.Contains("<DrawResearchBenchFacilityRequirement>") &&
				x.ReturnType == typeof(bool) &&
				x.GetParameters().Length == 1 &&
				x.GetParameters()[0].ParameterType == typeof(Thing) &&
				PatchProcessor.GetOriginalInstructions(x).Any(ci => ci.opcode == OpCodes.Ceq)) ?? throw new InvalidOperationException("Compiler-generated lambda of MainTabWindow_Research.DrawResearchBenchFacilityRequirement not found");
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instr)
	{
		var matcher = new CodeMatcher(instr);

		matcher.MatchStartForward(CodeMatch.LoadsField(typeof(Thing).DeclaredField(nameof(Thing.def))), CodeMatch.IsLdarg(0), new CodeMatch(OpCodes.Ldfld), new CodeMatch(OpCodes.Ceq)).ThrowIfInvalid("MainTabWindow_Research.DrawResearchBenchFacilityRequirement: facility def comparison not found");

		return InsertEquivalentDefLoad(matcher, 4, CodeInstruction.Call(() => EquivalentFacilityDef));
	}

	internal static ThingDef EquivalentFacilityDef(ThingDef actual, ThingDef required)
	{
		return VanillaExpandedFramework_ResearchProjectDef_CanBeResearchedAt_Lambda_Patch.AreFacilitiesEquivalent(actual, required) ? required : actual;
	}

	internal static ThingDef EquivalentBenchDef(ThingDef actual, ThingDef required)
	{
		return VanillaExpandedFramework_ResearchProjectDef_CanBeResearchedAt_Patch.AreBenchesEquivalent(actual, required) ? required : actual;
	}

	internal static IEnumerable<CodeInstruction> InsertEquivalentDefLoad(CodeMatcher matcher, int matchLength, CodeInstruction equivalentDefCall)
	{
		var start = matcher.Pos;
		var instructions = matcher.Instructions();
		List<CodeInstruction> loadRequiredDef = [];
		for (var i = start + 1; i < start + matchLength - 1; i++)
		{
			loadRequiredDef.Add(new CodeInstruction(instructions[i].opcode, instructions[i].operand));
		}
		loadRequiredDef.Add(equivalentDefCall);
		instructions.InsertRange(start + 1, loadRequiredDef);
		return instructions;
	}
}

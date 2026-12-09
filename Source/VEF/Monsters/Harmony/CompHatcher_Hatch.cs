using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using System.Collections.Generic;
using System.Reflection.Emit;
using Verse;

namespace VEF.Monsters
{
    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures

    public static class VEF_Monsters_CompHatcher_Hatch_Patch
    {
      
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var generatePawn = AccessTools.Method(typeof(PawnGenerator), nameof(PawnGenerator.GeneratePawn), new[] { typeof(PawnGenerationRequest) });
            var moveAttributes = AccessTools.Method(typeof(VEF_Monsters_CompHatcher_Hatch_Patch), nameof(MoveAttributes));

            foreach (var instruction in instructions)
            {
                yield return instruction;

                if (instruction.Calls(generatePawn))
                {
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return CodeInstruction.LoadArgument(0);
                    yield return new CodeInstruction(OpCodes.Call, moveAttributes);
                }
            }
        }

        private static void MoveAttributes(Pawn pawn, CompHatcher hatcher)
        {
            if (pawn == null)
                return;

            var eggComp = hatcher.parent.MonsterAttributes;
            var pawnComp = pawn.MonsterAttributes;

            if (eggComp == null || pawnComp == null)
                return;

            // Remove and readd attributes from the egg to the new pawn
            foreach (MonsterAttributeDef attribute in pawnComp.attributes)
            {
                MonsterAttributeUtility.RemoveAttribute(pawnComp, attribute);
            }

            foreach (MonsterAttributeDef attribute in eggComp.attributes)
            {
                MonsterAttributeUtility.AddAttribute(pawnComp, attribute);

            }

            return;
        }
    }
}

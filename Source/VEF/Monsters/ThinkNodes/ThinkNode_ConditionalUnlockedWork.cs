using Verse;
using Verse.AI;
using RimWorld;
namespace VEF.Monsters
{
    public class ThinkNode_ConditionalUnlockedWork : ThinkNode_Conditional
    {
        protected override bool Satisfied(Pawn pawn)
        {
            CompMonsterWithAttributes comp = pawn.MonsterAttributes;

            return comp != null && pawn.Faction == Faction.OfPlayerSilentFail && (comp.unlockedWorkTypeCounts.Count > 0 || comp.unlockedWorkGiverCounts.Count > 0);
        }
    }
}
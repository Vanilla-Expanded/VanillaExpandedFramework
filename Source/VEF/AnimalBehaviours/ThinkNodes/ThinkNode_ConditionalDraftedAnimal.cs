using Verse;
using Verse.AI;
using RimWorld;
namespace VEF.AnimalBehaviours
{
    public class ThinkNode_ConditionalDraftedAnimal : ThinkNode_Conditional
    {
        protected override bool Satisfied(Pawn pawn)
        {
           
            return pawn.Drafted;
        }
    }
}
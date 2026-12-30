using RimWorld;
using System;
using System.Collections.Generic;
using System.Text;

namespace VEF.AnimalBehaviours
{
    public class CompAbilityEffect_GiveHediffTrainableLocked: CompAbilityEffect_GiveHediff
    {
        public new CompProperties_AbilityGiveHediffTrainableLocked Props => (CompProperties_AbilityGiveHediffTrainableLocked)props;

        public override bool ShouldHideGizmo => !parent.pawn.training.HasLearned(Props.lockingTrainable);
    }
}

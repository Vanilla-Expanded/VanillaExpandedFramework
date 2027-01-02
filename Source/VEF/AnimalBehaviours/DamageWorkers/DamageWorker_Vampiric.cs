using System;
using System.Linq;
using Verse;

namespace VEF.AnimalBehaviours
{
    public class DamageWorker_Vampiric : DamageWorker_Stab
    {
        protected override void ApplySpecialEffectsToPart(Pawn pawn, float totalDamage, DamageInfo dinfo, DamageWorker.DamageResult result)
        {
            base.ApplySpecialEffectsToPart(pawn, totalDamage, dinfo, result);
            Pawn attacker = dinfo.Instigator as Pawn;
            if (attacker != null)
            {
                if (attacker.health != null)
                {
                    if (Utils.GetInjuriesTendable(attacker.health.hediffSet.hediffs) != null && Utils.GetInjuriesTendable(attacker.health.hediffSet.hediffs).Count() > 0)
                    {
                        foreach (Hediff_Injury injury in Utils.GetInjuriesTendable(attacker.health.hediffSet.hediffs))
                        {
                            injury.Severity -= 15f;
                            break;
                        }
                    }
                }
            }
        }
    }
}

using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VEF.AestheticScaling;
using Verse;
using Verse.Noise;
using Verse.Sound;

namespace VEF.Monsters
{
    public class HediffComp_SpawnMoreMonsters : HediffComp
    {

        public HediffCompProperties_SpawnMoreMonsters Props
        {
            get
            {
                return (HediffCompProperties_SpawnMoreMonsters)this.props;
            }
        }

        private bool summonOnce = true;

        public override void CompExposeData()
        {
            Scribe_Values.Look<bool>(ref this.summonOnce, "summonOnce", true, false);

        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            //SummonOnce guarantees it only happens once when the animal spawns
            if (summonOnce)
            {
                if (this.parent.pawn.Map != null)
                {
                    CompMonsterWithAttributes comp = this.parent.pawn.MonsterAttributes;
                    int numToSpawn = Props.monsterAmount.RandomInRange;
                    for (int i = 0; i < numToSpawn; i++)
                    {
                        Pawn summon = PawnGenerator.GeneratePawn(this.parent.pawn.kindDef, this.parent.pawn.Faction);
                        CompMonsterWithAttributes summonComp = summon.MonsterAttributes;
                        summonComp.attributes.AddRange(comp.attributes.Where(x => !x.summonsAdditionalMonsters && x.category != InternalDefOf.VQEMH_Body).ToList());
                        summonComp.attributesGenerated = true;
                        GenSpawn.Spawn(summon, CellFinder.StandableCellNear(this.parent.pawn.Position, this.parent.pawn.Map, 4f), this.parent.pawn.Map);
                        MonsterAttributeUtility.PostPawnSpawn(summon);
                        summon.ScalingData();
                      
                    }

                    summonOnce = false;
                }
            }
        }


    }
}

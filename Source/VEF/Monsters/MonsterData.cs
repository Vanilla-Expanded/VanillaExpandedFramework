using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using VEF.AestheticScaling;
using Verse;

namespace VEF.Monsters
{
    public class MonsterData : IExposable
    {
        public PawnKindDef kind;
        public Gender gender;
        public List<MonsterAttributeDef> attributes;
        public Color leatherColor = Color.white;
        public string name;
        public string description;

        public string Label => name ?? kind.LabelCap;

        public MonsterData()
        {
        }

        public MonsterData(PawnKindDef kind, int powerLevelBudget)
        {
            this.kind = kind;
            var race = kind.RaceProps;
            if (kind.fixedGender.HasValue)
            {
                gender = kind.fixedGender.Value;
            }
            else if (race.hasGenders)
            {
                gender = race.forceGender != Gender.None ? race.forceGender : Rand.Bool ? Gender.Male : Gender.Female;
            }

            var props = kind.race.GetCompProperties<CompProperties_MonsterWithAttributes>();
            attributes = MonsterAttributeUtility.RollAttributes(props, powerLevelBudget, new List<MonsterAttributeDef>());

            var leather = attributes.FirstOrDefault(x => x.category == InternalDefOf.VQEMH_Leather);
            if (leather is not null && !leather.colorOverrides.NullOrEmpty())
            {
                leatherColor = leather.colorOverrides.RandomElement().ToColor;
            }

            if (props.useProceduralDescription)
            {
                name = MonsterNameUtility.ChooseName(props, attributes);
            }
            description = MonsterDescriptionUtility.GenerateDescription(props, attributes, Label);
        }

        public Pawn GeneratePawn(Faction faction, PlanetTile tile)
        {
            var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, faction, tile: tile, forceGenerateNewPawn: true,
                canGeneratePawnRelations: false, fixedGender: gender));
            pawn.MonsterAttributes.ApplyData(this);
            pawn.ScalingData();
            return pawn;
        }

        public void ExposeData()
        {
            Scribe_Defs.Look(ref kind, "kind");
            Scribe_Values.Look(ref gender, "gender");
            Scribe_Collections.Look(ref attributes, "attributes", LookMode.Def);
            Scribe_Values.Look(ref leatherColor, "leatherColor", Color.white);
            Scribe_Values.Look(ref name, "name");
            Scribe_Values.Look(ref description, "description");
        }
    }
}

using RimWorld;
using Verse;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VEF.Monsters
{
    public class CompProperties_MonsterWithAttributes : CompProperties
    {
        public MonsterAttributeDef forcedBodyAttribute;

        public List<MonsterAttributeDef> forcedAttributes = new List<MonsterAttributeDef>();

        public List<string> partsPacks;

        public int maxAmountOfAttributes = 12;

        public IntRange powerLevelBudget = new IntRange(0, 30);

        public bool goManhunterOnSpawn = true;

        public int headAmount = 1;

        public int tailAmount = 1;

        public int attachmentAmount = 1;

        public int essentialAttachmentAmount = 1;

        public float chanceForWings = 0.5f;

        public string attributeName = "VQEMH_MonsterAttributes";

        public string attributeDesc = "VQEMH_MonsterAttributes_Desc";

        public string tabLabel = "VQEMH_TabMonster";

        public string budgetPointsName = "VQEMH_PowerLevel";

        public string budgetPointsDescription = "VQEMH_PowerLevelDesc";

        public string budgetPointsDescriptionLong = "VQEMH_PowerLevelDesc_Complete";

        public ThingDef customCastBubble;

        public RulePackDef nameMaker;
        public RulePackDef descriptionMaker;
        public RulePackDef descriptionMaker_Observations;
        public bool useProceduralDescription = true;

        public string powerLevelTexturePath = "UI/Attributes/Stat_PowerLevel";

        [Unsaved(false)]
        public CachedTexture powerLevelTexture;

        public string attributeBGTexturePath = "UI/Attributes/AttributeBackground";

        [Unsaved(false)]
        public CachedTexture attributeBGTexture;

        //This field is only used by VQE Monster Hunt
        public bool canTurnIntoTrophy = false;

        public override void ResolveReferences(ThingDef parentDef)
        {
            base.ResolveReferences(parentDef);
            powerLevelTexture = new CachedTexture(powerLevelTexturePath);
            attributeBGTexture = new CachedTexture(attributeBGTexturePath);
        }

        public CompProperties_MonsterWithAttributes()
        {
            compClass = typeof(CompMonsterWithAttributes);
        }
    }
}

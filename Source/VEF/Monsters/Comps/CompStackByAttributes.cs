using RimWorld;
using Verse;


namespace VEF.Monsters
{
    public class CompStackByAttributes : ThingComp
    {



        public override bool AllowStackWith(Thing other)
        {
            if (this.parent?.MonsterAttributes is not CompMonsterWithAttributes compThisEgg) { return base.AllowStackWith(other); }

            if (other?.MonsterAttributes is not CompMonsterWithAttributes compOtherEgg) { return base.AllowStackWith(other); }

            bool same = true;

            if (compThisEgg.attributes.Count != compOtherEgg.attributes.Count)
            {
                same = false;
            }
            else
            {
                foreach (var item in compThisEgg.attributes)
                {
                    if (!compOtherEgg.attributes.Contains(item))
                    {
                        same = false;
                        break;
                    }
                }
            }
            return base.AllowStackWith(other) && same;
        }



    }
}

using RimWorld;
using UnityEngine;

namespace VEF.Monsters
{
    public class Mote_MonsterCastBubble : MoteBubble
    {
        public CompAbilityEffect_MonsterTelegraph owner;

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (owner != null && owner.Active)
                base.DrawAt(drawLoc, flip);
        }

        protected override void TimeInterval(float deltaTime)
        {
            if (owner == null || !owner.Active)
                Destroy();
            else
                base.TimeInterval(deltaTime);
        }
    }
}

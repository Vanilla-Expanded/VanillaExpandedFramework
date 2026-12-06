using System.Collections.Generic;
using Verse;

namespace VEF.AnimalBehaviours

{
    public class DeathActionProperties_SpawnItemsAndFilth : DeathActionProperties
    {
        public float dropChance = 1f;
        public bool isRandom = false;
        public List<ThingDefCountClass> items = new List<ThingDefCountClass>();
        public bool makeFilth = true;
        public ThingDef filthCreated;
        public IntRange filthCountRange;
        public SoundDef sound;
        public bool doExplosion = false;

        public float babyExplosionRadius = 1.9f;
        public float juvenileExplosionRadius = 2.9f;
        public float adultExplosionRadius = 4.9f;

        public DamageDef damageDef;

        public int damAmount = -1;
        public int armorPenetration = 0;
        public SoundDef explosionSound = null;

        public DeathActionProperties_SpawnItemsAndFilth()
        {
            workerClass = typeof(DeathActionWorker_SpawnItemsAndFilth);
        }


    }
}
using HarmonyLib;
using RimWorld;
using System;
using System.Xml.Linq;
using Verse;

namespace VEF.Monsters
{
    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures
    public static class VEF_Monsters_LifeStageUtility_GetNearestLifestageSound_Patch
    {

        public enum MonsterSoundType
        {
            Wounded,
            Death,
            Angry,
            Call
        }

        public static void Postfix(Pawn pawn, Func<LifeStageAge, SoundDef> getter, ref SoundDef def, ref float pitch, ref float volume)
        {
            if (pawn?.MonsterAttributes is not CompMonsterWithAttributes comp)
                return;

            int num = pawn.ageTracker.CurLifeStageIndex;
            LifeStageAge lifeStage = pawn.RaceProps.lifeStageAges[num];
            SoundDef originalSound = getter(lifeStage);

            //Behold! A ternary monstrosity
            MonsterSoundType? soundType = originalSound == lifeStage.soundWounded
            ? MonsterSoundType.Wounded : originalSound == lifeStage.soundDeath
            ? MonsterSoundType.Death : originalSound == lifeStage.soundAngry
            ? MonsterSoundType.Angry : originalSound == lifeStage.soundCall
            ? MonsterSoundType.Call : null;

            if (!soundType.HasValue)
            {
                return;
            }

            SoundDef overrideSound = GetSoundOverride(comp, soundType.Value);

            if (overrideSound != null)
            {
                def = overrideSound;
            }

        }

        public static SoundDef GetSoundOverride(CompMonsterWithAttributes comp, MonsterSoundType soundType)
        {
            foreach (MonsterAttributeDef attribute in comp.attributes)
            {
                SoundDef sound = soundType switch
                {
                    MonsterSoundType.Wounded => attribute.soundWounded,
                    MonsterSoundType.Death => attribute.soundDeath,
                    MonsterSoundType.Angry => attribute.soundAngry,
                    MonsterSoundType.Call => attribute.soundCall,
                    _ => null
                };

                if (sound != null)
                {
                    return sound;
                }
            }
            return null;
        }
    }
}
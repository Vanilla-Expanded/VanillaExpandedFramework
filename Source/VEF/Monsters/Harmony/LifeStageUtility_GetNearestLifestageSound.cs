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

            SoundDef overrideSound = GetSoundOverride(comp, soundType.Value,pawn.gender == Gender.Female);

            if (overrideSound != null)
            {
                def = overrideSound;
            }

        }

        public static SoundDef GetSoundOverride(CompMonsterWithAttributes comp, MonsterSoundType soundType, bool isFemale)
        {
            foreach (MonsterAttributeDef attribute in comp.attributes)
            {
                SoundDef sound = soundType switch
                {
                    MonsterSoundType.Wounded => isFemale ? attribute.soundWoundedFemale ?? attribute.soundWounded : attribute.soundWounded,
                    MonsterSoundType.Death => isFemale ? attribute.soundDeathFemale ?? attribute.soundDeath : attribute.soundDeath,
                    MonsterSoundType.Angry => isFemale ? attribute.soundAngryFemale ?? attribute.soundAngry : attribute.soundAngry,
                    MonsterSoundType.Call => isFemale ? attribute.soundCallFemale ?? attribute.soundCall : attribute.soundCall,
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
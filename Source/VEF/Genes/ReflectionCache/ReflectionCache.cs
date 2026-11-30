using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using Verse;
using static RimWorld.FleshTypeDef;


namespace VEF.Genes
{
    public class ReflectionCache 
    {
        public static readonly AccessTools.FieldRef<FleshTypeDef,List<ResolvedWound>> woundsResolved =
           AccessTools.FieldRefAccess<FleshTypeDef,List<ResolvedWound>>(AccessTools.Field(typeof(FleshTypeDef), "woundsResolved"));

        public static readonly Action<Pawn_GeneTracker> checkForOverrides = (Action < Pawn_GeneTracker > )Delegate.CreateDelegate(typeof(Action<Pawn_GeneTracker>),
            AccessTools.Method(typeof(Pawn_GeneTracker), "CheckForOverrides"));

		public static readonly AccessTools.FieldRef<Pawn_TraderTracker, Pawn> traderPawn = AccessTools.FieldRefAccess<Pawn_TraderTracker, Pawn>(AccessTools.Field(typeof(Pawn_TraderTracker), "pawn"));

		public static readonly Func<Pawn_TraderTracker, Thing, bool> traderReachableForTrade = (Func<Pawn_TraderTracker, Thing, bool>)Delegate.CreateDelegate(typeof(Func<Pawn_TraderTracker, Thing, bool>), null, AccessTools.Method(typeof(Pawn_TraderTracker), "ReachableForTrade"));
    }
}

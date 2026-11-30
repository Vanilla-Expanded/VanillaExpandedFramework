using Verse;

namespace VEF.AestheticScaling
{
	public static class PawnDataCache
	{
		private static readonly CachedPawnData defaultData = new(null) { computed = true };

		public static CachedPawnData GetPawnDataCache(Pawn pawn, bool forceRefresh = false, bool canRefresh = true)
		{
			if (pawn is null) return defaultData;
			if (forceRefresh && canRefresh && UnityData.IsInMainThread)
			{
				var data = pawn.ScalingDataField();
				data.RegenerateCache();
				return data;
			}
			return canRefresh ? pawn.ScalingData() : pawn.ScalingDataField();
		}

		public static CachedPawnData GetCacheUltraSpeed(Pawn pawn, bool canRefresh = true) => GetPawnDataCache(pawn, canRefresh: canRefresh);
	}
}

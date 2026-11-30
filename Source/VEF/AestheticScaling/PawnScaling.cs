using Verse;
using Waylith.Injection;

namespace VEF.AestheticScaling
{
	public static class PawnScaling
	{
		[InjectedField(Initializer = nameof(Create))]
		public static extern ref CachedPawnData ScalingData(this Pawn pawn);

		private static CachedPawnData Create(Pawn pawn) => new(pawn);

		public static CachedPawnData ComputedScalingData(this Pawn pawn)
		{
			var data = pawn.ScalingData();
			if (data.computed is false)
			{
				data.RegenerateCache();
			}
			return data;
		}
	}
}

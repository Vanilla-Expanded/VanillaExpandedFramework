using Verse;
using Waylith.Injection;
using System.Runtime.CompilerServices;

namespace VEF.AestheticScaling
{
	public static class PawnScaling
	{
		[InjectedField(Initializer = nameof(Create))]
		public static extern ref CachedPawnData ScalingDataField(this Pawn pawn);

		private static CachedPawnData Create(Pawn pawn) => new(pawn);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ref CachedPawnData ScalingData(this Pawn pawn)
		{
			ref var data = ref pawn.ScalingDataField();
			if (data.computed is false && UnityData.IsInMainThread)
			{
				data.RegenerateCache();
			}
			return ref data;
		}
	}
}

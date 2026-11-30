using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace VEF.Apparels
{
	public class PawnPreviewRenderer
	{
		private static readonly Color DisplayBGColor = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, 15);

		private readonly RenderTexture[] textures = new RenderTexture[4];

		public void DoDisplay(Rect rect, Pawn pawn, Rot4 rotation, bool stylingStation = false)
		{
			Widgets.DrawBox(rect, 1, Texture2D.whiteTexture);
			Widgets.DrawBoxSolid(rect, DisplayBGColor);
			rect = rect.ContractedBy(3f);
			var pawnTexture = GetPawnTexture(pawn, rect.size, rotation, stylingStation: stylingStation);
			GUI.DrawTexture(rect, pawnTexture);
		}

		public void Dispose()
		{
			for (var i = 0; i < textures.Length; i++)
			{
				if (textures[i] != null)
				{
					textures[i].Release();
					Object.Destroy(textures[i]);
					textures[i] = null;
				}
			}
		}

		private RenderTexture GetPawnTexture(Pawn pawn, Vector2 size, Rot4 rotation, Vector3 cameraOffset = default, float cameraZoom = 1f, bool supersample = true, bool compensateForUIScale = true, bool renderHeadgear = true, bool renderClothes = true, Dictionary<Apparel, Color> overrideApparelColors = null, Color? overrideHairColor = null, bool stylingStation = false)
		{
			if (supersample)
			{
				size *= 1.25f;
			}
			if (compensateForUIScale)
			{
				size *= Prefs.UIScale;
			}
			var angle = 0f;
			Vector3 positionOffset = default;
			if (pawn.DeadOrDowned)
			{
				angle = 85f;
				positionOffset.x -= 0.18f;
				positionOffset.z -= 0.18f;
			}
			var renderTexture = NewRenderTexture(size, rotation);
			Find.PawnCacheRenderer.RenderPawn(pawn, renderTexture, cameraOffset, cameraZoom, angle, rotation,
				pawn.health.hediffSet.HasHead, renderHeadgear, renderClothes, portrait: false, positionOffset, overrideApparelColors, overrideHairColor, stylingStation);
			return renderTexture;
		}

		private RenderTexture NewRenderTexture(Vector2 size, Rot4 rotation)
		{
			ref var pawnTexture = ref textures[rotation.AsInt];
			if (pawnTexture is null)
			{
				pawnTexture = new RenderTexture((int)size.x, (int)size.y, 24)
				{
					name = "Portrait",
					useMipMap = false,
					filterMode = FilterMode.Bilinear
				};
			}
			return pawnTexture;
		}
	}
}

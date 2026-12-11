using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace VEF.Monsters
{
    public class PawnRenderNodeWorker_MonsterGraphics_Offset : PawnRenderNodeWorker
    {
        public MonsterAttributeDef GetAttribute(PawnDrawParms parms)
        {
            CompMonsterWithAttributes comp = parms.pawn.MonsterAttributes;
            return comp.attributes.FirstOrFallback(x => x.category == InternalDefOf.VQEMH_Body);
        }

        public DrawData GetAttachmentDrawData(PawnRenderNode_MonsterGraphics node, PawnDrawParms parms)
        {
            MonsterAttributeDef attribute = GetAttribute(parms);

            if (attribute == null)
                return null;

            List<DrawData> points = node.Props.category switch
            {
                var category when category == InternalDefOf.VQEMH_Head => attribute.headAttachmentPoints,
                var category when category == InternalDefOf.VQEMH_Tail => attribute.tailAttachmentPoints,
                var category when category == InternalDefOf.VQEMH_Attachment => attribute.genericAttachmentPoints,
                var category when category == InternalDefOf.VQEMH_EssentialAttachment => attribute.genericAttachmentPoints,
                var category when category == InternalDefOf.VQEMH_Wings => attribute.wingAttachmentPoints,
                _ => null
            };

            int index = node.Props.partIndex - 1;

            return points != null && index >= 0 && index < points.Count
                ? points[index]
                : null;
        }

        public override Vector3 OffsetFor(PawnRenderNode node, PawnDrawParms parms, out Vector3 pivot)
        {
            pivot = PivotFor(node, parms);

            PawnRenderNode_MonsterGraphics monsternode = (PawnRenderNode_MonsterGraphics)node;
            DrawData drawData = GetAttachmentDrawData(monsternode, parms);

            if (drawData == null)
            {
                return Vector3.zero;
            }

            Vector3 vector = drawData.OffsetForRot(parms.facing);

            if (drawData.scaleOffsetByBodySize)
            {
                vector *= ConversionRatio(parms.pawn);
            }

            return vector;
        }

        public override Quaternion RotationFor(PawnRenderNode node, PawnDrawParms parms)
        {
            PawnRenderNode_MonsterGraphics monsternode = (PawnRenderNode_MonsterGraphics)node;
            DrawData drawData = GetAttachmentDrawData(monsternode, parms);

            float angle = node.DebugAngleOffset;

            if (drawData != null)
            {
                angle += drawData.RotationOffsetForRot(parms.facing);
            }

            if (!parms.flags.FlagSet(PawnRenderFlags.Portrait)
                && node.TryGetAnimationRotation(parms, out float animationRotation))
            {
                angle += animationRotation;
            }

            if (node.FlipGraphic(parms))
            {
                angle *= -1f;
            }

            return Quaternion.AngleAxis(angle, Vector3.up);
        }

        public float ConversionRatio(Pawn pawn)
        {
            return pawn.ageTracker.CurKindLifeStage.bodyGraphicData.drawSize.x
                / pawn.kindDef.lifeStages.Last().bodyGraphicData.drawSize.x;
        }
    }
}
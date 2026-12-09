using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VEF.AestheticScaling;
using VEF.AnimalBehaviours;
using Verse;

namespace VEF.Monsters
{

    public enum GraphicOutlineType
    {
        Outline,
        Main
    }

    public class PawnRenderNode_MonsterGraphics : PawnRenderNode_AnimalPart
    {
        public new PawnRenderNodeProperties_MonsterGraphics Props => (PawnRenderNodeProperties_MonsterGraphics)props;

        public string cachedTexPath;

        public float cachedScale = 0;

        public Color cachedColor = Color.white;

        public ShaderTypeDef cachedShader;

        public MonsterAttributeDef cachedAttribute;

        public string PartGraphic(Pawn pawn)
        {
            if (cachedTexPath.NullOrEmpty())
            {
                CompMonsterWithAttributes comp = pawn.MonsterAttributes;
                MonsterAttributeDef attribute;

                List<MonsterAttributeDef> attributes = comp.attributes.Where(x => x.category == Props.category).ToList();
                if (attributes.Count > 0)
                {
                    attribute = attributes[Props.partIndex - 1];
                }
                else attribute = null;

                if (attribute != null)
                {
                    cachedAttribute = attribute;
                    if (Props.graphicType == GraphicOutlineType.Outline)
                    {
                        cachedTexPath = pawn.gender == Gender.Female && !attribute.femaleOutlinePath.NullOrEmpty()
                            ? attribute.femaleOutlinePath
                            : attribute.outlinePath;
                    }
                    else
                    {
                        cachedTexPath = pawn.gender == Gender.Female && !attribute.femaleTexturePath.NullOrEmpty()
                            ? attribute.femaleTexturePath
                            : attribute.texturePath;
                    }

                    if (attribute.shaderOverride != null)
                    {
                        cachedShader = attribute.shaderOverride;
                    }
                }
            }

            if (cachedTexPath.NullOrEmpty())
            {
                cachedTexPath = "Invalid";
            }

            return cachedTexPath;
        }

        public float PartScale(Pawn pawn)
        {
            if (cachedScale == 0)
            {
                CompMonsterWithAttributes comp = pawn.MonsterAttributes;
                if (Props.category == InternalDefOf.VQEMH_Head)
                {
                    return comp.attributes.Where(x => x.category == InternalDefOf.VQEMH_Body).Select(x => x.headAttachmentScale).FirstOrDefault();
                }
                if (Props.category == InternalDefOf.VQEMH_Tail)
                {
                    return comp.attributes.Where(x => x.category == InternalDefOf.VQEMH_Body).Select(x => x.tailAttachmentScale).FirstOrDefault();
                }
                if (Props.category == InternalDefOf.VQEMH_Attachment)
                {
                    return comp.attributes.Where(x => x.category == InternalDefOf.VQEMH_Attachment).Select(x => x.genericAttachmentScale).FirstOrDefault();
                }
                if (Props.category == InternalDefOf.VQEMH_EssentialAttachment)
                {
                    return comp.attributes.Where(x => x.category == InternalDefOf.VQEMH_EssentialAttachment).Select(x => x.genericAttachmentScale).FirstOrDefault();
                }
                if (Props.category == InternalDefOf.VQEMH_Wings)
                {
                    return comp.attributes.Where(x => x.category == InternalDefOf.VQEMH_Wings).Select(x => x.wingAttachmentScale).FirstOrDefault();
                }
            }
            if (cachedScale == 0)
            {
                cachedScale = 1;
            }
            return cachedScale;
        }

        public Color PartColor(Pawn pawn)
        {
            if (!cachedAttribute.neverTint)
            {
                CompMonsterWithAttributes comp = pawn.MonsterAttributes;

                if (comp.cachedLeatherColor == Color.white)
                {
                    MonsterAttributeDef leather = comp.attributes.FirstOrDefault(x => x.category == InternalDefOf.VQEMH_Leather);

                    if (leather != null && leather.colorOverrides != null && leather.colorOverrides.Count > 0)
                    {
                        comp.cachedLeatherColor = leather.colorOverrides.RandomElement().ToColor;
                    }
                }

                return comp.cachedLeatherColor;
            }

            return Color.white;
        }

        public PawnRenderNode_MonsterGraphics(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
           : base(pawn, props, tree)
        {
        }

        public override Graphic GraphicFor(Pawn pawn)
        {
            string partGraphic = PartGraphic(pawn);
            if (partGraphic == "Invalid") { return null; }

            PawnKindLifeStage curKindLifeStage = pawn.ageTracker.CurKindLifeStage;
            Graphic OGgraphic = pawn.ageTracker.CurKindLifeStage.bodyGraphicData.Graphic;
            float extraOutlineScale = Props.tagDef == InternalDefOf.Body ? pawn.ScalingData().bodyRenderSize : 1;

            Graphic graphic = GraphicDatabase.Get<Graphic_Multi>(partGraphic, cachedShader != null ? cachedShader.Shader : OGgraphic.Shader, PartScale(pawn) * OGgraphic.drawSize * extraOutlineScale, PartColor(pawn));
            if ((pawn.Dead || (pawn.IsMutant && pawn.mutant.Def.useCorpseGraphics)) && curKindLifeStage.corpseGraphicData != null)
            {
                graphic = ((pawn.gender == Gender.Female && curKindLifeStage.femaleCorpseGraphicData != null) ? curKindLifeStage.femaleCorpseGraphicData.Graphic.GetColoredVersion(curKindLifeStage.femaleCorpseGraphicData.Graphic.Shader, graphic.Color, graphic.ColorTwo) : curKindLifeStage.corpseGraphicData.Graphic.GetColoredVersion(curKindLifeStage.corpseGraphicData.Graphic.Shader, graphic.Color, graphic.ColorTwo));
            }
            switch (pawn.Drawer.renderer.CurRotDrawMode)
            {
                case RotDrawMode.Fresh:
                    if (ModsConfig.AnomalyActive && pawn.IsMutant && pawn.mutant.HasTurned)
                    {
                        return graphic.GetColoredVersion(ShaderDatabase.Cutout, MutantUtility.GetMutantSkinColor(pawn, graphic.Color), MutantUtility.GetMutantSkinColor(pawn, graphic.ColorTwo));
                    }
                    return graphic;
                case RotDrawMode.Rotting:
                    return graphic.GetColoredVersion(ShaderDatabase.Cutout, PawnRenderUtility.GetRottenColor(graphic.Color), PawnRenderUtility.GetRottenColor(graphic.ColorTwo));
                case RotDrawMode.Dessicated:
                    if (curKindLifeStage.dessicatedBodyGraphicData != null)
                    {
                        Graphic graphic2;
                        if (pawn.RaceProps.FleshType != FleshTypeDefOf.Insectoid)
                        {
                            graphic2 = ((pawn.gender == Gender.Female && curKindLifeStage.femaleDessicatedBodyGraphicData != null) ? curKindLifeStage.femaleDessicatedBodyGraphicData.GraphicColoredFor(pawn) : curKindLifeStage.dessicatedBodyGraphicData.GraphicColoredFor(pawn));
                        }
                        else
                        {
                            Color dessicatedColorInsect = PawnRenderUtility.DessicatedColorInsect;
                            graphic2 = ((pawn.gender == Gender.Female && curKindLifeStage.femaleDessicatedBodyGraphicData != null) ? curKindLifeStage.femaleDessicatedBodyGraphicData.Graphic.GetColoredVersion(ShaderDatabase.Cutout, dessicatedColorInsect, dessicatedColorInsect) : curKindLifeStage.dessicatedBodyGraphicData.Graphic.GetColoredVersion(ShaderDatabase.Cutout, dessicatedColorInsect, dessicatedColorInsect));
                        }
                        if (pawn.IsMutant)
                        {
                            graphic2.ShadowGraphic = graphic.ShadowGraphic;
                        }

                        return graphic2;
                    }
                    break;
            }

            return base.GraphicFor(pawn);
        }
    }
}

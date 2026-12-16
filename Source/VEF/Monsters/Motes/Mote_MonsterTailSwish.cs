using UnityEngine;
using Verse;

namespace VEF.Monsters
{
    public class Mote_MonsterTailSwish : Mote
    {
        public const int FrameCount = 8;
        public const float FramesPerSecond = 20f;
        private Mesh mesh;
        private MaterialPropertyBlock propertyBlock;
        private int lastFrame = -1;
        private readonly Vector2[] frameUVs = new Vector2[4];

        public static Vector4 FrameTransform(int frame)
        {
            frame = Mathf.Clamp(frame, 0, FrameCount - 1);
            return new Vector4(0.25f, 0.5f, (frame % 4) * 0.25f, (1 - frame / 4) * 0.5f);
        }

        public static void SetFrameUVs(int frame, Vector2[] uvs)
        {
            var rect = FrameTransform(frame);
            uvs[0] = new Vector2(rect.z, rect.w);
            uvs[1] = new Vector2(rect.z, rect.w + rect.y);
            uvs[2] = new Vector2(rect.z + rect.x, rect.w + rect.y);
            uvs[3] = new Vector2(rect.z + rect.x, rect.w);
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (Find.UIRoot.HideMotes)
                return;
            mesh ??= MeshMakerPlanes.NewPlaneMesh(new Vector2(linearScale.x*def.graphicData.drawSize.x, linearScale.z * def.graphicData.drawSize.y), false, false, false);
            propertyBlock ??= new MaterialPropertyBlock();
            int frame = Mathf.Clamp(Mathf.FloorToInt(AgeSecs * FramesPerSecond), 0, FrameCount - 1);
            if (frame != lastFrame)
            {
                SetFrameUVs(frame, frameUVs);
                mesh.uv = frameUVs;
                lastFrame = frame;
            }
            propertyBlock.SetFloat("_GameSeconds", AgeSecs);
            propertyBlock.SetFloat("_RandomPerObject", offsetRandom * 0.01f);
            var color = instanceColor;
            color.a *= Alpha;
            propertyBlock.SetColor(ShaderPropertyIDs.Color, color);
            exactPosition.y = def.altitudeLayer.AltitudeFor();
            UnityEngine.Graphics.DrawMesh(mesh, exactPosition, Quaternion.AngleAxis(exactRotation, Vector3.up), Graphic.MatSingle, 0, null, 0, propertyBlock);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            ReleaseMesh();
            base.DeSpawn(mode);
        }

        public override void Notify_MyMapRemoved()
        {
            ReleaseMesh();
            base.Notify_MyMapRemoved();
        }

        private void ReleaseMesh()
        {
            if (mesh != null) Object.Destroy(mesh);
            mesh = null;
            lastFrame = -1;
        }
    }
}

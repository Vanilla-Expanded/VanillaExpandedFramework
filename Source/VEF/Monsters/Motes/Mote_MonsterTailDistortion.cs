using System.Collections.Generic;
using UnityEngine;
using Verse;


namespace VEF.Monsters
{
    public class Mote_MonsterTailDistortion : Mote
    {
        private const int Segments = 24;
        public float maxRadius = 4f;
        public float arcAngle = 90f;
        private Mesh mesh;
        private Vector3[] directions;
        private readonly List<Vector3> vertices = new List<Vector3>(Segments + 2);
        private MaterialPropertyBlock propertyBlock;

        public static Vector3[] SectorDirections(float angle, float arc, int segments)
        {
            segments = Mathf.Max(1, segments);
            var points = new Vector3[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float radians = (angle - arc * 0.5f + arc * i / segments) * Mathf.Deg2Rad;
                points[i] = new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
            }
            return points;
        }

        public static float WaveRadius(float age, float lifespan, float radius)
        {

            return Mathf.Lerp(0.2f, radius / 0.85f, Mathf.Clamp01(age / Mathf.Max(0.001f, lifespan)));
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (Find.UIRoot.HideMotes)
                return;
            var drawMesh = mesh ?? InitializeMesh();
            float radius = WaveRadius(AgeSecs, def.mote.Lifespan, maxRadius);
            vertices.Clear();
            vertices.Add(Vector3.zero);
            foreach (var direction in directions)
                vertices.Add(direction * radius);
            drawMesh.SetVertices(vertices);
            drawMesh.RecalculateBounds();

            propertyBlock ??= new MaterialPropertyBlock();
            var color = instanceColor;
            color.a *= Alpha;
            propertyBlock.SetColor(ShaderPropertyIDs.Color, color);
            propertyBlock.SetFloat(ShaderPropertyIDs.AgeSecs, AgeSecs);
            exactPosition.y = def.altitudeLayer.AltitudeFor();
            UnityEngine.Graphics.DrawMesh(drawMesh, exactPosition, Quaternion.identity, Graphic.MatSingle, 0, null, 0, propertyBlock);
        }

        private Mesh InitializeMesh()
        {
            directions = SectorDirections(exactRotation, arcAngle, Segments);
            var uvs = new List<Vector2>(Segments + 2) { new Vector2(0.5f, 0.5f) };
            var triangles = new int[Segments * 3];
            vertices.Clear();
            vertices.Add(Vector3.zero);
            foreach (var direction in directions)
            {
                vertices.Add(direction);
                uvs.Add(new Vector2(0.5f + direction.x * 0.5f, 0.5f + direction.z * 0.5f));
            }
            for (int i = 0; i < Segments; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
            mesh = new Mesh { name = "Monster outward distortion" };
            mesh.MarkDynamic();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            return mesh;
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
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.EditorTools
{
    internal sealed class SanctuaryMasonry
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<int>[] triangles = { new List<int>(), new List<int>(), new List<int>() };
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, int material)
        {
            int index = vertices.Count;
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            foreach (Vector3 p in new[] { a, b, c })
            {
                vertices.Add(p);
                uv.Add(Mathf.Abs(normal.y) > 0.7f ? new Vector2(p.x, p.z) : Mathf.Abs(normal.x) > 0.7f ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
            }
            triangles[material].AddRange(new[] { index, index + 1, index + 2 });
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int material)
        { Triangle(a, b, c, material); Triangle(a, c, d, material); }

        public void Block(Vector3 center, Vector3 size, Quaternion rotation, int material = 0)
        {
            float bevel = Mathf.Min(0.075f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.18f);
            Vector3[] points = new Vector3[32];
            for (int ring = 0; ring < 4; ring++)
            {
                bool cap = ring == 0 || ring == 3;
                float x = size.x / 2f - (cap ? bevel : 0f), z = size.z / 2f - (cap ? bevel : 0f);
                float y = ring == 0 ? -size.y / 2f : ring == 1 ? -size.y / 2f + bevel : ring == 2 ? size.y / 2f - bevel : size.y / 2f;
                float cut = cap ? bevel * 0.4f : bevel;
                Vector2[] outline = { new Vector2(-x + cut,-z), new Vector2(x-cut,-z), new Vector2(x,-z+cut), new Vector2(x,z-cut),
                    new Vector2(x-cut,z), new Vector2(-x+cut,z), new Vector2(-x,z-cut), new Vector2(-x,-z+cut) };
                for (int i = 0; i < 8; i++) points[ring * 8 + i] = center + rotation * new Vector3(outline[i].x, y, outline[i].y);
            }
            for (int ring = 0; ring < 3; ring++) for (int i = 0; i < 8; i++)
                Quad(points[ring*8+i], points[(ring+1)*8+i], points[(ring+1)*8+(i+1)%8], points[ring*8+(i+1)%8], material);
            for (int i = 0; i < 8; i++)
            {
                Triangle(center + rotation * (Vector3.down * size.y / 2f), points[i], points[(i+1)%8], material);
                Triangle(center + rotation * (Vector3.up * size.y / 2f), points[24+(i+1)%8], points[24+i], material);
            }
        }
        public void Arch(Vector3 center, float inner, float outer, float depth, int pieces)
        {
            for (int i = 0; i < pieces; i++)
            {
                float a = i * Mathf.PI / pieces + 0.012f, b = (i+1) * Mathf.PI / pieces - 0.012f;
                Vector3[] p = new Vector3[8];
                for (int side = 0; side < 2; side++) for (int corner = 0; corner < 4; corner++)
                {
                    float angle = corner < 2 ? a : b, radius = corner % 2 == 0 ? inner : outer;
                    p[side*4+corner] = center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, (side == 0 ? -1f : 1f) * depth/2f);
                }
                int m = i % 5 == 0 ? 1 : 0;
                Quad(p[0],p[2],p[3],p[1],m); Quad(p[4],p[5],p[7],p[6],m);
                Quad(p[1],p[3],p[7],p[5],m); Quad(p[0],p[4],p[6],p[2],m);
                Quad(p[0],p[1],p[5],p[4],m); Quad(p[2],p[6],p[7],p[3],m);
            }
        }
        public void Leaf(Vector3 root, float angle, float length, float width, int material)
        {
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 side = Vector3.Cross(Vector3.up, direction) * width;
            Vector3 middle = root + direction * length * 0.35f + Vector3.up * length * 0.6f;
            Vector3 tip = root + direction * length * 0.75f + Vector3.up * length * 0.55f;
            Triangle(root, middle-side, tip, material); Triangle(root,tip,middle+side,material);
            Triangle(root,tip,middle-side,material); Triangle(root,middle+side,tip,material);
        }
        public Mesh Mesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.subMeshCount = 3;
            for (int i = 0; i < 3; i++) mesh.SetTriangles(triangles[i],i);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
    }
}

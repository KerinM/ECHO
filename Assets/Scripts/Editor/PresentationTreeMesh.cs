using System.Collections.Generic;
using UnityEngine;

namespace Echo.EditorTools
{
    // Shared procedural meshes: tapered branches and overlapping organic foliage, two material slots.
    internal static class PresentationTreeMesh
    {
        public static Mesh Build(int seed)
        {
            var vertices = new List<Vector3>(); var uv = new List<Vector2>();
            var bark = new List<int>(); var leaves = new List<int>();
            Tube(vertices, uv, bark, Vector3.zero, new Vector3(0.13f, 3.35f, 0.08f), 0.2f, 0.045f);
            for (int i = 0; i < 15; i++)
            {
                float angle = (i * 137.5f + seed * 29f) * Mathf.Deg2Rad;
                float level = i / 14f;
                float radius = Mathf.Lerp(1.2f, 0.35f, level);
                Vector3 start = new Vector3(0.08f, 1.3f + level * 1.75f, 0f);
                Vector3 end = new Vector3(Mathf.Cos(angle) * radius, 2.1f + level * 1.6f, Mathf.Sin(angle) * radius);
                Tube(vertices, uv, bark, start, end, 0.075f, 0.018f);
                Crown(vertices, uv, leaves, end + Vector3.up * 0.2f,
                    new Vector3(0.82f - level * 0.15f, 0.65f, 0.75f), seed + i);
            }
            Crown(vertices, uv, leaves, new Vector3(0.1f, 3.85f, 0.05f), new Vector3(0.63f, 0.7f, 0.67f), seed);
            Mesh mesh = new Mesh { name = "OrganicTree_" + seed };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.subMeshCount = 2;
            mesh.SetTriangles(bark, 0); mesh.SetTriangles(leaves, 1); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
        private static void Tube(List<Vector3> vertices, List<Vector2> uv, List<int> triangles, Vector3 start, Vector3 end, float baseRadius, float tipRadius)
        {
            const int sides = 8; int first = vertices.Count;
            Vector3 axis = (end - start).normalized;
            Vector3 right = Vector3.Cross(axis, Vector3.forward).normalized;
            if (right.sqrMagnitude < 0.1f) right = Vector3.right;
            Vector3 forward = Vector3.Cross(right, axis).normalized;
            for (int ring = 0; ring < 2; ring++) for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                vertices.Add((ring == 0 ? start : end) + (right * Mathf.Cos(a) + forward * Mathf.Sin(a)) * (ring == 0 ? baseRadius : tipRadius));
                uv.Add(new Vector2(i / (float)sides, ring));
            }
            for (int i = 0; i < sides; i++)
            {
                int a = first + i, b = a + sides + 1;
                triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        }
        private static void Crown(List<Vector3> vertices, List<Vector2> uv, List<int> triangles, Vector3 center, Vector3 scale, int seed)
        {
            const int columns = 12, rows = 8; int first = vertices.Count;
            for (int row = 0; row <= rows; row++) for (int col = 0; col <= columns; col++)
            {
                float a = (col % columns) * Mathf.PI * 2f / columns, b = row * Mathf.PI / rows;
                Vector3 dir = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                float noise = Mathf.PerlinNoise(seed + dir.x * 4f, 21f + dir.z * 4f + dir.y * 2f);
                vertices.Add(center + Vector3.Scale(dir, scale) * (0.88f + noise * 0.28f));
                uv.Add(new Vector2(col / (float)columns, row / (float)rows));
                if (row == rows || col == columns) continue;
                int p = first + row * (columns + 1) + col, n = p + columns + 1;
                triangles.AddRange(new[] { p, p + 1, n, p + 1, n + 1, n });
            }
        }
    }
}

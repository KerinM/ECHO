using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Echo.EditorTools
{
    internal static class SanctuarySurfaceMaps
    {
        public const string Folder = "Assets/VFX/ArtDirection";
        public static Texture2D Ground(string name, Vector2[] path, Vector2 center, bool night)
        {
            const int size = 2048, maskSize = 128;
            Color32[] grass = ReadPixels("Assets/Textures/Grass005_1K-JPG_Color.jpg", out int sourceSize);
            var mask = new float[maskSize * maskSize];
            var shade = new float[mask.Length];
            for (int y = 0; y < maskSize; y++) for (int x = 0; x < maskSize; x++)
            {
                Vector2 world = center + new Vector2(x / (float)(maskSize - 1) * 80f - 40f, y / (float)(maskSize - 1) * 80f - 40f);
                float noise = Mathf.PerlinNoise(world.x * 0.13f + 41f, world.y * 0.13f + 21f);
                float distance = PathDistance(world, path);
                mask[y * maskSize + x] = Mathf.Max(1f - Threshold(1.1f, 2.8f + noise * 1.4f, distance), Threshold(0.55f, 0.78f, noise) * 0.65f);
                shade[y * maskSize + x] = 0.85f + noise * 0.27f;
            }
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float gx = x / (float)(size - 1) * (maskSize - 1), gy = y / (float)(size - 1) * (maskSize - 1);
                float blend = Grid(mask, maskSize, gx, gy);
                // Two texture frequencies and a smooth path mask break up the old uniform carpet.
                int sx = (x * 18) % sourceSize, sy = (y * 18) % sourceSize;
                Color sample = grass[sy * sourceSize + sx];
                float grain = ((x * 73 + y * 151) & 255) / 255f;
                Color soil = new Color(0.27f, 0.235f, 0.17f) * (0.82f + grain * 0.29f);
                Color green = new Color(sample.r * 0.77f, sample.g * 0.8f, sample.b * 0.67f);
                Color result = Color.Lerp(green, soil, blend) * Grid(shade, maskSize, gx, gy);
                if (night) { float l = result.grayscale; result = Color.Lerp(result, new Color(l * 0.74f, l * 0.72f, l * 0.88f), 0.7f); }
                result.a = 1f; pixels[y * size + x] = result;
            }
            return Save(name, size, pixels);
        }
        public static Texture2D Stone()
        {
            Color32[] rock = ReadPixels("Assets/Textures/Rock012_1K-JPG_Color.jpg", out int size);
            for (int i = 0; i < rock.Length; i++)
            {
                Color c = rock[i]; float grain = c.grayscale;
                rock[i] = new Color(0.31f + grain * 0.55f, 0.29f + grain * 0.52f, 0.25f + grain * 0.47f, 1f);
            }
            return Save("T_AgedLimestone", size, rock);
        }
        private static Color32[] ReadPixels(string path, out int size)
        {
            Texture2D source = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (source == null) throw new System.InvalidOperationException("Falta " + path);
            size = source.width;
            RenderTexture buffer = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            var readable = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(source, buffer); RenderTexture.active = buffer;
                readable.ReadPixels(new Rect(0, 0, size, size), 0, 0); readable.Apply();
                return readable.GetPixels32();
            }
            finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(buffer); Object.DestroyImmediate(readable); }
        }
        private static float Grid(float[] values, int size, float x, float y)
        {
            int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(y), c = Mathf.Min(a + 1, size - 1), d = Mathf.Min(b + 1, size - 1);
            return Mathf.Lerp(Mathf.Lerp(values[b*size+a],values[b*size+c],x-a),Mathf.Lerp(values[d*size+a],values[d*size+c],x-a),y-b);
        }
        private static float Threshold(float from, float to, float value) => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(from,to,value));
        private static Texture2D Save(string name, int size, Color32[] pixels)
        {
            string path = Folder + "/" + name + ".asset";
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name };
                AssetDatabase.CreateAsset(texture, path);
            }
            else Undo.RecordObject(texture, "Art Direction");
            texture.SetPixels32(pixels); texture.Apply(true, false); texture.anisoLevel = 4; texture.wrapMode = TextureWrapMode.Repeat;
            EditorUtility.SetDirty(texture); AssetDatabase.SaveAssetIfDirty(texture); return texture;
        }
        public static float PathDistance(Vector2 point, Vector2[] points)
        {
            float distance = float.MaxValue;
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[i], v = points[i + 1] - a;
                Vector2 p = a + v * Mathf.Clamp01(Vector2.Dot(point - a, v) / Mathf.Max(0.001f, v.sqrMagnitude));
                distance = Mathf.Min(distance, Vector2.Distance(p, point));
            }
            return distance;
        }
    }
}

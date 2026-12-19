using System.Collections.Generic;
using UnityEngine;

namespace KingKhufu.World
{
    public static class ProceduralMaterials
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static Material Get(string key, Color color, float smoothness = 0.35f, float metallic = 0f, Texture texture = null)
        {
            if (Cache.TryGetValue(key, out Material cached)) return cached;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { name = "Khufu_" + key, enableInstancing = true };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (texture != null)
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            }
            Cache[key] = material;
            return material;
        }

        public static Texture2D NoiseTexture(string key, Color a, Color b, int size = 128, float scale = 0.12f, bool stripes = false)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = key, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x * scale, y * scale);
                if (stripes) n = 0.5f + 0.5f * Mathf.Sin((x + y * 0.25f) * 0.55f);
                pixels[y * size + x] = Color.Lerp(a, b, n);
            }
            texture.SetPixels(pixels); texture.Apply(true); return texture;
        }

        public static Material Sand => Get("sand", new Color(0.86f, 0.68f, 0.38f), 0.12f, 0f, NoiseTexture("sandTex", new Color(0.78f,0.58f,0.30f), new Color(0.95f,0.78f,0.48f), 128, 0.09f));
        public static Material Stone => Get("stone", new Color(0.78f, 0.70f, 0.55f), 0.25f, 0f, NoiseTexture("stoneTex", new Color(0.62f,0.55f,0.42f), new Color(0.88f,0.80f,0.63f), 128, 0.16f));
        public static Material Limestone => Get("limestone", new Color(0.92f, 0.85f, 0.68f), 0.3f, 0f, NoiseTexture("limeTex", new Color(0.80f,0.72f,0.55f), new Color(0.97f,0.91f,0.76f)));
        public static Material Mudbrick => Get("mudbrick", new Color(0.62f, 0.42f, 0.25f), 0.15f, 0f, NoiseTexture("brickTex", new Color(0.48f,0.31f,0.18f), new Color(0.74f,0.52f,0.32f), 128, 0.22f));
        public static Material Wood => Get("wood", new Color(0.45f, 0.28f, 0.14f), 0.35f, 0f, NoiseTexture("woodTex", new Color(0.32f,0.18f,0.08f), new Color(0.58f,0.37f,0.18f), 128, 0.08f, true));
        public static Material Gold => Get("gold", new Color(0.95f, 0.68f, 0.16f), 0.75f, 0.85f);
        public static Material Lapis => Get("lapis", new Color(0.05f, 0.16f, 0.55f), 0.55f, 0.1f);
        public static Material Turquoise => Get("turquoise", new Color(0.05f, 0.62f, 0.58f), 0.5f, 0.05f);
        public static Material Linen => Get("linen", new Color(0.96f, 0.91f, 0.78f), 0.25f);
        public static Material Skin => Get("skin", new Color(0.62f, 0.39f, 0.22f), 0.45f);
        public static Material SkinLight => Get("skinLight", new Color(0.72f, 0.48f, 0.29f), 0.45f);
        public static Material Black => Get("black", new Color(0.04f, 0.035f, 0.03f), 0.4f);
        public static Material Red => Get("red", new Color(0.62f, 0.10f, 0.07f), 0.4f);
        public static Material Palm => Get("palm", new Color(0.10f, 0.42f, 0.18f), 0.3f);
        public static Material Water => Get("water", new Color(0.03f, 0.35f, 0.52f, 0.82f), 0.9f, 0.05f, NoiseTexture("waterTex", new Color(0.02f,0.25f,0.42f), new Color(0.08f,0.55f,0.68f), 128, 0.07f));
    }

    public static class PrimitiveFactory
    {
        public static GameObject Create(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material, Vector3 rotation = default)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(rotation);
            Renderer renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material; renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; renderer.receiveShadow = true;
            return go;
        }
        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 rot = default) => Create(PrimitiveType.Cube, name, parent, pos, scale, mat, rot);
        public static GameObject Sphere(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat) => Create(PrimitiveType.Sphere, name, parent, pos, scale, mat);
        public static GameObject Cylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 rot = default) => Create(PrimitiveType.Cylinder, name, parent, pos, scale, mat, rot);
        public static GameObject Capsule(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 rot = default) => Create(PrimitiveType.Capsule, name, parent, pos, scale, mat, rot);
    }
}

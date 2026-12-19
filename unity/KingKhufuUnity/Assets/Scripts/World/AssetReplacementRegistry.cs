using System;
using System.Collections.Generic;
using UnityEngine;

namespace KingKhufu.World
{
    /// <summary>
    /// Replacement points for licensed production assets. Drop a prefab at
    /// Assets/Resources/Art/Characters/{heroId}.prefab (glTF/FBX imported by Unity)
    /// or a voice clip at Assets/Resources/Audio/Voice/{lineId}.ogg|wav and it is
    /// used automatically; otherwise the detailed procedural model / silent timed
    /// dialogue fallback is used. Keep licence records in Docs/ASSET_PIPELINE_AR.md.
    /// </summary>
    public static class AssetReplacementRegistry
    {
        public static GameObject TryInstantiateCharacter(string heroId, Transform parent)
        {
            GameObject prefab = Resources.Load<GameObject>("Art/Characters/" + heroId);
            if (prefab == null) return null;
            GameObject instance = Object.Instantiate(prefab, parent);
            instance.name = heroId + "_LicensedModel";
            return instance;
        }

        public static AudioClip VoiceClip(string lineId) => Resources.Load<AudioClip>("Audio/Voice/" + lineId);

        private static readonly Dictionary<string, Sprite> PortraitCache = new Dictionary<string, Sprite>();

        public static Sprite Portrait(string heroId)
        {
            if (PortraitCache.TryGetValue(heroId, out Sprite cached)) return cached;
            Sprite sprite = Resources.Load<Sprite>("Portraits/" + heroId);
            if (sprite == null)
            {
                // Portraits ship as base64 text so the whole project can be
                // pushed to GitHub as UTF-8; decode them at runtime.
                TextAsset encoded = Resources.Load<TextAsset>("Portraits/" + heroId + ".b64");
                if (encoded != null)
                {
                    try
                    {
                        byte[] bytes = Convert.FromBase64String(encoded.text.Trim());
                        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        if (texture.LoadImage(bytes))
                            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                    }
                    catch (FormatException) { sprite = null; }
                }
            }
            PortraitCache[heroId] = sprite;
            return sprite;
        }

        public static SkinnedMeshRenderer FindFaceMesh(GameObject root)
        {
            if (root == null) return null;
            foreach (SkinnedMeshRenderer renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (renderer.sharedMesh != null && renderer.sharedMesh.blendShapeCount > 0) return renderer;
            return null;
        }
    }
}

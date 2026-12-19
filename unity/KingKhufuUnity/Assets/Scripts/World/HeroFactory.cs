using UnityEngine;

namespace KingKhufu.World
{
    public sealed class HeroRig : MonoBehaviour
    {
        public Transform head;
        public Transform jaw;
        public Transform leftArm;
        public Transform rightArm;
        public Transform leftLeg;
        public Transform rightLeg;
        public SkinnedMeshRenderer faceMesh;
        private float walkPhase;
        private float blinkTimer = 2f;
        private Transform leftEyelid;
        private Transform rightEyelid;

        public void BuildEyelids(Transform headTransform)
        {
            leftEyelid = PrimitiveFactory.Box("LeftEyelid", headTransform, new Vector3(-0.09f, 0.08f, 0.21f), new Vector3(0.11f, 0.015f, 0.02f), ProceduralMaterials.Skin).transform;
            rightEyelid = PrimitiveFactory.Box("RightEyelid", headTransform, new Vector3(0.09f, 0.08f, 0.21f), new Vector3(0.11f, 0.015f, 0.02f), ProceduralMaterials.Skin).transform;
        }

        public void SetMouthOpen(float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (jaw != null) jaw.localRotation = Quaternion.Euler(amount * 18f, 0f, 0f);
            SetBlendShape("jawOpen", amount * 100f);
            SetBlendShape("mouthOpen", amount * 100f);
            SetBlendShape("viseme_aa", amount * 100f);
        }
        public void SetExpression(string expression)
        {
            float smile = expression == "smile" ? 70f : 0f;
            float angry = expression == "angry" ? 70f : 0f;
            SetBlendShape("mouthSmile", smile); SetBlendShape("browDownLeft", angry); SetBlendShape("browDownRight", angry);
            if (head != null) head.localRotation = Quaternion.Euler(expression == "proud" ? -4f : expression == "angry" ? 4f : 0f, 0f, 0f);
        }
        private void SetBlendShape(string shapeName, float weight)
        {
            if (faceMesh == null || faceMesh.sharedMesh == null) return;
            int index = faceMesh.sharedMesh.GetBlendShapeIndex(shapeName);
            if (index >= 0) faceMesh.SetBlendShapeWeight(index, weight);
        }
        public void AnimateWalk(float speed)
        {
            walkPhase += Time.deltaTime * Mathf.Max(0f, speed) * 2.2f;
            float swing = Mathf.Sin(walkPhase) * Mathf.Clamp01(speed / 4f) * 28f;
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 6f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(swing * 0.7f, 0f, -6f);
        }
        private void Update()
        {
            blinkTimer -= Time.deltaTime;
            float lid = blinkTimer < 0.12f ? 0.075f : 0.015f;
            if (blinkTimer <= 0f) blinkTimer = Random.Range(2.2f, 4.5f);
            if (leftEyelid != null) leftEyelid.localScale = new Vector3(0.11f, lid, 0.02f);
            if (rightEyelid != null) rightEyelid.localScale = new Vector3(0.11f, lid, 0.02f);
            SetBlendShape("eyeBlinkLeft", lid > 0.05f ? 100f : 0f);
            SetBlendShape("eyeBlinkRight", lid > 0.05f ? 100f : 0f);
        }
    }

    public static class HeroFactory
    {
        public static GameObject CreateHero(string heroId, Transform parent, Vector3 position, float scale = 1f)
        {
            var root = new GameObject("Hero_" + heroId);
            root.transform.SetParent(parent, false); root.transform.localPosition = position; root.transform.localScale = Vector3.one * scale;
            GameObject licensed = AssetReplacementRegistry.TryInstantiateCharacter(heroId, root.transform);
            HeroRig rig = root.AddComponent<HeroRig>();
            if (licensed != null)
            {
                rig.faceMesh = AssetReplacementRegistry.FindFaceMesh(licensed);
                rig.head = FindDeep(licensed.transform, "Head") ?? licensed.transform;
                rig.jaw = FindDeep(licensed.transform, "Jaw");
                return root;
            }

            Material skin = heroId == "isis" || heroId == "hatshepsut" ? ProceduralMaterials.SkinLight : ProceduralMaterials.Skin;
            Material cloth = heroId == "hatshepsut" ? ProceduralMaterials.Turquoise : heroId == "ramses" ? ProceduralMaterials.Red : ProceduralMaterials.Linen;
            Material accent = heroId == "khufu" ? ProceduralMaterials.Lapis : ProceduralMaterials.Gold;

            rig.leftLeg = Limb(root.transform, "LeftLeg", new Vector3(-0.16f, 0.95f, 0f), skin, cloth);
            rig.rightLeg = Limb(root.transform, "RightLeg", new Vector3(0.16f, 0.95f, 0f), skin, cloth);
            PrimitiveFactory.Cylinder("Skirt", root.transform, new Vector3(0f, 1.08f, 0f), new Vector3(0.48f, 0.34f, 0.38f), cloth);
            PrimitiveFactory.Capsule("Torso", root.transform, new Vector3(0f, 1.55f, 0f), new Vector3(0.62f, 0.62f, 0.42f), skin);
            PrimitiveFactory.Cylinder("BroadCollar", root.transform, new Vector3(0f, 1.88f, 0f), new Vector3(0.58f, 0.10f, 0.48f), accent);
            PrimitiveFactory.Cylinder("CollarGoldBand", root.transform, new Vector3(0f, 1.80f, 0f), new Vector3(0.52f, 0.05f, 0.43f), ProceduralMaterials.Gold);
            rig.leftArm = Arm(root.transform, "LeftArm", -0.42f, skin);
            rig.rightArm = Arm(root.transform, "RightArm", 0.42f, skin);

            var head = new GameObject("Head"); head.transform.SetParent(root.transform, false); head.transform.localPosition = new Vector3(0f, 2.18f, 0f); rig.head = head.transform;
            PrimitiveFactory.Sphere("Face", head.transform, Vector3.zero, new Vector3(0.42f, 0.52f, 0.44f), skin);
            PrimitiveFactory.Sphere("Nose", head.transform, new Vector3(0f, -0.02f, 0.24f), new Vector3(0.09f, 0.16f, 0.10f), skin);
            PrimitiveFactory.Sphere("LeftEye", head.transform, new Vector3(-0.10f, 0.08f, 0.21f), new Vector3(0.075f, 0.045f, 0.03f), ProceduralMaterials.Black);
            PrimitiveFactory.Sphere("RightEye", head.transform, new Vector3(0.10f, 0.08f, 0.21f), new Vector3(0.075f, 0.045f, 0.03f), ProceduralMaterials.Black);
            PrimitiveFactory.Box("LeftBrow", head.transform, new Vector3(-0.10f, 0.16f, 0.22f), new Vector3(0.13f, 0.025f, 0.02f), ProceduralMaterials.Black, new Vector3(0f, 0f, -8f));
            PrimitiveFactory.Box("RightBrow", head.transform, new Vector3(0.10f, 0.16f, 0.22f), new Vector3(0.13f, 0.025f, 0.02f), ProceduralMaterials.Black, new Vector3(0f, 0f, 8f));
            var jaw = new GameObject("Jaw"); jaw.transform.SetParent(head.transform, false); jaw.transform.localPosition = new Vector3(0f, -0.16f, 0.12f); rig.jaw = jaw.transform;
            PrimitiveFactory.Box("Mouth", jaw.transform, new Vector3(0f, -0.03f, 0.10f), new Vector3(0.16f, 0.035f, 0.03f), ProceduralMaterials.Red);
            PrimitiveFactory.Sphere("Chin", jaw.transform, new Vector3(0f, -0.12f, 0.05f), new Vector3(0.24f, 0.16f, 0.22f), skin);
            rig.BuildEyelids(head.transform);

            if (heroId == "isis")
            {
                PrimitiveFactory.Cylinder("IsisThroneHeaddress", head.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.34f, 0.22f, 0.30f), ProceduralMaterials.Gold);
                PrimitiveFactory.Sphere("SunDisk", head.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.28f, 0.28f, 0.08f), ProceduralMaterials.Gold);
            }
            else
            {
                PrimitiveFactory.Box("NemesTop", head.transform, new Vector3(0f, 0.24f, -0.03f), new Vector3(0.58f, 0.28f, 0.55f), accent);
                for (int i = -2; i <= 2; i++)
                    PrimitiveFactory.Box("NemesStripe", head.transform, new Vector3(i * 0.11f, 0.25f, 0.26f), new Vector3(0.055f, 0.30f, 0.025f), i % 2 == 0 ? ProceduralMaterials.Gold : accent);
                PrimitiveFactory.Box("NemesLeftFlap", head.transform, new Vector3(-0.31f, -0.12f, -0.02f), new Vector3(0.16f, 0.62f, 0.48f), accent, new Vector3(0f, 0f, 5f));
                PrimitiveFactory.Box("NemesRightFlap", head.transform, new Vector3(0.31f, -0.12f, -0.02f), new Vector3(0.16f, 0.62f, 0.48f), accent, new Vector3(0f, 0f, -5f));
                PrimitiveFactory.Sphere("Uraeus", head.transform, new Vector3(0f, 0.34f, 0.30f), new Vector3(0.10f, 0.18f, 0.08f), ProceduralMaterials.Gold);
            }
            AddWeapon(root.transform, heroId);
            AddLod(root);
            return root;
        }

        private static Transform Limb(Transform parent, string name, Vector3 hip, Material skin, Material cloth)
        {
            var pivot = new GameObject(name); pivot.transform.SetParent(parent, false); pivot.transform.localPosition = hip;
            PrimitiveFactory.Capsule("Thigh", pivot.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.20f, 0.42f, 0.20f), skin);
            PrimitiveFactory.Capsule("Shin", pivot.transform, new Vector3(0f, -0.68f, 0f), new Vector3(0.16f, 0.38f, 0.16f), skin);
            PrimitiveFactory.Box("Sandal", pivot.transform, new Vector3(0f, -0.92f, 0.10f), new Vector3(0.20f, 0.06f, 0.38f), ProceduralMaterials.Wood);
            PrimitiveFactory.Cylinder("Anklet", pivot.transform, new Vector3(0f, -0.82f, 0f), new Vector3(0.13f, 0.045f, 0.13f), ProceduralMaterials.Gold);
            return pivot.transform;
        }
        private static Transform Arm(Transform parent, string name, float x, Material skin)
        {
            var pivot = new GameObject(name); pivot.transform.SetParent(parent, false); pivot.transform.localPosition = new Vector3(x, 1.82f, 0f);
            PrimitiveFactory.Capsule("UpperArm", pivot.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.17f, 0.38f, 0.17f), skin);
            PrimitiveFactory.Capsule("Forearm", pivot.transform, new Vector3(0f, -0.68f, 0.04f), new Vector3(0.14f, 0.36f, 0.14f), skin);
            PrimitiveFactory.Sphere("Hand", pivot.transform, new Vector3(0f, -0.98f, 0.06f), new Vector3(0.16f, 0.18f, 0.16f), skin);
            PrimitiveFactory.Cylinder("ArmBand", pivot.transform, new Vector3(0f, -0.18f, 0f), new Vector3(0.14f, 0.07f, 0.14f), ProceduralMaterials.Gold);
            return pivot.transform;
        }
        private static void AddWeapon(Transform root, string heroId)
        {
            if (heroId == "hatshepsut")
            {
                PrimitiveFactory.Cylinder("Bow", root, new Vector3(0.62f, 1.45f, 0.25f), new Vector3(0.035f, 0.85f, 0.035f), ProceduralMaterials.Wood, new Vector3(0f, 0f, 18f));
                PrimitiveFactory.Cylinder("Arrow", root, new Vector3(0.62f, 1.45f, 0.38f), new Vector3(0.018f, 0.55f, 0.018f), ProceduralMaterials.Wood, new Vector3(90f, 0f, 0f));
            }
            else if (heroId == "ramses")
            {
                PrimitiveFactory.Cylinder("Spear", root, new Vector3(0.62f, 1.55f, 0.18f), new Vector3(0.035f, 1.45f, 0.035f), ProceduralMaterials.Wood);
                PrimitiveFactory.Cylinder("SpearTip", root, new Vector3(0.62f, 3.05f, 0.18f), new Vector3(0.09f, 0.22f, 0.09f), ProceduralMaterials.Gold);
                PrimitiveFactory.Box("Shield", root, new Vector3(-0.62f, 1.35f, 0.28f), new Vector3(0.55f, 0.95f, 0.08f), ProceduralMaterials.Red);
            }
            else if (heroId == "isis")
            {
                PrimitiveFactory.Cylinder("Staff", root, new Vector3(0.58f, 1.45f, 0.18f), new Vector3(0.035f, 1.25f, 0.035f), ProceduralMaterials.Gold);
                PrimitiveFactory.Sphere("StaffOrb", root, new Vector3(0.58f, 2.78f, 0.18f), new Vector3(0.22f, 0.22f, 0.22f), ProceduralMaterials.Turquoise);
            }
            else
            {
                PrimitiveFactory.Box("KhopeshBlade", root, new Vector3(0.62f, 1.20f, 0.28f), new Vector3(0.09f, 0.85f, 0.035f), ProceduralMaterials.Gold, new Vector3(0f, 0f, -28f));
                PrimitiveFactory.Cylinder("KhopeshGrip", root, new Vector3(0.48f, 0.82f, 0.28f), new Vector3(0.045f, 0.22f, 0.045f), ProceduralMaterials.Wood, new Vector3(0f, 0f, -28f));
            }
        }
        private static void AddLod(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            LODGroup group = root.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.12f, renderers), new LOD(0.03f, renderers), new LOD(0.005f, new Renderer[0]) });
            group.RecalculateBounds();
        }
        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root) { Transform found = FindDeep(child, name); if (found != null) return found; }
            return null;
        }
    }
}

using System.Collections.Generic;
using KingKhufu.Core;
using KingKhufu.Data;
using UnityEngine;

namespace KingKhufu.World
{
    public sealed class CitizenWalker : MonoBehaviour
    {
        public Vector3[] path;
        public float speed = 1.4f;
        private int index;
        private HeroRig rig;
        private void Start() => rig = GetComponent<HeroRig>();
        private void Update()
        {
            if (path == null || path.Length == 0) return;
            Vector3 target = path[index];
            Vector3 delta = target - transform.position; delta.y = 0f;
            if (delta.magnitude < 0.25f) { index = (index + 1) % path.Length; return; }
            transform.position += delta.normalized * speed * Time.deltaTime;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta.normalized), Time.deltaTime * 6f);
            if (rig != null) rig.AnimateWalk(speed);
        }
    }

    public sealed class InstancedScatter : MonoBehaviour
    {
        public Mesh mesh;
        public Material material;
        public Matrix4x4[] matrices;
        private void Update()
        {
            if (mesh != null && material != null && matrices != null && matrices.Length > 0)
                Graphics.DrawMeshInstanced(mesh, 0, material, matrices, matrices.Length);
        }
    }

    public sealed class CityBuilder : MonoBehaviour
    {
        private GameData data;
        private GameState state;
        private Transform buildingsRoot;
        private Material waterMaterial;
        private Light sun;
        private readonly Dictionary<string, Vector3> plots = new Dictionary<string, Vector3>();

        public void Build(GameData gameData, GameState gameState)
        {
            data = gameData; state = gameState;
            BuildEnvironment();
            BuildLandmarks();
            buildingsRoot = new GameObject("Buildings").transform; buildingsRoot.SetParent(transform, false);
            string[] ids = { "palace","farm","quarry","market","barracks","temple","granary","workshop","observatory","walls","training","embassy" };
            for (int i = 0; i < ids.Length; i++)
            {
                int col = i % 4; int row = i / 4;
                plots[ids[i]] = new Vector3(-27f + col * 18f, 0f, -14f + row * 17f);
            }
            RefreshBuildings();
            BuildCitizens();
            BuildScatter();
        }

        public void RefreshBuildings()
        {
            if (buildingsRoot == null) return;
            for (int i = buildingsRoot.childCount - 1; i >= 0; i--) Destroy(buildingsRoot.GetChild(i).gameObject);
            foreach (BuildingDef def in data.Buildings) BuildBuilding(def, plots[def.id]);
        }

        private void BuildEnvironment()
        {
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.86f, 0.74f, 0.55f); RenderSettings.fogDensity = 0.0035f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.85f, 0.72f, 0.50f);
            RenderSettings.ambientGroundColor = new Color(0.45f, 0.34f, 0.20f);

            var sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(transform, false);
            sun = sunObject.AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 2.6f;
            sun.color = new Color(1f, 0.88f, 0.70f); sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.75f;
            sunObject.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            PrimitiveFactory.Box("DesertGround", transform, new Vector3(0f, -0.55f, 0f), new Vector3(190f, 1f, 150f), ProceduralMaterials.Sand);
            PrimitiveFactory.Box("CityPlaza", transform, new Vector3(0f, 0.03f, 2f), new Vector3(82f, 0.12f, 62f), ProceduralMaterials.Stone);
            PrimitiveFactory.Box("ProcessionalRoad", transform, new Vector3(0f, 0.12f, 2f), new Vector3(7f, 0.10f, 66f), ProceduralMaterials.Limestone);
            PrimitiveFactory.Box("CrossRoad", transform, new Vector3(0f, 0.12f, 2f), new Vector3(84f, 0.10f, 6f), ProceduralMaterials.Limestone);
            waterMaterial = ProceduralMaterials.Water;
            GameObject nile = PrimitiveFactory.Box("Nile", transform, new Vector3(0f, 0.02f, 58f), new Vector3(190f, 0.18f, 30f), waterMaterial);
            nile.GetComponent<Collider>().enabled = false;
            PrimitiveFactory.Box("FertileBank", transform, new Vector3(0f, 0.08f, 40f), new Vector3(190f, 0.16f, 8f), ProceduralMaterials.Get("fertile", new Color(0.25f,0.48f,0.20f), 0.2f));
            for (int i = -4; i <= 4; i++)
            {
                PrimitiveFactory.Cylinder("DockPost", transform, new Vector3(i * 10f, 0.8f, 44f), new Vector3(0.28f, 0.9f, 0.28f), ProceduralMaterials.Wood);
                if (i % 2 == 0) BuildBoat(new Vector3(i * 11f, 0.35f, 55f + (i % 3) * 4f));
            }
        }

        private void BuildBoat(Vector3 position)
        {
            var boat = new GameObject("NileBoat"); boat.transform.SetParent(transform, false); boat.transform.position = position;
            PrimitiveFactory.Box("Hull", boat.transform, Vector3.zero, new Vector3(5.5f, 0.7f, 1.5f), ProceduralMaterials.Wood, new Vector3(0f, 0f, 3f));
            PrimitiveFactory.Cylinder("Mast", boat.transform, new Vector3(0f, 2.2f, 0f), new Vector3(0.09f, 2.2f, 0.09f), ProceduralMaterials.Wood);
            PrimitiveFactory.Box("Sail", boat.transform, new Vector3(0.8f, 2.6f, 0f), new Vector3(2.2f, 2.6f, 0.06f), ProceduralMaterials.Linen, new Vector3(0f, 0f, -8f));
        }

        private void BuildLandmarks()
        {
            BuildPyramid(new Vector3(-58f, 0f, -42f), 34f, 24f);
            BuildPyramid(new Vector3(-34f, 0f, -50f), 24f, 17f);
            BuildPyramid(new Vector3(58f, 0f, -46f), 28f, 20f);
            for (int i = -2; i <= 2; i++) BuildObelisk(new Vector3(i * 16f, 0f, 34f));
            for (int i = 0; i < 18; i++)
            {
                float x = -45f + i * 5.3f;
                PrimitiveFactory.Box("CityWallSouth", transform, new Vector3(x, 2.2f, -30f), new Vector3(5.4f, 4.4f, 1.6f), ProceduralMaterials.Mudbrick);
                if (i % 3 == 0) PrimitiveFactory.Box("WallTower", transform, new Vector3(x, 3.4f, -30f), new Vector3(3.2f, 6.8f, 3.2f), ProceduralMaterials.Stone);
            }
            PrimitiveFactory.Box("MainGateLeft", transform, new Vector3(-4.5f, 3.5f, -30f), new Vector3(3f, 7f, 3f), ProceduralMaterials.Limestone);
            PrimitiveFactory.Box("MainGateRight", transform, new Vector3(4.5f, 3.5f, -30f), new Vector3(3f, 7f, 3f), ProceduralMaterials.Limestone);
            PrimitiveFactory.Box("MainGateLintel", transform, new Vector3(0f, 7.4f, -30f), new Vector3(12f, 1.2f, 3.2f), ProceduralMaterials.Gold);
        }

        private void BuildPyramid(Vector3 position, float width, float height)
        {
            var root = new GameObject("Pyramid"); root.transform.SetParent(transform, false); root.transform.position = position;
            int steps = 9;
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)steps;
                PrimitiveFactory.Box("PyramidStep", root.transform, new Vector3(0f, height * (t + 0.5f / steps), 0f),
                    new Vector3(width * (1f - t * 0.92f), height / steps, width * (1f - t * 0.92f)),
                    i % 2 == 0 ? ProceduralMaterials.Limestone : ProceduralMaterials.Stone);
            }
            PrimitiveFactory.Sphere("Pyramidion", root.transform, new Vector3(0f, height + 0.7f, 0f), new Vector3(2.2f, 1.4f, 2.2f), ProceduralMaterials.Gold);
        }
        private void BuildObelisk(Vector3 position)
        {
            var root = new GameObject("Obelisk"); root.transform.SetParent(transform, false); root.transform.position = position;
            PrimitiveFactory.Box("Base", root.transform, new Vector3(0f, 0.7f, 0f), new Vector3(2.4f, 1.4f, 2.4f), ProceduralMaterials.Stone);
            PrimitiveFactory.Box("Shaft", root.transform, new Vector3(0f, 6.2f, 0f), new Vector3(1.25f, 10f, 1.25f), ProceduralMaterials.Limestone);
            PrimitiveFactory.Sphere("GoldTip", root.transform, new Vector3(0f, 11.6f, 0f), new Vector3(1.15f, 1.15f, 1.15f), ProceduralMaterials.Gold);
        }

        private void BuildBuilding(BuildingDef def, Vector3 plot)
        {
            BuildingState building = state.Building(def.id);
            int level = Mathf.Max(0, building.level);
            var root = new GameObject("Building_" + def.id); root.transform.SetParent(buildingsRoot, false); root.transform.position = plot;
            float height = 2.2f + level * 1.15f;
            Material wall = def.id == "temple" || def.id == "palace" ? ProceduralMaterials.Limestone : def.id == "farm" ? ProceduralMaterials.Mudbrick : ProceduralMaterials.Stone;
            if (level == 0)
            {
                PrimitiveFactory.Box("EmptyPlot", root.transform, new Vector3(0f, 0.18f, 0f), new Vector3(11f, 0.35f, 9f), ProceduralMaterials.Sand);
                PrimitiveFactory.Box("Foundation", root.transform, new Vector3(0f, 0.55f, 0f), new Vector3(8f, 0.7f, 6f), ProceduralMaterials.Stone);
            }
            else
            {
                PrimitiveFactory.Box("MainHall", root.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(9f, height, 7f), wall);
                PrimitiveFactory.Box("Roof", root.transform, new Vector3(0f, height + 0.35f, 0f), new Vector3(10f, 0.7f, 8f), def.id == "market" ? ProceduralMaterials.Turquoise : ProceduralMaterials.Wood);
                PrimitiveFactory.Box("Door", root.transform, new Vector3(0f, 1.25f, 3.56f), new Vector3(1.7f, 2.5f, 0.18f), ProceduralMaterials.Wood);
                for (int i = -2; i <= 2; i++)
                {
                    PrimitiveFactory.Cylinder("Column", root.transform, new Vector3(i * 2.1f, height * 0.5f, 4.1f), new Vector3(0.34f, height * 0.5f, 0.34f), ProceduralMaterials.Limestone);
                    PrimitiveFactory.Box("ColumnCapital", root.transform, new Vector3(i * 2.1f, height + 0.05f, 4.1f), new Vector3(0.85f, 0.35f, 0.85f), ProceduralMaterials.Gold);
                }
                for (int i = 0; i < level; i++)
                    PrimitiveFactory.Box("LevelBanner", root.transform, new Vector3(-3.6f + i * 1.8f, height - 0.5f, 3.62f), new Vector3(1.1f, 1.8f, 0.08f), i % 2 == 0 ? ProceduralMaterials.Lapis : ProceduralMaterials.Gold);
            }
            AddBuildingSignature(root.transform, def.id, level);
            if (building.daysRemaining > 0) BuildScaffolding(root.transform, height + 2f);
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                LODGroup lod = root.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.08f, renderers), new LOD(0.02f, renderers), new LOD(0.003f, new Renderer[0]) });
                lod.RecalculateBounds();
            }
        }

        private void AddBuildingSignature(Transform root, string id, int level)
        {
            switch (id)
            {
                case "farm":
                    for (int x = -4; x <= 4; x += 2) for (int z = -2; z <= 2; z += 2)
                        PrimitiveFactory.Cylinder("Wheat", root, new Vector3(x, 0.8f, 6f + z), new Vector3(0.35f, 0.8f, 0.35f), ProceduralMaterials.Get("wheat", new Color(0.85f,0.65f,0.18f), 0.2f));
                    break;
                case "market":
                    for (int i = -1; i <= 1; i++)
                    {
                        PrimitiveFactory.Box("Stall", root, new Vector3(i * 4f, 0.8f, 6f), new Vector3(3f, 1.6f, 2f), ProceduralMaterials.Wood);
                        PrimitiveFactory.Box("Awning", root, new Vector3(i * 4f, 2.1f, 6f), new Vector3(3.6f, 0.18f, 2.8f), i == 0 ? ProceduralMaterials.Red : ProceduralMaterials.Turquoise, new Vector3(12f, 0f, 0f));
                        PrimitiveFactory.Sphere("Goods", root, new Vector3(i * 4f, 1.85f, 6f), new Vector3(1.6f, 0.7f, 1.2f), ProceduralMaterials.Gold);
                    }
                    break;
                case "temple":
                    PrimitiveFactory.Sphere("SunDisk", root, new Vector3(0f, 5.5f + level, 4.4f), new Vector3(2f, 2f, 0.35f), ProceduralMaterials.Gold);
                    break;
                case "barracks": case "training":
                    for (int i = -2; i <= 2; i++) PrimitiveFactory.Cylinder("TrainingPost", root, new Vector3(i * 2f, 1.2f, 6f), new Vector3(0.28f, 1.2f, 0.28f), ProceduralMaterials.Wood);
                    break;
                case "quarry":
                    for (int i = 0; i < 7; i++) PrimitiveFactory.Box("StoneBlock", root, new Vector3(-4f + i * 1.35f, 0.65f, 6f + (i % 2)), new Vector3(1.15f, 1.1f, 1.15f), ProceduralMaterials.Stone, new Vector3(0f, i * 17f, 0f));
                    break;
                case "observatory":
                    PrimitiveFactory.Cylinder("ObservationTower", root, new Vector3(3.8f, 4f + level, 0f), new Vector3(1.1f, 4f + level, 1.1f), ProceduralMaterials.Limestone);
                    PrimitiveFactory.Sphere("StarGlobe", root, new Vector3(3.8f, 8.4f + level * 2f, 0f), new Vector3(1.2f, 1.2f, 1.2f), ProceduralMaterials.Lapis);
                    break;
                case "walls":
                    PrimitiveFactory.Box("GateWall", root, new Vector3(0f, 2.6f, 6f), new Vector3(11f, 5.2f, 1.4f), ProceduralMaterials.Mudbrick);
                    break;
                case "embassy":
                    PrimitiveFactory.Cylinder("FlagPole", root, new Vector3(0f, 4.5f, 5f), new Vector3(0.12f, 4.5f, 0.12f), ProceduralMaterials.Wood);
                    PrimitiveFactory.Box("Flag", root, new Vector3(1.2f, 7.8f, 5f), new Vector3(2.4f, 1.2f, 0.08f), ProceduralMaterials.Turquoise);
                    break;
            }
        }

        private void BuildScaffolding(Transform root, float height)
        {
            for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
                PrimitiveFactory.Cylinder("ScaffoldPole", root, new Vector3(x * 5f, height * 0.5f, z * 4f), new Vector3(0.14f, height * 0.5f, 0.14f), ProceduralMaterials.Wood);
            for (int i = 1; i <= 3; i++)
                PrimitiveFactory.Box("ScaffoldPlank", root, new Vector3(0f, height * i / 3f, 4f), new Vector3(10.5f, 0.18f, 0.7f), ProceduralMaterials.Wood);
        }

        private void BuildCitizens()
        {
            string[] ids = { "khufu", "hatshepsut", "ramses", "isis" };
            for (int i = 0; i < 24; i++)
            {
                GameObject citizen = HeroFactory.CreateHero(ids[i % ids.Length], transform, new Vector3(-30f + (i % 8) * 8f, 0f, -18f + (i / 8) * 16f), 0.72f);
                citizen.name = "Citizen_" + i;
                CitizenWalker walker = citizen.AddComponent<CitizenWalker>();
                float lane = -18f + (i % 5) * 9f;
                walker.path = new[] { new Vector3(-34f, 0f, lane), new Vector3(34f, 0f, lane), new Vector3(34f, 0f, lane + 5f), new Vector3(-34f, 0f, lane + 5f) };
                walker.speed = Random.Range(1.1f, 2.0f);
            }
        }

        private void BuildScatter()
        {
            GameObject palmPrototype = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Mesh palmMesh = palmPrototype.GetComponent<MeshFilter>().sharedMesh;
            Destroy(palmPrototype);
            var matrices = new List<Matrix4x4>();
            var random = new System.Random(1907);
            for (int i = 0; i < 90; i++)
            {
                float x = -78f + (float)random.NextDouble() * 156f;
                float z = i < 55 ? 36f + (float)random.NextDouble() * 7f : -38f + (float)random.NextDouble() * 72f;
                if (Mathf.Abs(x) < 46f && z > -34f && z < 36f) continue;
                matrices.Add(Matrix4x4.TRS(new Vector3(x, 2.6f, z), Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 4f), new Vector3(0.45f, 5.2f, 0.45f)));
            }
            var scatter = new GameObject("InstancedPalmTrunks");
            scatter.transform.SetParent(transform, false);
            InstancedScatter component = scatter.AddComponent<InstancedScatter>();
            component.mesh = palmMesh; component.material = ProceduralMaterials.Wood; component.matrices = matrices.ToArray();
            foreach (Matrix4x4 matrix in matrices)
            {
                Vector3 pos = matrix.GetPosition() + Vector3.up * 2.8f;
                for (int i = 0; i < 6; i++)
                    PrimitiveFactory.Box("PalmFrond", transform, pos, new Vector3(4.2f, 0.10f, 0.55f), ProceduralMaterials.Palm, new Vector3(0f, i * 60f, 18f));
            }
        }

        private void Update()
        {
            if (waterMaterial != null && waterMaterial.HasProperty("_BaseMap"))
                waterMaterial.SetTextureOffset("_BaseMap", new Vector2(Time.time * 0.015f, Time.time * 0.006f));
            if (sun != null)
            {
                float angle = 42f + Mathf.Sin(Time.time * 0.01f) * 10f;
                sun.transform.rotation = Quaternion.Euler(angle, -35f + Time.time * 0.15f % 20f, 0f);
            }
        }
    }
}

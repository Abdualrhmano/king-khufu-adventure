using System;
using System.Collections.Generic;
using KingKhufu.Core;
using KingKhufu.Data;
using KingKhufu.World;
using UnityEngine;

namespace KingKhufu.Battle
{
    public enum ArmyOrder { Attack, Hold, Retreat }
    public enum Formation { Line, Block, Wedge, Circle }

    public sealed class BattleUnit : MonoBehaviour
    {
        public bool friendly;
        public string unitId;
        public float hp;
        public float maxHp;
        public float damage;
        public float range;
        public float speed;
        public bool isHero;
        public string heroId;
        public Vector3 formationOffset;
        public HeroRig rig;
        private float cooldown;
        private RtsBattle battle;

        public void Init(RtsBattle owner, bool isFriendly, string id, float health, float dmg, float attackRange, float moveSpeed)
        {
            battle = owner; friendly = isFriendly; unitId = id; hp = maxHp = health; damage = dmg; range = attackRange; speed = moveSpeed;
            rig = GetComponent<HeroRig>();
        }
        public void TakeDamage(float amount, string attackerType)
        {
            float multiplier = 1f;
            if (attackerType == "spear" && unitId == "chariot") multiplier = 1.8f;
            if (attackerType == "archer" && unitId == "spear") multiplier = 1.45f;
            if (attackerType == "infantry" && unitId == "archer") multiplier = 1.4f;
            if (attackerType == "chariot" && (unitId == "infantry" || unitId == "archer")) multiplier = 1.5f;
            hp -= amount * multiplier;
            if (hp <= 0f) { battle.OnUnitDied(this); gameObject.SetActive(false); }
        }
        public void Heal(float amount) { if (hp > 0f) hp = Mathf.Min(maxHp, hp + amount); }

        private void Update()
        {
            if (battle == null || !battle.IsRunning || hp <= 0f) return;
            cooldown -= Time.deltaTime;
            BattleUnit target = battle.FindTarget(this);
            Vector3 destination;
            if (!friendly || battle.Order == ArmyOrder.Attack)
                destination = target != null ? target.transform.position : battle.ObjectiveFor(this);
            else if (battle.Order == ArmyOrder.Retreat)
                destination = battle.RetreatPoint + formationOffset;
            else
                destination = battle.FormationAnchor + formationOffset;

            if (unitId == "priest" && friendly)
            {
                BattleUnit wounded = battle.FindWoundedAlly(this);
                if (wounded != null && Vector3.Distance(transform.position, wounded.transform.position) <= range && cooldown <= 0f)
                {
                    wounded.Heal(18f + battle.PriestBonus); cooldown = 1.4f; battle.SpawnEffect(wounded.transform.position + Vector3.up * 2f, ProceduralMaterials.Turquoise);
                    return;
                }
            }

            float distance = target != null ? Vector3.Distance(transform.position, target.transform.position) : Vector3.Distance(transform.position, destination);
            bool gateTarget = battle.HasGate && friendly && target == null;
            if (target != null && distance <= range + 0.6f)
            {
                Face(target.transform.position);
                if (cooldown <= 0f)
                {
                    cooldown = unitId == "archer" ? 1.5f : 1.0f;
                    if (range > 5f) battle.SpawnProjectile(transform.position + Vector3.up * 1.8f, target, damage, unitId);
                    else target.TakeDamage(damage * battle.DamageMultiplier(this), unitId);
                    if (rig != null) rig.AnimateWalk(2f);
                }
                return;
            }
            if (gateTarget && distance <= range + 2.5f)
            {
                Face(destination);
                if (cooldown <= 0f) { cooldown = 1.1f; battle.DamageGate(damage * (heroId == "ramses" ? 2f : 1f)); }
                return;
            }
            Vector3 delta = destination - transform.position; delta.y = 0f;
            if (delta.magnitude > 0.35f)
            {
                transform.position += delta.normalized * speed * Time.deltaTime;
                Face(transform.position + delta);
                if (rig != null) rig.AnimateWalk(speed);
            }
        }
        private void Face(Vector3 point)
        {
            Vector3 delta = point - transform.position; delta.y = 0f;
            if (delta.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta), Time.deltaTime * 8f);
        }
    }

    public sealed class Projectile : MonoBehaviour
    {
        public BattleUnit target;
        public float damage;
        public string attackerType;
        private void Update()
        {
            if (target == null || target.hp <= 0f) { Destroy(gameObject); return; }
            Vector3 destination = target.transform.position + Vector3.up * 1.2f;
            transform.position = Vector3.MoveTowards(transform.position, destination, 24f * Time.deltaTime);
            transform.LookAt(destination);
            if (Vector3.Distance(transform.position, destination) < 0.35f) { target.TakeDamage(damage, attackerType); Destroy(gameObject); }
        }
    }

    public sealed class RtsBattle : MonoBehaviour
    {
        public bool IsRunning { get; private set; }
        public ArmyOrder Order { get; private set; } = ArmyOrder.Attack;
        public Formation CurrentFormation { get; private set; } = Formation.Line;
        public Vector3 FormationAnchor { get; private set; } = new Vector3(-18f, 0f, 0f);
        public Vector3 RetreatPoint => new Vector3(-42f, 0f, 0f);
        public bool HasGate => gateHp > 0f;
        public float PriestBonus => state != null && state.selectedHeroId == "isis" ? 10f : 0f;
        public event Action<bool, int> BattleFinished;

        private GameData data;
        private GameState state;
        private MissionDef mission;
        private readonly List<BattleUnit> units = new List<BattleUnit>();
        private Transform arena;
        private GameObject gate;
        private float gateHp;
        private float abilityCooldown;
        private bool raidDefense;

        public void StartMission(GameData gameData, GameState gameState, MissionDef missionDef, bool isRaid = false)
        {
            data = gameData; state = gameState; mission = missionDef; raidDefense = isRaid;
            ClearArena();
            arena = new GameObject("BattleArena").transform; arena.SetParent(transform, false);
            BuildArena(mission.type == "siege" || mission.type == "final");
            SpawnArmies();
            ApplyFormation(ParseFormation(state.formation));
            Order = ArmyOrder.Attack; IsRunning = true; abilityCooldown = 0f;
        }

        public void StopBattle() { IsRunning = false; ClearArena(); }
        public void SetOrder(ArmyOrder order) => Order = order;
        public void SetFormation(Formation formation)
        {
            CurrentFormation = formation;
            state.formation = formation.ToString().ToLowerInvariant();
            ApplyFormation(formation);
        }
        private Formation ParseFormation(string value)
        {
            if (value == "block") return Formation.Block;
            if (value == "wedge") return Formation.Wedge;
            if (value == "circle") return Formation.Circle;
            return Formation.Line;
        }

        private void BuildArena(bool siege)
        {
            PrimitiveFactory.Box("BattleGround", arena, new Vector3(0f, -0.45f, 80f), new Vector3(130f, 0.9f, 80f), ProceduralMaterials.Sand);
            PrimitiveFactory.Box("BattleRoad", arena, new Vector3(0f, 0.06f, 80f), new Vector3(105f, 0.12f, 9f), ProceduralMaterials.Stone);
            for (int i = -5; i <= 5; i++)
            {
                PrimitiveFactory.Cylinder("BattlePalmTrunk", arena, new Vector3(i * 11f, 2.5f, 112f), new Vector3(0.4f, 2.5f, 0.4f), ProceduralMaterials.Wood);
                PrimitiveFactory.Box("BattlePalmFronds", arena, new Vector3(i * 11f, 5.4f, 112f), new Vector3(5f, 0.15f, 0.7f), ProceduralMaterials.Palm, new Vector3(0f, i * 23f, 14f));
            }
            if (siege)
            {
                gateHp = 900f + mission.enemyPower * 350f;
                gate = new GameObject("SiegeGate"); gate.transform.SetParent(arena, false); gate.transform.position = new Vector3(28f, 0f, 80f);
                PrimitiveFactory.Box("GateWallLeft", gate.transform, new Vector3(0f, 4f, -13f), new Vector3(3f, 8f, 18f), ProceduralMaterials.Mudbrick);
                PrimitiveFactory.Box("GateWallRight", gate.transform, new Vector3(0f, 4f, 13f), new Vector3(3f, 8f, 18f), ProceduralMaterials.Mudbrick);
                PrimitiveFactory.Box("GateDoor", gate.transform, new Vector3(0f, 3f, 0f), new Vector3(1.2f, 6f, 8f), ProceduralMaterials.Wood);
                PrimitiveFactory.Box("GateCrack", gate.transform, new Vector3(-0.7f, 3.2f, 0f), new Vector3(0.15f, 4.5f, 0.35f), ProceduralMaterials.Black, new Vector3(0f, 0f, 18f));
                PrimitiveFactory.Cylinder("RamLog", arena, new Vector3(18f, 1.4f, 80f), new Vector3(0.55f, 4.5f, 0.55f), ProceduralMaterials.Wood, new Vector3(0f, 0f, 90f));
                PrimitiveFactory.Box("CatapultBase", arena, new Vector3(-28f, 1f, 66f), new Vector3(4f, 1.4f, 3f), ProceduralMaterials.Wood);
                PrimitiveFactory.Cylinder("CatapultArm", arena, new Vector3(-28f, 3f, 66f), new Vector3(0.22f, 3f, 0.22f), ProceduralMaterials.Wood, new Vector3(0f, 0f, -42f));
            }
            else gateHp = 0f;
        }

        private void SpawnArmies()
        {
            units.Clear();
            HeroDef hero = data.Hero(state.selectedHeroId);
            GameObject heroObject = HeroFactory.CreateHero(hero.id, arena, new Vector3(-24f, 0f, 80f), 1.15f);
            BattleUnit heroUnit = heroObject.AddComponent<BattleUnit>();
            heroUnit.Init(this, true, "hero", hero.hp, hero.damage, hero.range, hero.speed);
            heroUnit.isHero = true; heroUnit.heroId = hero.id; units.Add(heroUnit);

            int friendlyBudget = Mathf.Min(49, state.ArmyCount);
            string[] types = { "infantry", "spear", "archer", "chariot", "priest" };
            int spawned = 0;
            foreach (string type in types)
            {
                int count = Mathf.Min(state.CountOf(type), friendlyBudget - spawned);
                for (int i = 0; i < count; i++) { SpawnUnit(true, type, FormationPosition(spawned, true), 1f); spawned++; }
            }
            int enemyCount = Mathf.Clamp(mission.enemyCount + (raidDefense ? 6 : 0), 8, 50);
            for (int i = 0; i < enemyCount; i++)
            {
                string type = types[i % types.Length];
                SpawnUnit(false, type, FormationPosition(i, false), mission.enemyPower);
            }
            FormationAnchor = new Vector3(-20f, 0f, 80f);
        }

        private Vector3 FormationPosition(int index, bool friendly)
        {
            int col = index % 10; int row = index / 10;
            float x = friendly ? -28f + row * 2.2f : 34f - row * 2.2f;
            return new Vector3(x, 0f, 68f + col * 2.5f);
        }

        private void SpawnUnit(bool friendly, string type, Vector3 position, float power)
        {
            UnitDef def = data.Unit(type);
            string visualHero = friendly ? (type == "archer" ? "hatshepsut" : type == "priest" ? "isis" : type == "spear" ? "ramses" : "khufu") : "ramses";
            GameObject obj = HeroFactory.CreateHero(visualHero, arena, position, type == "chariot" ? 0.9f : 0.78f);
            obj.name = (friendly ? "Friendly_" : "Enemy_") + type;
            if (!friendly) TintEnemy(obj);
            if (type == "chariot") BuildChariot(obj.transform, friendly);
            BattleUnit unit = obj.AddComponent<BattleUnit>();
            float tech = friendly ? 1f + state.TechnologyBonus("army", data) : 1f;
            unit.Init(this, friendly, type, def.hp * power * tech, def.damage * power, def.range, def.speed);
            units.Add(unit);
        }

        private void BuildChariot(Transform root, bool friendly)
        {
            PrimitiveFactory.Box("ChariotCab", root, new Vector3(0f, 0.75f, -0.7f), new Vector3(1.5f, 0.9f, 1.1f), friendly ? ProceduralMaterials.Gold : ProceduralMaterials.Red);
            PrimitiveFactory.Cylinder("WheelLeft", root, new Vector3(-0.85f, 0.65f, -0.7f), new Vector3(0.65f, 0.12f, 0.65f), ProceduralMaterials.Wood, new Vector3(0f, 0f, 90f));
            PrimitiveFactory.Cylinder("WheelRight", root, new Vector3(0.85f, 0.65f, -0.7f), new Vector3(0.65f, 0.12f, 0.65f), ProceduralMaterials.Wood, new Vector3(0f, 0f, 90f));
            PrimitiveFactory.Capsule("HorseBody", root, new Vector3(0f, 1.05f, 1.5f), new Vector3(0.65f, 0.65f, 1.15f), ProceduralMaterials.Get("horse", new Color(0.36f,0.22f,0.12f), 0.45f), new Vector3(90f, 0f, 0f));
            PrimitiveFactory.Sphere("HorseHead", root, new Vector3(0f, 1.55f, 2.45f), new Vector3(0.42f, 0.55f, 0.75f), ProceduralMaterials.Get("horse", new Color(0.36f,0.22f,0.12f), 0.45f));
        }
        private void TintEnemy(GameObject obj)
        {
            foreach (Renderer renderer in obj.GetComponentsInChildren<Renderer>())
                if (renderer.sharedMaterial == ProceduralMaterials.Linen || renderer.sharedMaterial == ProceduralMaterials.Turquoise)
                    renderer.sharedMaterial = ProceduralMaterials.Red;
        }

        private void ApplyFormation(Formation formation)
        {
            int index = 0;
            foreach (BattleUnit unit in units)
            {
                if (!unit.friendly || unit.isHero) continue;
                switch (formation)
                {
                    case Formation.Block: unit.formationOffset = new Vector3((index / 6) * 2.1f, 0f, (index % 6 - 2.5f) * 2.2f); break;
                    case Formation.Wedge: int row = Mathf.FloorToInt(Mathf.Sqrt(index)); unit.formationOffset = new Vector3(-row * 2.2f, 0f, (index - row * row - row) * 2.1f); break;
                    case Formation.Circle: float angle = index * Mathf.PI * 2f / 24f; unit.formationOffset = new Vector3(Mathf.Cos(angle) * 10f, 0f, Mathf.Sin(angle) * 10f); break;
                    default: unit.formationOffset = new Vector3((index / 12) * 2.2f, 0f, (index % 12 - 5.5f) * 2.2f); break;
                }
                index++;
            }
        }

        public BattleUnit FindTarget(BattleUnit seeker)
        {
            BattleUnit best = null; float bestDistance = float.MaxValue;
            foreach (BattleUnit unit in units)
            {
                if (unit == seeker || unit.friendly == seeker.friendly || unit.hp <= 0f || !unit.gameObject.activeInHierarchy) continue;
                if (HasGate && seeker.friendly && unit.transform.position.x > 28f) continue;
                float distance = Vector3.Distance(seeker.transform.position, unit.transform.position);
                if (distance < bestDistance) { bestDistance = distance; best = unit; }
            }
            return best;
        }
        public BattleUnit FindWoundedAlly(BattleUnit seeker)
        {
            BattleUnit best = null; float ratio = 0.98f;
            foreach (BattleUnit unit in units)
            {
                if (!unit.friendly || unit.hp <= 0f) continue;
                float current = unit.hp / unit.maxHp;
                if (current < ratio) { ratio = current; best = unit; }
            }
            return best;
        }
        public Vector3 ObjectiveFor(BattleUnit unit)
        {
            if (HasGate && unit.friendly) return new Vector3(26f, 0f, 80f);
            return unit.friendly ? new Vector3(38f, 0f, 80f) : new Vector3(-30f, 0f, 80f);
        }
        public float DamageMultiplier(BattleUnit unit)
        {
            float multiplier = unit.friendly ? 1f + state.TechnologyBonus("army", data) : 1f;
            if (unit.friendly && CurrentFormation == Formation.Wedge && Order == ArmyOrder.Attack) multiplier *= 1.12f;
            if (unit.friendly && CurrentFormation == Formation.Circle && Order == ArmyOrder.Hold) multiplier *= 0.9f;
            return multiplier;
        }
        public void DamageGate(float amount)
        {
            gateHp -= amount;
            SpawnEffect(new Vector3(27f, 3f, 80f), ProceduralMaterials.Wood);
            if (gateHp <= 0f && gate != null) { gate.transform.rotation = Quaternion.Euler(0f, 0f, 72f); gate.transform.position += Vector3.down * 2f; }
        }
        public void SpawnProjectile(Vector3 from, BattleUnit target, float damage, string attackerType)
        {
            GameObject arrow = PrimitiveFactory.Cylinder("ArrowProjectile", arena, from, new Vector3(0.035f, 0.45f, 0.035f), ProceduralMaterials.Wood, new Vector3(90f, 0f, 0f));
            Projectile projectile = arrow.AddComponent<Projectile>();
            projectile.target = target; projectile.damage = damage; projectile.attackerType = attackerType;
        }
        public void SpawnEffect(Vector3 position, Material material)
        {
            GameObject effect = PrimitiveFactory.Sphere("BattleEffect", arena, position, Vector3.one * 0.55f, material);
            Destroy(effect, 0.35f);
        }
        public void UseHeroAbility()
        {
            if (!IsRunning || abilityCooldown > 0f) return;
            abilityCooldown = 18f;
            BattleUnit hero = units.Find(u => u.isHero && u.hp > 0f);
            if (hero == null) return;
            switch (hero.heroId)
            {
                case "hatshepsut":
                    foreach (BattleUnit enemy in units) if (!enemy.friendly && enemy.hp > 0f) SpawnProjectile(hero.transform.position + Vector3.up * 3f, enemy, 55f, "archer");
                    break;
                case "ramses":
                    hero.transform.position += hero.transform.forward * 7f;
                    foreach (BattleUnit enemy in units) if (!enemy.friendly && Vector3.Distance(hero.transform.position, enemy.transform.position) < 7f) enemy.TakeDamage(90f, "chariot");
                    if (HasGate) DamageGate(260f);
                    break;
                case "isis":
                    foreach (BattleUnit ally in units) if (ally.friendly) ally.Heal(130f);
                    SpawnEffect(hero.transform.position + Vector3.up * 3f, ProceduralMaterials.Turquoise);
                    break;
                default:
                    foreach (BattleUnit enemy in units) if (!enemy.friendly && Vector3.Distance(hero.transform.position, enemy.transform.position) < 13f) enemy.TakeDamage(95f, "hero");
                    SpawnEffect(hero.transform.position + Vector3.up * 3f, ProceduralMaterials.Gold);
                    break;
            }
        }
        public void OnUnitDied(BattleUnit unit) => CheckEnd();
        private void Update()
        {
            if (!IsRunning) return;
            abilityCooldown -= Time.deltaTime;
            CheckEnd();
        }
        private void CheckEnd()
        {
            if (!IsRunning) return;
            int friendlyAlive = units.FindAll(u => u.friendly && u.hp > 0f).Count;
            int enemyAlive = units.FindAll(u => !u.friendly && u.hp > 0f).Count;
            if (enemyAlive == 0 || friendlyAlive == 0)
            {
                IsRunning = false;
                BattleFinished?.Invoke(enemyAlive == 0, friendlyAlive);
            }
        }
        private void ClearArena()
        {
            if (arena != null) Destroy(arena.gameObject);
            units.Clear(); gate = null; gateHp = 0f;
        }
    }
}

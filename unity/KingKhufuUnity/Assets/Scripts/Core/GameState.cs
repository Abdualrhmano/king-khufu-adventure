using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace KingKhufu.Core
{
    [Serializable] public class BuildingState { public string id; public int level; public int daysRemaining; }
    [Serializable] public class DiplomacyState { public string faction; public int relation; public int truceDays; public bool allied; }

    [Serializable]
    public sealed class GameState
    {
        public int gold = 420;
        public int wheat = 320;
        public int stone = 220;
        public int papyrus = 90;
        public int reputation = 10;
        public int day = 1;
        public int seasonIndex;
        public string selectedHeroId = "khufu";
        public int completedMissions;
        public int victories;
        public List<BuildingState> buildings = new List<BuildingState>();
        public List<string> technologies = new List<string>();
        public List<string> unlockedHeroes = new List<string> { "khufu" };
        public List<string> ownedProvinces = new List<string> { "p1", "p2" };
        public List<DiplomacyState> diplomacy = new List<DiplomacyState>
        {
            new DiplomacyState { faction = "النوبة", relation = -10 },
            new DiplomacyState { faction = "الهكسوس", relation = -35 },
            new DiplomacyState { faction = "الحيثيون", relation = -25 }
        };
        public int infantry = 10;
        public int spear = 6;
        public int archer = 6;
        public int chariot = 1;
        public int priest = 2;
        public string formation = "line";
        public float musicVolume = 0.7f;
        public float voiceVolume = 1f;

        public int ArmyCount => infantry + spear + archer + chariot + priest;
        public string SeasonName => seasonIndex == 0 ? "آخت — الفيضان" : seasonIndex == 1 ? "بيريت — النمو" : "شمو — الحصاد";
        public float WheatSeasonMultiplier => seasonIndex == 0 ? 0.75f : seasonIndex == 1 ? 1.1f : 1.45f;
        public float PriceSeasonMultiplier => seasonIndex == 0 ? 1.2f : seasonIndex == 2 ? 0.85f : 1f;

        public BuildingState Building(string id)
        {
            BuildingState found = buildings.Find(b => b.id == id);
            if (found == null) { found = new BuildingState { id = id, level = id == "palace" || id == "farm" || id == "market" || id == "barracks" ? 1 : 0 }; buildings.Add(found); }
            return found;
        }
        public int BuildingLevel(string id) => Building(id).level;
        public int WorkerSlots => Mathf.Clamp(1 + BuildingLevel("palace"), 2, 3);
        public int ActiveConstructions => buildings.FindAll(b => b.daysRemaining > 0).Count;
        public int ArmyCap => 24 + BuildingLevel("barracks") * 12;
        public bool HasTechnology(string id) => technologies.Contains(id);
        public float TechnologyBonus(string branch, KingKhufu.Data.GameData data)
        {
            float bonus = 0f;
            foreach (var tech in data.Technologies) if (tech.branch == branch && technologies.Contains(tech.id)) bonus += tech.bonusPercent / 100f;
            return bonus;
        }
        public int CountOf(string unitId)
        {
            switch (unitId) { case "spear": return spear; case "archer": return archer; case "chariot": return chariot; case "priest": return priest; default: return infantry; }
        }
        public void AddUnit(string unitId, int amount)
        {
            switch (unitId) { case "spear": spear += amount; break; case "archer": archer += amount; break; case "chariot": chariot += amount; break; case "priest": priest += amount; break; default: infantry += amount; break; }
        }
        public bool Spend(int goldCost, int wheatCost = 0, int stoneCost = 0, int papyrusCost = 0)
        {
            if (gold < goldCost || wheat < wheatCost || stone < stoneCost || papyrus < papyrusCost) return false;
            gold -= goldCost; wheat -= wheatCost; stone -= stoneCost; papyrus -= papyrusCost; return true;
        }
    }

    public static class SaveSystem
    {
        private static string PathName => Path.Combine(Application.persistentDataPath, "king-khufu-save.json");
        public static void Save(GameState state) => File.WriteAllText(PathName, JsonUtility.ToJson(state, true));
        public static GameState Load()
        {
            if (!File.Exists(PathName)) return new GameState();
            try { return JsonUtility.FromJson<GameState>(File.ReadAllText(PathName)) ?? new GameState(); }
            catch (Exception ex) { Debug.LogWarning("Save load failed, starting fresh: " + ex.Message); return new GameState(); }
        }
        public static void Delete() { if (File.Exists(PathName)) File.Delete(PathName); }
    }
}

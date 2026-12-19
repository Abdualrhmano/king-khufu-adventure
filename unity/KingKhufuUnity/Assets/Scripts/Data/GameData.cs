using System;
using System.Collections.Generic;
using UnityEngine;

namespace KingKhufu.Data
{
    [Serializable] public class BuildingDef { public string id; public string nameAr; public string effect; public int baseGold; public int baseStone; public int baseDays; }
    [Serializable] public class BuildingList { public List<BuildingDef> buildings = new List<BuildingDef>(); }
    [Serializable] public class TechnologyDef { public string id; public string branch; public int tier; public string nameAr; public int gold; public int papyrus; public int bonusPercent; }
    [Serializable] public class TechnologyList { public List<TechnologyDef> technologies = new List<TechnologyDef>(); }
    [Serializable] public class ProvinceDef { public string id; public string nameAr; public int incomeGold; public int incomeWheat; public float x; public float z; }
    [Serializable] public class MissionDef { public string id; public string provinceId; public string type; public string nameAr; public int enemyCount; public float enemyPower; public int rewardGold; public int rewardWheat; public string unlockHero; }
    [Serializable] public class CampaignData { public List<ProvinceDef> provinces = new List<ProvinceDef>(); public List<MissionDef> missions = new List<MissionDef>(); }
    [Serializable] public class HeroDef { public string id; public string nameAr; public string roleAr; public float hp; public float damage; public float speed; public float range; public string abilityAr; public int unlockMission; }
    [Serializable] public class HeroList { public List<HeroDef> heroes = new List<HeroDef>(); }
    [Serializable] public class UnitDef { public string id; public string nameAr; public int gold; public int wheat; public float hp; public float damage; public float range; public float speed; public string counter; }
    [Serializable] public class UnitList { public List<UnitDef> units = new List<UnitDef>(); }
    [Serializable] public class DialogueLine { public string id; public string heroId; public string textAr; public string expression; public List<string> choices = new List<string>(); }
    [Serializable] public class DialogueList { public List<DialogueLine> lines = new List<DialogueLine>(); }

    public sealed class GameData
    {
        public List<BuildingDef> Buildings { get; private set; }
        public List<TechnologyDef> Technologies { get; private set; }
        public CampaignData Campaign { get; private set; }
        public List<HeroDef> Heroes { get; private set; }
        public List<UnitDef> Units { get; private set; }
        public List<DialogueLine> Dialogue { get; private set; }

        public static GameData Load()
        {
            return new GameData
            {
                Buildings = LoadJson<BuildingList>("Data/buildings").buildings,
                Technologies = LoadJson<TechnologyList>("Data/technologies").technologies,
                Campaign = LoadJson<CampaignData>("Data/campaign"),
                Heroes = LoadJson<HeroList>("Data/heroes").heroes,
                Units = LoadJson<UnitList>("Data/units").units,
                Dialogue = LoadJson<DialogueList>("Data/dialogue").lines
            };
        }

        private static T LoadJson<T>(string path) where T : new()
        {
            TextAsset asset = Resources.Load<TextAsset>(path);
            if (asset == null) { Debug.LogError("Missing Resources JSON: " + path); return new T(); }
            return JsonUtility.FromJson<T>(asset.text) ?? new T();
        }

        public HeroDef Hero(string id) => Heroes.Find(h => h.id == id) ?? Heroes[0];
        public UnitDef Unit(string id) => Units.Find(u => u.id == id) ?? Units[0];
        public BuildingDef Building(string id) => Buildings.Find(b => b.id == id);
        public DialogueLine Line(string id) => Dialogue.Find(l => l.id == id) ?? Dialogue[0];
    }
}

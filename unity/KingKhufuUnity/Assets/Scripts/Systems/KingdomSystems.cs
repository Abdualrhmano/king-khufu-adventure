using System;
using KingKhufu.Core;
using KingKhufu.Data;
using UnityEngine;

namespace KingKhufu.Systems
{
    public sealed class KingdomSystems
    {
        private readonly GameData data;
        private readonly GameState state;
        private readonly System.Random random = new System.Random();
        public KingdomSystems(GameData gameData, GameState gameState) { data = gameData; state = gameState; }

        public string QueueBuilding(string buildingId)
        {
            BuildingDef def = data.Building(buildingId);
            BuildingState building = state.Building(buildingId);
            if (def == null) return "مبنى غير معروف.";
            if (building.level >= 5) return def.nameAr + " وصل للمستوى الأقصى.";
            if (building.daysRemaining > 0) return def.nameAr + " قيد البناء بالفعل.";
            if (state.ActiveConstructions >= state.WorkerSlots) return "طابور العمال ممتلئ. رقِّ القصر لفتح خانة إضافية.";
            int multiplier = building.level + 1;
            int gold = Mathf.RoundToInt(def.baseGold * multiplier * (1f - state.TechnologyBonus("urban", data) * 0.35f));
            int stone = def.baseStone * multiplier;
            if (!state.Spend(gold, 0, stone)) return "الموارد لا تكفي لبناء " + def.nameAr + ".";
            building.daysRemaining = Mathf.Max(1, def.baseDays + building.level - (state.HasTechnology("urban_1") ? 1 : 0));
            return "بدأ بناء " + def.nameAr + " للمستوى " + (building.level + 1) + " خلال " + building.daysRemaining + " يوم.";
        }

        public string SpeedBuilding(string buildingId)
        {
            BuildingState building = state.Building(buildingId);
            if (building.daysRemaining <= 0) return "لا يوجد بناء جارٍ هنا.";
            if (!state.Spend(25)) return "تحتاج 25 ذهبًا للتسريع.";
            building.daysRemaining--;
            if (building.daysRemaining == 0) { building.level++; return "اكتمل البناء ووصل للمستوى " + building.level + "."; }
            return "تم التسريع. تبقى " + building.daysRemaining + " يوم.";
        }

        public int MarketPrice(string resource, bool buying)
        {
            int basePrice = resource == "wheat" ? 2 : resource == "stone" ? 3 : 4;
            float heroDiscount = state.selectedHeroId == "hatshepsut" ? 0.92f : 1f;
            float market = 1f - state.BuildingLevel("market") * 0.04f;
            float price = basePrice * 10f * state.PriceSeasonMultiplier * heroDiscount * market;
            return Mathf.Max(5, Mathf.RoundToInt(buying ? price : price * 0.72f));
        }

        public string Trade(string resource, bool buying, int amount = 20)
        {
            int price = MarketPrice(resource, buying);
            if (buying)
            {
                if (!state.Spend(price)) return "الذهب لا يكفي للشراء.";
                AddResource(resource, amount);
                return "اشتريت " + amount + " من " + ResourceName(resource) + " مقابل " + price + " ذهب.";
            }
            if (GetResource(resource) < amount) return "لا تملك كمية كافية للبيع.";
            AddResource(resource, -amount); state.gold += price;
            return "بعت " + amount + " من " + ResourceName(resource) + " مقابل " + price + " ذهب.";
        }

        public string Recruit(string unitId, int amount = 1)
        {
            UnitDef unit = data.Unit(unitId);
            if (state.ArmyCount + amount > state.ArmyCap) return "سقف الجيش ممتلئ. رقِّ الثكنة.";
            if (!state.Spend(unit.gold * amount, unit.wheat * amount)) return "الموارد لا تكفي لتجنيد " + unit.nameAr + ".";
            state.AddUnit(unitId, amount);
            return "تم تجنيد " + amount + " من " + unit.nameAr + ". الجيش الآن " + state.ArmyCount + "/" + state.ArmyCap + ".";
        }

        public string Research(string technologyId)
        {
            TechnologyDef tech = data.Technologies.Find(t => t.id == technologyId);
            if (tech == null) return "تقنية غير معروفة.";
            if (state.HasTechnology(technologyId)) return "هذه التقنية مبحوثة بالفعل.";
            if (tech.tier > 1 && !state.HasTechnology(tech.branch + "_" + (tech.tier - 1))) return "ابحث المستوى السابق أولًا.";
            int papyrus = Mathf.RoundToInt(tech.papyrus * (1f - state.BuildingLevel("observatory") * 0.06f));
            if (!state.Spend(tech.gold, 0, 0, papyrus)) return "الذهب أو البردي لا يكفي للبحث.";
            state.technologies.Add(technologyId);
            return "اكتمل بحث " + tech.nameAr + ": مكافأة " + tech.bonusPercent + "٪.";
        }

        public string CivilQuest(string questId)
        {
            switch (questId)
            {
                case "dam":
                    if (!state.Spend(0, 0, 45)) return "إصلاح السد يحتاج 45 حجرًا.";
                    state.wheat += 90; state.reputation += 3; return "أُصلح السد، وزاد القمح والسمعة.";
                case "market":
                    if (state.ArmyCount < 8) return "حماية السوق تحتاج 8 جنود على الأقل.";
                    state.gold += 75; state.reputation += 2; return "حُمي السوق وعادت القوافل. +75 ذهب.";
                case "punt":
                    if (!state.Spend(60, 40)) return "قافلة بونت تحتاج 60 ذهبًا و40 قمحًا.";
                    state.papyrus += 45; state.gold += 130; return "عادت قافلة بونت بالبخور والبردي والذهب.";
                case "feast":
                    if (!state.Spend(0, 70)) return "وليمة المعبد تحتاج 70 قمحًا.";
                    state.reputation += 5; state.papyrus += 20; return "أُقيمت وليمة المعبد وارتفعت السمعة.";
                default: return "مهمة مدنية غير معروفة.";
            }
        }

        public string Diplomacy(string faction, string action)
        {
            DiplomacyState entry = state.diplomacy.Find(d => d.faction == faction);
            if (entry == null) return "فصيل غير معروف.";
            if (action == "gift")
            {
                if (!state.Spend(80, 40)) return "الهدية تحتاج 80 ذهبًا و40 قمحًا.";
                entry.relation += 18; return "أُرسلت هدية إلى " + faction + ". العلاقة الآن " + entry.relation + ".";
            }
            if (action == "truce")
            {
                if (entry.relation < -20) return faction + " يرفض الهدنة. أرسل هدية أولًا.";
                if (!state.Spend(50)) return "الهدنة تحتاج 50 ذهبًا.";
                entry.truceDays = 12; entry.relation += 8; return "هدنة مع " + faction + " لمدة 12 يومًا.";
            }
            if (entry.relation < 25) return "التحالف يحتاج علاقة 25 على الأقل مع " + faction + ".";
            if (!state.Spend(150, 0, 0, 30)) return "التحالف يحتاج 150 ذهبًا و30 برديًا.";
            entry.allied = true; entry.relation += 15;
            return "تحالفت مع " + faction + ". ستقل الغارات وتزيد التجارة.";
        }

        public string AdvanceDay(out bool raidIncoming, out string raidFaction)
        {
            raidIncoming = false; raidFaction = string.Empty;
            state.day++;
            if ((state.day - 1) % 10 == 0 && state.day > 1) state.seasonIndex = (state.seasonIndex + 1) % 3;
            float economy = 1f + state.TechnologyBonus("economy", data);
            int taxes = Mathf.RoundToInt((35 + state.BuildingLevel("market") * 12 + state.ownedProvinces.Count * 6) * economy);
            int wheatIncome = Mathf.RoundToInt((30 + state.BuildingLevel("farm") * 28) * state.WheatSeasonMultiplier * economy);
            int stoneIncome = 8 + state.BuildingLevel("quarry") * 14;
            int papyrusIncome = 4 + state.BuildingLevel("temple") * 5 + state.BuildingLevel("observatory") * 4;
            int food = state.ArmyCount;
            state.gold += taxes; state.wheat += wheatIncome - food; state.stone += stoneIncome; state.papyrus += papyrusIncome;
            if (state.wheat < 0) { state.reputation = Mathf.Max(0, state.reputation - 2); state.wheat = 0; }
            foreach (ProvinceDef province in data.Campaign.provinces)
                if (state.ownedProvinces.Contains(province.id)) { state.gold += province.incomeGold / 3; state.wheat += province.incomeWheat / 3; }

            string completed = string.Empty;
            foreach (BuildingState building in state.buildings)
            {
                if (building.daysRemaining <= 0) continue;
                building.daysRemaining--;
                if (building.daysRemaining == 0) { building.level++; completed += " اكتمل " + data.Building(building.id).nameAr + " مستوى " + building.level + "."; }
            }
            foreach (DiplomacyState entry in state.diplomacy)
            {
                if (entry.truceDays > 0) entry.truceDays--;
                if (!entry.allied && entry.truceDays == 0 && entry.relation < -15 && random.NextDouble() < 0.16)
                { raidIncoming = true; raidFaction = entry.faction; }
            }
            string allianceTrade = state.diplomacy.Exists(d => d.allied) ? " دخل تحالف تجاري +25 ذهب." : string.Empty;
            if (allianceTrade.Length > 0) state.gold += 25;
            return "اليوم " + state.day + " — " + state.SeasonName + ". ضرائب +" + taxes + "، قمح +" + wheatIncome + " وإطعام -" + food + "، حجر +" + stoneIncome + "، بردي +" + papyrusIncome + "." + completed + allianceTrade;
        }

        public string CompleteMission(MissionDef mission, bool victory, int survivors)
        {
            if (!victory)
            {
                state.reputation = Mathf.Max(0, state.reputation - 2);
                return "انتهت المعركة بالتراجع. أعد التجنيد وجرّب تشكيلًا آخر.";
            }
            state.victories++;
            int missionIndex = data.Campaign.missions.IndexOf(mission);
            if (missionIndex == state.completedMissions) state.completedMissions++;
            if (!state.ownedProvinces.Contains(mission.provinceId)) state.ownedProvinces.Add(mission.provinceId);
            state.gold += mission.rewardGold; state.wheat += mission.rewardWheat; state.reputation += 3;
            string unlock = string.Empty;
            if (!string.IsNullOrEmpty(mission.unlockHero) && !state.unlockedHeroes.Contains(mission.unlockHero))
            {
                state.unlockedHeroes.Add(mission.unlockHero);
                unlock = " فُتحت شخصية " + data.Hero(mission.unlockHero).nameAr + ".";
            }
            return "نصر في " + mission.nameAr + "! غنائم +" + mission.rewardGold + " ذهب و+" + mission.rewardWheat + " قمح. الناجون " + survivors + "." + unlock;
        }

        private int GetResource(string resource) => resource == "wheat" ? state.wheat : resource == "stone" ? state.stone : state.papyrus;
        private void AddResource(string resource, int amount)
        {
            if (resource == "wheat") state.wheat += amount; else if (resource == "stone") state.stone += amount; else state.papyrus += amount;
        }
        private string ResourceName(string resource) => resource == "wheat" ? "القمح" : resource == "stone" ? "الحجر" : "البردي";
    }
}

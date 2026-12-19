using System.Collections.Generic;
using KingKhufu.Battle;
using KingKhufu.Data;
using KingKhufu.Dialogue;
using KingKhufu.Systems;
using KingKhufu.UI;
using KingKhufu.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace KingKhufu.Core
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        private GameData data;
        private GameState state;
        private KingdomSystems systems;
        private CityBuilder city;
        private RtsBattle battle;
        private DialogueSystem dialogue;
        private RtsCameraController cameraController;
        private Font font;
        private Text resourceText;
        private Text messageText;
        private GameObject sidePanel;
        private Transform sideContent;
        private Text sideTitle;
        private GameObject battleBar;
        private MissionDef activeMission;
        private bool activeRaid;
        private GameObject heroDisplay;

        private void Awake()
        {
            EnsureRenderPipeline();
            data = GameData.Load();
            state = SaveSystem.Load();
            systems = new KingdomSystems(data, state);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCamera();
            city = new GameObject("KhufuCity").AddComponent<CityBuilder>();
            city.Build(data, state);
            battle = new GameObject("KhufuBattle").AddComponent<RtsBattle>();
            battle.BattleFinished += OnBattleFinished;
            BuildHeroDisplay();
            BuildUi();
            ShowCityPanel();
            SetMessage("أهلًا بك في مملكة خوفو. ابنِ المدينة، جنّد الجيش، ثم افتح الحملة حتى قادش.");
            dialogue.Play("intro_1", heroDisplay.GetComponent<HeroRig>(), choice =>
            {
                if (choice == 0) { state.gold += 60; state.papyrus += 25; state.formation = "wedge"; SetMessage("اخترت التجنيد والحرب: +60 ذهب و+25 بردي وتشكيل إسفين."); }
                else if (choice == 1) { state.wheat += 80; state.stone += 60; state.reputation += 2; SetMessage("اخترت البناء والإطعام: +80 قمح و+60 حجر وسمعة +2."); }
                else { state.reputation += 3; state.formation = "block"; SetMessage("اخترت بركة المعبد: سمعة +3 وتشكيل كتلة."); }
                RefreshHud();
            });
        }

        private void EnsureRenderPipeline()
        {
            if (GraphicsSettings.defaultRenderPipeline == null)
            {
                UniversalRenderPipelineAsset urp = UniversalRenderPipelineAsset.Create();
                urp.renderScale = 0.92f;
                urp.shadowDistance = 110f;
                GraphicsSettings.defaultRenderPipeline = urp;
                QualitySettings.renderPipeline = urp;
            }
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void BuildCamera()
        {
            Camera main = Camera.main;
            if (main == null)
            {
                var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                main = cameraObject.GetComponent<Camera>();
            }
            main.clearFlags = CameraClearFlags.Skybox;
            main.nearClipPlane = 0.3f;
            main.farClipPlane = 420f;
            main.fieldOfView = 48f;
            cameraController = main.gameObject.AddComponent<RtsCameraController>();
            cameraController.SetFocus(new Vector3(0f, 0f, 4f), 78f);
            main.gameObject.AddComponent<AdaptiveQuality>();
        }

        private void BuildHeroDisplay()
        {
            if (heroDisplay != null) Destroy(heroDisplay);
            heroDisplay = HeroFactory.CreateHero(state.selectedHeroId, transform, new Vector3(0f, 0f, 27f), 1.35f);
            heroDisplay.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }

        private void BuildUi()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                eventSystem.transform.SetParent(transform, false);
            }
            var canvasObject = new GameObject("KhufuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = canvasObject.transform;

            GameObject top = UiFactory.Panel(root, "TopBar", new Vector2(0f, 0.90f), new Vector2(1f, 1f), new Color(0.02f, 0.05f, 0.12f, 0.94f));
            UiFactory.Text(top.transform, "Title", "مملكة خوفو", font, 30, new Vector2(0.78f, 0f), new Vector2(0.99f, 1f), new Color(1f, 0.78f, 0.25f), TextAnchor.MiddleRight);
            resourceText = UiFactory.Text(top.transform, "Resources", string.Empty, font, 21, new Vector2(0.01f, 0f), new Vector2(0.78f, 1f), Color.white, TextAnchor.MiddleRight);

            GameObject messagePanel = UiFactory.Panel(root, "MessagePanel", new Vector2(0.18f, 0.82f), new Vector2(0.82f, 0.90f), new Color(0.02f, 0.05f, 0.12f, 0.82f));
            messageText = UiFactory.Text(messagePanel.transform, "Message", string.Empty, font, 21, Vector2.zero, Vector2.one, Color.white, TextAnchor.MiddleCenter);

            sidePanel = UiFactory.Panel(root, "SidePanel", new Vector2(0.68f, 0.16f), new Vector2(0.99f, 0.82f), new Color(0.03f, 0.06f, 0.13f, 0.94f));
            sideTitle = UiFactory.Text(sidePanel.transform, "SideTitle", string.Empty, font, 27, new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.99f), new Color(1f, 0.78f, 0.25f), TextAnchor.MiddleRight);
            sideContent = UiFactory.Panel(sidePanel.transform, "SideContent", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.89f), Color.clear).transform;

            GameObject bottom = UiFactory.Panel(root, "BottomBar", new Vector2(0f, 0f), new Vector2(1f, 0.14f), new Color(0.02f, 0.05f, 0.12f, 0.96f));
            string[] labels = { "المدينة", "السوق", "التجنيد", "التقنيات", "الحملة", "الأبطال", "يوم جديد", "حفظ" };
            System.Action[] actions = { ShowCityPanel, ShowMarketPanel, ShowRecruitPanel, ShowTechPanel, ShowCampaignPanel, ShowHeroPanel, AdvanceDay, SaveGame };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                float right = 1f - i / (float)labels.Length;
                float left = 1f - (i + 1) / (float)labels.Length;
                UiFactory.Button(bottom.transform, labels[i], font, new Vector2(left + 0.004f, 0.12f), new Vector2(right - 0.004f, 0.88f), () => actions[index]());
            }

            battleBar = UiFactory.Panel(root, "BattleBar", new Vector2(0.02f, 0.16f), new Vector2(0.66f, 0.30f), new Color(0.10f, 0.03f, 0.03f, 0.92f));
            string[] battleLabels = { "هجوم", "ثبات", "تراجع", "خط", "كتلة", "إسفين", "دائرة", "قدرة البطل", "إنهاء" };
            System.Action[] battleActions =
            {
                () => battle.SetOrder(ArmyOrder.Attack), () => battle.SetOrder(ArmyOrder.Hold), () => battle.SetOrder(ArmyOrder.Retreat),
                () => battle.SetFormation(Formation.Line), () => battle.SetFormation(Formation.Block), () => battle.SetFormation(Formation.Wedge),
                () => battle.SetFormation(Formation.Circle), () => battle.UseHeroAbility(), EndBattleManually
            };
            for (int i = 0; i < battleLabels.Length; i++)
            {
                int index = i;
                UiFactory.Button(battleBar.transform, battleLabels[i], font, new Vector2(i / 9f + 0.004f, 0.15f), new Vector2((i + 1) / 9f - 0.004f, 0.85f), () => battleActions[index]());
            }
            battleBar.SetActive(false);

            dialogue = gameObject.AddComponent<DialogueSystem>();
            dialogue.Init(data, root, font);
            RefreshHud();
        }

        private void ClearSide(string title)
        {
            sideTitle.text = ArabicText.Shape(title);
            for (int i = sideContent.childCount - 1; i >= 0; i--) Destroy(sideContent.GetChild(i).gameObject);
        }
        private void AddRow(int index, int count, string label, System.Action action)
        {
            float height = 1f / Mathf.Max(1, count);
            float top = 1f - index * height;
            UiFactory.Button(sideContent, label, font, new Vector2(0f, top - height + 0.006f), new Vector2(1f, top - 0.006f), () => { action(); RefreshHud(); });
        }
        private void AddInfo(int index, int count, string label)
        {
            float height = 1f / Mathf.Max(1, count);
            float top = 1f - index * height;
            UiFactory.Text(sideContent, "Info" + index, label, font, 20, new Vector2(0f, top - height), new Vector2(1f, top), Color.white, TextAnchor.MiddleRight);
        }

        private void ShowCityPanel()
        {
            cameraController.SetFocus(new Vector3(0f, 0f, 4f), 78f);
            ClearSide("المدينة والمباني");
            int rows = data.Buildings.Count + 4;
            AddInfo(0, rows, "طابور العمال: " + state.ActiveConstructions + "/" + state.WorkerSlots + " — اضغط المبنى للبناء أو الترقية");
            for (int i = 0; i < data.Buildings.Count; i++)
            {
                BuildingDef def = data.Buildings[i];
                BuildingState building = state.Building(def.id);
                string status = building.daysRemaining > 0 ? "قيد البناء " + building.daysRemaining + " يوم" : "مستوى " + building.level + "/5";
                AddRow(i + 1, rows, def.nameAr + " — " + status, () =>
                {
                    SetMessage(building.daysRemaining > 0 ? systems.SpeedBuilding(def.id) : systems.QueueBuilding(def.id));
                    city.RefreshBuildings(); ShowCityPanel();
                });
            }
            string[] quests = { "dam", "market", "punt", "feast" };
            string[] questNames = { "مهمة مدنية: إصلاح السد", "مهمة مدنية: حماية السوق", "مهمة مدنية: قافلة بونت", "مهمة مدنية: وليمة المعبد" };
            for (int i = 0; i < quests.Length; i++)
            {
                int index = i;
                AddRow(data.Buildings.Count + 1 + i, rows, questNames[i], () =>
                {
                    dialogue.Play(index == 1 ? "civil_market" : "civil_dam", heroDisplay.GetComponent<HeroRig>(), _ =>
                    {
                        SetMessage(systems.CivilQuest(quests[index])); RefreshHud();
                    });
                });
            }
        }

        private void ShowMarketPanel()
        {
            ClearSide("السوق الفرعوني");
            string[] resources = { "wheat", "stone", "papyrus" };
            string[] names = { "قمح", "حجر", "بردي" };
            for (int i = 0; i < resources.Length; i++)
            {
                int index = i;
                AddRow(i * 2, 7, "شراء 20 " + names[i] + " — " + systems.MarketPrice(resources[i], true) + " ذهب", () => { SetMessage(systems.Trade(resources[index], true)); ShowMarketPanel(); });
                AddRow(i * 2 + 1, 7, "بيع 20 " + names[i] + " — " + systems.MarketPrice(resources[i], false) + " ذهب", () => { SetMessage(systems.Trade(resources[index], false)); ShowMarketPanel(); });
            }
            AddInfo(6, 7, "الأسعار تتأثر بالموسم ومستوى السوق وحتشبسوت إن قادت.");
        }

        private void ShowRecruitPanel()
        {
            ClearSide("الثكنة والتجنيد");
            int rows = data.Units.Count * 2 + 1;
            AddInfo(0, rows, "الجيش " + state.ArmyCount + "/" + state.ArmyCap + " — المضادات: رماح ضد عربات، رماة ضد رماح، مشاة ضد رماة");
            for (int i = 0; i < data.Units.Count; i++)
            {
                UnitDef unit = data.Units[i];
                AddRow(i * 2 + 1, rows, unit.nameAr + " ×1 — عندك " + state.CountOf(unit.id) + " — " + unit.gold + " ذهب و" + unit.wheat + " قمح",
                    () => { SetMessage(systems.Recruit(unit.id, 1)); ShowRecruitPanel(); });
                AddRow(i * 2 + 2, rows, unit.nameAr + " ×5", () => { SetMessage(systems.Recruit(unit.id, 5)); ShowRecruitPanel(); });
            }
        }

        private void ShowTechPanel()
        {
            ClearSide("التقنيات: اقتصاد وجيش وعمران");
            for (int i = 0; i < data.Technologies.Count; i++)
            {
                TechnologyDef tech = data.Technologies[i];
                string branch = tech.branch == "economy" ? "اقتصاد" : tech.branch == "army" ? "جيش" : "عمران";
                string status = state.HasTechnology(tech.id) ? "مبحوثة" : tech.gold + " ذهب و" + tech.papyrus + " بردي";
                AddRow(i, data.Technologies.Count, branch + " " + tech.tier + ": " + tech.nameAr + " — " + status,
                    () => { SetMessage(systems.Research(tech.id)); ShowTechPanel(); });
            }
        }

        private void ShowCampaignPanel()
        {
            ClearSide("الحملة والدبلوماسية");
            int rows = data.Campaign.missions.Count + state.diplomacy.Count * 3 + 1;
            AddInfo(0, rows, "المقاطعات المملوكة " + state.ownedProvinces.Count + "/12 — المهمات المكتملة " + state.completedMissions + "/12");
            for (int i = 0; i < data.Campaign.missions.Count; i++)
            {
                MissionDef mission = data.Campaign.missions[i];
                bool unlocked = i <= state.completedMissions;
                string province = data.Campaign.provinces[i].nameAr;
                AddRow(i + 1, rows, (unlocked ? "" : "مقفل: ") + province + " — " + mission.nameAr + " — عدو " + mission.enemyCount,
                    () => { if (unlocked) StartMission(mission, false); else SetMessage("أكمل المهمة السابقة لفتح " + province + "."); });
            }
            int row = data.Campaign.missions.Count + 1;
            foreach (DiplomacyState entry in state.diplomacy)
            {
                DiplomacyState captured = entry;
                AddRow(row++, rows, captured.faction + ": هدية — علاقة " + captured.relation, () => { SetMessage(systems.Diplomacy(captured.faction, "gift")); ShowCampaignPanel(); });
                AddRow(row++, rows, captured.faction + ": هدنة" + (captured.truceDays > 0 ? " (" + captured.truceDays + " يوم)" : string.Empty), () => { SetMessage(systems.Diplomacy(captured.faction, "truce")); ShowCampaignPanel(); });
                AddRow(row++, rows, captured.faction + ": تحالف" + (captured.allied ? " — مفعّل" : string.Empty), () => { SetMessage(systems.Diplomacy(captured.faction, "alliance")); ShowCampaignPanel(); });
            }
        }

        private void ShowHeroPanel()
        {
            ClearSide("القادة الأبطال");
            for (int i = 0; i < data.Heroes.Count; i++)
            {
                HeroDef hero = data.Heroes[i];
                bool unlocked = state.unlockedHeroes.Contains(hero.id);
                string label = hero.nameAr + " — " + hero.roleAr + " — " + hero.abilityAr + (unlocked ? (state.selectedHeroId == hero.id ? " — القائد الحالي" : " — اختيار") : " — تُفتح بالمهمة " + hero.unlockMission);
                AddRow(i, data.Heroes.Count + 1, label, () =>
                {
                    if (!unlocked) { SetMessage(hero.nameAr + " لم تُفتح بعد."); return; }
                    state.selectedHeroId = hero.id; BuildHeroDisplay(); SetMessage("القائد الآن: " + hero.nameAr + ".");
                    dialogue.Play(hero.id == "khufu" ? "intro_1" : hero.id == "hatshepsut" ? "intro_2" : hero.id == "ramses" ? "intro_3" : "intro_4",
                        heroDisplay.GetComponent<HeroRig>(), _ => { });
                    ShowHeroPanel();
                });
            }
            AddInfo(data.Heroes.Count, data.Heroes.Count + 1, "البورتريهات الحالية مضمّنة، ويمكن استبدال النموذج والصوت بأصول مرخصة من مجلدات Resources.");
        }

        private void StartMission(MissionDef mission, bool raid)
        {
            activeMission = mission; activeRaid = raid;
            string line = mission.type == "final" ? "kadesh" : "campaign_start";
            dialogue.Play(line, heroDisplay.GetComponent<HeroRig>(), _ =>
            {
                sidePanel.SetActive(false); battleBar.SetActive(true);
                cameraController.SetFocus(new Vector3(0f, 0f, 80f), 82f);
                battle.StartMission(data, state, mission, raid);
                SetMessage("بدأت " + mission.nameAr + ". أوامر: هجوم وثبات وتراجع، وتشكيلات خط وكتلة وإسفين ودائرة.");
            });
        }

        private void OnBattleFinished(bool victory, int survivors)
        {
            battleBar.SetActive(false); sidePanel.SetActive(true);
            cameraController.SetFocus(new Vector3(0f, 0f, 4f), 78f);
            if (activeMission != null) SetMessage(systems.CompleteMission(activeMission, victory, survivors));
            if (activeRaid && victory) { state.gold += 90; SetMessage("صُدّت الغارة المضادة. غنائم +90 ذهب."); }
            activeMission = null; activeRaid = false;
            SaveSystem.Save(state); RefreshHud(); ShowCampaignPanel();
        }
        private void EndBattleManually()
        {
            battle.StopBattle();
            OnBattleFinished(false, 0);
        }

        private void AdvanceDay()
        {
            string report = systems.AdvanceDay(out bool raid, out string faction);
            SetMessage(report);
            city.RefreshBuildings(); RefreshHud(); ShowCityPanel();
            if (raid)
            {
                MissionDef defense = data.Campaign.missions[Mathf.Clamp(state.completedMissions, 0, data.Campaign.missions.Count - 1)];
                SetMessage(report + " غارة مضادة من " + faction + " تقترب من مخزن القمح!");
                StartMission(defense, true);
            }
        }
        private void SaveGame()
        {
            SaveSystem.Save(state);
            SetMessage("حُفظ تقدم المملكة في ملف JSON على الجهاز.");
        }
        private void RefreshHud()
        {
            if (resourceText == null) return;
            resourceText.text = ArabicText.Shape("اليوم " + state.day + " | " + state.SeasonName + " | ذهب " + state.gold + " | قمح " + state.wheat + " | حجر " + state.stone + " | بردي " + state.papyrus + " | جيش " + state.ArmyCount + "/" + state.ArmyCap + " | سمعة " + state.reputation);
        }
        private void SetMessage(string message)
        {
            if (messageText != null) messageText.text = ArabicText.Shape(message);
            RefreshHud();
        }
        private void OnApplicationPause(bool paused) { if (paused) SaveSystem.Save(state); }
        private void OnApplicationQuit() => SaveSystem.Save(state);
    }
}

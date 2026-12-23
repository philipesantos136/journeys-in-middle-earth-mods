using System;
using System.Collections.Generic;
using System.IO;
using FFG.Common;
using FFG.JIME;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Janela modal nativa (NGUI) clonada de UIOptionsPage para selecao rapida de campanha,
    /// missao e numero de herois (debug). Usa slot -1 (kEditorSaveIndex) e pula o prologo.
    /// </summary>
    public static class MissionSelectorModal
    {
        public const string ModalObjectName = "JimeMods_MissionSelectorModal";

        private static bool registered;
        private static bool initialSelectionDone;
        private static GameObject cachedModal;

        private static readonly List<CampaignModel> campaigns = new List<CampaignModel>(8);
        private static int selectedCampaignIndex;
        private static int selectedMissionIndex;
        private static int heroCount = MissionSelectorRules.MinHeroes;

        private static UILabel campaignValueLabel;
        private static UILabel missionValueLabel;
        private static UILabel missionSubLabel;
        private static UILabel heroesValueLabel;
        private static UILabel heroesSubLabel;
        private static UIButton playButton;

        public static void Register()
        {
            if (registered)
            {
                return;
            }
            StartUpMenuPatch.MissionsButtonClicked += OnMissionsButtonClicked;
            registered = true;
        }

        public static void Unregister()
        {
            if (!registered)
            {
                return;
            }
            StartUpMenuPatch.MissionsButtonClicked -= OnMissionsButtonClicked;
            registered = false;
        }

        private static void OnMissionsButtonClicked()
        {
            if (!ModPreferences.IsEnabled(Feature.MissionSelector))
            {
                return;
            }
            StartUpMenuController controller = UnityEngine.Object.FindObjectOfType<StartUpMenuController>();
            if (controller == null)
            {
                return;
            }
            ToggleModal(controller);
        }

        public static GameObject ToggleModal(StartUpMenuController controller)
        {
            if (controller == null)
            {
                return null;
            }

            if (cachedModal != null)
            {
                bool nextState = !cachedModal.activeSelf;
                cachedModal.SetActive(nextState);
                if (nextState)
                {
                    RefreshData();
                    RefreshLabels();
                    PlayWindowSound(open: true);
                }
                else
                {
                    PlayWindowSound(open: false);
                }
                return cachedModal;
            }

            cachedModal = CreateModalFromOptionsPage(controller);
            if (cachedModal != null)
            {
                cachedModal.SetActive(true);
                RefreshData();
                RefreshLabels();
                PlayWindowSound(open: true);
            }
            return cachedModal;
        }

        public static void CloseModal()
        {
            if (cachedModal != null && cachedModal.activeSelf)
            {
                cachedModal.SetActive(false);
                PlayWindowSound(open: false);
            }
        }

        private static GameObject CreateModalFromOptionsPage(StartUpMenuController controller)
        {
            if (SingletonBehaviour<UI_Game>.Instance == null ||
                SingletonBehaviour<UI_Game>.Instance.MenuPage == null ||
                SingletonBehaviour<UI_Game>.Instance.MenuPage.OptionsPage == null)
            {
                return null;
            }

            UIOptionsPage optionsPage = SingletonBehaviour<UI_Game>.Instance.MenuPage.OptionsPage;
            Transform rootParent = optionsPage.transform.parent != null ? optionsPage.transform.parent : controller.transform.parent;
            int layer = optionsPage.gameObject.layer;

            UIPanel optionsPanel = optionsPage.GetComponent<UIPanel>();
            int modalPanelDepth = optionsPanel != null ? optionsPanel.depth + 6 : 52;

            GameObject modal = new GameObject(ModalObjectName);
            modal.layer = layer;
            modal.transform.SetParent(rootParent, false);
            modal.transform.localScale = Vector3.one;
            modal.transform.localPosition = Vector3.zero;

            UIPanel panel = modal.AddComponent<UIPanel>();
            panel.depth = modalPanelDepth;

            // 1. Escurecimento de fundo
            Transform srcDarkening = optionsPage.transform.Find("z_Darkening");
            if (srcDarkening != null)
            {
                GameObject darkening = UnityEngine.Object.Instantiate(srcDarkening.gameObject, modal.transform, false);
                darkening.name = "z_Darkening";
                darkening.SetActive(true);
                UIButton darkBtn = darkening.GetComponent<UIButton>();
                if (darkBtn != null)
                {
                    darkBtn.onClick = new List<EventDelegate>();
                    darkBtn.onClick.Add(new EventDelegate(CloseModal));
                }
                UIEventListener darkListener = darkening.GetComponent<UIEventListener>();
                if (darkListener != null)
                {
                    UnityEngine.Object.Destroy(darkListener);
                }
            }

            // 2. Moldura principal (720 x 500)
            int bgDepth = 10;
            Transform srcBg = optionsPage.transform.Find("Options_BG");
            if (srcBg != null)
            {
                GameObject bg = UnityEngine.Object.Instantiate(srcBg.gameObject, modal.transform, false);
                bg.name = "Options_BG";
                bg.SetActive(true);
                ClearAnchors(bg);
                bg.transform.localScale = Vector3.one;
                bg.transform.localPosition = Vector3.zero;

                UIWidget bgWidget = bg.GetComponent<UIWidget>();
                if (bgWidget != null)
                {
                    bgWidget.width = 720;
                    bgWidget.height = 500;
                    bgDepth = bgWidget.depth;
                }

                BoxCollider bgCollider = bg.GetComponent<BoxCollider>();
                if (bgCollider != null)
                {
                    bgCollider.size = new Vector3(720f, 500f, 0f);
                }
            }

            int baseDepth = bgDepth + 5;

            // 3. Titulo
            Transform srcTitle = optionsPage.transform.Find("Label_Options");
            GameObject labelTemplate = srcTitle != null ? srcTitle.gameObject : null;
            if (labelTemplate != null)
            {
                CreateLabel(modal.transform, labelTemplate, "Label_Title", "Missões", new Vector3(0f, 195f, 0f), 620, 32, baseDepth);
            }

            GameObject btnTemplate = null;
            if (controller.MenuButtons != null && controller.MenuButtons.Length > 0)
            {
                SlidingElement preferred = controller.MenuButtons.Length > 3 && controller.MenuButtons[3] != null
                    ? controller.MenuButtons[3]
                    : controller.MenuButtons[0];
                if (preferred != null)
                {
                    btnTemplate = preferred.gameObject;
                }
            }

            if (labelTemplate != null && btnTemplate != null)
            {
                // Secao: Campanha (y = 110)
                CreateLabel(modal.transform, labelTemplate, "Label_CampaignHeader", "Campanha", new Vector3(0f, 146f, 0f), 500, 18, baseDepth);
                CreateCompactButton(modal.transform, btnTemplate, "Btn_CampaignPrev", "<", new Vector3(-285f, 110f, 0f), 64, 52, baseDepth, OnCampaignPrev);
                campaignValueLabel = CreateLabel(modal.transform, labelTemplate, "Label_CampaignValue", "-", new Vector3(0f, 110f, 0f), 470, 22, baseDepth);
                CreateCompactButton(modal.transform, btnTemplate, "Btn_CampaignNext", ">", new Vector3(285f, 110f, 0f), 64, 52, baseDepth, OnCampaignNext);

                // Secao: Missao (y = 20)
                CreateLabel(modal.transform, labelTemplate, "Label_MissionHeader", "Missão", new Vector3(0f, 58f, 0f), 500, 18, baseDepth);
                CreateCompactButton(modal.transform, btnTemplate, "Btn_MissionPrev", "<", new Vector3(-285f, 20f, 0f), 64, 52, baseDepth, OnMissionPrev);
                missionValueLabel = CreateLabel(modal.transform, labelTemplate, "Label_MissionValue", "-", new Vector3(0f, 20f, 0f), 470, 22, baseDepth);
                CreateCompactButton(modal.transform, btnTemplate, "Btn_MissionNext", ">", new Vector3(285f, 20f, 0f), 64, 52, baseDepth, OnMissionNext);
                missionSubLabel = CreateLabel(modal.transform, labelTemplate, "Label_MissionSub", "", new Vector3(0f, -20f, 0f), 600, 17, baseDepth);

                // Secao: Herois (y = -85)
                CreateLabel(modal.transform, labelTemplate, "Label_HeroesHeader", "Heróis", new Vector3(0f, -52f, 0f), 500, 18, baseDepth);
                CreateCompactButton(modal.transform, btnTemplate, "Btn_HeroesPrev", "-", new Vector3(-285f, -85f, 0f), 64, 52, baseDepth, OnHeroesDec);
                heroesValueLabel = CreateLabel(modal.transform, labelTemplate, "Label_HeroesValue", "-", new Vector3(0f, -85f, 0f), 470, 22, baseDepth);
                CreateCompactButton(modal.transform, btnTemplate, "Btn_HeroesNext", "+", new Vector3(285f, -85f, 0f), 64, 52, baseDepth, OnHeroesInc);
                heroesSubLabel = CreateLabel(modal.transform, labelTemplate, "Label_HeroesSub", "", new Vector3(0f, -118f, 0f), 640, 15, baseDepth);

                // Rodape: Jogar / Fechar (y = -188)
                GameObject playGo = CreateCompactButton(modal.transform, btnTemplate, "Button_Play", "Jogar", new Vector3(-135f, -188f, 0f), 190, 56, baseDepth, LaunchSelectedMission);
                playButton = playGo != null ? playGo.GetComponent<UIButton>() : null;
                CreateCompactButton(modal.transform, btnTemplate, "Button_Close", "Fechar", new Vector3(135f, -188f, 0f), 190, 56, baseDepth, CloseModal);
            }

            return modal;
        }

        private static UILabel CreateLabel(
            Transform parent,
            GameObject templateGo,
            string name,
            string text,
            Vector3 position,
            int width,
            int fontSize,
            int depth)
        {
            GameObject go = UnityEngine.Object.Instantiate(templateGo, parent, false);
            go.name = name;
            go.SetActive(true);
            ClearAnchors(go);
            StripLocalizers(go);
            go.transform.localScale = Vector3.one;
            go.transform.localPosition = position;

            UILabel label = go.GetComponent<UILabel>();
            if (label != null)
            {
                label.text = text;
                label.width = width;
                label.height = Mathf.Max(26, fontSize + 12);
                label.fontSize = fontSize;
                label.alignment = NGUIText.Alignment.Center;
                label.overflowMethod = UILabel.Overflow.ShrinkContent;
                label.depth = depth;
            }
            return label;
        }

        private static GameObject CreateCompactButton(
            Transform parent,
            GameObject templateGo,
            string name,
            string text,
            Vector3 position,
            int width,
            int height,
            int baseDepth,
            EventDelegate.Callback onClick)
        {
            GameObject go = UnityEngine.Object.Instantiate(templateGo, parent, false);
            go.name = name;
            go.SetActive(true);
            ClearAnchors(go);
            StripLocalizers(go);

            SlidingElement sliding = go.GetComponent<SlidingElement>();
            if (sliding != null)
            {
                UnityEngine.Object.Destroy(sliding);
            }

            Transform dlcBadge = go.transform.Find("Sprite_DLC_Available");
            if (dlcBadge != null)
            {
                UnityEngine.Object.Destroy(dlcBadge.gameObject);
            }

            go.transform.localScale = Vector3.one;
            go.transform.localPosition = position;

            UIWidget rootWidget = go.GetComponent<UIWidget>();
            if (rootWidget != null)
            {
                rootWidget.width = width;
                rootWidget.height = height;
                rootWidget.depth = baseDepth + 2;
            }

            UISprite[] sprites = go.GetComponentsInChildren<UISprite>(true);
            for (int i = 0; i < sprites.Length; i++)
            {
                sprites[i].width = width;
                sprites[i].height = height;
                if (sprites[i].depth <= baseDepth)
                {
                    sprites[i].depth = baseDepth + 2 + i;
                }
            }

            UILabel label = go.GetComponentInChildren<UILabel>(true);
            if (label != null)
            {
                label.text = text;
                label.width = Mathf.Max(24, width - 12);
                label.height = Mathf.Max(24, height - 8);
                label.alignment = NGUIText.Alignment.Center;
                label.overflowMethod = UILabel.Overflow.ShrinkContent;
                label.depth = baseDepth + 6;
            }

            BoxCollider collider = go.GetComponent<BoxCollider>();
            if (collider != null)
            {
                collider.size = new Vector3(width, height, 0f);
                collider.center = Vector3.zero;
                collider.enabled = true;
            }

            UIButton uiButton = go.GetComponent<UIButton>();
            if (uiButton != null)
            {
                uiButton.onClick = new List<EventDelegate>();
                uiButton.onClick.Add(new EventDelegate(delegate ()
                {
                    if (SingletonBehaviour<AudioController>.Instance != null)
                    {
                        SingletonBehaviour<AudioController>.Instance.PlayDefaultButtonSound(next: true);
                    }
                    if (onClick != null)
                    {
                        onClick();
                    }
                }));
                uiButton.isEnabled = true;
            }

            UIEventListener oldListener = go.GetComponent<UIEventListener>();
            if (oldListener != null)
            {
                UnityEngine.Object.Destroy(oldListener);
            }

            return go;
        }

        private static void RefreshData()
        {
            Chapter1Controller.EnsureCustomAdventuresRegisteredInCollection();
            Chapter1Localization.RegisterAll();
            Chapter2Localization.RegisterAll();
            Chapter3Localization.RegisterAll();

            int prevCampaignId = GetSelectedCampaign() != null ? GetSelectedCampaign().Id : -1;
            int prevAdventureId = GetSelectedAdventure() != null ? GetSelectedAdventure().Id : -1;

            campaigns.Clear();
            List<CampaignModel> loaded = UserCollectionManager.GetCampaigns(ownedOnly: true, ignoreQuestLauncher: true);
            if (loaded != null)
            {
                for (int i = 0; i < loaded.Count; i++)
                {
                    CampaignModel camp = loaded[i];
                    if (camp != null && camp.Adventures != null && camp.Adventures.Length > 0)
                    {
                        campaigns.Add(camp);
                    }
                }
            }

            int[] campaignIds = new int[campaigns.Count];
            for (int i = 0; i < campaigns.Count; i++)
            {
                campaignIds[i] = campaigns[i].Id;
            }

            if (!initialSelectionDone)
            {
                selectedCampaignIndex = MissionSelectorRules.FindPreferredCampaignIndex(campaignIds, MissionSelectorRules.PreferredCampaignId);
                CampaignModel initialCamp = GetSelectedCampaign();
                if (initialCamp != null)
                {
                    selectedMissionIndex = MissionSelectorRules.FindInitialMissionIndex(initialCamp.Id, GetAdventureIds(initialCamp));
                }
                else
                {
                    selectedMissionIndex = 0;
                }
                initialSelectionDone = true;
            }
            else
            {
                int foundCamp = -1;
                for (int i = 0; i < campaigns.Count; i++)
                {
                    if (campaigns[i].Id == prevCampaignId)
                    {
                        foundCamp = i;
                        break;
                    }
                }
                selectedCampaignIndex = foundCamp >= 0 ? foundCamp : 0;

                CampaignModel camp = GetSelectedCampaign();
                if (camp != null && camp.Adventures != null && camp.Adventures.Length > 0)
                {
                    int foundAdv = -1;
                    for (int i = 0; i < camp.Adventures.Length; i++)
                    {
                        if (camp.Adventures[i] != null && camp.Adventures[i].Id == prevAdventureId)
                        {
                            foundAdv = i;
                            break;
                        }
                    }
                    selectedMissionIndex = foundAdv >= 0 ? foundAdv : 0;
                }
                else
                {
                    selectedMissionIndex = 0;
                }
            }

            heroCount = MissionSelectorRules.ClampHeroCount(heroCount, ModPreferences.IsEnabled(Feature.SevenPlayers));
        }

        private static void OnCampaignPrev()
        {
            if (campaigns.Count == 0)
            {
                return;
            }
            selectedCampaignIndex = MissionSelectorRules.WrapIndex(selectedCampaignIndex, -1, campaigns.Count);
            selectedMissionIndex = 0;
            RefreshLabels();
        }

        private static void OnCampaignNext()
        {
            if (campaigns.Count == 0)
            {
                return;
            }
            selectedCampaignIndex = MissionSelectorRules.WrapIndex(selectedCampaignIndex, 1, campaigns.Count);
            selectedMissionIndex = 0;
            RefreshLabels();
        }

        private static void OnMissionPrev()
        {
            CampaignModel camp = GetSelectedCampaign();
            if (camp == null || camp.Adventures == null || camp.Adventures.Length == 0)
            {
                return;
            }
            selectedMissionIndex = MissionSelectorRules.WrapIndex(selectedMissionIndex, -1, camp.Adventures.Length);
            RefreshLabels();
        }

        private static void OnMissionNext()
        {
            CampaignModel camp = GetSelectedCampaign();
            if (camp == null || camp.Adventures == null || camp.Adventures.Length == 0)
            {
                return;
            }
            selectedMissionIndex = MissionSelectorRules.WrapIndex(selectedMissionIndex, 1, camp.Adventures.Length);
            RefreshLabels();
        }

        private static void OnHeroesDec()
        {
            heroCount = MissionSelectorRules.ClampHeroCount(heroCount - 1, ModPreferences.IsEnabled(Feature.SevenPlayers));
            RefreshLabels();
        }

        private static void OnHeroesInc()
        {
            heroCount = MissionSelectorRules.ClampHeroCount(heroCount + 1, ModPreferences.IsEnabled(Feature.SevenPlayers));
            RefreshLabels();
        }

        private static void RefreshLabels()
        {
            CampaignModel camp = GetSelectedCampaign();
            AdventureModel adv = GetSelectedAdventure();

            if (campaignValueLabel != null)
            {
                campaignValueLabel.text = camp != null
                    ? ResolveLocalized(camp.TitleKey, camp.name) + " (#" + camp.Id.ToString() + ")"
                    : "Nenhuma campanha";
            }

            if (missionValueLabel != null)
            {
                if (adv != null)
                {
                    string missionName = ResolveLocalized(adv.NameKey, adv.name);
                    missionValueLabel.text = MissionSelectorRules.BuildMissionTitleLine(selectedMissionIndex + 1, missionName, adv.Id);
                }
                else
                {
                    missionValueLabel.text = "Nenhuma missão";
                }
            }

            if (missionSubLabel != null)
            {
                if (adv != null)
                {
                    string loc = ResolveLocalized(adv.LocationKey, "");
                    string kind = adv.Type == AdventureTypes.Battleboard ? "Batalha" : "Jornada";
                    missionSubLabel.text = string.IsNullOrEmpty(loc) ? kind : (loc + " · " + kind);
                }
                else
                {
                    missionSubLabel.text = "";
                }
            }

            if (heroesValueLabel != null)
            {
                heroesValueLabel.text = heroCount.ToString() + " Heróis";
            }

            if (heroesSubLabel != null)
            {
                List<HeroModel> heroes = GetAvailableHeroes();
                List<string> names = new List<string>(heroCount);
                int count = Math.Min(heroCount, heroes.Count);
                for (int i = 0; i < count; i++)
                {
                    names.Add(ResolveLocalized(heroes[i].NameKey, heroes[i].name));
                }
                heroesSubLabel.text = string.Join(", ", names.ToArray());
            }

            if (playButton != null)
            {
                playButton.isEnabled = camp != null && adv != null && GetAvailableHeroes().Count >= MissionSelectorRules.MinHeroes;
            }
        }

        private static void LaunchSelectedMission()
        {
            if (LevelLoader.IsLoading)
            {
                return;
            }

            CampaignModel campaign = GetSelectedCampaign();
            AdventureModel adventure = GetSelectedAdventure();
            if (campaign == null || adventure == null)
            {
                return;
            }

            List<HeroModel> availableHeroes = GetAvailableHeroes();
            List<RoleModel> availableRoles = UserCollectionManager.GetRoles(ownedOnly: true);
            if (availableHeroes == null || availableHeroes.Count < MissionSelectorRules.MinHeroes || availableRoles == null || availableRoles.Count == 0)
            {
                Debug.LogWarning("[JimeMods.MissionSelector] Herois ou papeis insuficientes para iniciar a missao de debug.");
                return;
            }

            int actualHeroCount = Math.Min(
                MissionSelectorRules.ClampHeroCount(heroCount, ModPreferences.IsEnabled(Feature.SevenPlayers)),
                availableHeroes.Count);

            SerializedGame data = new SerializedGame();
            data.CampaignId = campaign.Id;
            data.CurrentAdventureId = adventure.Id;
            data.PartyName = "Debug";
            data.CampaignDifficulty = (int)GameDifficulty.Normal;
            data.IsHardcore = false;
            data.CompletedAdventureIds = new List<int>(
                MissionSelectorRules.GetPriorCompletedAdventureIds(GetAdventureIds(campaign), selectedMissionIndex));

            List<ProductModel> ownedProducts = UserCollectionManager.GetProducts(ownedOnly: true);
            if (ownedProducts != null)
            {
                data.ProductIds = new List<int>(ownedProducts.Count);
                for (int i = 0; i < ownedProducts.Count; i++)
                {
                    if (ownedProducts[i] != null)
                    {
                        data.ProductIds.Add(ownedProducts[i].Id);
                    }
                }
            }
            else
            {
                data.ProductIds = new List<int>();
            }

            HashSet<int> usedRoleIds = new HashSet<int>();
            data.HeroInfo = new SerializedHero[actualHeroCount];
            for (int i = 0; i < actualHeroCount; i++)
            {
                HeroModel hero = availableHeroes[i];
                RoleModel role = PickRoleForHero(hero, availableRoles, usedRoleIds, i);

                SerializedHero sHero = new SerializedHero(hero.Id);
                if (role != null)
                {
                    sHero.RoleId = role.Id;
                    sHero.AvailableXP.Add(new SerializedRole(role.Id, 0));
                    usedRoleIds.Add(role.Id);
                }

                if (hero.DefaultWeapon != null)
                {
                    sHero.HeroItemIds.Add(hero.DefaultWeapon.Id);
                }
                if (hero.DefaultArmor != null)
                {
                    sHero.HeroItemIds.Add(hero.DefaultArmor.Id);
                }
                if (hero.DefaultSecondWeapon != null)
                {
                    sHero.HeroItemIds.Add(hero.DefaultSecondWeapon.Id);
                }

                if (hero.StartingSkills != null)
                {
                    for (int s = 0; s < hero.StartingSkills.Length; s++)
                    {
                        SkillQuantity sq = hero.StartingSkills[s];
                        if (sq != null && sq.Skill != null)
                        {
                            for (int q = 0; q < sq.Quantity; q++)
                            {
                                sHero.EquippedSkillIds.Add(sq.Skill.Id);
                            }
                        }
                    }
                }

                data.HeroInfo[i] = sHero;
            }

            try
            {
                string debugSlotDir = SaveLoadUtility.GetSlotIndexDir(SaveLoadUtility.kEditorSaveIndex);
                if (!Directory.Exists(debugSlotDir))
                {
                    Directory.CreateDirectory(debugSlotDir);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[JimeMods.MissionSelector] Falha ao preparar diretorio do slot de debug: " + ex.Message);
            }

            SingletonBehaviour<GameData>.Instance.CurrentSaveIndex = SaveLoadUtility.kEditorSaveIndex;
            GameData.GlobalVariables.ResetAll(data.HeroInfo.Length);
            SingletonBehaviour<GameData>.Instance.Initialize(data);

            MissionLauncherPatches.PrepareDebugLaunch(adventure.Id);
            Chapter1Controller.SetPendingChapter1Load(adventure.Id == Chapter1Rules.AdventureId);

            CloseModal();
            SingletonBehaviour<LevelLoader>.Instance.TitlescreenToGame(data, adventure, isNew: true);
        }

        private static RoleModel PickRoleForHero(HeroModel hero, List<RoleModel> roles, HashSet<int> usedRoleIds, int fallbackIndex)
        {
            for (int i = 0; i < roles.Count; i++)
            {
                RoleModel candidate = roles[i];
                if (candidate == null || usedRoleIds.Contains(candidate.Id))
                {
                    continue;
                }
                if (!IsHeroRestricted(candidate, hero))
                {
                    return candidate;
                }
            }

            for (int i = 0; i < roles.Count; i++)
            {
                RoleModel candidate = roles[i];
                if (candidate != null && !usedRoleIds.Contains(candidate.Id))
                {
                    return candidate;
                }
            }

            return roles[fallbackIndex % roles.Count];
        }

        private static bool IsHeroRestricted(RoleModel role, HeroModel hero)
        {
            if (role == null || hero == null || role.RestrictedHeroes == null)
            {
                return false;
            }
            for (int i = 0; i < role.RestrictedHeroes.Length; i++)
            {
                if (role.RestrictedHeroes[i] == hero)
                {
                    return true;
                }
            }
            return false;
        }

        private static List<HeroModel> GetAvailableHeroes()
        {
            List<HeroModel> list = UserCollectionManager.GetHeroes(ownedOnly: true);
            if (list == null)
            {
                return new List<HeroModel>();
            }
            return list;
        }

        private static CampaignModel GetSelectedCampaign()
        {
            if (campaigns.Count == 0 || selectedCampaignIndex < 0 || selectedCampaignIndex >= campaigns.Count)
            {
                return null;
            }
            return campaigns[selectedCampaignIndex];
        }

        private static AdventureModel GetSelectedAdventure()
        {
            CampaignModel camp = GetSelectedCampaign();
            if (camp == null || camp.Adventures == null || camp.Adventures.Length == 0)
            {
                return null;
            }
            if (selectedMissionIndex < 0 || selectedMissionIndex >= camp.Adventures.Length)
            {
                return null;
            }
            return camp.Adventures[selectedMissionIndex];
        }

        private static int[] GetAdventureIds(CampaignModel campaign)
        {
            if (campaign == null || campaign.Adventures == null)
            {
                return new int[0];
            }
            int[] ids = new int[campaign.Adventures.Length];
            for (int i = 0; i < campaign.Adventures.Length; i++)
            {
                ids[i] = campaign.Adventures[i] != null ? campaign.Adventures[i].Id : -1;
            }
            return ids;
        }

        private static string ResolveLocalized(string key, string fallback)
        {
            if (string.IsNullOrEmpty(key))
            {
                return fallback ?? "";
            }
            string value = Localization.Get(key, warnIfMissing: false, 0uL);
            if (string.IsNullOrEmpty(value) || value == key)
            {
                return string.IsNullOrEmpty(fallback) ? key : fallback;
            }
            return value;
        }

        private static void ClearAnchors(GameObject go)
        {
            UIRect[] rects = go.GetComponentsInChildren<UIRect>(true);
            for (int i = 0; i < rects.Length; i++)
            {
                rects[i].SetAnchor((Transform)null);
            }
        }

        private static void StripLocalizers(GameObject go)
        {
            UILocalize[] locs = go.GetComponentsInChildren<UILocalize>(true);
            for (int i = 0; i < locs.Length; i++)
            {
                UnityEngine.Object.Destroy(locs[i]);
            }
        }

        private static void PlayWindowSound(bool open)
        {
            if (SingletonBehaviour<AudioController>.Instance == null)
            {
                return;
            }
            if (open)
            {
                SingletonBehaviour<AudioController>.Instance.PlayDefaultWindowOpen();
            }
            else
            {
                SingletonBehaviour<AudioController>.Instance.PlayDefaultButtonSound(next: false);
            }
        }
    }
}

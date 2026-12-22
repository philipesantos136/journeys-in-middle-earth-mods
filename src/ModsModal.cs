using System.Collections.Generic;
using FFG.Common;
using FFG.JIME;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Janela modal nativa (NGUI) clonada de UIOptionsPage (Panel_Options), preservando
    /// a moldura, escurecimento de fundo, fontes, checkboxes UIToggle e botao nativo do jogo.
    /// </summary>
    public static class ModsModal
    {
        public const string ModalObjectName = "JimeMods_ModsModal";

        private static bool registered;
        private static GameObject cachedModal;

        public static void Register()
        {
            if (registered)
            {
                return;
            }
            StartUpMenuPatch.ModsButtonClicked += OnModsButtonClicked;
            registered = true;
        }

        public static void Unregister()
        {
            if (!registered)
            {
                return;
            }
            StartUpMenuPatch.ModsButtonClicked -= OnModsButtonClicked;
            registered = false;
        }

        private static void OnModsButtonClicked()
        {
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
                    RefreshToggles(cachedModal);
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
                RefreshToggles(cachedModal);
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
            int modalPanelDepth = optionsPanel != null ? optionsPanel.depth + 5 : 50;

            GameObject modal = new GameObject(ModalObjectName);
            modal.layer = layer;
            modal.transform.SetParent(rootParent, false);
            modal.transform.localScale = Vector3.one;
            modal.transform.localPosition = Vector3.zero;

            UIPanel panel = modal.AddComponent<UIPanel>();
            panel.depth = modalPanelDepth;

            // 1. Escurecimento de fundo clonado de Panel_Options/z_Darkening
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

            // 2. Moldura principal clonada de Panel_Options/Options_BG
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
                    bgWidget.width = 600;
                    bgWidget.height = 490;
                    bgDepth = bgWidget.depth;
                }

                BoxCollider bgCollider = bg.GetComponent<BoxCollider>();
                if (bgCollider != null)
                {
                    bgCollider.size = new Vector3(600f, 490f, 0f);
                }
            }

            // 3. Titulo clonado de Panel_Options/Label_Options
            Transform srcTitle = optionsPage.transform.Find("Label_Options");
            if (srcTitle != null)
            {
                GameObject title = UnityEngine.Object.Instantiate(srcTitle.gameObject, modal.transform, false);
                title.name = "Label_Title";
                title.SetActive(true);
                ClearAnchors(title);
                StripLocalizers(title);
                title.transform.localScale = Vector3.one;
                title.transform.localPosition = new Vector3(0f, 188f, 0f);

                UILabel titleLabel = title.GetComponent<UILabel>();
                if (titleLabel != null)
                {
                    titleLabel.text = "Mods";
                    titleLabel.depth = bgDepth + 5;
                }
            }

            // 4. Linhas de Toggle clonadas de Toggle_ShowZoomBar (e seu pai Label_ShowZoomBar)
            Transform srcToggle = FindDescendant(optionsPage.transform, "Toggle_ShowZoomBar");
            if (srcToggle != null && srcToggle.parent != null)
            {
                GameObject rowTemplate = srcToggle.parent.gameObject;
                CreateToggleRow(modal.transform, rowTemplate, "Toggle_Radagast", "Radagast, o Castanho", Feature.Radagast, 95f, bgDepth + 5);
                CreateToggleRow(modal.transform, rowTemplate, "Toggle_SevenPlayers", "Suporte a 7 Jogadores", Feature.SevenPlayers, 35f, bgDepth + 5);
                CreateToggleRow(modal.transform, rowTemplate, "Toggle_CustomCampaign", "Campanha Customizada (Dev)", Feature.CustomCampaign, -25f, bgDepth + 5);
                CreateToggleRow(modal.transform, rowTemplate, "Toggle_MissionSelector", "Seletor de Missões (Debug)", Feature.MissionSelector, -85f, bgDepth + 5);
            }

            // 5. Botao Fechar clonado de um botao nativo do menu principal
            if (controller.MenuButtons != null && controller.MenuButtons.Length > 0)
            {
                SlidingElement btnTemplate = controller.MenuButtons.Length > 3 && controller.MenuButtons[3] != null
                    ? controller.MenuButtons[3]
                    : controller.MenuButtons[0];
                if (btnTemplate != null)
                {
                    CreateCloseButton(modal.transform, btnTemplate.gameObject, bgDepth + 5);
                }
            }

            return modal;
        }

        private static void CreateToggleRow(
            Transform parent,
            GameObject rowTemplate,
            string rowName,
            string displayText,
            Feature feature,
            float posY,
            int baseDepth)
        {
            GameObject row = UnityEngine.Object.Instantiate(rowTemplate, parent, false);
            row.name = rowName;
            row.SetActive(true);
            ClearAnchors(row);
            StripLocalizers(row);

            row.transform.localScale = Vector3.one;
            row.transform.localPosition = new Vector3(-210f, posY, 0f);

            UILabel rowLabel = row.GetComponent<UILabel>();
            if (rowLabel != null)
            {
                rowLabel.text = displayText;
                rowLabel.width = 340;
                rowLabel.depth = baseDepth;
            }

            UIToggle toggle = row.GetComponentInChildren<UIToggle>(true);
            if (toggle != null)
            {
                ClearAnchors(toggle.gameObject);
                toggle.transform.localPosition = new Vector3(380f, 0f, 0f);
                toggle.group = 0;
                toggle.optionCanBeNone = true;

                bool initial = ModPreferences.IsEnabled(feature);
                toggle.startsActive = initial;
                toggle.onChange = new List<EventDelegate>();
                toggle.Set(initial, notify: false);

                UIEventListener oldListener = toggle.GetComponent<UIEventListener>();
                if (oldListener != null)
                {
                    UnityEngine.Object.Destroy(oldListener);
                }

                UIWidget[] widgets = toggle.GetComponentsInChildren<UIWidget>(true);
                for (int i = 0; i < widgets.Length; i++)
                {
                    if (widgets[i].depth <= baseDepth)
                    {
                        widgets[i].depth = baseDepth + 2 + i;
                    }
                }

                UIToggle capturedToggle = toggle;
                Feature capturedFeature = feature;
                toggle.onChange.Add(new EventDelegate(delegate ()
                {
                    if (UIToggle.current == capturedToggle)
                    {
                        ModPreferences.SetEnabled(capturedFeature, capturedToggle.value);
                        if (capturedFeature == Feature.MissionSelector)
                        {
                            StartUpMenuPatch.RefreshMissionButtonVisibility();
                            if (!capturedToggle.value)
                            {
                                MissionSelectorModal.CloseModal();
                            }
                        }
                    }
                }));
            }
        }

        private static void CreateCloseButton(Transform parent, GameObject templateGo, int baseDepth)
        {
            GameObject closeBtn = UnityEngine.Object.Instantiate(templateGo, parent, false);
            closeBtn.name = "Button_Close";
            closeBtn.SetActive(true);
            ClearAnchors(closeBtn);
            StripLocalizers(closeBtn);

            SlidingElement sliding = closeBtn.GetComponent<SlidingElement>();
            if (sliding != null)
            {
                UnityEngine.Object.Destroy(sliding);
            }

            Transform dlcBadge = closeBtn.transform.Find("Sprite_DLC_Available");
            if (dlcBadge != null)
            {
                UnityEngine.Object.Destroy(dlcBadge.gameObject);
            }

            closeBtn.transform.localScale = Vector3.one;
            closeBtn.transform.localPosition = new Vector3(0f, -182f, 0f);

            UILabel label = closeBtn.GetComponentInChildren<UILabel>(true);
            if (label != null)
            {
                label.text = "Fechar";
            }

            UIWidget[] widgets = closeBtn.GetComponentsInChildren<UIWidget>(true);
            for (int i = 0; i < widgets.Length; i++)
            {
                if (widgets[i].depth <= baseDepth)
                {
                    widgets[i].depth = baseDepth + 2 + i;
                }
            }

            UIButton uiButton = closeBtn.GetComponent<UIButton>();
            if (uiButton != null)
            {
                uiButton.onClick = new List<EventDelegate>();
                uiButton.onClick.Add(new EventDelegate(CloseModal));
                uiButton.isEnabled = true;
            }

            UIEventListener oldListener = closeBtn.GetComponent<UIEventListener>();
            if (oldListener != null)
            {
                UnityEngine.Object.Destroy(oldListener);
            }
        }

        private static void RefreshToggles(GameObject modal)
        {
            RefreshRowToggle(modal.transform, "Toggle_Radagast", Feature.Radagast);
            RefreshRowToggle(modal.transform, "Toggle_SevenPlayers", Feature.SevenPlayers);
            RefreshRowToggle(modal.transform, "Toggle_CustomCampaign", Feature.CustomCampaign);
            RefreshRowToggle(modal.transform, "Toggle_MissionSelector", Feature.MissionSelector);
        }

        private static void RefreshRowToggle(Transform root, string rowName, Feature feature)
        {
            Transform row = root.Find(rowName);
            if (row == null)
            {
                return;
            }
            UIToggle toggle = row.GetComponentInChildren<UIToggle>(true);
            if (toggle != null)
            {
                toggle.Set(ModPreferences.IsEnabled(feature), notify: false);
            }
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

        private static Transform FindDescendant(Transform root, string targetName)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == targetName)
                {
                    return child;
                }
                Transform nested = FindDescendant(child, targetName);
                if (nested != null)
                {
                    return nested;
                }
            }
            return null;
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

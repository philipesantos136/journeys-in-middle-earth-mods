using System;
using System.Collections.Generic;
using FFG.Common;
using FFG.JIME;
using HarmonyLib;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Botoes "Mods" e "Missoes" no menu principal (ADR 001), clonados de um botao nativo,
    /// posicionados no lado direito da tela e animados em sincronia com os botoes originais.
    /// </summary>
    [HarmonyPatch(typeof(StartUpMenuController), "Show")]
    public static class StartUpMenuPatch
    {
        public const string ButtonLabel = "Mods";
        public const string ButtonObjectName = "JimeMods_ModsButton";
        public const string MissionsButtonLabel = "Missões";
        public const string MissionsButtonObjectName = "JimeMods_MissionsButton";

        public static event Action ModsButtonClicked;
        public static event Action MissionsButtonClicked;

        private static StartUpMenuController activeController;
        private static GameObject activeModsButton;
        private static GameObject activeMissionsButton;
        private static bool menuButtonsVisible;
        private static Vector3 restingPosition = new Vector3(490f, 75f, 0f);
        private static Vector3 missionsRestingPosition = new Vector3(490f, 0f, 0f);

        public static void Postfix(StartUpMenuController __instance)
        {
            EnsureModsButton(__instance);
        }

        public static GameObject EnsureModsButton(StartUpMenuController controller)
        {
            if (controller == null || controller.MenuButtons == null || controller.MenuButtons.Length == 0)
            {
                return null;
            }

            // Prefere Button_Rules (MenuButtons[3], sem selo de DLC); fallback para MenuButtons[0].
            SlidingElement templateElement = controller.MenuButtons.Length > 3 && controller.MenuButtons[3] != null
                ? controller.MenuButtons[3]
                : controller.MenuButtons[0];
            SlidingElement anchor = controller.MenuButtons[0] != null ? controller.MenuButtons[0] : templateElement;
            if (templateElement == null || anchor == null)
            {
                return null;
            }

            restingPosition = ComputeRightPosition(controller.transform, anchor);
            float verticalStep = ComputeVerticalStep(controller.MenuButtons);
            missionsRestingPosition = new Vector3(restingPosition.x, restingPosition.y - verticalStep, restingPosition.z);
            activeController = controller;
            menuButtonsVisible = false;

            Transform existing = controller.transform.Find(ButtonObjectName);
            GameObject button;
            if (existing == null)
            {
                button = CreateClonedButton(controller.transform, templateElement.gameObject);
            }
            else
            {
                button = existing.gameObject;
                button.transform.localScale = Vector3.one;
                button.transform.localPosition = restingPosition;
            }

            activeModsButton = button;
            // Inicia oculto ate ButtonsVisibility(true) ou CoroutineAnimateButtons deslizar os botoes.
            button.SetActive(false);

            Transform existingMissions = controller.transform.Find(MissionsButtonObjectName);
            GameObject missionsButton;
            if (existingMissions == null)
            {
                missionsButton = CreateClonedMenuButton(
                    controller.transform,
                    templateElement.gameObject,
                    MissionsButtonObjectName,
                    MissionsButtonLabel,
                    missionsRestingPosition,
                    OnMissionsButtonClicked);
            }
            else
            {
                missionsButton = existingMissions.gameObject;
                missionsButton.transform.localScale = Vector3.one;
                missionsButton.transform.localPosition = missionsRestingPosition;
            }

            activeMissionsButton = missionsButton;
            missionsButton.SetActive(false);

            return button;
        }

        public static void RefreshMissionButtonVisibility()
        {
            if (activeMissionsButton == null)
            {
                return;
            }
            activeMissionsButton.transform.localPosition = missionsRestingPosition;
            activeMissionsButton.SetActive(menuButtonsVisible && ModPreferences.IsEnabled(Feature.MissionSelector));
        }

        private static GameObject CreateClonedButton(Transform titleMenuTransform, GameObject templateGo)
        {
            return CreateClonedMenuButton(
                titleMenuTransform,
                templateGo,
                ButtonObjectName,
                ButtonLabel,
                restingPosition,
                OnModsButtonClicked);
        }

        private static GameObject CreateClonedMenuButton(
            Transform titleMenuTransform,
            GameObject templateGo,
            string objectName,
            string labelText,
            Vector3 targetPosition,
            EventDelegate.Callback clickHandler)
        {
            GameObject clone = UnityEngine.Object.Instantiate(templateGo, titleMenuTransform, false);
            clone.name = objectName;
            clone.layer = titleMenuTransform.gameObject.layer;

            // Remove qualquer badge de DLC caso o fallback tenha sido Button_NewCampaign.
            Transform dlcBadge = clone.transform.Find("Sprite_DLC_Available");
            if (dlcBadge != null)
            {
                UnityEngine.Object.Destroy(dlcBadge.gameObject);
            }

            // Remove UILocalize para evitar sobrescrita do texto pelo idioma do jogo.
            UILocalize[] localizers = clone.GetComponentsInChildren<UILocalize>(true);
            for (int i = 0; i < localizers.Length; i++)
            {
                UnityEngine.Object.Destroy(localizers[i]);
            }

            UIRect rect = clone.GetComponent<UIRect>();
            if (rect != null)
            {
                rect.SetAnchor((Transform)null);
            }

            UILabel label = clone.GetComponentInChildren<UILabel>(true);
            if (label != null)
            {
                label.text = labelText;
            }

            // Isola totalmente a lista onClick (nova instancia) para nunca alterar o botao nativo.
            UIButton uiButton = clone.GetComponent<UIButton>();
            if (uiButton != null)
            {
                uiButton.onClick = new List<EventDelegate>();
                uiButton.onClick.Add(new EventDelegate(clickHandler));
                uiButton.isEnabled = true;
            }

            UIEventListener oldListener = clone.GetComponent<UIEventListener>();
            if (oldListener != null)
            {
                UnityEngine.Object.Destroy(oldListener);
            }

            Collider collider = clone.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = true;
            }

            clone.transform.localScale = Vector3.one;
            clone.transform.localPosition = targetPosition;
            return clone;
        }

        private static Vector3 ComputeRightPosition(Transform titleMenuTransform, SlidingElement anchor)
        {
            float rightX = 490f;
            float topY = 75f;

            Transform menuBg = titleMenuTransform.Find("Menu_BG");
            if (menuBg != null)
            {
                rightX = Mathf.Abs(menuBg.localPosition.x);
                Transform table = menuBg.Find("Table");
                if (table != null)
                {
                    topY = menuBg.localPosition.y + table.localPosition.y;
                }
            }
            else if (anchor != null)
            {
                rightX = Mathf.Abs(anchor.transform.localPosition.x) + 490f;
                topY = anchor.transform.localPosition.y;
            }

            return new Vector3(rightX, topY, 0f);
        }

        private static float ComputeVerticalStep(SlidingElement[] buttons)
        {
            if (buttons != null && buttons.Length > 1 && buttons[0] != null && buttons[1] != null)
            {
                float delta = Mathf.Abs(buttons[0].transform.localPosition.y - buttons[1].transform.localPosition.y);
                if (delta > 20f && delta < 200f)
                {
                    return delta;
                }
            }
            return 75f;
        }

        private static void OnModsButtonClicked()
        {
            if (SingletonBehaviour<AudioController>.Instance != null)
            {
                SingletonBehaviour<AudioController>.Instance.PlayDefaultButtonSound(next: true);
            }

            Action handler = ModsButtonClicked;
            if (handler != null)
            {
                handler();
            }
        }

        private static void OnMissionsButtonClicked()
        {
            if (SingletonBehaviour<AudioController>.Instance != null)
            {
                SingletonBehaviour<AudioController>.Instance.PlayDefaultButtonSound(next: true);
            }

            Action handler = MissionsButtonClicked;
            if (handler != null)
            {
                handler();
            }
        }

        [HarmonyPatch(typeof(StartUpMenuController), "ButtonsVisibility")]
        public static class ButtonsVisibilityPatch
        {
            public static void Postfix(StartUpMenuController __instance, bool show)
            {
                if (__instance == activeController)
                {
                    menuButtonsVisible = show;
                    if (activeModsButton != null)
                    {
                        activeModsButton.transform.localPosition = restingPosition;
                        activeModsButton.SetActive(show);
                    }
                    if (activeMissionsButton != null)
                    {
                        activeMissionsButton.transform.localPosition = missionsRestingPosition;
                        activeMissionsButton.SetActive(show && ModPreferences.IsEnabled(Feature.MissionSelector));
                    }
                }
            }
        }

        [HarmonyPatch(typeof(SlidingElement), "SlidingInAnimation")]
        public static class SlidingInSyncPatch
        {
            public static void Postfix(SlidingElement __instance, bool farther)
            {
                if (activeController == null || activeController.MenuButtons == null || activeController.MenuButtons.Length == 0)
                {
                    return;
                }

                if (__instance == activeController.MenuButtons[0])
                {
                    menuButtonsVisible = true;
                    if (activeModsButton != null)
                    {
                        SlidingElement modsSliding = activeModsButton.GetComponent<SlidingElement>();
                        if (modsSliding != null && modsSliding != __instance)
                        {
                            activeModsButton.transform.localPosition = restingPosition;
                            activeModsButton.SetActive(true);
                            activeController.StartCoroutine(modsSliding.SlidingInAnimation(new Vector3(-300f, 0f, 0f), farther));
                        }
                    }

                    if (activeMissionsButton != null && ModPreferences.IsEnabled(Feature.MissionSelector))
                    {
                        SlidingElement missionsSliding = activeMissionsButton.GetComponent<SlidingElement>();
                        if (missionsSliding != null && missionsSliding != __instance)
                        {
                            activeMissionsButton.transform.localPosition = missionsRestingPosition;
                            activeMissionsButton.SetActive(true);
                            activeController.StartCoroutine(missionsSliding.SlidingInAnimation(new Vector3(-300f, 0f, 0f), farther));
                        }
                    }
                }
            }
        }
    }
}

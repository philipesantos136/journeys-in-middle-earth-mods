using System;
using System.Collections.Generic;
using FFG.Common;
using FFG.JIME;
using HarmonyLib;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Botao "Mods" no menu principal (ADR 001), clonado de um botao nativo do menu,
    /// posicionado de forma espelhada no lado direito da tela e animado em sincronia
    /// com os botoes originais (escondido na abertura e deslizando da direita).
    /// </summary>
    [HarmonyPatch(typeof(StartUpMenuController), "Show")]
    public static class StartUpMenuPatch
    {
        public const string ButtonLabel = "Mods";
        public const string ButtonObjectName = "JimeMods_ModsButton";

        public static event Action ModsButtonClicked;

        private static StartUpMenuController activeController;
        private static GameObject activeModsButton;
        private static Vector3 restingPosition = new Vector3(490f, 75f, 0f);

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
            activeController = controller;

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
            return button;
        }

        private static GameObject CreateClonedButton(Transform titleMenuTransform, GameObject templateGo)
        {
            GameObject clone = UnityEngine.Object.Instantiate(templateGo, titleMenuTransform, false);
            clone.name = ButtonObjectName;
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
                label.text = ButtonLabel;
            }

            // Isola totalmente a lista onClick (nova instancia) para nunca alterar o botao nativo.
            UIButton uiButton = clone.GetComponent<UIButton>();
            if (uiButton != null)
            {
                uiButton.onClick = new List<EventDelegate>();
                uiButton.onClick.Add(new EventDelegate(OnModsButtonClicked));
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
            clone.transform.localPosition = restingPosition;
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

        [HarmonyPatch(typeof(StartUpMenuController), "ButtonsVisibility")]
        public static class ButtonsVisibilityPatch
        {
            public static void Postfix(StartUpMenuController __instance, bool show)
            {
                if (__instance == activeController && activeModsButton != null)
                {
                    activeModsButton.transform.localPosition = restingPosition;
                    activeModsButton.SetActive(show);
                }
            }
        }

        [HarmonyPatch(typeof(SlidingElement), "SlidingInAnimation")]
        public static class SlidingInSyncPatch
        {
            public static void Postfix(SlidingElement __instance, bool farther)
            {
                if (activeController == null || activeModsButton == null ||
                    activeController.MenuButtons == null || activeController.MenuButtons.Length == 0)
                {
                    return;
                }

                if (__instance == activeController.MenuButtons[0])
                {
                    SlidingElement modsSliding = activeModsButton.GetComponent<SlidingElement>();
                    if (modsSliding != null && modsSliding != __instance)
                    {
                        activeModsButton.transform.localPosition = restingPosition;
                        activeModsButton.SetActive(true);
                        activeController.StartCoroutine(modsSliding.SlidingInAnimation(new Vector3(-300f, 0f, 0f), farther));
                    }
                }
            }
        }
    }
}

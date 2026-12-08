using System;
using System.Collections.Generic;
using FFG.Common;
using FFG.JIME;
using HarmonyLib;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Botao "Mods" no menu principal (ADR 001), clonado de um botao nativo do menu e
    /// posicionado de forma espelhada no lado direito da tela para nao colidir com
    /// "DLC Disponivel!", a engrenagem superior direita ou os logos inferiores.
    /// </summary>
    [HarmonyPatch(typeof(StartUpMenuController), "Show")]
    public static class StartUpMenuPatch
    {
        public const string ButtonLabel = "Mods";
        public const string ButtonObjectName = "JimeMods_ModsButton";

        public static event Action ModsButtonClicked;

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

            Transform existing = controller.transform.Find(ButtonObjectName);
            GameObject button;
            if (existing == null)
            {
                button = CreateClonedButton(controller.transform, templateElement.gameObject, anchor);
            }
            else
            {
                button = existing.gameObject;
                PositionButtonOnRight(button, controller.transform, anchor);
            }

            ModsButtonVisibilitySync sync = controller.GetComponent<ModsButtonVisibilitySync>();
            if (sync == null)
            {
                sync = controller.gameObject.AddComponent<ModsButtonVisibilitySync>();
            }
            sync.Initialize(anchor.gameObject, button);

            button.SetActive(anchor.gameObject.activeSelf);
            return button;
        }

        private static GameObject CreateClonedButton(Transform titleMenuTransform, GameObject templateGo, SlidingElement anchor)
        {
            GameObject clone = UnityEngine.Object.Instantiate(templateGo, titleMenuTransform, false);
            clone.name = ButtonObjectName;
            clone.layer = titleMenuTransform.gameObject.layer;

            // Remove comportamento de slide/animacao do botao clonado para manter posicao fixa a direita.
            SlidingElement sliding = clone.GetComponent<SlidingElement>();
            if (sliding != null)
            {
                UnityEngine.Object.Destroy(sliding);
            }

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

            PositionButtonOnRight(clone, titleMenuTransform, anchor);
            return clone;
        }

        private static void PositionButtonOnRight(GameObject button, Transform titleMenuTransform, SlidingElement anchor)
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

            button.transform.localScale = Vector3.one;
            button.transform.localPosition = new Vector3(rightX, topY, 0f);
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
    }

    /// <summary>
    /// Sincroniza a visibilidade do botao Mods com o primeiro botao nativo do menu,
    /// garantindo que ele suma durante animacoes de entrada, transicoes e submenus.
    /// </summary>
    public sealed class ModsButtonVisibilitySync : MonoBehaviour
    {
        private GameObject anchorButton;
        private GameObject modsButton;

        public void Initialize(GameObject anchor, GameObject target)
        {
            anchorButton = anchor;
            modsButton = target;
        }

        private void LateUpdate()
        {
            if (anchorButton == null || modsButton == null)
            {
                return;
            }

            bool shouldBeVisible = anchorButton.activeSelf;
            if (modsButton.activeSelf != shouldBeVisible)
            {
                modsButton.SetActive(shouldBeVisible);
            }
        }
    }
}

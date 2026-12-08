using System;
using FFG.JIME;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Janela modal nativa (NGUI) para ligar/desligar features do mod na tela inicial.
    /// Herda camada, fonte, cores e depth dos rotulos originais do menu.
    /// </summary>
    public static class ModsModal
    {
        public const string ModalObjectName = "JimeMods_ModsModal";

        private static bool registered;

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

            Transform existing = controller.transform.Find(ModalObjectName);
            if (existing != null)
            {
                bool nextState = !existing.gameObject.activeSelf;
                existing.gameObject.SetActive(nextState);
                if (nextState)
                {
                    RefreshLabels(existing.gameObject);
                }
                return existing.gameObject;
            }

            GameObject modal = CreateModal(controller);
            modal.SetActive(true);
            return modal;
        }

        private static GameObject CreateModal(StartUpMenuController controller)
        {
            int layer = controller.gameObject.layer;
            UILabel templateLabel = FindTemplateLabel(controller);
            int baseDepth = templateLabel != null ? templateLabel.depth + 20 : 100;

            GameObject modal = new GameObject(ModalObjectName);
            modal.layer = layer;
            modal.transform.SetParent(controller.transform, false);
            modal.transform.localPosition = Vector3.zero;

            UIPanel panel = modal.AddComponent<UIPanel>();
            panel.depth = baseDepth;

            // Fundo escuro semi-transparente cobrindo a tela para bloquear cliques atras do modal.
            UITexture backdrop = CreateSolidBox(modal.transform, "Backdrop", layer, 2000, 1200, new Color(0f, 0f, 0f, 0.72f), baseDepth);
            NGUITools.AddWidgetCollider(backdrop.gameObject);

            // Caixa principal do modal com borda dourada discreta.
            UITexture border = CreateSolidBox(modal.transform, "Border", layer, 548, 348, new Color(0.72f, 0.58f, 0.28f, 0.95f), baseDepth + 1);
            CreateSolidBox(border.transform, "Background", layer, 540, 340, new Color(0.09f, 0.08f, 0.07f, 0.96f), baseDepth + 2);

            CreateLabel(modal.transform, "Title", "Mods", templateLabel, 480, 44, new Vector3(0f, 120f, 0f), baseDepth + 3, new Color(0.95f, 0.85f, 0.58f, 1f));

            CreateToggleRow(modal.transform, "Toggle_Radagast", "Radagast, o Castanho", Feature.Radagast, templateLabel, new Vector3(0f, 40f, 0f), baseDepth + 3);
            CreateToggleRow(modal.transform, "Toggle_SevenPlayers", "Suporte a 7 Jogadores", Feature.SevenPlayers, templateLabel, new Vector3(0f, -25f, 0f), baseDepth + 3);

            CreateCloseButton(modal, templateLabel, baseDepth + 3);
            return modal;
        }

        private static void CreateToggleRow(
            Transform parent,
            string name,
            string displayName,
            Feature feature,
            UILabel templateLabel,
            Vector3 localPos,
            int depth)
        {
            GameObject row = new GameObject(name);
            row.layer = parent.gameObject.layer;
            row.transform.SetParent(parent, false);
            row.transform.localPosition = localPos;

            UITexture rowBg = CreateSolidBox(row.transform, "RowBg", row.layer, 460, 46, new Color(0.16f, 0.14f, 0.12f, 0.95f), depth);
            UILabel label = CreateLabel(row.transform, "Label", FormatToggleText(displayName, feature), templateLabel, 440, 40, Vector3.zero, depth + 1, Color.white);

            UIButton btn = row.AddComponent<UIButton>();
            btn.tweenTarget = rowBg.gameObject;
            NGUITools.AddWidgetCollider(rowBg.gameObject);

            UIEventListener listener = UIEventListener.Get(rowBg.gameObject);
            listener.onClick = delegate (GameObject go)
            {
                bool next = !ModPreferences.IsEnabled(feature);
                ModPreferences.SetEnabled(feature, next);
                label.text = FormatToggleText(displayName, feature);
            };
        }

        private static void CreateCloseButton(GameObject modal, UILabel templateLabel, int depth)
        {
            GameObject btnGo = new GameObject("Button_Close");
            btnGo.layer = modal.layer;
            btnGo.transform.SetParent(modal.transform, false);
            btnGo.transform.localPosition = new Vector3(0f, -110f, 0f);

            UITexture bg = CreateSolidBox(btnGo.transform, "Bg", modal.layer, 180, 44, new Color(0.32f, 0.16f, 0.12f, 0.95f), depth);
            CreateLabel(btnGo.transform, "Label", "Fechar", templateLabel, 170, 40, Vector3.zero, depth + 1, Color.white);

            UIButton btn = btnGo.AddComponent<UIButton>();
            btn.tweenTarget = bg.gameObject;
            NGUITools.AddWidgetCollider(bg.gameObject);

            UIEventListener listener = UIEventListener.Get(bg.gameObject);
            listener.onClick = delegate (GameObject go)
            {
                modal.SetActive(false);
            };
        }

        private static void RefreshLabels(GameObject modal)
        {
            UpdateRowLabel(modal.transform, "Toggle_Radagast", "Radagast, o Castanho", Feature.Radagast);
            UpdateRowLabel(modal.transform, "Toggle_SevenPlayers", "Suporte a 7 Jogadores", Feature.SevenPlayers);
        }

        private static void UpdateRowLabel(Transform root, string rowName, string displayName, Feature feature)
        {
            Transform row = root.Find(rowName);
            if (row == null)
            {
                return;
            }
            Transform labelTf = row.Find("Label");
            if (labelTf == null)
            {
                return;
            }
            UILabel label = labelTf.GetComponent<UILabel>();
            if (label != null)
            {
                label.text = FormatToggleText(displayName, feature);
            }
        }

        private static string FormatToggleText(string displayName, Feature feature)
        {
            return displayName + ": " + (ModPreferences.IsEnabled(feature) ? "[LIGADO]" : "[DESLIGADO]");
        }

        private static UILabel FindTemplateLabel(StartUpMenuController controller)
        {
            if (controller.MenuButtons == null)
            {
                return null;
            }
            for (int i = 0; i < controller.MenuButtons.Length; i++)
            {
                if (controller.MenuButtons[i] != null)
                {
                    UILabel label = controller.MenuButtons[i].GetComponentInChildren<UILabel>();
                    if (label != null)
                    {
                        return label;
                    }
                }
            }
            return null;
        }

        private static UITexture CreateSolidBox(Transform parent, string name, int layer, int width, int height, Color color, int depth)
        {
            GameObject go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            UITexture tex = go.AddComponent<UITexture>();
            tex.mainTexture = Texture2D.whiteTexture;
            tex.width = width;
            tex.height = height;
            tex.color = color;
            tex.depth = depth;
            return tex;
        }

        private static UILabel CreateLabel(
            Transform parent,
            string name,
            string text,
            UILabel template,
            int width,
            int height,
            Vector3 localPos,
            int depth,
            Color color)
        {
            GameObject go = new GameObject(name);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            UILabel label = go.AddComponent<UILabel>();
            if (template != null)
            {
                if (template.font != null)
                {
                    label.font = template.font;
                }
                else if (template.trueTypeFont != null)
                {
                    label.trueTypeFont = template.trueTypeFont;
                }
                if (template.fontSize > 0)
                {
                    label.fontSize = template.fontSize;
                }
                label.fontStyle = template.fontStyle;
            }
            label.text = text;
            label.width = width;
            label.height = height;
            label.color = color;
            label.depth = depth;
            return label;
        }
    }
}

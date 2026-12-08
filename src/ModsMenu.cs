using System;
using FFG.JIME;
using HarmonyLib;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Menu Mods no menu principal (ADR 001). Este patch apenas acrescenta um botao a direita
    /// dos botoes nativos: <see cref="StartUpMenuController.MenuButtons"/>, os callbacks e as
    /// animacoes originais continuam intocados, e nada e criado quando o menu nao expoe botoes
    /// nativos (sem referencial de posicao, um botao solto cairia no canto do menu).
    /// Compilado tambem pelo Add-Type do Windows PowerShell (C# 5): sem sintaxe de C# 6+.
    /// </summary>
    [HarmonyPatch(typeof(StartUpMenuController), "Show")]
    public static class StartUpMenuPatch
    {
        /// <summary>Rotulo do botao; os testes o usam para achar o controle.</summary>
        public const string ButtonLabel = "Mods";

        /// <summary>
        /// Nome fixo do GameObject: e por ele que o patch reconhece o botao da abertura
        /// anterior e evita duplicar o controle a cada Show().
        /// </summary>
        public const string ButtonObjectName = "JimeMods_ModsButton";

        /// <summary>
        /// Ponto de ligacao do modal Mods (P1.P3b): disparado uma vez por clique no botao.
        /// O modal se registra aqui, sem que este patch precise conhece-lo.
        /// </summary>
        public static event Action ModsButtonClicked;

        public static void Postfix(StartUpMenuController __instance)
        {
            EnsureModsButton(__instance);
        }

        /// <summary>
        /// Instala o botao Mods ou reaproveita o da abertura anterior. Devolve null quando o
        /// menu nao tem botoes nativos para servir de referencia.
        /// </summary>
        public static GameObject EnsureModsButton(StartUpMenuController controller)
        {
            if (controller == null || controller.MenuButtons == null || controller.MenuButtons.Length == 0)
            {
                return null;
            }

            SlidingElement anchor = controller.MenuButtons[0];
            if (anchor == null)
            {
                // Sem o primeiro botao nativo nao ha referencia de posicao nem de visibilidade.
                return null;
            }

            // O botao Mods nasce FILHO do primeiro botao nativo. Isso preserva, por heranca de
            // hierarquia, as duas coisas que o menu real faz com os botoes nativos:
            //   * StartUpMenuController.ButtonsVisibility e MenuTransitioner.MapSceneVisibility
            //     so chamam SetActive nos MenuButtons, entao o Mods some e volta junto com o
            //     botao que o abriga (o painel do menu continua ativo nesses casos);
            //   * SlidingElement.SlidingInAnimation/SlidingOutAnimation movem o localPosition do
            //     proprio MenuButtons[i], entao o Mods acompanha o deslizar sem codigo extra.
            Transform parent = anchor.transform;

            int width;
            int height;
            UILabel template;
            if (!MeasureNativeButtons(controller.MenuButtons, out width, out height, out template))
            {
                return null;
            }

            GameObject button = FindInChildren(parent, ButtonObjectName);
            ModsButtonLayout layout;
            if (button == null)
            {
                button = CreateButton(parent, width, height, template);
                layout = button.AddComponent<ModsButtonLayout>();
            }
            else
            {
                layout = button.GetComponent<ModsButtonLayout>();
                if (layout == null)
                {
                    layout = button.AddComponent<ModsButtonLayout>();
                }
            }

            // Reaponta o layout para os botoes desta abertura, mesmo no botao reaproveitado.
            layout.Initialize(controller.MenuButtons, button);
            button.SetActive(true);
            // Posiciona antes de devolver (e nao no primeiro LateUpdate) para o botao nao
            // aparecer um frame em (0,0) nem em repouso desatualizado de uma abertura anterior.
            layout.Place();
            return button;
        }

        /// <summary>
        /// Largura/altura do botao Mods acompanham a maior das nativas, para ele parecer parte do
        /// menu; <paramref name="template"/> e o rotulo nativo usado como fonte do texto (um
        /// UILabel sem fonte nao desenha nada).
        /// </summary>
        private static bool MeasureNativeButtons(
            SlidingElement[] nativeButtons,
            out int width,
            out int height,
            out UILabel template)
        {
            width = ModsButtonLayout.MinButtonWidth;
            height = ModsButtonLayout.MinButtonHeight;
            template = null;

            bool found = false;
            for (int i = 0; i < nativeButtons.Length; i++)
            {
                SlidingElement native = nativeButtons[i];
                if (native == null)
                {
                    continue;
                }

                found = true;
                UILabel label = native.GetComponentInChildren<UILabel>();
                float nativeWidth = label != null ? label.width : ModsButtonLayout.FallbackButtonWidth;
                float nativeHeight = label != null ? label.height : ModsButtonLayout.FallbackButtonHeight;
                width = Math.Max(width, (int)nativeWidth);
                height = Math.Max(height, (int)nativeHeight);
                if (template == null && label != null)
                {
                    template = label;
                }
            }

            return found;
        }

        private static GameObject CreateButton(Transform parent, int width, int height, UILabel template)
        {
            GameObject root = new GameObject(ButtonObjectName);
            // Mesmo layer do menu: e o layer que decide qual camera NGUI recebe o clique.
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);

            GameObject labelGo = new GameObject(ModsButtonLayout.LabelObjectName);
            labelGo.layer = parent.gameObject.layer;
            labelGo.transform.SetParent(root.transform, false);
            UILabel label = labelGo.AddComponent<UILabel>();
            label.text = ButtonLabel;
            label.width = width;
            label.height = height;
            // Copia fonte/tamanho/cor do rotulo nativo: um UILabel sem fonte nao desenha texto,
            // e um tamanho diferente do menu faria o botao destoar dos originais.
            CopyLabelAppearance(template, label);

            // UIButton da o realce de hover/press nativo; o clique chega pelo UIEventListener,
            // que e o mesmo caminho de eventos que o NGUI usa nos botoes do jogo.
            UIButton button = root.AddComponent<UIButton>();
            button.tweenTarget = labelGo;

            NGUITools.AddWidgetCollider(root);

            UIEventListener listener = UIEventListener.Get(root);
            listener.onClick = new UIEventListener.VoidDelegate(OnModsButtonClicked);
            return root;
        }

        /// <summary>
        /// Herda do rotulo nativo o que o NGUI precisa para desenhar o texto (fonte bitmap ou
        /// TrueType, tamanho, estilo e cor). Campos nulos do nativo sao ignorados para nao
        /// apagar um padrao valido.
        /// </summary>
        private static void CopyLabelAppearance(UILabel source, UILabel destination)
        {
            if (source == null || destination == null)
            {
                return;
            }

            if (source.font != null)
            {
                destination.font = source.font;
            }
            else if (source.trueTypeFont != null)
            {
                destination.trueTypeFont = source.trueTypeFont;
            }

            if (source.fontSize > 0)
            {
                destination.fontSize = source.fontSize;
            }

            destination.fontStyle = source.fontStyle;
            destination.color = source.color;
            // Mesmo depth do rotulo nativo: sem isso o texto pode ficar atras do fundo do menu.
            destination.depth = source.depth;
        }

        private static void OnModsButtonClicked(GameObject source)
        {
            Action handler = ModsButtonClicked;
            if (handler != null)
            {
                handler();
            }
        }

        private static GameObject FindInChildren(Transform parent, string objectName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == objectName)
                {
                    return child.gameObject;
                }

                GameObject nested = FindInChildren(child, objectName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Mantem o botao Mods colado a direita dos botoes nativos.
    ///
    /// E um componente com LateUpdate, e nao uma medicao unica no Show, porque as posicoes que o
    /// postfix le sao TRANSITORIAS: StartUpMenuController.Show apenas dispara CoroutineShow, e
    /// quem poe os botoes no lugar e SlidingElement.SlidingInAnimation (localPosition -= direction
    /// e depois SlideElement levando o botao de volta ao destino), chamado por
    /// CoroutineAnimateButtons com 0.2s de intervalo entre botoes e ainda precedido de
    /// ResetForAnimation/ButtonsVisibility(false). No instante do postfix os botoes estao
    /// deslocados e fora de fase; medir so ali congelaria o deslocamento de um instante
    /// intermediario para sempre.
    /// </summary>
    public sealed class ModsButtonLayout : MonoBehaviour
    {
        public const string LabelObjectName = "Label";

        // Folga em pontos de UI entre a borda direita dos botoes nativos e o botao Mods.
        internal const float ButtonSpacing = 24f;

        // Medidas usadas quando o botao nativo ainda nao tem UILabel medido (fonte nao iniciada).
        internal const float FallbackButtonWidth = 160f;
        internal const float FallbackButtonHeight = 50f;

        internal const int MinButtonWidth = 80;
        internal const int MinButtonHeight = 30;

        private SlidingElement[] nativeButtons;

        private GameObject button;

        internal void Initialize(SlidingElement[] natives, GameObject target)
        {
            nativeButtons = natives;
            button = target;
        }

        private void LateUpdate()
        {
            // Reposiciona a cada frame: durante a entrada os botoes nativos se movem um a um, entao
            // o deslocamento correto muda ate a transicao terminar e estabiliza apos ela.
            Place();
        }

        /// <summary>
        /// Reaplica o deslocamento a partir das posicoes ATUAIS dos botoes nativos. O resultado e
        /// relativo ao proprio botao ancora (MenuButtons[0]), que e o pai do botao Mods: assim a
        /// posicao nao depende de onde a animacao de entrada esta naquele frame, e no repouso ela
        /// e simplesmente a posicao final.
        /// </summary>
        public void Place()
        {
            if (button == null || nativeButtons == null || nativeButtons.Length == 0)
            {
                return;
            }

            SlidingElement anchor = nativeButtons[0];
            if (anchor == null)
            {
                return;
            }

            Transform anchorParent = anchor.transform.parent;
            float anchorX = anchor.transform.localPosition.x;

            // Borda direita dos botoes nativos no referencial do proprio pai (o Mods): a do pai
            // entra como zero, as demais entram deslocadas em relacao a ele.
            float rightEdge = 0f;
            for (int i = 0; i < nativeButtons.Length; i++)
            {
                SlidingElement native = nativeButtons[i];
                if (native == null)
                {
                    continue;
                }

                // Botoes sob outro pai nao estao no mesmo referencial: comparar seria enganoso.
                if (anchorParent != null && native.transform.parent != anchorParent)
                {
                    continue;
                }

                UILabel label = native.GetComponentInChildren<UILabel>();
                float nativeWidth = label != null ? label.width : FallbackButtonWidth;
                float relativeX = native.transform.localPosition.x - anchorX;
                float edge = relativeX + nativeWidth * 0.5f;
                if (edge > rightEdge)
                {
                    rightEdge = edge;
                }
            }

            UILabel ownLabel = button.GetComponentInChildren<UILabel>();
            float ownWidth = ownLabel != null ? ownLabel.width : FallbackButtonWidth;
            // Y/Z zero: o Mods fica na mesma linha do botao que o abriga.
            button.transform.localPosition = new Vector3(rightEdge + ButtonSpacing + ownWidth * 0.5f, 0f, 0f);
        }
    }
}

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# Teste do botao Mods (P1.P3a).
#
# Parte 1 (fixture offline): compila o codigo REAL de src/ModsMenu.cs contra stubs minimos do
# motor/NGUI/Harmony (guardados em tmp/) e exercita o postfix de StartUpMenuController.Show.
# O patch nao e reimplementado aqui; os stubs so fazem o papel do motor e do NGUI.
#
# Parte 2 (build real): roda scripts/build_runtime.ps1 com o BepInEx oficial x86 e o Managed do
# jogo, ambos somente leitura. Se faltarem essas referencias na maquina, o build real e
# reportado como NAO VERIFICADO, separado do fixture, que continua valendo.

$root = Split-Path $PSScriptRoot -Parent
$modsMenuSource = Join-Path $root 'src/ModsMenu.cs'
$builder = Join-Path $root 'scripts/build_runtime.ps1'

$failures = New-Object System.Collections.Generic.List[string]

# Compara numeros como numeros (posicoes float nao batem por texto) e o resto por string.
function Assert-Fixture {
    param([string]$Scenario, [object]$Expected, [object]$Observed)
    $expectedNumber = 0.0
    $observedNumber = 0.0
    if ([double]::TryParse("$Expected", [ref]$expectedNumber) -and
        [double]::TryParse("$Observed", [ref]$observedNumber)) {
        if ([Math]::Abs($expectedNumber - $observedNumber) -le 0.001) { return }
    }
    elseif ("$Expected" -ceq "$Observed") { return }
    $script:failures.Add("cenario: $Scenario; esperado: $Expected; observado: $Observed")
}

# Stubs do ambiente: cada membro imita a assinatura usada pelo patch no Unity 2022/NGUI/HarmonyX.
$stub = @'
namespace UnityEngine
{
    public class Vector3
    {
        public float x;
        public float y;
        public float z;

        public Vector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }
    }

    public struct Color
    {
        public float r;
        public float g;
        public float b;
        public float a;

        public Color(float r, float g, float b, float a)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }
    }

    public enum FontStyle
    {
        Normal,
        Bold,
        Italic,
        BoldAndItalic
    }

    public class Font : Object
    {
        public Font(string name) { this.name = name; }
    }

    public class Object
    {
        public string name = "";
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }

        public Transform transform { get { return gameObject.transform; } }

        public T GetComponent<T>() where T : class { return gameObject.GetComponent<T>(); }

        public T GetComponentInChildren<T>() where T : class
        {
            return gameObject.GetComponentInChildren<T>();
        }
    }

    public class Behaviour : Component
    {
        public bool enabled = true;
    }

    public class MonoBehaviour : Behaviour
    {
    }

    public class Transform : Component
    {
        private readonly System.Collections.Generic.List<Transform> children =
            new System.Collections.Generic.List<Transform>();

        public Vector3 localPosition;

        public Transform parent { get; internal set; }

        public int childCount { get { return children.Count; } }

        // No Unity transform.name e o nome do GameObject: aqui o campo herdado ficaria vazio e
        // esconderia o nome real de quem procura por nome na hierarquia.
        public new string name
        {
            get { return gameObject.name; }
            set { gameObject.name = value; }
        }

        public Transform GetChild(int index) { return children[index]; }

        public void SetParent(Transform newParent, bool worldPositionStays)
        {
            if (parent != null) { parent.children.Remove(this); }
            parent = newParent;
            if (newParent != null) { newParent.children.Add(this); }
        }
    }

    public class GameObject : Object
    {
        private readonly System.Collections.Generic.List<Component> components =
            new System.Collections.Generic.List<Component>();

        public int layer;

        public bool activeSelf = true;

        public GameObject(string name)
        {
            this.name = name;
            transform = new Transform();
            transform.gameObject = this;
            transform.localPosition = new Vector3(0f, 0f, 0f);
            components.Add(transform);
        }

        public readonly Transform transform;

        public bool activeInHierarchy
        {
            get
            {
                GameObject current = this;
                while (current != null)
                {
                    if (!current.activeSelf) { return false; }
                    Transform up = current.transform.parent;
                    current = up == null ? null : up.gameObject;
                }
                return true;
            }
        }

        public void SetActive(bool value) { activeSelf = value; }

        public T AddComponent<T>() where T : Component, new()
        {
            T component = new T();
            component.gameObject = this;
            components.Add(component);
            return component;
        }

        public T GetComponent<T>() where T : class
        {
            for (int i = 0; i < components.Count; i++)
            {
                T typed = components[i] as T;
                if (typed != null) { return typed; }
            }
            return null;
        }

        public T GetComponentInChildren<T>() where T : class
        {
            T own = GetComponent<T>();
            if (own != null) { return own; }
            for (int i = 0; i < transform.childCount; i++)
            {
                T nested = transform.GetChild(i).gameObject.GetComponentInChildren<T>();
                if (nested != null) { return nested; }
            }
            return null;
        }
    }
}

public class UIWidget : UnityEngine.MonoBehaviour
{
    private int widgetWidth = 100;
    private int widgetHeight = 100;

    public int width { get { return widgetWidth; } set { widgetWidth = value; } }

    public int height { get { return widgetHeight; } set { widgetHeight = value; } }

    public int depth;

    public UnityEngine.Color color;
}

public class UILabel : UIWidget
{
    public string text = "";

    // Sem font/trueTypeFont o NGUI nao desenha o texto: o patch precisa herda-los do
    // rotulo nativo, e o fixture confere isso.
    public INGUIFont font;

    public UnityEngine.Font trueTypeFont;

    public int fontSize = 16;

    public UnityEngine.FontStyle fontStyle;
}

// No NGUI real o rotulo aponta para INGUIFont (UIFont/NGFont); so o tipo importa aqui.
public interface INGUIFont
{
}

public class UIFont : UnityEngine.MonoBehaviour, INGUIFont
{
}

public class UIButton : UnityEngine.MonoBehaviour
{
    public UnityEngine.GameObject tweenTarget;
}

public class BoxCollider : UnityEngine.MonoBehaviour
{
    public bool isTrigger;
}

public class UIEventListener : UnityEngine.MonoBehaviour
{
    public delegate void VoidDelegate(UnityEngine.GameObject go);

    public VoidDelegate onClick;

    // Mesmo contrato do UIEventListener.Get do NGUI: um listener por GameObject, reaproveitado.
    public static UIEventListener Get(UnityEngine.GameObject go)
    {
        UIEventListener listener = go.GetComponent<UIEventListener>();
        if (listener == null) { listener = go.AddComponent<UIEventListener>(); }
        return listener;
    }

    // Mesmo corpo do OnClick do NGUI, que o UICamera aciona no clique.
    public void OnClick()
    {
        if (onClick != null) { onClick(gameObject); }
    }
}

public static class NGUITools
{
    public static int CollidersAdded;

    public static void AddWidgetCollider(UnityEngine.GameObject go)
    {
        if (go.GetComponent<BoxCollider>() == null)
        {
            BoxCollider collider = go.AddComponent<BoxCollider>();
            collider.isTrigger = true;
        }
        CollidersAdded++;
    }
}

namespace HarmonyLib
{
    [System.AttributeUsage(System.AttributeTargets.Class)]
    public class HarmonyPatch : System.Attribute
    {
        public System.Type TargetType;

        public string MethodName;

        public HarmonyPatch(System.Type targetType, string methodName)
        {
            TargetType = targetType;
            MethodName = methodName;
        }
    }
}

namespace FFG.JIME
{
    public class SlidingElement : UnityEngine.MonoBehaviour
    {
    }

    public class StartUpMenuController : UnityEngine.MonoBehaviour
    {
        public SlidingElement[] MenuButtons;

        // No jogo o menu ja existe na hierarquia: Show() reativa o controller.
        public void Show()
        {
            gameObject.SetActive(true);
        }

        // Unico caminho que esconde so os botoes nativos, sem desativar o painel do menu
        // (MenuTransitioner.MapSceneVisibility / CoroutineAnimateButtons).
        public void ButtonsVisibility(bool show)
        {
            for (int i = 0; i < MenuButtons.Length; i++)
            {
                MenuButtons[i].gameObject.SetActive(show);
            }
        }
    }
}
'@

$tmp = Join-Path $root ('tmp/mod-button-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tmp -Force | Out-Null
try {
    if (!(Test-Path -LiteralPath $modsMenuSource -PathType Leaf)) {
        throw "esperado o codigo do menu Mods em $modsMenuSource; ausente"
    }

    $fixtureSource = Join-Path $tmp 'fixture-stubs.cs'
    Set-Content -LiteralPath $fixtureSource -Value $stub -Encoding UTF8

    # Compila o stub junto com o codigo real do patch, num unico assembly de teste.
    # O codigo real vem primeiro: suas clausulas using precisam preceder os tipos dos stubs.
    $combined = (Get-Content -LiteralPath $modsMenuSource -Raw -Encoding UTF8) + "`n" +
        (Get-Content -LiteralPath $fixtureSource -Raw -Encoding UTF8)
    $created = @(Add-Type -TypeDefinition $combined -PassThru -WarningAction SilentlyContinue)

    $patchType = $created | Where-Object { $_.Name -eq 'StartUpMenuPatch' } | Select-Object -First 1
    if (!$patchType) { throw 'esperado o tipo JimeMods.StartUpMenuPatch no src/ModsMenu.cs; nao compilado' }
    $controllerType = $created | Where-Object { $_.Name -eq 'StartUpMenuController' } | Select-Object -First 1
    $slidingType = $created | Where-Object { $_.Name -eq 'SlidingElement' } | Select-Object -First 1
    $labelType = $created | Where-Object { $_.Name -eq 'UILabel' } | Select-Object -First 1
    $listenerType = $created | Where-Object { $_.Name -eq 'UIEventListener' } | Select-Object -First 1
    $colliderType = $created | Where-Object { $_.Name -eq 'BoxCollider' } | Select-Object -First 1
    $gameObjectType = $created | Where-Object { $_.Name -eq 'GameObject' } | Select-Object -First 1
    $vectorType = $created | Where-Object { $_.Name -eq 'Vector3' } | Select-Object -First 1
    $layoutType = $created | Where-Object { $_.Name -eq 'ModsButtonLayout' } | Select-Object -First 1

    # AddComponent<T>/GetComponent<T>/GetComponentInChildren<T> por reflexao: o PowerShell 5.1 nao
    # invoca metodo generico com o tipo vindo de uma variavel.
    function New-Component {
        param([object]$GameObject, [Type]$ComponentType)
        return $GameObject.GetType().GetMethod('AddComponent').MakeGenericMethod($ComponentType).Invoke($GameObject, @())
    }

    function Get-Component {
        param([object]$GameObject, [Type]$ComponentType)
        return $GameObject.GetType().GetMethod('GetComponent').MakeGenericMethod($ComponentType).Invoke($GameObject, @())
    }

    function Get-ChildComponent {
        param([object]$GameObject, [Type]$ComponentType)
        return $GameObject.GetType().GetMethod('GetComponentInChildren').MakeGenericMethod($ComponentType).Invoke($GameObject, @())
    }

    function New-GameObject {
        param([string]$Name)
        return [Activator]::CreateInstance($gameObjectType, @($Name))
    }

    function New-Vector3 {
        param([float]$X, [float]$Y, [float]$Z)
        return [Activator]::CreateInstance($vectorType, @($X, $Y, $Z))
    }

    # O atributo e o que liga o postfix a StartUpMenuController.Show; sem ele o Harmony nunca
    # chamaria este patch no jogo. O fixture chama o postfix direto (o Harmony nao roda aqui).
    $binding = @($patchType.GetCustomAttributes($true)) |
        Where-Object { $_.GetType().Name -eq 'HarmonyPatch' } |
        Select-Object -First 1
    $boundTarget = if ($binding) { $binding.TargetType.FullName + '|' + $binding.MethodName } else { 'nenhum' }
    Assert-Fixture 'patch ligado a StartUpMenuController.Show' `
        ($controllerType.FullName + '|Show') $boundTarget

    $showMethod = $controllerType.GetMethod('Show', [Type[]]@())
    $showSignature = if ($showMethod) { "$($showMethod.ReturnType.Name) $($showMethod.Name)" } else { 'ausente' }
    Assert-Fixture 'StartUpMenuController.Show existe e devolve void' 'Void Show' $showSignature

    $postfix = $patchType.GetMethod('Postfix', [Type[]]@($controllerType))
    Assert-Fixture 'postfix publico recebendo StartUpMenuController' 'True' ($postfix -ne $null)

    # --- Cena nativa: dois botoes, rotulos distintos, posicoes horizontais distintas ---------
    $menuRoot = New-GameObject 'MenuRoot'
    $menuRoot.layer = 5
    $controllerGo = New-GameObject 'StartUpMenuController'
    $controllerGo.transform.SetParent($menuRoot.transform, $false)
    $controller = New-Component -GameObject $controllerGo -ComponentType $controllerType

    $script:nativeCounts = New-Object 'System.Collections.Generic.Dictionary[string,int]'
    $script:nativeLabelByName = New-Object 'System.Collections.Generic.Dictionary[string,string]'
    $nativeObjects = New-Object System.Collections.Generic.List[object]
    $nativeSpecs = @(
        @{ Name = 'NativeButtonCampaign'; Label = 'Campaign'; X = -320.0 },
        @{ Name = 'NativeButtonOptions'; Label = 'Options'; X = -160.0 }
    )
    # Fonte compartilhada pelos rotulos nativos: e dela que o rotulo do Mods herda a aparencia.
    $fontType = $created | Where-Object { $_.Name -eq 'UIFont' } | Select-Object -First 1
    $colorType = $created | Where-Object { $_.Name -eq 'Color' } | Select-Object -First 1
    $nativeFont = New-Component -GameObject (New-GameObject 'MenuFont') -ComponentType $fontType
    $nativeColor = [Activator]::CreateInstance($colorType, @([float]0.9, [float]0.85, [float]0.7, [float]1))
    foreach ($spec in $nativeSpecs) {
        $go = New-GameObject $spec.Name
        $go.layer = 5
        $go.transform.SetParent($menuRoot.transform, $false)
        $go.transform.localPosition = New-Vector3 -X $spec.X -Y 100 -Z 0
        $labelGo = New-GameObject 'Label'
        $labelGo.layer = 5
        $labelGo.transform.SetParent($go.transform, $false)
        $label = New-Component -GameObject $labelGo -ComponentType $labelType
        $label.text = $spec.Label
        $label.width = 200
        $label.height = 60
        $label.font = $nativeFont
        $label.fontSize = 28
        $label.color = $nativeColor
        New-Component -GameObject $go -ComponentType $slidingType | Out-Null

        $script:nativeCounts[$spec.Label] = 0
        $script:nativeLabelByName[$spec.Name] = $spec.Label
        $nativeObjects.Add($go)
    }

    # Um unico delegate para os nativos: resolve o contador pelo nome do GameObject clicado.
    $nativeHandler = [UIEventListener+VoidDelegate] {
        param([UnityEngine.GameObject]$clicked)
        $label = $script:nativeLabelByName[$clicked.name]
        $script:nativeCounts[$label] = $script:nativeCounts[$label] + 1
    }
    foreach ($go in $nativeObjects) {
        New-Component -GameObject $go -ComponentType $listenerType | Out-Null
        (Get-Component -GameObject $go -ComponentType $listenerType).onClick = $nativeHandler
    }

    $controller.MenuButtons = @(
        (Get-Component -GameObject $nativeObjects[0] -ComponentType $slidingType),
        (Get-Component -GameObject $nativeObjects[1] -ComponentType $slidingType)
    )

    # Contador do callback proprio, no ponto de ligacao do futuro modal.
    $script:modsClicks = 0
    $modsHandler = [Action] {
        $script:modsClicks = $script:modsClicks + 1
    }
    $patchType.GetEvent('ModsButtonClicked').GetAddMethod().Invoke($null, @($modsHandler))

    # Posicao horizontal no referencial do menu: soma dos localPosition ate a raiz dele.
    function Get-FlatX {
        param([object]$Transform)
        $x = 0.0
        $cursor = $Transform
        while ($cursor -ne $null) {
            $x += $cursor.localPosition.x
            $cursor = $cursor.parent
        }
        return $x
    }

    function Get-LabelText {
        param([object]$GameObject)
        $label = Get-ChildComponent -GameObject $GameObject -ComponentType $labelType
        if ($label -eq $null) { return '<sem rotulo>' }
        return $label.text
    }

    function Get-Descendants {
        param([object]$Transform)
        $all = @()
        for ($i = 0; $i -lt $Transform.childCount; $i++) {
            $child = $Transform.GetChild($i)
            $all += $child.gameObject
            $all += @(Get-Descendants $child)
        }
        return $all
    }

    # Controles clicaveis sob o menu, com o rotulo pedido: rotulo + listener + collider + ativo.
    # Varre a hierarquia inteira: o botao Mods e filho do primeiro botao nativo, de proposito.
    function Get-ClickableButtons {
        param([string]$Label)
        $found = @()
        foreach ($child in @(Get-Descendants $menuRoot.transform)) {
            if ((Get-LabelText $child) -ne $Label) { continue }
            if ((Get-Component -GameObject $child -ComponentType $listenerType) -eq $null) { continue }
            if ((Get-Component -GameObject $child -ComponentType $colliderType) -eq $null) { continue }
            if (!$child.activeInHierarchy) { continue }
            $found += $child
        }
        return $found
    }

    # Um frame: o Unity chama LateUpdate de todo MonoBehaviour ativo. O fixture chama o MESMO
    # gancho do motor (ModsButtonLayout.LateUpdate), para nao inventar um ciclo proprio. E nele
    # que o layout reposiciona o Mods a cada frame (P1.P3ab), entao os cenarios que mudam as
    # posicoes nativas entre frames exercitam o reposicionamento continuo.
    function Step-Frame {
        foreach ($descendant in @(Get-Descendants $menuRoot.transform)) {
            if (!$descendant.activeInHierarchy) { continue }
            $component = Get-Component -GameObject $descendant -ComponentType $layoutType
            if ($component -eq $null) { continue }
            $lateUpdate = $layoutType.GetMethod('LateUpdate', [Reflection.BindingFlags]'Instance,NonPublic')
            $lateUpdate.Invoke($component, @())
        }
    }

    function Invoke-Show {
        # Show() e quem dispara o postfix no jogo; aqui o alvo do patch e chamado direto.
        $controller.Show()
        $postfix.Invoke($null, @($controller))
    }

    # No jogo o postfix roda antes de qualquer LateUpdate, entao cada abertura passa por um frame.
    # O fixture usa o mesmo caminho do motor (Show -> frame) porque e no LateUpdate que o layout
    # reacompanha as posicoes nativas (P1.P3ab).
    function Invoke-ShowAndFrame {
        Invoke-Show
        Step-Frame
    }

    function Invoke-Click {
        param([object]$GameObject)
        # OnClick do listener por reflexao: o PowerShell 5.1 nao invoca metodo publico de tipo
        # vindo de Add-Type por chamada direta (so propriedades/campos).
        $listener = Get-Component -GameObject $GameObject -ComponentType $listenerType
        $listenerType.GetMethod('OnClick').Invoke($listener, @())
    }

    # Cliques e seus efeitos nos contadores, em DELTAS: o mesmo bloco roda na primeira abertura e
    # na reabertura, entao o valor absoluto de cada contador depende de quantos cliques ja houve.
    # Um clique em Mods so pode mexer no callback proprio; um clique num nativo, so no contador
    # daquele nativo. Qualquer vazamento entre os dois caminhos de evento aparece como delta != 1.
    function Assert-ClickCallbacks {
        param([string]$Scenario, [object]$ModsButton)

        $modsBefore = $script:modsClicks
        $campaignBefore = $script:nativeCounts['Campaign']
        $optionsBefore = $script:nativeCounts['Options']

        Invoke-Click $ModsButton
        Assert-Fixture ("{0}: clique em Mods aciona so o callback proprio" -f $Scenario) '1,0,0' `
            (@(($script:modsClicks - $modsBefore),
                ($script:nativeCounts['Campaign'] - $campaignBefore),
                ($script:nativeCounts['Options'] - $optionsBefore)) -join ',')

        # Um clique em cada nativo: so o contador daquele nativo avanca, um por vez.
        $campaign = @($nativeObjects | Where-Object { (Get-LabelText $_) -eq 'Campaign' })[0]
        $options = @($nativeObjects | Where-Object { (Get-LabelText $_) -eq 'Options' })[0]
        Invoke-Click $campaign
        Assert-Fixture ("{0}: clique em Campaign aciona so o contador Campaign" -f $Scenario) '1,1,0' `
            (@(($script:modsClicks - $modsBefore),
                ($script:nativeCounts['Campaign'] - $campaignBefore),
                ($script:nativeCounts['Options'] - $optionsBefore)) -join ',')

        Invoke-Click $options
        Assert-Fixture ("{0}: clique em Options aciona so o contador Options" -f $Scenario) '1,1,1' `
            (@(($script:modsClicks - $modsBefore),
                ($script:nativeCounts['Campaign'] - $campaignBefore),
                ($script:nativeCounts['Options'] - $optionsBefore)) -join ',')

        # Botao reaproveitado entre aberturas nao acumula listener: um segundo clique tem de
        # somar exatamente mais 1 (dois listeners no mesmo botao dariam +2).
        $afterFirstModsClick = $script:modsClicks
        Invoke-Click $ModsButton
        Assert-Fixture ("{0}: clique repetido no botao reaproveitado soma um" -f $Scenario) 1 `
            ($script:modsClicks - $afterFirstModsClick)
    }

    function Get-NativeLabelsInOrder {
        # Controles nativos clicaveis rotulados, na ordem em que estao no menu.
        return @(for ($i = 0; $i -lt $menuRoot.transform.childCount; $i++) {
                $child = $menuRoot.transform.GetChild($i).gameObject
                $text = Get-LabelText $child
                if ($text -eq 'Campaign' -or $text -eq 'Options') { $text }
            }) -join ','
    }

    # --- Cenario 1: primeiro Show -------------------------------------------------------------
    Invoke-ShowAndFrame
    $modsButtons = @(Get-ClickableButtons 'Mods')
    Assert-Fixture 'primeiro Show: controles clicaveis rotulados Mods' 1 $modsButtons.Count
    if ($modsButtons.Count -eq 1) {
        $modsX = Get-FlatX $modsButtons[0].transform
        foreach ($native in $nativeObjects) {
            Assert-Fixture ("primeiro Show: Mods a direita de '{0}'" -f $native.name) `
                $true ($modsX -gt (Get-FlatX $native.transform))
        }

        # Um UILabel sem fonte nao desenha texto no NGUI: o rotulo do Mods precisa herdar a
        # fonte e o tamanho do rotulo nativo.
        $modsLabel = Get-ChildComponent -GameObject $modsButtons[0] -ComponentType $labelType
        $nativeLabel = Get-ChildComponent -GameObject $nativeObjects[0] -ComponentType $labelType
        Assert-Fixture 'rotulo do Mods: mesma fonte do rotulo nativo' $true `
            ($modsLabel.font -ne $null -and [object]::ReferenceEquals($modsLabel.font, $nativeLabel.font))
        Assert-Fixture 'rotulo do Mods: mesmo tamanho de fonte do nativo' $nativeLabel.fontSize $modsLabel.fontSize
        Assert-Fixture 'rotulo do Mods: mesma cor do nativo' $true `
            ($modsLabel.color.r -eq $nativeLabel.color.r -and $modsLabel.color.a -eq $nativeLabel.color.a)

        # Mesma checagem de callbacks da reabertura: a primeira abertura tambem tem de ter os
        # caminhos de evento independentes.
        Assert-ClickCallbacks 'primeiro Show' $modsButtons[0]
    }

    # Identidades, rotulos, ordem e posicoes dos nativos intactos.
    Assert-Fixture 'nativos: ordem e rotulos preservados' 'Campaign,Options' (Get-NativeLabelsInOrder)
    Assert-Fixture 'nativos: posicoes horizontais preservadas' '-320,-160' `
        (@($nativeObjects | ForEach-Object { Get-FlatX $_.transform }) -join ',')
    Assert-Fixture 'nativos: continuam filhos do menu, ativos e com listener' 'True,True' `
        (@($nativeObjects | ForEach-Object {
                    $listener = Get-Component -GameObject $_ -ComponentType $listenerType
                    [bool]($_.transform.parent -eq $menuRoot.transform -and $_.activeSelf -and
                        $listener -ne $null -and $listener.onClick -ne $null)
                }) -join ',')

    # --- Cenario 2: ocultar e reabrir o menu duas vezes -------------------------------------
    for ($reopen = 1; $reopen -le 2; $reopen++) {
        # Mesma sequencia do jogo: o menu some inteiro e volta a abrir.
        $controllerGo.SetActive($false)
        $menuRoot.SetActive($false)
        $menuRoot.SetActive($true)
        $controllerGo.SetActive($true)

        Invoke-ShowAndFrame
        Assert-Fixture "reabertura ${reopen}: continua exatamente um Mods clicavel" 1 `
            (@(Get-ClickableButtons 'Mods').Count)
        Assert-Fixture "reabertura ${reopen}: nativos seguem um de cada, na ordem" 'Campaign,Options' `
            (Get-NativeLabelsInOrder)
        Assert-Fixture "reabertura ${reopen}: posicoes nativas preservadas" '-320,-160' `
            (@($nativeObjects | ForEach-Object { Get-FlatX $_.transform }) -join ',')
    }

    # --- Cenario 3: estado estavel depois de reabrir, com os callbacks independentes ----------
    # Os nativos ficam no repouso (-320, -160) definido na criacao; a transicao com posicoes
    # transitorias e o cenario 4, abaixo.
    $modsButtons = @(Get-ClickableButtons 'Mods')
    Assert-Fixture 'apos reabrir: exatamente um botao Mods' 1 $modsButtons.Count
    if ($modsButtons.Count -eq 1) {
        $modsX = Get-FlatX $modsButtons[0].transform
        Assert-Fixture 'apos reabrir: Mods segue a direita do nativo mais a direita' $true `
            ($modsX -gt (Get-FlatX $nativeObjects[1].transform))

        # Cliques na reabertura: um em Mods e um em cada nativo, com os contadores independentes.
        Assert-ClickCallbacks 'apos reabrir' $modsButtons[0]
    }

    # --- Cenario 5: reposicao por frame com posicoes iniciais != finais (P1.P3ab) -----------
    # Em jogo as coordenadas lidas pelo postfix sao TRANSITORIAS: Show() so dispara
    # CoroutineShow, e quem poe os botoes no lugar e SlidingElement.SlidingInAnimation
    # (localPosition -= direction e depois o tween de volta), chamada botao a botao por
    # CoroutineAnimateButtons. O cenario abaixo (fornecido pelo revisor) reproduz isso com um
    # frame do motor por fase e deve ser dot-sourced neste ponto: DEPOIS das reaberturas e ANTES
    # das checagens de callback no estado estavel.
    #
    # Por que ele separa "medicao unica" de "reposicionamento por frame": no instante inicial os
    # nativos estao praticamente coincidentes (-360, -350), entao uma medicao unica ali calcula um
    # deslocamento pequeno (~234); no repouso o ancora vai para -320 e o vizinho para -80, o que
    # exigiria ~464. Com o deslocamento congelado o Mods cai em -320+234 = -86, a ESQUERDA do
    # nativo mais a direita (-80) -- o cenario falha. So reposicionando por frame ele termina em
    # -320+464 = 144, a direita de todos.
    . (Join-Path $PSScriptRoot 'mod_menu_animation_scenario.ps1')
}
catch {
    $failures.Add("cenario: fixture do botao Mods; esperado: execucao sem erro; observado: $($_.Exception.Message) @ $($_.InvocationInfo.ScriptLineNumber)")
}
finally {
    if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue }
}

if ($failures.Count -gt 0) {
    $failures | ForEach-Object { Write-Host $_ }
    Write-Host ("Mod button fixture: FAIL ({0} verificacao(oes))" -f $failures.Count)
    exit 1
}
Write-Host 'Mod button fixture: PASS'

# --- Parte 2: build real (independente do fixture) ------------------------------------------
# Managed do jogo e BepInEx so sao lidos; a saida vai para uma pasta nova em tmp/.
$game = $env:JIME_GAME_PATH
if (!$game) { $game = 'D:/SteamLibrary/steamapps/common/Journeys in Middle-earth' }
$managed = @()
foreach ($dataDir in @(Get-ChildItem -LiteralPath $game -Directory -Filter '*_Data' -ErrorAction SilentlyContinue)) {
    $candidate = Join-Path $dataDir.FullName 'Managed'
    if (Test-Path -LiteralPath (Join-Path $candidate 'Assembly-CSharp.dll') -PathType Leaf) { $managed += $candidate }
}
$bepInExCores = @()
$candidates = @($env:JIME_BEPINEX_PATH, (Join-Path $game 'BepInEx'))
foreach ($candidate in $candidates) {
    if (!$candidate) { continue }
    foreach ($dir in @($candidate, (Join-Path $candidate 'core'))) {
        if ((Test-Path -LiteralPath (Join-Path $dir 'BepInEx.dll') -PathType Leaf) -and
            (Test-Path -LiteralPath (Join-Path $dir '0Harmony.dll') -PathType Leaf)) { $bepInExCores += $dir }
    }
}
$tmpRoot = Join-Path $root 'tmp'
if (Test-Path -LiteralPath $tmpRoot -PathType Container) {
    foreach ($extracted in @(Get-ChildItem -LiteralPath $tmpRoot -Directory -Filter 'bepinex*' -ErrorAction SilentlyContinue)) {
        foreach ($dir in @(Get-ChildItem -LiteralPath $extracted.FullName -Directory -Filter 'core' -Recurse -ErrorAction SilentlyContinue)) {
            if ((Test-Path -LiteralPath (Join-Path $dir.FullName 'BepInEx.dll') -PathType Leaf) -and
                (Test-Path -LiteralPath (Join-Path $dir.FullName '0Harmony.dll') -PathType Leaf)) {
                $bepInExCores += $dir.FullName
            }
        }
    }
}

if ($managed.Count -ne 1 -or $bepInExCores.Count -eq 0) {
    Write-Host ("Plugin build: NOT VERIFIED (managed={0}, bepinex={1}); defina JIME_GAME_PATH/JIME_BEPINEX_PATH para checar o build real. O fixture acima nao depende disso." -f $managed.Count, $bepInExCores.Count)
    exit 0
}

$managedDir = $managed[0]
$coreDir = $bepInExCores[0]
# Procedencia do loader: o fixture escolhe o primeiro core disponivel, entao registre QUAL pacote
# ele alimentou o build (versao do BepInEx/0Harmony e arquitetura do PE). Diagnostico, nao assercao:
# versoes futuras do pacote oficial x86 nao devem quebrar o teste.
$bepInExVersion = (Get-Item -LiteralPath (Join-Path $coreDir 'BepInEx.dll')).VersionInfo.FileVersion
$harmonyVersion = (Get-Item -LiteralPath (Join-Path $coreDir '0Harmony.dll')).VersionInfo.FileVersion
$preloaderMachine = ''
try {
    $bytes = [IO.File]::ReadAllBytes((Join-Path $coreDir 'BepInEx.Preloader.dll'))
    $peOffset = [BitConverter]::ToInt32($bytes, 0x3c)
    $machine = [BitConverter]::ToUInt16($bytes, $peOffset + 4)
    $preloaderMachine = if ($machine -eq 0x014c) { 'x86 (I386)' } elseif ($machine -eq 0x8664) { 'x64' } else { '0x{0:x}' -f $machine }
}
catch {
    $preloaderMachine = "indeterminada ($($_.Exception.Message))"
}
Write-Host ("Plugin build: core=$coreDir BepInEx=$bepInExVersion 0Harmony=$harmonyVersion PE=$preloaderMachine")
$gameAssembly = Join-Path $managedDir 'Assembly-CSharp.dll'
$hashBefore = (Get-FileHash -LiteralPath $gameAssembly).Hash
$output = Join-Path $tmpRoot ('mod-button-build-' + [Guid]::NewGuid().ToString('N'))
$previousPreference = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
try {
    $lines = & powershell -NoProfile -ExecutionPolicy Bypass -File $builder -GamePath $game -BepInExPath $coreDir -OutputPath $output 2>&1 | ForEach-Object { "$_" }
    $buildExit = $LASTEXITCODE
}
finally {
    $ErrorActionPreference = $previousPreference
}

$buildFailures = New-Object System.Collections.Generic.List[string]
try {
    if ($buildExit -ne 0) {
        $buildFailures.Add("cenario: build real; esperado: exit 0; observado: exit $buildExit")
        Write-Host (($lines | Select-Object -Last 15) -join [Environment]::NewLine)
    }
    elseif (!(Test-Path -LiteralPath (Join-Path $output 'JimeMods.dll') -PathType Leaf)) {
        $buildFailures.Add("cenario: build real; esperado: JimeMods.dll em $output; observado: ausente")
    }
    elseif ((Get-FileHash -LiteralPath $gameAssembly).Hash -ne $hashBefore) {
        $buildFailures.Add('cenario: build real; esperado: Assembly-CSharp.dll com SHA-256 inalterado; observado: hash mudou')
    }
    else {
        $published = @(Get-ChildItem -LiteralPath $output -Filter '*.dll' -File)
        if ($published.Count -ne 1 -or $published[0].Name -ne 'JimeMods.dll') {
            $buildFailures.Add(("cenario: build real; esperado: so JimeMods.dll; observado: {0}" -f
                    (($published | ForEach-Object { $_.Name }) -join ',')))
        }
    }
}
finally {
    if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Recurse -Force -ErrorAction SilentlyContinue }
}

if ($buildFailures.Count -gt 0) {
    $buildFailures | ForEach-Object { Write-Host $_ }
    Write-Host ("Plugin build: FAIL ({0} verificacao(oes))" -f $buildFailures.Count)
    exit 1
}
Write-Host 'Plugin build: PASS (JimeMods.dll gerada em tmp/; Assembly-CSharp.dll com SHA-256 inalterado)'
exit 0

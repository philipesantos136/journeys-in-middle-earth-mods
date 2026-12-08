# ADR 001: Patches C# via BepInEx + Harmony em `src/`

## Status
Aprovado

## Contexto
As modificações em código C# (suporte a 7 jogadores, traduções dinâmicas de mods e o futuro Menu Mods com Feature Toggles) foram inicialmente prototipadas diretamente na `Assembly-CSharp.dll` local. Distribuir a `Assembly-CSharp.dll` modificada em um repositório público violaria direitos autorais de código proprietário do jogo e quebraria a cada atualização oficial na Steam.

## Decisão
- Adotar **BepInEx + Harmony** como arquitetura padrão para todas as modificações de código C# distribuídas no repositório (`src/`).
- O plugin do mod será compilado como uma DLL independente que aplica patches em memória durante a inicialização do jogo, sem alterar ou versionar a `Assembly-CSharp.dll` original.
- O instalador (`scripts/install.ps1`) será responsável por verificar/instalar o BepInEx e copiar o plugin compilado junto aos assets do mod.

## Consequências
- **Zero código proprietário no repositório:** apenas o código dos patches criados pelo projeto fica versionado em `src/`.
- **Maior resiliência a atualizações da Steam:** atualizações do jogo não sobrescrevem o código-fonte do mod, exigindo ajuste apenas se alguma assinatura de método patchado mudar.
- **Compatibilidade com Feature Toggles:** cada patch do Harmony pode consultar diretamente as preferências do jogador (`FFGPlayerPrefs` / Menu Mods) antes de alterar o comportamento original.

## Invariantes
- **Shutdown do Unity:** nunca chamar `harmony.UnpatchSelf()` durante `OnApplicationQuit` / encerramento do `UnityPlayer` (pode causar access violation nativo ao desmontar o runtime Mono). Guardar `OnApplicationQuit()` com flag `isQuitting`.
- **Listas em cache do jogo:** em patches `Postfix` que filtram listas retornadas pelo jogo (ex.: `UserCollectionManager.GetHeroes`), nunca mutar `__result` *in-place*; criar uma nova `List<T>` filtrada para que o toggle possa ser religado na mesma sessão.

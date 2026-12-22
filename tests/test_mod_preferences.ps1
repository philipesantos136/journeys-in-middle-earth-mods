$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot '../runtime/ModPreferences.cs'
if (!(Test-Path $source)) { throw "Missing $source" }
$stub = @'
public static class FFGPlayerPrefs {
    public static readonly System.Collections.Generic.Dictionary<string, bool> Values = new System.Collections.Generic.Dictionary<string, bool>();
    public static bool GetBool(string k, bool d = false) { bool v; return Values.TryGetValue(k, out v) ? v : d; }
    public static bool SetBool(string k, bool v) { Values[k] = v; return true; }
}
namespace UnityEngine { public static class PlayerPrefs { public static int Flushes; public static void Save() { Flushes++; } } }
'@
Add-Type -TypeDefinition ($stub + "`n" + (Get-Content -Raw $source)) -WarningAction SilentlyContinue
function Assert-Equal($actual, $expected, $label) { if ($actual -ne $expected) { throw "${label}: expected $expected; got $actual" } }
$features = [Enum]::GetValues([JimeMods.Feature])
Assert-Equal ($features -join ',') 'Radagast,SevenPlayers,CustomCampaign,MissionSelector' 'Feature list'
foreach ($feature in $features) {
    Assert-Equal ([JimeMods.ModPreferences]::IsEnabled($feature)) $true "Default $feature"
    [JimeMods.ModPreferences]::SetEnabled($feature, $false)
    foreach ($other in $features) { Assert-Equal ([JimeMods.ModPreferences]::IsEnabled($other)) ($other -ne $feature) "Disable $feature, read $other" }
    [JimeMods.ModPreferences]::SetEnabled($feature, $true)
    Assert-Equal ([JimeMods.ModPreferences]::IsEnabled($feature)) $true "Re-enable $feature"
}
Assert-Equal ([FFGPlayerPrefs]::Values.Count) 4 'Independent persistent keys'
Assert-Equal ([UnityEngine.PlayerPrefs]::Flushes) 8 'Flush after each change'
Write-Output 'Mod preferences: PASS'

# Regenerates the Optimization Guide, in English and Portuguese, from the tweak database (src/Ouroboros.Core/Data/Tweaks/*.json).
# The Portuguese texts come from the program's own table (src/Ouroboros.App/Infrastructure/Lang.cs).
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$tweaks = Get-ChildItem "$root\src\Ouroboros.Core\Data\Tweaks\*.json" | Sort-Object Name | ForEach-Object { Get-Content $_ -Raw -Encoding UTF8 | ConvertFrom-Json } | ForEach-Object { $_ } | Where-Object { -not $_.retired }
$evidence = @{
  PerformanceVerified = 'Performance verified'; HardwareSpecific = 'Hardware specific'; Conditional = 'Conditional'
  Experimental = 'Experimental'; NoMeasurableBenefit = 'No measurable benefit'; NotRecommended = 'Not recommended'; NotPerformance = 'No performance claim'
}
$table = New-Object 'System.Collections.Generic.Dictionary[string,string]'
$lang = [IO.File]::ReadAllText("$root\src\Ouroboros.App\Infrastructure\Lang.cs")
foreach ($m in [regex]::Matches($lang, '\["((?:[^"\\]|\\.)*)"\]\s*=\s*"((?:[^"\\]|\\.)*)"')) {
  $table[[regex]::Unescape($m.Groups[1].Value)] = [regex]::Unescape($m.Groups[2].Value)
}
$missing = New-Object System.Collections.Generic.List[string]
# Same rule as L.T: the whole text, otherwise sentence by sentence.
function Convert-Text([string]$s, [bool]$pt) {
  if (-not $pt -or -not $s) { return $s }
  if ($table.ContainsKey($s)) { return $table[$s] }
  $parts = [regex]::Split($s.Trim(), '(?<=[.!?])\s+(?=[A-Z' + [char]0x2022 + '"''(])')
  (@($parts) | ForEach-Object { if ($table.ContainsKey($_)) { $table[$_] } else { $missing.Add($_); $_ } }) -join ' '
}
$url = 'https://github.com/000shell/OUROBOROS/blob/main/Documentation'
# Fixed words are read from a UTF-8 file, because Windows PowerShell reads this script in the system code page.
$words = Get-Content "$PSScriptRoot\optimization-guide.words.json" -Raw -Encoding UTF8 | ConvertFrom-Json
foreach ($code in 'en', 'pt') {
  $pt = $code -eq 'pt'
  $w = $words.$code
  $sb = [System.Text.StringBuilder]::new()
  function Add([string]$line = '') { [void]$sb.AppendLine($line) }
  Add "# $($w.title)"; Add
  Add ($w.switch -replace '\{url\}', $url); Add
  foreach ($p in $w.intro) { Add $p; Add }
  $first = $true
  foreach ($group in $tweaks | Group-Object category | Sort-Object Name) {
    if (-not $first) { Add }; $first = $false
    Add "## $(Convert-Text $group.Name $pt)"
    foreach ($t in $group.Group | Sort-Object name) {
      Add; Add "### $(Convert-Text $t.name $pt)"; Add
      $admin = if ($t.requiresAdmin -eq $false) { $w.no } else { $w.yes }
      $restart = if ($t.requiresRestart) { $w.yes } else { $w.no }
      Add "``$($t.id)`` | $($w.evidence): **$(Convert-Text $evidence[$t.evidence] $pt)** | $($w.risk): **$(Convert-Text $t.risk $pt)** | $($w.admin): $admin | $($w.restart): $restart"
      Add; Add (Convert-Text $t.description $pt)
      Add; Add "**$($w.changes):** $(Convert-Text $t.technical $pt)"
      if ($t.benefits) { Add; Add "**$($w.benefit):** $(Convert-Text $t.benefits $pt)" }
      if ($t.drawbacks) { Add; Add "**$($w.drawbacks):** $(Convert-Text $t.drawbacks $pt)" }
      if ($t.optional) { Add; Add $w.optional }
      if ($t.usesMoreBattery) { Add; Add $w.battery }
      if ($t.antiCheatNote) { Add; Add "> **$($w.antiCheat):** $(Convert-Text $t.antiCheatNote $pt)" }
      if ($t.requires) {
        $r = @()
        if ($t.requires.minBuild) { $r += "$($w.minBuild) $($t.requires.minBuild)+" }
        if ($t.requires.maxBuild) { $r += "$($w.maxBuild) $($t.requires.maxBuild)" }
        if ($t.requires.cpuVendors) { $r += "$($w.cpu): $($t.requires.cpuVendors -join '/')" }
        if ($t.requires.gpuVendors) { $r += "$($w.gpu): $($t.requires.gpuVendors -join '/')" }
        if ($t.requires.services) { $r += "$($w.services): $($t.requires.services -join ', ')" }
        if ($t.requires.requiresWiredActive) { $r += $w.wired }
        if ($r) { Add; Add "**$($w.requires):** $($r -join '; ')" }
      }
      if ($t.dependsOn) { Add; Add "**$($w.dependsOn):** $(($t.dependsOn | ForEach-Object { '`' + $_ + '`' }) -join ', ')" }
      if ($t.conflictsWith) { Add; Add "**$($w.conflicts):** $(($t.conflictsWith | ForEach-Object { '`' + $_ + '`' }) -join ', ')" }
      if ($t.references) { Add; Add "**$($w.references):** $(($t.references | ForEach-Object { '<' + $_ + '>' }) -join ' ')" }
    }
  }
  $dir = if ($pt) { "$root\Documentation\pt-BR" } else { "$root\Documentation" }
  [IO.File]::WriteAllText("$dir\Optimization_Guide.md", $sb.ToString(), (New-Object System.Text.UTF8Encoding $false))
}
Write-Host "Wrote $(@($tweaks).Count) tweaks in 2 languages"
if ($missing.Count) { Write-Warning "$($missing.Count) texts without Portuguese:`n$(($missing | Select-Object -Unique) -join "`n")"; exit 1 }

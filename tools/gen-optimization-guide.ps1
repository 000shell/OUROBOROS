# Regenerates Documentation/Optimization_Guide.md from the tweak database (src/Ouroboros.Core/Data/Tweaks/*.json).
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$tweaks = Get-ChildItem "$root\src\Ouroboros.Core\Data\Tweaks\*.json" | Sort-Object Name | ForEach-Object { Get-Content $_ -Raw -Encoding UTF8 | ConvertFrom-Json } | ForEach-Object { $_ } | Where-Object { -not $_.retired }
$evidence = @{
  PerformanceVerified = 'Performance verified'; HardwareSpecific = 'Hardware specific'; Conditional = 'Conditional'
  Experimental = 'Experimental'; NoMeasurableBenefit = 'No measurable benefit'; NotRecommended = 'Not recommended'; NotPerformance = 'No performance claim'
}
$sb = [System.Text.StringBuilder]::new()
[void]$sb.AppendLine('# Optimization Guide')
[void]$sb.AppendLine()
[void]$sb.AppendLine('Generated from the tweak database by `tools/gen-optimization-guide.ps1`. Do not edit by hand.')
[void]$sb.AppendLine()
[void]$sb.AppendLine('Every optimization is a list of registry values or service start types. Before applying, OUROBOROS stores the original value of each one (including "did not exist"), so Restore puts the exact previous state back.')
[void]$sb.AppendLine()
[void]$sb.AppendLine('**Evidence classes:** *Performance verified* = repeatable lab measurements on the stated hardware. *Conditional* = helps in specific situations. *Experimental* = not proven; lab testing decides. *No measurable benefit* = tested, nothing found. *Not recommended* = caused problems. *No performance claim* = privacy, security or quality-of-life setting.')
foreach ($group in $tweaks | Group-Object category | Sort-Object Name) {
  [void]$sb.AppendLine()
  [void]$sb.AppendLine("## $($group.Name)")
  foreach ($t in $group.Group | Sort-Object name) {
    [void]$sb.AppendLine()
    [void]$sb.AppendLine("### $($t.name)")
    [void]$sb.AppendLine()
    [void]$sb.AppendLine("``$($t.id)`` | Evidence: **$($evidence[$t.evidence])** | Risk: **$($t.risk)** | Admin: $(if ($t.requiresAdmin -eq $false) {'no'} else {'yes'}) | Restart: $(if ($t.requiresRestart) {'yes'} else {'no'})")
    [void]$sb.AppendLine()
    [void]$sb.AppendLine($t.description)
    [void]$sb.AppendLine()
    [void]$sb.AppendLine("**What it changes:** $($t.technical)")
    if ($t.benefits) { [void]$sb.AppendLine(); [void]$sb.AppendLine("**Benefit:** $($t.benefits)") }
    if ($t.drawbacks) { [void]$sb.AppendLine(); [void]$sb.AppendLine("**Drawbacks:** $($t.drawbacks)") }
    if ($t.securityWarning) { [void]$sb.AppendLine(); [void]$sb.AppendLine("> **Security warning:** $($t.securityWarning)") }
    if ($t.antiCheatNote) { [void]$sb.AppendLine(); [void]$sb.AppendLine("> **Anti-cheat:** $($t.antiCheatNote)") }
    if ($t.requires) {
      $r = @()
      if ($t.requires.minBuild) { $r += "Windows build $($t.requires.minBuild)+" }
      if ($t.requires.maxBuild) { $r += "Windows build up to $($t.requires.maxBuild)" }
      if ($t.requires.cpuVendors) { $r += "CPU: $($t.requires.cpuVendors -join '/')" }
      if ($t.requires.gpuVendors) { $r += "GPU: $($t.requires.gpuVendors -join '/')" }
      if ($t.requires.services) { $r += "services: $($t.requires.services -join ', ')" }
      if ($t.requires.requiresWiredActive) { $r += 'active Ethernet connection' }
      if ($r) { [void]$sb.AppendLine(); [void]$sb.AppendLine("**Requires:** $($r -join '; ')") }
    }
    if ($t.dependsOn) { [void]$sb.AppendLine(); [void]$sb.AppendLine("**Depends on:** $(($t.dependsOn | ForEach-Object { '`' + $_ + '`' }) -join ', ')") }
    if ($t.conflictsWith) { [void]$sb.AppendLine(); [void]$sb.AppendLine("**Conflicts with:** $(($t.conflictsWith | ForEach-Object { '`' + $_ + '`' }) -join ', ')") }
    if ($t.references) { [void]$sb.AppendLine(); [void]$sb.AppendLine("**References:** $(($t.references | ForEach-Object { '<' + $_ + '>' }) -join ' ')") }
  }
}
Set-Content -Path "$root\Documentation\Optimization_Guide.md" -Value $sb.ToString() -Encoding utf8
Write-Host "Wrote $($tweaks.Count) tweaks"

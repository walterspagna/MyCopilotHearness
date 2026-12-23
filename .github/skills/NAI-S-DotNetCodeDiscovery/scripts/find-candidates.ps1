<#
.SYNOPSIS  Elenca le operazioni candidate in CodeBase/ (classi che corrispondono a un pattern di nome e relativi metodi pubblici). Sola lettura.
.EXAMPLE   pwsh -File .github/skills/NAI-S-DotNetCodeDiscovery/scripts/find-candidates.ps1 -Out Processi/Analisi/WorkFile/<SessionId>/02-inventory.tsv
.PARAMETER ClassPattern  Regex sul nome della classe. Default '(Manager|Controller|Service)$'. Estendila con i pattern di Processi/Analisi/KnowledgeBase/NAI-CodePatterns.md.
Colonne TSV dell'output: Kind Namespace Class Method HttpVerb Route Signature File Line
#>
param(
    [Parameter(Mandatory = $true)][string]$Out,
    [string]$ClassPattern = '(Manager|Controller|Service)$',
    [string]$CodeBase = 'CodeBase'
)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path $CodeBase)) { Write-Error "Cartella CodeBase non trovata: $CodeBase"; exit 2 }
$outDir = Split-Path -Parent $Out
if ($outDir) { New-Item -ItemType Directory -Force -Path $outDir | Out-Null }

function Get-Kind([string]$c) {
    if ($c -match 'Controller$') { 'API' } elseif ($c -match 'Manager$') { 'Manager' } elseif ($c -match 'Service$') { 'Service' } else { 'Other' }
}
function Get-AttrValue([string]$s) { if ($s -match '\("([^"]*)"') { $Matches[1] } else { '' } }

$rows = New-Object System.Collections.Generic.List[string]
$rows.Add("Kind`tNamespace`tClass`tMethod`tHttpVerb`tRoute`tSignature`tFile`tLine")
$root = (Get-Location).Path

Get-ChildItem -Path $CodeBase -Recurse -File -Filter *.cs |
  Where-Object { $_.FullName -notmatch '[\\/](bin|obj|Migrations)[\\/]' -and $_.Name -notmatch '\.(Designer|g)\.cs$' } |
  ForEach-Object {
    $file = $_.FullName.Substring($root.Length + 1).Replace('\', '/')
    $ns = ''; $cls = ''; $croute = ''; $pendRoute = ''; $verb = ''; $mroute = ''; $n = 0
    foreach ($line in [System.IO.File]::ReadLines($_.FullName)) {
        $n++
        if ($line -match '^\s*//') { continue }
        if ($line -match '^\s*namespace\s+([A-Za-z0-9_.]+)') { $ns = $Matches[1]; continue }
        if ($line -match '^\s*\[Route\(') { $pendRoute = Get-AttrValue $line }
        if ($line -match '\[Http(Get|Post|Put|Delete|Patch)(.*)') { $verb = $Matches[1].ToUpper(); $mroute = Get-AttrValue $Matches[2]; continue }
        if ($line -match '(^|\s)interface\s+[A-Za-z0-9_]+') { $cls = ''; $pendRoute = ''; continue }
        if ($line -match '(^|\s)class\s+([A-Za-z0-9_]+)') { $cls = $Matches[2]; $croute = $pendRoute; $pendRoute = ''; $verb = ''; $mroute = ''; continue }
        if ($cls -and $cls -match $ClassPattern -and $line -match '^\s*public\s+[^=;]*\s([A-Za-z0-9_]+)\s*(<[^>]*>)?\s*\(' -and $line -notmatch '\s(class|interface|struct|record|enum)\s') {
            $meth = $Matches[1]
            if ($meth -eq $cls) { $verb = ''; $mroute = ''; continue }
            $r = $mroute
            if ($croute) { $r = if ($r) { "$croute/$r" } else { $croute } }
            if ($cls.Length -gt 10) { $r = $r.Replace('[controller]', $cls.Substring(0, $cls.Length - 10).ToLower()) }
            $sig = ($line.Trim() -replace "`t", ' ')
            if ($sig.Length -gt 200) { $sig = $sig.Substring(0, 200) }
            $rows.Add(("{0}`t{1}`t{2}`t{3}`t{4}`t{5}`t{6}`t{7}`t{8}" -f (Get-Kind $cls), $ns, $cls, $meth, $verb, $r, $sig, $file, $n))
            $verb = ''; $mroute = ''
        }
    }
  }
[System.IO.File]::WriteAllLines((Join-Path $root $Out), $rows, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ("Candidati: {0} -> {1}" -f ($rows.Count - 1), $Out)

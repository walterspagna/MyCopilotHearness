<#
.SYNOPSIS  Crea una nuova sessione NAI (Processi/Analisi/WorkFile/<Slug>_<ts>/state.json e Processi/Analisi/Output/<Slug>/).
.EXAMPLE   pwsh -File .github/skills/NAI-S-FileFactory/scripts/new-session.ps1 -Slug InstallmentPlan
#>
param([Parameter(Mandatory = $true)][string]$Slug)
$ErrorActionPreference = 'Stop'
if ($Slug -notmatch '^[A-Za-z0-9]{1,40}$') { Write-Error "Slug '$Slug' non valido (atteso ^[A-Za-z0-9]{1,40}$)"; exit 2 }

$root = (Get-Location).Path
$template = Join-Path $root '.github/skills/NAI-S-FileFactory/templates/state.template.json'
if (-not (Test-Path $template)) { Write-Error "Esegui dalla radice dell'harness: modello non trovato ($template)"; exit 3 }

$workRoot = Join-Path $root 'Processi/Analisi/WorkFile'
New-Item -ItemType Directory -Force -Path $workRoot | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $root "Processi/Analisi/Output/$Slug") | Out-Null

$ts = (Get-Date).ToString('yyyyMMddHHmmssfffffff')
$base = "${Slug}_$ts"
$id = $base
for ($i = 1; $i -le 99; $i++) {
    $dir = Join-Path $workRoot $id
    try {
        # New-Item senza -Force fallisce se la cartella esiste => prenotazione atomica
        New-Item -ItemType Directory -Path $dir -ErrorAction Stop | Out-Null
        break
    } catch {
        if ($i -eq 99) { Write-Error 'Troppe collisioni'; exit 4 }
        $id = '{0}_{1:D2}' -f $base, $i
    }
}

$created = (Get-Date).ToString('o')
$json = (Get-Content -Raw -Path $template).Replace('__SESSION_ID__', $id).Replace('__SLUG__', $Slug).Replace('__CREATED_AT__', $created)
[System.IO.File]::WriteAllText((Join-Path $dir 'state.json'), $json, (New-Object System.Text.UTF8Encoding($false)))
Write-Output "SessionId=$id"
Write-Output "StateFile=Processi/Analisi/WorkFile/$id/state.json"
Write-Output "OutputDir=Processi/Analisi/Output/$Slug"

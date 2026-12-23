<#
.SYNOPSIS  Crea in modo atomico un artefatto NAI vuoto con nome univoco e ne stampa il percorso relativo.
.EXAMPLE   pwsh -File .github/skills/NAI-S-FileFactory/scripts/new-artifact.ps1 -Kind Report -Slug InstallmentPlan
.EXAMPLE   pwsh -File .github/skills/NAI-S-FileFactory/scripts/new-artifact.ps1 -Kind Spec -Slug InstallmentPlan -OpId OP0007 -Name calculate_installment_plan
.EXAMPLE   pwsh -File .github/skills/NAI-S-FileFactory/scripts/new-artifact.ps1 -Kind Capability -Slug InstallmentPlan -Name InstallmentPlan
           Crea Processi/Schede/<Name>/ con una <Name>.scheda.md vuota e le cartelle instructions/ e mock/; stampa il percorso relativo della scheda.
           Termina con codice 5 (nulla viene toccato) se Processi/Schede/<Name>/ esiste già: chiedi all'utente se aggiornarla sul posto (riesegui con -Update) o scegliere un altro nome.
#>
param(
    [Parameter(Mandatory = $true)][ValidateSet('Report', 'Spec', 'Capability')][string]$Kind,
    [Parameter(Mandatory = $true)][string]$Slug,
    [string]$OpId,
    [string]$Name,
    [switch]$Update
)
$ErrorActionPreference = 'Stop'
if ($Slug -notmatch '^[A-Za-z0-9]{1,40}$') { Write-Error "Slug '$Slug' non valido"; exit 2 }
if ($Kind -eq 'Spec') {
    if ($OpId -notmatch '^OP[0-9]{4}$') { Write-Error "OpId '$OpId' non valido (atteso OPnnnn)"; exit 2 }
    if ($Name -notmatch '^[a-z][a-z0-9_]{2,80}$') { Write-Error "Name '$Name' non valido (snake_case)"; exit 2 }
}
if ($Kind -eq 'Capability') {
    if ($Name -notmatch '^[A-Za-z][A-Za-z0-9]{2,60}$') { Write-Error "Name '$Name' non valido (nome della capability in PascalCase)"; exit 2 }
}
if ($Kind -eq 'Capability') {
    # Il pacchetto vive dove lo legge l'agente di sviluppo: Processi/Schede/<Name>/ (nessun timestamp, la scheda porta con sé la propria versione).
    $rel = "Processi/Schede/$Name"
    $pkg = Join-Path (Get-Location).Path $rel
    if (Test-Path -LiteralPath $pkg) {
        if (-not $Update) { [Console]::Error.WriteLine("La cartella della capability esiste già: $rel (nulla è stato toccato). Chiedi all'utente: aggiornare sul posto (-Update) o scegliere un altro nome."); exit 5 }
        New-Item -ItemType Directory -Force -Path (Join-Path $pkg 'instructions'), (Join-Path $pkg 'mock') | Out-Null
        $sheet = Join-Path $pkg "$Name.scheda.md"
        if (-not (Test-Path -LiteralPath $sheet)) { New-Item -ItemType File -Path $sheet | Out-Null }
        Write-Output "$rel/$Name.scheda.md"
        exit 0
    }
    if ($Update) { [Console]::Error.WriteLine("Cartella della capability non trovata: $rel (-Update richiede un pacchetto esistente)"); exit 5 }
    try {
        New-Item -ItemType Directory -Path $pkg -ErrorAction Stop | Out-Null   # fallisce se esiste già
        New-Item -ItemType Directory -Path (Join-Path $pkg 'instructions') | Out-Null
        New-Item -ItemType Directory -Path (Join-Path $pkg 'mock') | Out-Null
        $fs = [System.IO.File]::Open((Join-Path $pkg "$Name.scheda.md"), [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
        $fs.Close()
    } catch [System.IO.IOException] {
        [Console]::Error.WriteLine("La cartella della capability esiste già: $rel"); exit 5
    }
    Write-Output "$rel/$Name.scheda.md"
    exit 0
}

$outDir = Join-Path (Get-Location).Path "Processi/Analisi/Output/$Slug"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$ts = (Get-Date).ToString('yyyyMMddHHmmssfffffff')

$stem = if ($Kind -eq 'Report') { "NAI-Report_${Slug}_$ts" } else { "NAI-Spec_${OpId}_${Name}_$ts" }
$fileName = "$stem.md"
for ($i = 1; $i -le 99; $i++) {
    $full = Join-Path $outDir $fileName
    try {
        $fs = [System.IO.File]::Open($full, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
        $fs.Close()
        Write-Output "Processi/Analisi/Output/$Slug/$fileName"
        exit 0
    } catch [System.IO.IOException] {
        $fileName = '{0}_{1:D2}.md' -f $stem, $i
    }
}
Write-Error 'Troppe collisioni'; exit 4

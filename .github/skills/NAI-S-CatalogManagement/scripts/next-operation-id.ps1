<#
.SYNOPSIS  Riserva i prossimi ID di operazione OPnnnn. Gli ID non vengono mai riusati. Esegui dalla radice dell'harness.
.EXAMPLE   pwsh -File .github/skills/NAI-S-CatalogManagement/scripts/next-operation-id.ps1 -Count 3
#>
param([ValidateRange(1, 999)][int]$Count = 1)
$ErrorActionPreference = 'Stop'
$cat = 'Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md'; $cnt = 'Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.counter'; $lock = 'Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.lock'
if (-not (Test-Path $cat)) { Write-Error "Catalogo non trovato: $cat (esegui dalla radice dell'harness)"; exit 3 }
$lockFs = $null
for ($i = 1; $i -le 50; $i++) {
    try { $lockFs = [System.IO.File]::Open((Join-Path (Get-Location) $lock), 'CreateNew', 'Write', 'None'); break }
    catch { if ($i -eq 50) { Write-Error "Catalogo bloccato ($lock). Rimuovilo se è obsoleto."; exit 4 }; Start-Sleep -Milliseconds 200 }
}
try {
    $last = 0
    if (Test-Path $cnt) { [int]::TryParse(((Get-Content -Raw $cnt) -replace '\D', ''), [ref]$last) | Out-Null }
    $ids = Select-String -Path $cat -Pattern '\|\s*OP(\d{4})\s*\|' -AllMatches | ForEach-Object { $_.Matches } | ForEach-Object { [int]$_.Groups[1].Value }
    $maxCat = ($ids | Measure-Object -Maximum).Maximum
    if ($maxCat -and $maxCat -gt $last) { $last = [int]$maxCat }
    for ($k = 0; $k -lt $Count; $k++) { $last++; Write-Output ('OP{0:D4}' -f $last) }
    Set-Content -Path $cnt -Value $last -NoNewline
}
finally {
    if ($lockFs) { $lockFs.Close() }
    Remove-Item -Path $lock -ErrorAction SilentlyContinue
}

# Run from PowerShell 7. Examples: ./Tools/Test.ps1 Pack,Rules or ./Tools/Test.ps1 Full -Isolated
[CmdletBinding()]
param(
    [Parameter(Position=0)][string[]]$Suite = @('Full'),
    [switch]$Isolated
)

$ErrorActionPreference = 'Stop'
$selection = $Suite -join ','
if ($selection -notmatch '^[A-Za-z]+(,[A-Za-z]+)*$') { throw 'Expected comma-separated check names.' }
$root = Split-Path -Parent $PSScriptRoot
$project = $root
$clock = [Diagnostics.Stopwatch]::StartNew()

function Sync-CheckProject {
    # Mirror only disposable inputs. Keep Library between runs, even in Play Mode.
    $cache = Join-Path $root 'Artifacts/TestSpeed'
    $copy = Join-Path $cache 'Project'
    $marker = Join-Path $copy '.vysota-check-copy'
    foreach ($path in (Join-Path $root 'Artifacts'), $cache, $copy) {
        if ((Test-Path -LiteralPath $path) -and (Get-Item -LiteralPath $path -Force).LinkType) {
            throw "Refusing linked test cache: $path"
        }
    }
    if (!(Test-Path -LiteralPath $copy)) {
        New-Item -ItemType Directory -Path $copy | Out-Null
        Set-Content -LiteralPath $marker -Value $root
    }
    if (!(Test-Path -LiteralPath $marker) -or (Get-Content -LiteralPath $marker -Raw).Trim() -ne $root) {
        throw "Test directory is not owned by this checkout: $copy"
    }
    if (Test-Path -LiteralPath "$copy/Temp/UnityLockfile") { throw "Test copy already in use: $copy" }
    foreach ($folder in 'Assets','Packages','ProjectSettings','Vendor') {
        $dest = Join-Path $copy $folder
        if ((Test-Path -LiteralPath $dest) -and (Get-Item -LiteralPath $dest -Force).LinkType) {
            throw "Refusing linked destination: $dest"
        }
        robocopy (Join-Path $root $folder) $dest /MIR /XJ /R:1 /W:1 /NP /NFL /NDL /NJH /NJS | Out-Host
        if ($LASTEXITCODE -ge 8) { throw "Cannot sync $folder (robocopy $LASTEXITCODE)" }
    }
    return $copy
}

if ($Isolated) { $project = Sync-CheckProject }
if (Test-Path -LiteralPath "$project/Temp/UnityLockfile") {
    # Never leave Play Mode or run the last good assemblies after a compile error.
    $editor = unity command editor status --project-path $project --format json | ConvertFrom-Json
    if ($LASTEXITCODE -or $editor.playMode -ne 'stopped') {
        throw 'Editor unavailable or in Play Mode. Use -Isolated to test a separate copy.'
    }
    $compile = unity recompile --project-path $project --format json
    if ($LASTEXITCODE) { throw ($compile -join [Environment]::NewLine) }
    $report = unity command script eval --project-path $project --timeout 120 --format json --caller plugin --skill unity-pipeline "return Vysota.NetworkChecks.RunSelected(`"$selection`");"
    if ($LASTEXITCODE) { throw ($report -join [Environment]::NewLine) }
    $result = $report | ConvertFrom-Json
} else {
    $logs = Join-Path $root 'Artifacts/TestSpeed'
    New-Item -ItemType Directory -Path $logs -Force | Out-Null
    $log = Join-Path $logs "checks-$PID.log"
    unity run $project --timeout 600 --log-file $log --no-tail -- -nographics -executeMethod Vysota.NetworkChecks.Batch -vysotaChecks $selection
    if ($LASTEXITCODE) {
        if (Test-Path -LiteralPath $log) {
            Select-String -LiteralPath $log -Pattern 'error CS|Exception:|executeMethod .* failed' -Context 0,3 | Select-Object -First 5 | Out-Host
        }
        throw "Unity checks failed. See $log"
    }
    $result = (Select-String -LiteralPath $log -Pattern '^Vysota PASS ' | Select-Object -Last 1).Line
}
if ($result -notlike 'Vysota PASS *') { throw "Missing check result for $selection." }
"$result | wall $([math]::Round($clock.Elapsed.TotalSeconds,2))s"

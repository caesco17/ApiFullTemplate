<#
.SYNOPSIS
    Scaffolds a new Clean Architecture project from the ApiFullTemplate.

.DESCRIPTION
    Copies the template to a new directory, replaces all "ApiFullTemplate"
    occurrences with the new project name, regenerates solution GUIDs,
    and optionally initialises a git repository.

.PARAMETER ProjectName
    PascalCase name for the new project (e.g. "OrderManagement", "MyApi").
    Used for namespaces, assembly names, and the solution file.

.PARAMETER OutputPath
    Destination folder. Defaults to the parent of this script's directory,
    creating a sibling folder named after the project.

.PARAMETER InitGit
    Switch. If present, runs `git init` in the new project folder.

.EXAMPLE
    .\New-ProjectFromTemplate.ps1 -ProjectName "OrderManagement"

.EXAMPLE
    .\New-ProjectFromTemplate.ps1 -ProjectName "InventoryApi" -OutputPath "C:\repos" -InitGit
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^[A-Z][A-Za-z0-9]*$')]
    [string] $ProjectName,

    [Parameter()]
    [string] $OutputPath,

    [switch] $InitGit
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# ── Resolve paths ──────────────────────────────────────────────────────────
$templateRoot = $PSScriptRoot

if (-not $OutputPath) {
    $OutputPath = Split-Path $templateRoot -Parent
}

$targetRoot = Join-Path $OutputPath $ProjectName

if (Test-Path $targetRoot) {
    Write-Error "Destination already exists: $targetRoot"
    exit 1
}

# ── Derived names ──────────────────────────────────────────────────────────
# "ApiFullTemplate"  → $ProjectName           (PascalCase, used in code)
# "apifulltemplate"  → $ProjectName.ToLower() (used in DB names, docker)

$sourceName   = 'ApiFullTemplate'
$sourceNameLC = 'apifulltemplate'
$targetNameLC = $ProjectName.ToLower()

# ── Excluded paths (never copied) ─────────────────────────────────────────
$excluded = @(
    '.claude',
    '.git',
    'bin',
    'obj',
    'TestResults',
    'coverage',
    '.vs',
    '.idea',
    '.vscode'
)

# ── Step 1 – Copy files ────────────────────────────────────────────────────
Write-Host "`n[1/4] Copying template to $targetRoot ..." -ForegroundColor Cyan

$allItems = Get-ChildItem -Path $templateRoot -Recurse -Force

foreach ($item in $allItems) {

    # Skip excluded directories (and their children)
    $relative = $item.FullName.Substring($templateRoot.Length).TrimStart('\', '/')
    $topLevel = $relative.Split([IO.Path]::DirectorySeparatorChar)[0]
    if ($excluded -contains $topLevel) { continue }

    # Skip the script itself
    if ($item.FullName -eq $MyInvocation.MyCommand.Path) { continue }

    # Build destination path, replacing the source name in directory/file names
    $destRelative = $relative -replace [regex]::Escape($sourceName), $ProjectName
    $destPath     = Join-Path $targetRoot $destRelative

    if ($item.PSIsContainer) {
        New-Item -ItemType Directory -Path $destPath -Force | Out-Null
    }
    else {
        $destDir = Split-Path $destPath -Parent
        if (-not (Test-Path $destDir)) {
            New-Item -ItemType Directory -Path $destDir -Force | Out-Null
        }
        Copy-Item -Path $item.FullName -Destination $destPath -Force
    }
}

Write-Host "    Done." -ForegroundColor Green

# ── Step 2 – Replace text content ─────────────────────────────────────────
Write-Host "[2/4] Replacing '$sourceName' → '$ProjectName' in file contents ..." -ForegroundColor Cyan

$textExtensions = @(
    '*.cs', '*.csproj', '*.sln', '*.json', '*.yml', '*.yaml',
    '*.xml', '*.md', '*.dockerfile', 'Dockerfile', '*.gitignore',
    '*.props', '*.targets', '*.txt'
)

$textFiles = @()
foreach ($ext in $textExtensions) {
    $textFiles += Get-ChildItem -Path $targetRoot -Recurse -Filter $ext -File -ErrorAction SilentlyContinue
}
# Also grab extensionless files like Dockerfile
$textFiles += Get-ChildItem -Path $targetRoot -Recurse -File | Where-Object { $_.Extension -eq '' }

foreach ($file in ($textFiles | Sort-Object FullName -Unique)) {
    $content = Get-Content -Path $file.FullName -Raw -Encoding UTF8 -ErrorAction SilentlyContinue
    if ($null -eq $content) { continue }

    $updated = $content `
        -replace [regex]::Escape($sourceName),   $ProjectName `
        -replace [regex]::Escape($sourceNameLC), $targetNameLC

    if ($updated -ne $content) {
        Set-Content -Path $file.FullName -Value $updated -Encoding UTF8 -NoNewline
    }
}

Write-Host "    Done." -ForegroundColor Green

# ── Step 3 – Regenerate solution GUIDs ────────────────────────────────────
Write-Host "[3/4] Regenerating solution GUIDs ..." -ForegroundColor Cyan

$slnFile = Get-ChildItem -Path $targetRoot -Filter '*.sln' -File | Select-Object -First 1

if ($slnFile) {
    $slnContent = Get-Content -Path $slnFile.FullName -Raw -Encoding UTF8

    # Find every project GUID and map old → new
    $guidPattern = '\{[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12}\}'
    $oldGuids    = [regex]::Matches($slnContent, $guidPattern) |
                    Select-Object -ExpandProperty Value -Unique |
                    Where-Object { $_ -ne '{9A19103F-16F7-4668-BE54-9A1E7A4F7556}' }  # keep SDK-style project type GUID

    $guidMap = @{}
    foreach ($old in $oldGuids) {
        $guidMap[$old] = "{$([guid]::NewGuid().ToString().ToUpper())}"
    }

    foreach ($pair in $guidMap.GetEnumerator()) {
        $slnContent = $slnContent -replace [regex]::Escape($pair.Key), $pair.Value
    }

    Set-Content -Path $slnFile.FullName -Value $slnContent -Encoding UTF8 -NoNewline
    Write-Host "    Regenerated $($guidMap.Count) project GUIDs." -ForegroundColor Green
}
else {
    Write-Host "    No .sln found — skipped." -ForegroundColor Yellow
}

# ── Step 4 – Optional git init ─────────────────────────────────────────────
if ($InitGit) {
    Write-Host "[4/4] Initialising git repository ..." -ForegroundColor Cyan
    Push-Location $targetRoot
    try {
        git init | Out-Null
        git add . | Out-Null
        git commit -m "Initial commit from ApiFullTemplate" | Out-Null
        Write-Host "    git init + initial commit done." -ForegroundColor Green
    }
    finally {
        Pop-Location
    }
}
else {
    Write-Host "[4/4] Skipping git init (pass -InitGit to enable)." -ForegroundColor DarkGray
}

# ── Done ───────────────────────────────────────────────────────────────────
Write-Host ""
Write-Host "Project '$ProjectName' created at:" -ForegroundColor Green
Write-Host "  $targetRoot" -ForegroundColor White
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "  cd '$targetRoot'"
Write-Host "  docker-compose up                          # start postgres + api"
Write-Host "  dotnet ef migrations add InitialCreate \`"
Write-Host "    -p src/Infrastructure -s src/Api        # first migration"
Write-Host "  dotnet test                                # run all tests"
Write-Host ""

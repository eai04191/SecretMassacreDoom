#!/usr/bin/env pwsh
# csproj の <Version> を single source として、build → archive → tag → gh release create までまとめる。
# 使い方: ./tools/release.ps1            (本番)
#         ./tools/release.ps1 -DryRun    (dist/ への成果物生成だけ。tag/push/release は作らない)

[CmdletBinding()]
param([switch]$DryRun)

$ErrorActionPreference = 'Stop'
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
Set-Location $RepoRoot

# --- version 取得 (csproj single source) ---
$Csproj = 'src/SecretMassacreDoom/SecretMassacreDoom.csproj'
[xml]$xml = Get-Content $Csproj
$version = ($xml.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
if (-not $version) { throw "Version not found in $Csproj" }
$tag = "v$version"
Write-Host "Releasing $tag" -ForegroundColor Cyan

# --- preflight ---
if (-not $DryRun) {
    if (git status --porcelain) { throw 'Working tree is dirty. Commit before release.' }
    if (git tag --list $tag) { throw "Tag $tag already exists." }
}
git submodule update --init --recursive | Out-Null

# --- dist clean ---
$Dist = Join-Path $RepoRoot 'dist'
if (Test-Path $Dist) { Remove-Item $Dist -Recurse -Force }
New-Item -ItemType Directory -Path $Dist | Out-Null

# --- build ---
dotnet build src/SecretMassacreDoom -c Release
if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed.' }

# --- plugin zip (DLL + LICENSE + README) ---
$PluginZip = Join-Path $Dist "SecretMassacreDoom-$tag.zip"
Compress-Archive -Force -Path `
    'src/SecretMassacreDoom/bin/Release/net6.0/SecretMassacreDoom.dll', `
    'LICENSE', `
    'README.md' `
    -DestinationPath $PluginZip
Write-Host "Wrote $PluginZip" -ForegroundColor Green

# --- submodule 込み source tar.gz ---
# git archive は submodule の中身を含めないので、main + 各 submodule を staging に
# untar してまとめて再 tar する (--concatenate 等 tar 実装依存の機能を避ける)
$SrcTarGz = Join-Path $Dist "SecretMassacreDoom-$tag-source.tar.gz"
$SrcTarGzRel = "dist/SecretMassacreDoom-$tag-source.tar.gz"
$bashScript = @'
set -euo pipefail
TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT
mkdir "$TMP/staging"
git archive --prefix=SecretMassacreDoom/ HEAD | tar -x -C "$TMP/staging"
git submodule foreach --quiet --recursive '
  git archive --prefix=SecretMassacreDoom/$sm_path/ HEAD | tar -x -C "$TMP/staging"
'
tar -czf "__OUTPUT__" -C "$TMP/staging" SecretMassacreDoom
'@ -replace '__OUTPUT__', $SrcTarGzRel
$tmpSh = [System.IO.Path]::GetTempFileName() + '.sh'
Set-Content -Path $tmpSh -Value $bashScript -NoNewline -Encoding ASCII
$tmpShPosix = $tmpSh -replace '\\', '/'
# PATH 上の bash が WSL の場合があるので Git for Windows の bash をフルパスで使う
$gitBash = Join-Path (Split-Path (Split-Path (Get-Command git).Source -Parent) -Parent) 'bin\bash.exe'
if (-not (Test-Path $gitBash)) { throw "Git Bash not found at $gitBash" }
try {
    & $gitBash $tmpShPosix
    if ($LASTEXITCODE -ne 0) { throw 'source archive failed.' }
} finally {
    Remove-Item $tmpSh -Force -ErrorAction SilentlyContinue
}
Write-Host "Wrote $SrcTarGz" -ForegroundColor Green

# --- DryRun は ここで終了 ---
if ($DryRun) {
    Write-Host 'DryRun: artifacts written to dist/, no tag/release created.' -ForegroundColor Yellow
    return
}

# --- tag + push + gh release ---
git tag $tag
git push origin $tag
gh release create $tag $PluginZip $SrcTarGz --title $tag --notes "Release $tag."
Write-Host "Released $tag" -ForegroundColor Green

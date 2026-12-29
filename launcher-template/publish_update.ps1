param(
    [string]$Version = "",
    [switch]$Upload,
    [switch]$SkipHub
)

$ErrorActionPreference = "Stop"
$Root = "D:\2. Kerjaan AI\PS 3 NATIVE"
$Repo = Join-Path $Root "ps3-native-recomp"
$GamesDir = Join-Path $Root "Games"
$RelDir = Join-Path $Root "Releases"
$TplDir = Join-Path $Repo "launcher-template"
$VerFile = Join-Path $TplDir "version.txt"
$Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$GhRepo = "RickyDzm/PS-3-NATIVE-PC"

if ([string]::IsNullOrWhiteSpace($Version)) {
    if (Test-Path $VerFile) { $Version = (Get-Content $VerFile -Raw).Trim() }
    else { $Version = "v1.0.0" }
}
if (-not $Version.StartsWith("v")) { $Version = "v$Version" }
$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText($VerFile, $Version + "`n", $Utf8NoBom)

# Sync AppVersion inside GameHub.cs & GameLauncher.cs
foreach ($cs in @("GameHub.cs", "GameLauncher.cs")) {
    $p = Join-Path $TplDir $cs
    if (Test-Path $p) {
        $txt = [System.IO.File]::ReadAllText($p, [System.Text.Encoding]::UTF8)
        $txt = [System.Text.RegularExpressions.Regex]::Replace($txt, 'private const string AppVersion = "[^"]+";', "private const string AppVersion = `"$Version`";")
        [System.IO.File]::WriteAllText($p, $txt, $Utf8NoBom)
    }
}

Write-Host "=== Publishing PS3 Native PC $Version ===" -ForegroundColor Cyan

# Daftarkan setiap port game PS3 di sini:
$Games = @(
    # @{ Slug = "ben-10-omniverse"; Base = "Ben 10 - Omniverse"; Title = "Ben 10: Omniverse (USA) - Native PC Port $Version"; TagBase = "ben10"; Launcher = "Ben 10 - Omniverse Launcher.exe" }
)

if (-not $SkipHub) {
    Write-Host "[1/4] Compiling PS3 Native Hub.exe ($Version)..." -ForegroundColor Cyan
    $hubNew = "$Root\PS3 Native Hub.new.exe"
    $hubExe = "$Root\PS3 Native Hub.exe"
    & $Csc /nologo /codepage:65001 /target:winexe /optimize+ "/win32icon:$TplDir\tools\creator_logo.ico" `
        /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
        /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
        "/out:$hubNew" "$TplDir\GameHub.cs"
    if ($LASTEXITCODE -ne 0) { throw "Hub compile failed" }
    try {
        Move-Item -Force -LiteralPath $hubNew -Destination $hubExe -ErrorAction Stop
    } catch {
        $hubOld = "$Root\PS3 Native Hub.old.exe"
        if (Test-Path $hubOld) { Remove-Item -Force $hubOld -ErrorAction SilentlyContinue }
        Move-Item -Force -LiteralPath $hubExe -Destination $hubOld
        Move-Item -Force -LiteralPath $hubNew -Destination $hubExe
        Write-Host "  Hub sedang terbuka; diganti dengan aman." -ForegroundColor Yellow
    }
}

Write-Host "[2/4] Compiling game launchers..." -ForegroundColor Cyan
foreach ($g in $Games) {
    $gDir = Join-Path $GamesDir $g.Base
    if (-not (Test-Path $gDir)) { continue }
    $ico = Join-Path $gDir "game\icon.ico"
    $out = Join-Path $gDir $g.Launcher
    $iconArg = if (Test-Path $ico) { "/win32icon:$ico" } else { "/win32icon:$TplDir\tools\creator_logo.ico" }
    & $Csc /nologo /codepage:65001 /target:winexe /optimize+ $iconArg `
        /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll `
        /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
        "/out:$out" "$TplDir\GameLauncher.cs"
    if ($LASTEXITCODE -ne 0) { throw "Launcher compile failed for $($g.Slug)" }
    $hvPath = Join-Path $gDir ".hub_version.json"
    if (-not (Test-Path $hvPath)) {
        $verJson = @{ tag = "$($g.TagBase)-$Version"; name = ""; updatedAt = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ"); size = 0 } | ConvertTo-Json -Compress
        [System.IO.File]::WriteAllText($hvPath, $verJson, $Utf8NoBom)
    }
}

Write-Host "[3/4] Packaging $Version ZIPs in $RelDir..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force $RelDir | Out-Null
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$hubZip = Join-Path $RelDir "PS3 Native Hub $Version.zip"
if (-not $SkipHub) {
    if (Test-Path $hubZip) { Remove-Item -Force $hubZip }
    $zf = [System.IO.Compression.ZipFile]::Open($hubZip, "Create")
    try {
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zf, "$Root\PS3 Native Hub.exe", "PS3 Native Hub.exe", "Optimal") | Out-Null
        if (Test-Path "$Root\creator_logo.png") {
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zf, "$Root\creator_logo.png", "creator_logo.png", "Optimal") | Out-Null
        }
        $entry = $zf.CreateEntry("README-Hub.txt")
        $sw = New-Object System.IO.StreamWriter($entry.Open(), $Utf8NoBom)
        $sw.WriteLine("PS3 Native PC Hub $Version - by Ricky_Dzm")
        $sw.WriteLine("Native PS3 static recompilation launcher hub (powered by ps3recomp).")
        $sw.WriteLine("Repo: https://github.com/$GhRepo")
        $sw.Dispose()
    } finally {
        $zf.Dispose()
    }
    Write-Host "  Created $hubZip"
    Get-ChildItem $RelDir -Filter "PS3 Native Hub v*.zip" | Where-Object { $_.FullName -ne $hubZip } | Remove-Item -Force -ErrorAction SilentlyContinue
}

foreach ($g in $Games) {
    $srcRoot = Join-Path $GamesDir $g.Base
    if (-not (Test-Path $srcRoot)) { continue }
    $outZip = Join-Path $RelDir "$($g.Base) $Version.zip"
    $tmp = "$outZip.tmp"
    if (Test-Path $tmp) { Remove-Item -Force $tmp }
    $zNew = [System.IO.Compression.ZipFile]::Open($tmp, "Create")
    try {
        $skipFiles = @(".hub_version.json", ".hub_self_version.json", ".hub_user_state.json", ".launcher_update_cache.json", "launcher_settings.json")
        Get-ChildItem -LiteralPath $srcRoot -Recurse -File | ForEach-Object {
            $rel = $_.FullName.Substring($srcRoot.Length).TrimStart('\', '/')
            if ($rel -match '^(?i)saves([\\/]|$)') { return }
            if ($skipFiles -contains $_.Name.ToLowerInvariant()) { return }
            $entryName = "$($g.Base)/" + ($rel -replace '\\', '/')
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zNew, $_.FullName, $entryName, "Optimal") | Out-Null
        }
    } finally {
        $zNew.Dispose()
    }
    Move-Item -Force $tmp $outZip
    Write-Host "  Created $outZip"
}

if ($Upload) {
    Write-Host "[4/4] Publishing $Version to GitHub Releases ($GhRepo)..." -ForegroundColor Cyan
    function Publish-One($tagBase, $tag, $title, $zipPath, $targetBranch, $gameFolder) {
        $exists = $false
        try {
            $null = gh release view $tag --repo $GhRepo 2>$null
            if ($LASTEXITCODE -eq 0) { $exists = $true }
        } catch {}
        if ($exists) {
            gh release upload $tag $zipPath --repo $GhRepo --clobber
            Write-Host "  Updated $tag" -ForegroundColor Green
        } else {
            gh release create $tag $zipPath --repo $GhRepo --target $targetBranch --title $title --notes "PS3 Native PC $Version"
            Write-Host "  Created $tag" -ForegroundColor Green
        }
        $info = gh api "repos/$GhRepo/releases/tags/$tag" | ConvertFrom-Json
        if ($info.assets -and $info.assets.Count -gt 0) {
            $a = $info.assets[0]
            if ($gameFolder -and (Test-Path $gameFolder)) {
                $verJson = @{ tag = $tag; name = $a.name; size = [long]$a.size; updatedAt = $a.updated_at } | ConvertTo-Json -Compress
                [System.IO.File]::WriteAllText((Join-Path $gameFolder ".hub_version.json"), $verJson, $Utf8NoBom)
            } elseif ($tagBase -eq "ps3-native-hub") {
                $selfJson = @{ tag = $tag; name = $a.name; size = [long]$a.size; updatedAt = $a.updated_at } | ConvertTo-Json -Compress
                [System.IO.File]::WriteAllText((Join-Path $Root ".hub_self_version.json"), $selfJson, $Utf8NoBom)
            }
        }
    }
    foreach ($g in $Games) {
        $outZip = Join-Path $RelDir "$($g.Base) $Version.zip"
        $gFolder = Join-Path $GamesDir $g.Base
        if (Test-Path $outZip) {
            Publish-One $g.TagBase "$($g.TagBase)-$Version" $g.Title $outZip $g.Slug $gFolder
        }
    }
    if (-not $SkipHub) {
        Publish-One "ps3-native-hub" "ps3-native-hub-$Version" "PS3 Native PC Hub $Version - Ricky_Dzm" $hubZip "main" $null
        gh release edit "ps3-native-hub-$Version" --repo $GhRepo --latest
        Write-Host "  Marked ps3-native-hub-$Version as Latest" -ForegroundColor Green
    }
} else {
    Write-Host "[4/4] Skipped upload. Gunakan -Upload untuk publish ke GitHub Releases." -ForegroundColor Yellow
}

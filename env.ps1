# Portable toolchain environment for PS3 Native PC
# Dot-source in PowerShell: . .\env.ps1
$env:PS3RECOMP_DIR = "D:\2. Kerjaan AI\PS 3 NATIVE\ps3recomp"
$env:PS3RECOMP_BUILD_DIR = "D:\2. Kerjaan AI\PS 3 NATIVE\ps3recomp\build"

$llvmBin = "C:\Program Files\LLVM\bin"
$retcommBin = "C:\Users\Ricky Saputra\.local\share\retcomm\toolchains\cmake-clang-v1\latest\bin"
$vsWhere = "C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe"

$parts = @()
if (Test-Path $llvmBin) { $parts += $llvmBin }
if (Test-Path $retcommBin) { $parts += $retcommBin }
if ($parts.Count -gt 0) {
    $env:Path = ($parts -join ';') + ';' + $env:Path
}

if (Test-Path $vsWhere) {
    $vsPath = & $vsWhere -latest -products * -property installationPath
    if ($vsPath) { $env:VS_BUILDTOOLS_DIR = $vsPath }
}

Write-Host "PS3 Native toolchain ready (clang-cl + MSVC Build Tools + CMake + Ninja + ps3recomp)." -ForegroundColor Cyan

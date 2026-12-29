# PS3 Native PC (`ps3-native-recomp`)

Workspace, launcher hub, dan pipeline standar untuk porting game **PlayStation 3** menjadi executable PC Windows native (tanpa emulator) berbasis **[sp00nznet/ps3recomp](https://github.com/sp00nznet/ps3recomp)**.

## Struktur Folder

- `D:\2. Kerjaan AI\PS 3 NATIVE\ps3recomp\` — engine static recompilation & runtime (`ps3recomp_runtime.lib` sudah terbuild)
- `D:\2. Kerjaan AI\PS 3 NATIVE\ps3-native-recomp\` — repo ini:
  - `docs\WORKFLOW.md` — panduan permanen 8 tahap porting & rilis
  - `launcher-template\` — `GameHub.cs`, `GameLauncher.cs`, `publish_update.ps1`, `tools\`
  - `ports\` — proyek port per-game
  - `cheats\` — koleksi patch/cheat terverifikasi
  - `env.ps1` — helper aktivasi toolchain (`clang-cl`, MSVC Build Tools, CMake, Ninja)
- `D:\2. Kerjaan AI\PS 3 NATIVE\Games\` — folder portable tiap game
- `D:\2. Kerjaan AI\PS 3 NATIVE\Releases\` — arsip ZIP siap rilis

## Memulai

```powershell
cd "D:\2. Kerjaan AI\PS 3 NATIVE\ps3-native-recomp"
. .\env.ps1
powershell -ExecutionPolicy Bypass -File .\launcher-template\publish_update.ps1 -Version v1.0.0
```

Lihat [docs/WORKFLOW.md](docs/WORKFLOW.md) untuk checklist lengkap.

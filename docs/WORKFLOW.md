# Panduan Permanen Porting Game PS3 Native PC (`v1.0.0`)

Checklist & alur standar dari salinan legal game PS3 (`EBOOT.BIN` / `PS3_GAME` / `.iso` / `.pkg` yang sudah didekripsi) sampai terbit di **PS3 Native PC Hub** & **GitHub Releases** — tanpa emulator, menggunakan static recompilation **`sp00nznet/ps3recomp`**.

---

## Prasyarat & Path Penting

- **Aturan Versi & Rilis:** Selalu naikkan versi (`launcher-template\version.txt`, mis. `v1.0.0` → `v1.0.1` untuk perubahan kecil / `v1.1.0` untuk fitur baru) pada **setiap** pembaruan. Setelah rilis baru diterbitkan (`--latest`), **hapus rilis & tag versi lama** (`gh release delete <tag-lama> --yes --cleanup-tag`) agar halaman GitHub Releases selalu bersih hanya menampilkan versi terbaru.
- **Aturan Framerate Tinggi (Tanpa Kunci 30/60 FPS):** Jangan pernah mengunci port game secara permanen hanya di `30` atau `60 FPS`. Selalu audit loop waktu/fisika (`delta-time` vs *fixed timestep*) pada tiap game agar mendukung opsi **`60 / 120 / 144 / Uncapped FPS`** secara aman — **tanpa** mempercepat gameplay (*fast-forward*), merusak fisika, audio, cutscene, atau timer. Gunakan patch *timestep* / *delta-time* per-game bila fisika terikat pada framerate asli.

- **Root proyek:** `D:\2. Kerjaan AI\PS 3 NATIVE`
- **Repo utama:** `D:\2. Kerjaan AI\PS 3 NATIVE\ps3-native-recomp` (branch `main`, remote `https://github.com/RickyDzm/PS-3-NATIVE-PC.git`)
- **Engine static recompiler:** `D:\2. Kerjaan AI\PS 3 NATIVE\ps3recomp` (`sp00nznet/ps3recomp`, runtime sudah terbuild di `ps3recomp\build\ps3recomp_runtime.lib`)
- **Toolchain C/C++ Windows:**
  - **LLVM / `clang-cl`:** `23.1.7` (`C:\Program Files\LLVM\bin\clang-cl.exe`)
  - **MSVC Build Tools 2022:** `17.14.47` (MSVC `14.44.35207` + Windows SDK `10.0.26100.0`)
  - **CMake:** `3.31.12` & **Ninja:** `1.13.2`
  - **Python:** `3.12.10` (+ `pycryptodome`, `capstone`, `construct`, `tabulate`, `tqdm`)
- **Aktifkan environment:** `. .\env.ps1` di `ps3-native-recomp`
- **Compiler Launcher/Hub:** `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`
- **Folder output portable:** `D:\2. Kerjaan AI\PS 3 NATIVE\Games\<Nama Game>\`
- **Folder arsip rilis:** `D:\2. Kerjaan AI\PS 3 NATIVE\Releases\<Nama Game> v1.0.0.zip`
- **AI Banner Lokal (Gratis, Tanpa Kuota):** **SD WebUI Forge** di `D:\2. Kerjaan AI\AI\`
  - Model: `D:\2. Kerjaan AI\AI\webui\models\Stable-diffusion\Juggernaut-XL_v9_RunDiffusionPhoto_v2.safetensors` (`6.62 GB`)
  - Jalankan via API: `D:\2. Kerjaan AI\AI\system\python\python.exe launch.py --api --skip-install` di `D:\2. Kerjaan AI\AI\webui\` (`http://127.0.0.1:7860`, cek readiness di `/sdapi/v1/progress`, matikan setelah selesai agar VRAM/RAM bebas)
- **Alat bantu di `launcher-template\tools\`:**
  - `set_exe_icon.exe` (`set_exe_icon.cs`) — tanam `icon.ico` ke executable runner (`bin\ps3run.exe`)
  - `capture_one.exe` (`capture_one.cs`) — ambil screenshot GUI Hub/Launcher
  - `gen_banner.py` — generate `game\banner.jpg` (`1344×756`) + gradasi gelap kiri via API SD WebUI Forge lokal
  - `creator_logo.ico` — ikon untuk `PS3 Native Hub.exe`

---

## Diagram Alur (8 Tahap)

```mermaid
flowchart TD
    A["1. Inspeksi Disc & Dekripsi ELF"] --> B["2. Analisis PPU, SPU & NID"]
    B --> C["3. Riset Patch / Cheat (60 FPS, Widescreen, RPCS3 patches)"]
    C --> D["4. Lifting PPU/SPU & Build Native (clang-cl + Ninja)"]
    D --> E["5. Uji Boot, Debugging Runtime & RSX (D3D12)"]
    E --> F["6. Siapkan Aset (Banner & Icon) + Tema Hub/Launcher"]
    F --> G["7. Pack Portable + Embed Ikon + ZIP"]
    G --> H["8. Screenshot Launcher + Push & GitHub Release"]
```

---

## Tahap Demi Tahap

### 1. Inspeksi Game & Dekripsi `EBOOT.BIN`
- Ekstrak `PARAM.SFO` dan `PS3_GAME\USRDIR\EBOOT.BIN` dari salinan legal game PS3.
- Catat **Title ID / Serial** (`BLUS`/`BLES`/`BLJM`/`BCUS`/`BCES`/`NPUB`/`NPEB`), region, versi game, dan daftar `.sprx` / modul yang dipakai.
- Dekripsi `EBOOT.BIN` (SELF) menjadi ELF mentah (`EBOOT.elf`) dengan tool resmi/legal Anda.
- Tentukan `<slug>` huruf kecil dengan tanda `-` (mis. `demons-souls`, `drakengard-3`).

### 2. Analisis PPU, SPU & NID (`ps3recomp\tools\`)
Jalankan pipeline analisis `ps3recomp`:
- Parse ELF/SELF/PRX: `python ..\ps3recomp\tools\elf_parser.py <EBOOT.elf>`
- Deteksi batas fungsi PPU: `python ..\ps3recomp\tools\find_functions.py <EBOOT.elf>`
- Ekstrak & deteksi image SPU (jika ada): `extract_spu_images.py`, `find_spu_functions.py`, `wrap_spu_elf.py`
- Analisis impor/ekspor PRX & NID: `prx_analyzer.py`, `nid_database.py`
- Generate skeleton HLE stub dari daftar NID: `generate_stubs.py`

### 3. Riset Patch & Cheat
- Kumpulkan patch terverifikasi (mis. unlock framerate `60 FPS`, resolusi/aspect ratio, skip intro, atau patch gameplay).
- Verifikasi alamat & *byte* asli terhadap `EBOOT.elf` sebelum diterapkan.
- Simpan di `game\cheats.cht` (format `[Nama Cheat]`) dan daftar default nonaktif di `game\cheats_disabled.txt`.

### 4. Lifting PPU/SPU & Build Native (`clang-cl` + MSVC + Ninja)
- Lift instruksi PowerPC/PPU ke C: `ppu_lifter.py`
- Lift instruksi SPU ke C (jika digunakan): `spu_lifter.py`
- Siapkan proyek per-game di `ports\<slug>\` dari scaffold `ps3recomp\templates\project`.
- Build menggunakan environment MSVC (`vcvars64.bat`) + `clang-cl 23.1.7` + Ninja:
  ```powershell
  cmd /c 'call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul && cmake -S "D:\2. Kerjaan AI\PS 3 NATIVE\ports\<slug>" -B "D:\2. Kerjaan AI\PS 3 NATIVE\ports\<slug>\build" -G Ninja -DCMAKE_C_COMPILER="C:/Program Files/LLVM/bin/clang-cl.exe" -DCMAKE_CXX_COMPILER="C:/Program Files/LLVM/bin/clang-cl.exe" && cmake --build "D:\2. Kerjaan AI\PS 3 NATIVE\ports\<slug>\build" --parallel'
  ```

### 5. Uji Boot, Debugging Runtime & RSX (D3D12)
- Jalankan executable hasil build dan pantau log syscall LV2, thread PPU/SPU, serta command stream RSX/cellGcm (backend Windows default: **D3D12**).
- Tangani blocker spesifik game (HLE stub yang belum ada, callback, sinkronisasi audio/SPU) sampai masuk logo → menu → gameplay.

### 6. Aset & Tema Kustom
- **`game\banner.jpg` (`1344×756`):** ilustrasi *cinematic* tanpa teks dengan sisi kiri gelap.
  ```powershell
  python launcher-template\tools\gen_banner.py --prompt "<deskripsi cinematic game tanpa teks>" --out "D:\2. Kerjaan AI\PS 3 NATIVE\Games\<Nama Game>\game\banner.jpg"
  ```
- **`game\icon.ico` (multi-size `256/128/64/48/32/16`):** logo/emblem asli game.
- Tambahkan entri game di:
  1. `launcher-template\GameHub.cs` (`Catalog`)
  2. `launcher-template\GameLauncher.cs` (`ApplyTheme`)
  3. `launcher-template\publish_update.ps1` (`$Games`)

### 7. Packaging Portable (`Games\<Nama Game>\`)
Isi folder game:
- `bin\` — executable native hasil compile (`ps3run.exe`) & DLL runtime
- `game\` — `banner.jpg`, `icon.ico`, `creator_logo.png`, `cheats.cht`, `cheats_disabled.txt`, serta data/konfigurasi port
- `saves\` — folder kosong (jangan diikutkan ke dalam ZIP)
- `game.json` — manifest launcher (`title`, `serial`, `runner`, `launcher`, `gameDir`, `memcardDir`, dll.)
- `<Nama Game> Launcher.exe` — dicompile oleh `publish_update.ps1`

Tanam ikon ke runner:
```powershell
& "launcher-template\tools\set_exe_icon.exe" "D:\2. Kerjaan AI\PS 3 NATIVE\Games\<Nama Game>\bin\ps3run.exe" "D:\2. Kerjaan AI\PS 3 NATIVE\Games\<Nama Game>\game\icon.ico"
```

### 8. Uji Akhir & Publikasi GitHub Releases
1. Ambil screenshot GUI launcher:
   ```powershell
   & "launcher-template\tools\capture_one.exe" "D:\2. Kerjaan AI\PS 3 NATIVE\Games\<Nama Game>\<Nama Game> Launcher.exe" "docs\launcher_<slug>.png"
   ```
2. Jalankan build & zip:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\launcher-template\publish_update.ps1 -Version v1.0.0
   ```
3. Push perubahan ke `main` di `https://github.com/RickyDzm/PS-3-NATIVE-PC.git` dan upload release dengan `-Upload` (Hub tetap `--latest`).
4. Pastikan `DownloadUrl` di `GameHub.cs` memakai titik (`.`) untuk pengganti spasi pada nama asset GitHub.

# Changelog — PS3 Native PC Hub

Riwayat lengkap seluruh pembaruan **PS3 Native PC Hub** dari rilis awal hingga versi terbaru.

## v1.3.5
- Perbaiki `ResolveEbootElf()` di `GameLauncher.cs` agar otomatis fallback ke `defaultDisc` (`PS3_GAME\USRDIR\EBOOT.elf`) saat path yang dipilih di Launcher masih berupa file `.iso`

## v1.3.4
- Perbaiki tampilan **Launcher UI/UX** yang tumpang tindih: pindahkan & ubah badge **`BHS: ID`** menjadi tombol interaktif (**`BHS: ID` / `LANG: EN`**) di samping badge kreator, perpendek subtitle hero agar bersih tanpa tabrakan
- Ratakan grid 2 kolom di kartu **Tampilan & Kualitas Grafis** dan **Performa, FPS & Preset Cepat** agar simetris penuh
- Perbaiki deteksi status folder **`PS3_GAME`** (`Directory.Exists`) sehingga langsung tampil hijau **"Game siap: PS3_GAME (BLUS31017 · EBOOT.elf ✓)"**

## v1.3.3
- Hapus seluruh sisa kode, tema game lama (`tomba`, `crash`, `harvest moon`, dll.), parser ISO9660/CUE/`SYSTEM.CNF` (`SLUS`/`SLES`/`SLPS`/`SCUS`/`SCES`), komentar `PS2 Native Launcher`, dan nama properti (`memcardDir` -> `savesDir`, `pgxp` -> `spuInterp`, `fastCd` -> `diagLog`) dari `GameLauncher.cs`, `GameHub.cs`, `publish_update.ps1`, dan `docs\WORKFLOW.md`
- Jadikan seluruh ekosistem Hub & Launcher **100% khusus PS3 Native PC** (tema `Ben 10` Omnitrix green + electric blue, `DualShock 3`, `PARAM.SFO`, `EBOOT.elf`, `LV2 HLE (ps3recomp)`)

## v1.3.2
- Bersihkan seluruh teks warisan PS1 di `GameLauncher.cs` (`SCPH1001.BIN` -> `LV2 HLE (ps3recomp)`, `Auto (OpenGL)` -> `D3D12 (Windows)` / `Vulkan`, `PGXP Anti-Wobble` / `Fast CD Loading` -> `SPU Job Interp` / `Log Diagnostik`, `DualShock` -> `DualShock 3` / `XInput` / `Keyboard + Mouse`, `(.chd / .iso / .bin / .cue)` -> `(PS3_GAME / EBOOT.elf / .iso)`)
- Hubungkan dropdown **Batas FPS** (`Uncapped (High FPS)`, `144 FPS`, `120 FPS`, `60 FPS`) dan checkbox **SPU Job Interp** / **Log Diagnostik** langsung ke environment variable `PS3_TARGET_FPS` dan `SPU_JOB_INTERP`

## v1.3.1
- Perbaiki `GameLauncher.cs` agar meluncurkan executable native PS3 (`ps3run.exe "<EBOOT.elf>"`) — menghapus seluruh argumen lama warisan PS1 (`--bios`, `--memcard-dir`, `PSX_*`)
- Otomatis aktifkan `PS3_TARGET_FPS=0` (uncapped/high-FPS) dan `SPU_JOB_INTERP=1` (fallback interpreter SPU untuk SPURS raw job `JOBCRT Ver14`)

## v1.3.0
- Toggle tampilan **Grid / List** di samping tombol **Urut**
- **Drag & Drop** folder `PS3_GAME`, `PARAM.SFO`, `.iso`, atau `.pkg` langsung ke jendela Hub
- **Auto-backup** folder `saves\` ke `Backups\` otomatis sebelum update game
- Info **ukuran folder game** di Verifikasi File & **sisa ruang disk** di **Settings**
- **Export & Import** profil Hub (`.json`) di modal **Settings**
- **Galeri Screenshot** per game (folder `shots\`) dari menu klik kanan
- Pilihan **Tema Aksen Hub** (*Obsidian Blue*, *Graphite*, *Midnight Purple*) di **Settings**

## v1.2.0
- Tab **Katalog** + tombol **Install** game langsung dari GitHub Releases
- **Hero Spotlight** *"Lanjutkan Bermain"* di atas daftar game
- **Menu klik kanan kartu game** (Mainkan, Buka Launcher, Buat Shortcut Desktop, Buka Folder Save, Verifikasi File, Hapus Game dengan simpan save)
- Indikator **Gamepad / XInput** live di stats strip (`Gamepad: OK` / `-`)
- Navigasi keyboard **Big Picture** (Panah, `Enter`, `Esc`)
- Notifikasi **Toast** dark-glass ringkas di pojok kanan bawah
- Toggle **Auto-Check Update** & cek prasyarat PC (**D3D12**, **Vulkan**, **VC++ x64**) di modal **Settings**
- Sinkronisasi parser **`PARAM.SFO`** & deteksi `EBOOT.BIN` (`ELF`/`SELF`) di `GameLauncher.cs`

## v1.1.7
- Tambah tombol **Riwayat / Changelog** di dalam Hub untuk melihat daftar pembaruan dari semua versi
- Tambah file dokumentasi `CHANGELOG.md` di repository

## v1.1.6
- Pembersihan otomatis file `PS3 Native Hub.exe.old` di latar belakang setelah self-update berhasil
- Rilis versi lama di GitHub Releases kini selalu dibersihkan otomatis sehingga hanya versi terbaru yang tampil

## v1.1.5
- Redesign total modal **Settings** (borderless dark-glass PS3 XMB, tanpa title bar putih Windows)
- Ganti dropdown `ComboBox` putih dengan 2 tombol pill modern: **D3D12 (Windows)** / **Vulkan**
- Hapus tombol `WORKFLOW.md` dan `Releases\` dari Settings
- Redesign total modal **Saves** agar seragam dark-glass PS3 XMB (tanpa popup putih Windows)

## v1.1.4
- Pisahkan fungsi tombol: **Refresh** kini hanya memuat ulang daftar game lokal (tanpa pop-up update)
- Tambah tombol khusus **Cek Update / Check Update** di kanan stats strip untuk mengecek rilis GitHub & membuka pop-up update

## v1.1.3
- Ganti `MessageBox` putih bawaan Windows saat klik Cek Update ("Sudah Versi Terbaru") dengan modal dark-glass PS3 XMB custom (`ShowInfoPopup`)
- Dukungan Bahasa Indonesia & Inggris mengikuti toggle `BHS: ID / EN`

## v1.1.2
- Perbaiki bug perbandingan versi di `CheckUpdatesAsync` menggunakan perbandingan SemVer numerik (`IsNewerVersion`) agar tidak pernah menawarkan downgrade ke versi lama

## v1.1.1
- Redesign total pop-up **Notifikasi Update** & **Fitur Pembaruan Terbaru** (borderless dark-glass, sudut membulat, border glow, bisa di-drag)
- Hapus scrollbar putih bawaan Windows & kursor berkedip, diganti scrollbar tipis biru gelap custom
- Daftar update kini berupa kartu modern dengan checkbox rounded, badge `HUB`/`GAME`, diff versi & pill ukuran MB
- Perbaiki bug simbol `&` yang hilang di subtitle (`UseMnemonic = false`)

## v1.1.0
- Tema baru **PS3 XMB** (obsidian + electric PlayStation blue)
- Empty state kartu sambutan dengan 3 tombol aksi cepat
- Search pill dengan ikon kaca pembesar, placeholder & tombol hapus (`×`)
- Stats strip (Game, Disc Siap, Playtime, Saves, Backend `D3D12`/`Vulkan`)
- Parser `PARAM.SFO` & deteksi `EBOOT.BIN` (`ELF` vs `SELF`)
- Manajer **Saves** (+ Backup Saves ZIP) & modal **Settings** global
- Pelacakan Playtime & Terakhir Main + 4 mode sortir
- Notifikasi & pop-up auto-updater untuk Hub & game
- Pop-up **Fitur Pembaruan Terbaru (What's New)** otomatis setelah update

## v1.0.0
- Rilis awal **PS3 Native PC Hub** & struktur proyek `ps3-native-recomp`
- Integrasi engine static recompilation `sp00nznet/ps3recomp` (`clang-cl 23.1.7` + MSVC + CMake + Ninja)
- Template `GameHub.cs`, `GameLauncher.cs`, `publish_update.ps1`, `env.ps1`, dan `docs/WORKFLOW.md`

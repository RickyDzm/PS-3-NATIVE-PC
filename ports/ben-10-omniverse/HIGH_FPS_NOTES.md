# Catatan Patch Framerate Tinggi — Ben 10: Omniverse (`BLUS31017`)

Berdasarkan audit *frame-step* di `ref-recomp/notes/2026-10-xx-framestep-audit.md` dan `2026-10-xx-framestep-hook.md`.

## Alamat Kunci (`EBOOT.elf`, TOC `0x8B5C30`)
- **`[0x901778]`** — word `mode` (`0` = 30 Hz, `1` = 60 Hz, `2` = 20 Hz)
- **`[0x90177C]`** — integer `step` dalam satuan `1/600 detik`
- **`[0x8B4270]`** — `double` durasi frame (`+0x10` dari `0x8B4260`)
- **Setter:** `func_000583D8` (hook setelah `lwz r3,0x18(r3)` di **`0x000583E4`**) & `func_000B2638` (hook setelah `lwz r0,0x18(r3)` di **`0x000B2638`**)
- **Scene Loop:** `func_00822120` (men-cache `[0x90177C]` ke `r28` **sekali saat masuk scene**)
- **Frame Limiter:** `func_000F7CF4` (observer di `0x000F7CF4` & `0x000F7FDC`)

## Aturan Keamanan Fisika (Wajib)
- **Jangan** ubah `[0x90177C]` di tengah scene — akan menyebabkan desync (`dt=20` vs `dt=10`).
- Selalu terapkan perubahan **di batas scene** (di dalam setter `func_000583D8` & `func_000B2638`).

## Nilai `step` Presisi (Kelipatan `1/600 s`, Tanpa Drift)
| Target FPS | `step` (`[0x90177C]`) | `double` (`[0x8B4270]`) | Catatan |
|---|---:|---:|---|
| `30 FPS` | `20` | `1.0 / 30.0` | Default bawaan (`mode = 0`) |
| `60 FPS` | `10` | `1.0 / 60.0` | Mode native bawaan (`mode = 1`, terverifikasi `speed = 0.998`) |
| `100 FPS` | `6` | `1.0 / 100.0` | Kelipatan integer eksak |
| `120 FPS` | `5` | `1.0 / 120.0` | Kelipatan integer eksak |
| `150 FPS` | `4` | `1.0 / 150.0` | Kelipatan integer eksak |
| `200 FPS` | `3` | `1.0 / 200.0` | Kelipatan integer eksak |
| `300 FPS` | `2` | `1.0 / 300.0` | Kelipatan integer eksak |
| `Uncapped` | dinamis | elapsed | Butuh refresh `r28` di `func_00822120` + audit situs dingin |

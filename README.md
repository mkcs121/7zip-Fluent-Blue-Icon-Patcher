# 7z.dll Fluent Blue Icon Patcher

Standalone Windows executable (`7zIconPatcher.exe`) that replaces all 27 filetype icon groups (`"0"` and `1`–`26`) inside 7-Zip's `7z.dll` with embedded Fluent Blue icons (`256×256` PNG, plus `48×48`, `32×32`, and `16×16` 32-bit BMP).

Zero external dependencies are required—all icons are embedded inside `7zIconPatcher.exe`.

## Requirements

- Windows with .NET Framework 4.x (built into Windows 10/11)
- Administrator privileges only when patching a protected path such as `C:\Program Files\7-Zip\7z.dll`

## Usage

```text
7zIconPatcher.exe [path\to\7z.dll] [options]
```

When no path is provided, the patcher looks for `7z.dll` in the same folder as `7zIconPatcher.exe`, then in the current working directory.

### Options

| Option | Description |
| --- | --- |
| `-l`, `--list` | Inspect `7z.dll` version, signature status, `RT_STRING` `100`, icon counts, and planned mapping without modifying files |
| `-r`, `--restore` | Restore `7z.dll` from `7z.dll.bak` in the same folder and refresh the icon cache |
| `--no-backup` | Skip creating `7z.dll.bak` before patching |
| `--no-refresh` | Skip calling `SHChangeNotify` / `ie4uinit.exe -show` after patching or restoring |
| `--no-pause` | Exit immediately without waiting for a keypress (automatic when arguments are passed or input is redirected) |
| `-h`, `--help`, `/?` | Show usage help |

### Examples

```powershell
# Patch 7z.dll in the same folder (or double-click 7zIconPatcher.exe)
.\7zIconPatcher.exe

# Inspect an installed 7z.dll without modifying it
.\7zIconPatcher.exe "C:\Program Files\7-Zip\7z.dll" --list

# Patch an installed 7-Zip DLL (run PowerShell as Administrator)
.\7zIconPatcher.exe "C:\Program Files\7-Zip\7z.dll"

# Restore the original 7z.dll from 7z.dll.bak
.\7zIconPatcher.exe "C:\Program Files\7-Zip\7z.dll" --restore
```

## Embedded Icon Mapping

`7z.dll` stores group `0` as the string resource name `"0"` (since Win32 integer resource ID `0` is invalid) and groups `1`–`26` as integer resource IDs. The patcher preserves this exact PE resource directory order so Windows `DefaultIcon` indices (`7z.dll,0`, `7z.dll,1`, …) stay aligned.

| Group | Resource ID | Label | Embedded File | `7z.dll` `RT_STRING` `100` (v26.06) |
| ---: | --- | --- | --- | --- |
| 0 | `"0"` | `7z` | `7z.ico` | `7z` |
| 1 | `1` | `zip` | `zip.ico` | `zip` |
| 2 | `2` | `bz2` | `bz2.ico` | `bz2`, `bzip2`, `tbz2`, `tbz` |
| 3 | `3` | `rar` | `rar.ico` | `rar` |
| 4 | `4` | `arj` | `arj.ico` | `arj` |
| 5 | `5` | `z` | `z.ico` | `z`, `taz` |
| 6 | `6` | `lha` | `lha.ico` | `lzh`, `lha` |
| 7 | `7` | `cab` | `cab.ico` | `cab` |
| 8 | `8` | `iso` | `iso.ico` | `iso` |
| 9 | `9` | `001` | `001.ico` | `001` |
| 10 | `10` | `rpm` | `rpm.ico` | `rpm` |
| 11 | `11` | `deb` | `deb.ico` | `deb` |
| 12 | `12` | `cpio` | `cpio.ico` | `cpio` |
| 13 | `13` | `tar` | `tar.ico` | `tar` |
| 14 | `14` | `gz` | `gz.ico` | `gz`, `gzip`, `tgz`, `tpz` |
| 15 | `15` | `wim` | `wim.ico` | `wim`, `swm`, `esd` |
| 16 | `16` | `lzh` | `lzh.ico` | `lzma` *(see note below)* |
| 17 | `17` | `dmg` | `dmg.ico` | `dmg` |
| 18 | `18` | `hfs` | `hfs.ico` | `hfs` |
| 19 | `19` | `xar` | `xar.ico` | `xar` |
| 20 | `20` | `vhd` | `vhd.ico` | `vhd`, `vhdx` |
| 21 | `21` | `fat` | `fat.ico` | `fat` |
| 22 | `22` | `ntfs` | `ntfs.ico` | `ntfs` |
| 23 | `23` | `xz` | `xz.ico` | `xz`, `txz` |
| 24 | `24` | `sqfs` | `sq.ico` | `squashfs` (icon label reads `SQFS`) |
| 25 | `25` | `apfs` | `apfs.ico` | `apfs` |
| 26 | `26` | `zst` | `zst.ico` | `zst`, `tzst` |

> **Note on group `16`:** `lzh.ico` is intentionally embedded in group `16` per the configured sequence. In 7-Zip `26.06`, `RT_STRING` `100` maps group `16` to `lzma`, so the patcher prints a reminder note when replacing it.

## Icons Not Updating Immediately?

After patching or restoring, the patcher calls `SHChangeNotify(SHCNE_ASSOCCHANGED)` and runs `ie4uinit.exe -show`. However, Windows 10/11 persists cached icon bitmaps in `%LOCALAPPDATA%\Microsoft\Windows\Explorer\iconcache*.db` by DLL path and index, so Explorer often keeps showing old icons—even after a logoff or restart.

To force an immediate refresh (Explorer will briefly restart):

```powershell
Stop-Process -Name explorer -Force
Start-Sleep -Seconds 1
Remove-Item -Path "$env:LOCALAPPDATA\IconCache.db" -Force -ErrorAction SilentlyContinue
Remove-Item -Path "$env:LOCALAPPDATA\Microsoft\Windows\Explorer\iconcache*.db" -Force -ErrorAction SilentlyContinue
Start-Process explorer.exe
```

If an application such as 7-Zip File Manager (`7zFM.exe`) still shows old icons, restart that app as well.

## Upgrading 7-Zip & Other Versions / Architectures

- **Newer 7-Zip versions:** Nothing is hardcoded to `26.06`, file sizes, offsets, or hashes. Resources are enumerated dynamically via Win32 APIs while keeping each group's original language ID, `RT_STRING`, `RT_VERSION`, exports, and code intact. New groups added in future releases (`27+`) are left untouched; missing or reassigned groups are skipped or noted using `RT_STRING` `100`.
- **Clean up old backups after upgrading:** The patcher never overwrites an existing `7z.dll.bak`. After upgrading 7-Zip, delete the old `7z.dll.bak` before re-patching so `--restore` does not revert to the previous 7-Zip version.
- **Architectures (`x86`, `x64`, `ARM64`):** `7zIconPatcher.exe` is compiled with `/platform:anycpu` and supports both `PE32` and `PE32+` headers via data-only resource loading and Win32 `UpdateResourceW`. It has been tested on 7-Zip `26.06` (`x64`); run `--list` first when trying `x86` or `ARM64`, and always patch each install's own matching `7z.dll`.

## Safety Notes

- Patching is staged on a temporary copy (`7z.dll.patching.<pid>.tmp`) and verified before replacing the target file, so errors never leave `7z.dll` corrupted.
- A backup (`7z.dll.bak`) is created once before the first patch (unless `--no-backup` is passed) and preserved on subsequent runs.
- If the target `7z.dll` is Authenticode-signed, the patcher warns you because modifying PE resources invalidates digital signatures.
- If `7z.dll` is locked by another process, close 7-Zip or restart Windows Explorer and try again.

## Building from Source

Requires `csc.exe` from .NET Framework 4.x (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

To replace any icon, swap the corresponding `.ico` file in `.\icons\` (or update the filename in `Program.cs` and `build.ps1`) and re-run `build.ps1`.
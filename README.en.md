<!--
  Hexa4 — Nintendo 64 emulator for Windows
  English project overview
-->
<p align="center">
  <img src="assets/icone.png" width="132" alt="Hexa4 app icon">
</p>

<h1 align="center">Hexa4</h1>
<p align="center">
  <strong>Pick a game. Set your controller. Play.</strong><br>
  A polished Nintendo 64 emulator frontend for Windows.
</p>
<p align="center">
  <a href="https://github.com/MuriloToshi/Hexa4/releases"><img src="https://img.shields.io/github/v/release/MuriloToshi/Hexa4?display_name=tag&style=for-the-badge&color=2563eb" alt="Latest release"></a>
  <img src="https://img.shields.io/badge/platform-Windows%20x64-111827?style=for-the-badge" alt="Windows x64">
  <img src="https://img.shields.io/badge/language-English%20%7C%20Portugu%C3%AAs%20%7C%20Espa%C3%B1ol-111827?style=for-the-badge" alt="Languages">
  <a href="https://github.com/MuriloToshi/Hexa4/actions/workflows/compilar.yml"><img src="https://img.shields.io/github/actions/workflow/status/MuriloToshi/Hexa4/compilar.yml?branch=main&style=for-the-badge&label=build" alt="Build status"></a>
</p>
<p align="center">
  <a href="https://github.com/MuriloToshi/Hexa4/releases"><strong>Download for Windows</strong></a>
  · <a href="https://github.com/MuriloToshi/Hexa4/issues">Report a problem</a>
  · <a href="https://github.com/MuriloToshi/Hexa4/blob/main/LICENSE">License</a>
</p>

> [!IMPORTANT]
> **Hexa4 is an emulator frontend only. It does not include, distribute, or provide links to ROMs or games.** Use only game copies you are legally entitled to use.

## A cleaner way to enjoy your N64 library

Hexa4 brings your personal Nintendo 64 collection, controller setup, graphics options, and save management together in one Windows app.

### Library and discovery
- Cover-based library with search, game regions, favorites, and pinned titles.
- Organize games with custom collections, genres, and per-game notes.
- Game details with editable metadata, cover art, and custom backgrounds.
- Automatic ROM-folder scanning, including subfolders.
- Support for `.z64`, `.n64`, `.v64`, and `.zip` files, plus drag and drop.

### Play your way
- Up to four players with keyboard or gamepad support.
- Per-game controller and graphics profiles.
- Customizable save-state hotkeys.
- Transfer Pak support for compatible Game Boy and Game Boy Color games.
- Optional light/dark appearance, accent color, and interface sounds.

### In-game overlay
Press **Shift + Tab** while playing to open the Hexa4 quick overlay above the game. From there, access save states, slots, screenshots, and game actions without returning to the main library. Press **Shift + Tab** or **Esc** to close it.

### Save management
- Save-state slots with thumbnails and timestamps when available.
- Automatic backups and restore tools.
- Save-file organization linked to each game.
- Screenshot gallery.

## Graphics

Hexa4 currently uses **Mupen64Plus with GLideN64 (OpenGL)** as its graphics path. Available GLideN64 options include internal framebuffer scaling, MSAA/FXAA, anisotropic filtering, texture filtering, 2D alignment options, and HD texture-pack paths. Settings can be adjusted globally or per game.

**ParaLLEl-RDP/ParaLLEl-RSP with Vulkan is not included.** It requires a compatible Libretro/RetroArch core and Vulkan integration; it is not a drop-in Mupen64Plus video plugin. VI/interlacing controls and external shader chains are not exposed by the bundled GLideN64 build.

## Get started

**Requirements:** 64-bit Windows and .NET Framework 4.

1. Open the [Releases page](https://github.com/MuriloToshi/Hexa4/releases).
2. Download the latest `Hexa4-windows-x64.zip` package.
3. Extract the entire archive into a folder.
4. Run `Hexa4.exe` and choose **English** on the language selection screen.
5. Add your own legally obtained game files to the library.

Keep the whole extracted folder together: the emulator engine and its supporting DLLs must remain beside the application.

## Default in-game shortcuts

| Shortcut | Action |
| --- | --- |
| `Shift + Tab` | Open or close the quick overlay |
| `F5` | Save state |
| `F7` | Load state |
| `F12` | Capture a screenshot |
| `Alt + Enter` | Toggle fullscreen |
| Hold `Esc` | Safely save and quit |

Save/load function keys can be customized in **Emulation → Save hotkeys**. The overlay shortcut and screenshot key are reserved.

## Build from source

1. Install the .NET Framework 4 developer tools / C# compiler on Windows.
2. Clone or download this repository.
3. Run `compilar.bat` from the repository root.
4. The script builds `Hexa4.exe` from the C# files in `src/`.

The GitHub Actions workflow also builds a Windows x64 artifact.

## Project layout

| Path | Contents |
| --- | --- |
| `src/` | Hexa4 application source (C#) |
| `motor/` | Mupen64Plus core, video/audio/input plugins, and licenses |
| `assets/` | Application icon and project artwork |
| `docs/` | Project website |
| `compilar.bat` | Local Windows build script |
| `.github/workflows/` | Automated build workflow |

## Credits and licensing

- [Mupen64Plus](https://github.com/mupen64plus) — emulation core.
- [GLideN64](https://github.com/gonetz/GLideN64) — OpenGL video plugin.
- Component license texts are included in `motor/doc/`.
- Hexa4 application code is licensed under **GPL-2.0-or-later**; see [LICENSE](LICENSE).

Hexa4 is an independent community project and is not affiliated with, sponsored by, or endorsed by Nintendo. Nintendo and Nintendo 64 are trademarks of their respective owners.

## Contributing

Bug reports and focused suggestions are welcome through [GitHub Issues](https://github.com/MuriloToshi/Hexa4/issues). Include the relevant excerpt from `dados/registro.txt` when reporting a crash. **Do not upload ROMs, game files, or copyrighted game assets.**

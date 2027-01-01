<p align="center">
  <img src="assets/icone.png" width="150" alt="Hexa4 app icon">
</p>

<h1 align="center">Hexa4</h1>
<p align="center">
  <strong>Pick a game. Set your controller. Play.</strong><br>
  A polished Nintendo 64 emulator frontend for Windows.
</p>

<p align="center">
  <a href="https://github.com/MuriloToshi/Hexa4/releases"><img src="https://img.shields.io/github/v/release/MuriloToshi/Hexa4?style=for-the-badge&color=2563eb" alt="Latest release"></a>
  <img src="https://img.shields.io/badge/platform-Windows%20x64-111827?style=for-the-badge" alt="Windows x64">
  <img src="https://img.shields.io/badge/.NET-Framework%204-512bd4?style=for-the-badge" alt=".NET Framework 4">
  <a href="https://github.com/MuriloToshi/Hexa4/actions/workflows/compilar.yml"><img src="https://img.shields.io/github/actions/workflow/status/MuriloToshi/Hexa4/compilar.yml?branch=main&style=for-the-badge&label=build" alt="Build status"></a>
</p>

<p align="center">
  <a href="https://github.com/MuriloToshi/Hexa4/releases"><strong>Download for Windows</strong></a>
  · <a href="https://github.com/MuriloToshi/Hexa4/issues">Report a problem</a>
  · <a href="LICENSE">License</a>
</p>

> [!IMPORTANT]
> **Hexa4 is an emulator frontend only. It does not include, distribute, or provide links to ROMs or games.** Use only game copies you are legally entitled to use.

## Choose your graphics backend

Hexa4 keeps its original **Mupen64Plus + GLideN64 (OpenGL)** backend and can optionally launch games through **RetroArch + the Parallel-N64 Libretro core**, configured to use **ParaLLEl-RDP and ParaLLEl-RSP with Vulkan**.

| Backend | What it offers | Requirements |
| --- | --- | --- |
| **Mupen64Plus + GLideN64** | The bundled/default backend, with GLideN64 graphics options and the existing Mupen save-slot tools. | Included in the Hexa4 package. |
| **RetroArch + ParaLLEl-RDP/RSP** | An optional Libretro path for Vulkan rendering and the Parallel-N64 core's `parallel` graphics/RSP plugins. | A separate Windows x64 RetroArch installation, a compatible `parallel_n64_libretro.dll` core build, and a Vulkan-capable graphics driver. |

The Vulkan option is not a Mupen64Plus video-plugin replacement. Hexa4 starts RetroArch as a separate process and generates a dedicated config for each game. The Vulkan loader check only confirms that `vulkan-1.dll` can be loaded; the actual GPU and core compatibility is determined when RetroArch initializes the Vulkan device and loads the core.

### Configure the optional Vulkan backend

1. Install **RetroArch for Windows x64** separately.
2. Install or build a **Parallel-N64 Libretro core** that supports both the `parallel` graphics plugin and the `parallel` RSP plugin.
3. In Hexa4, open **Options → Configure RetroArch / ParaLLEl-RDP**.
4. Select `retroarch.exe` and `parallel_n64_libretro.dll`.
5. Open **Graphics** and choose **RetroArch + ParaLLEl-RDP (Vulkan)** globally, or set the backend for an individual game in that game's settings.

Hexa4 does not download or redistribute RetroArch, Libretro cores, firmware, or game files. If the core fails to initialize, check `dados\registro.txt` and verify that the selected RetroArch/core build is 64-bit and Vulkan-enabled.

### Saves and controller notes

Mupen64Plus and Libretro use different save-state formats. Hexa4 keeps Libretro SRAM and states in a separate per-game folder under `dados\libretro\games`; these files are not interchangeable with Mupen64Plus slots. RetroArch handles its own auto-load/auto-save state flow. Use **F5** to save a state and **F7** to load one during a Libretro session. The Mupen64Plus slot manager and Mupen-specific controller profiles do not apply to Libretro sessions; configure controller mapping in RetroArch.

## Library and gameplay

- Search and organize your personal N64 library.
- Favorite and pin games, and customize game covers and backgrounds.
- Configure controls for up to four players with keyboard or gamepads on the Mupen64Plus backend.
- Manage Mupen64Plus save slots, backups, and screenshots.
- Use per-game graphics settings with GLideN64.
- Open the Hexa4 in-game quick overlay with **Shift + Tab** while a supported game window is active.

## In-game shortcuts

| Shortcut | Action |
| --- | --- |
| `Shift + Tab` | Open or close the Hexa4 quick overlay |
| `F5` | Save state |
| `F7` | Load state |
| `F12` | Capture a screenshot |
| `Alt + Enter` | Toggle fullscreen (Mupen64Plus backend) |
| Hold `Esc` | Safely save and quit |

The RetroArch backend also maps **P** to pause. RetroArch's own menu is mapped to **F1**. Save/load hotkeys can be customized for the Mupen64Plus backend; RetroArch input mappings are handled by RetroArch.

## Advanced emulation tools

- **Netplay:** direct-IP RetroArch/Parallel-N64 sessions with ROM CRC matching, UDP port, nickname, and optional password. No matchmaking or relay service is provided.
- **GameShark:** per-game Mupen cheat selection and custom code pairs; Libretro cheats are managed through RetroArch's Quick Menu.
- **Controller calibration:** independent X/Y deadzone settings per player, with a live stick preview.
- **Runtime monitor:** process CPU/memory/session metrics, log tail, and pause/save/load commands. A full CPU debugger requires a Mupen64Plus core built with debugger support; the bundled core does not expose a working debugger.
- **Nintendo 64DD:** Mupen64Plus IPL + disk launch with a protected working copy. This is partial, title-dependent support and is not available through the Parallel-N64 backend.

See [Advanced Emulation Features](docs/advanced-emulation.md) for dependencies and limitations.

## Get started

**Requirements:** 64-bit Windows and .NET Framework 4.

1. Open the [Releases page](https://github.com/MuriloToshi/Hexa4/releases).
2. Download the latest Windows x64 ZIP package.
3. Extract the entire archive into one folder.
4. Run `Hexa4.exe` and choose **English** in the language selector.
5. Add your own legally obtained N64 game files to the library.

Keep the complete extracted folder together. The `motor` folder and its supporting DLLs must remain beside `Hexa4.exe`.

## Build from source

1. Install the .NET Framework 4 developer tools / C# compiler on Windows.
2. Clone or download this repository.
3. Run `compilar.bat` from the repository root.
4. The script builds `Hexa4.exe` from the C# files in `src/`.

GitHub Actions also builds a Windows x64 artifact on pushes and pull requests.

## Project layout

| Path | Contents |
| --- | --- |
| `src/` | Hexa4 application source (C#) |
| `motor/` | Mupen64Plus core, video/audio/input plugins, and component licenses |
| `assets/` | Application icon and project artwork |
| `docs/` | Project website |
| `compilar.bat` | Local Windows build script |
| `.github/workflows/` | Automated Windows build workflow |

## Credits and licensing

- [Mupen64Plus](https://github.com/mupen64plus) — emulation core.
- [GLideN64](https://github.com/gonetz/GLideN64) — OpenGL video plugin.
- [RetroArch](https://www.retroarch.com/) and [Parallel-N64](https://github.com/libretro/parallel-n64) are optional external dependencies for the Vulkan backend.
- Component license texts are included in `motor/doc/`.
- Hexa4 application source is licensed under **GPL-2.0-or-later**; see [LICENSE](LICENSE).

Hexa4 is an independent community project and is not affiliated with, sponsored by, or endorsed by Nintendo. Nintendo and Nintendo 64 are trademarks of their respective owners.

## Contributing

Bug reports and focused suggestions are welcome through [GitHub Issues](https://github.com/MuriloToshi/Hexa4/issues). Include the relevant excerpt from `dados\registro.txt` when reporting a crash. **Do not upload ROMs, game files, or copyrighted game assets.**

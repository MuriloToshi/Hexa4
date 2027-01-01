# Optional ParaLLEl-RDP / Vulkan setup

Hexa4 supports two graphics paths:

- **Mupen64Plus + GLideN64 (OpenGL):** bundled with Hexa4 and remains the default.
- **RetroArch + Parallel-N64 (ParaLLEl-RDP / ParaLLEl-RSP):** optional external backend using Vulkan.

The second path is a separate Libretro launch. ParaLLEl-RDP is not a Mupen64Plus video DLL, so Hexa4 does not load it into the Mupen64Plus process.

## Requirements

1. RetroArch for Windows x64.
2. The Parallel-N64 Libretro core (`parallel_n64_libretro.dll`) for Windows x64.
3. A core build that exposes both the `parallel` graphics plugin and the `parallel` RSP plugin.
4. A graphics driver with Vulkan support and the Windows Vulkan loader (`vulkan-1.dll`).

RetroArch and the Libretro core are external dependencies. Hexa4 does not download or redistribute them.

## Configure Hexa4

1. Install RetroArch and install/build the Parallel-N64 core separately.
2. Open Hexa4 and choose **Options → Configure RetroArch / ParaLLEl-RDP**.
3. Browse to `retroarch.exe` and `parallel_n64_libretro.dll`.
4. Save the configuration.
5. In **Options → Graphics**, choose **RetroArch + ParaLLEl-RDP (Vulkan)** to make it the global default; or choose it in **Emulation → Settings for this game** for one title only.
6. Start a game. Hexa4 generates a per-game RetroArch configuration and selects the core's `parallel` graphics and RSP plugins.

The setup dialog checks whether the executable, core DLL, and Vulkan loader are present. This is only a preliminary check. RetroArch must still initialize the Vulkan driver and the selected core successfully on your GPU.

## Resolution, fullscreen, and controls

Hexa4 passes its global or per-game window resolution to RetroArch. Fullscreen and V-Sync follow the current Hexa4 graphics settings. The generated RetroArch configuration maps:

| Key | Action |
| --- | --- |
| `F5` | Save state |
| `F7` | Load state |
| `F12` | Screenshot |
| `P` | Pause / resume |
| `F1` | RetroArch menu |
| `Shift + Tab` | Hexa4 quick overlay |

The Hexa4 overlay pauses the game with `P` while it is open and resumes it when closed. Use RetroArch's own input settings for gamepad mapping on this backend. Hexa4's Mupen64Plus controller profile editor does not reconfigure Libretro input.

## Saves and screenshots

Libretro SRAM and states are stored separately for each game under:

`dados/libretro/games/<game>/saves/`

`dados/libretro/games/<game>/states/`

These files are not interchangeable with Mupen64Plus save states or its slot manager. RetroArch auto-loads/auto-saves its state in the per-game states folder, and F5/F7 provide manual state shortcuts. Screenshots are written to Hexa4's shared `dados/capturas/` folder and appear in its capture gallery.

## Troubleshooting

- If the backend fails to start, check `dados/registro.txt` for RetroArch's verbose startup output.
- Confirm RetroArch and the core are both 64-bit.
- Confirm the selected core is Parallel-N64 and exposes the `parallel` graphics and RSP options. Not every core build includes the same plugins.
- Confirm the GPU driver supports Vulkan. Having `vulkan-1.dll` alone does not guarantee a compatible Vulkan device.
- Start RetroArch independently with the same core and verify Vulkan initialization before launching through Hexa4.
- To return to the bundled backend, choose **Mupen64Plus + GLideN64 (OpenGL)** in the Graphics settings.

The Mupen64Plus cheat manager, save-slot manager, HD texture-pack settings, and per-game Mupen controller profiles are specific to that backend. Use the corresponding RetroArch/core features when available.

# Advanced Emulation Features

This document describes what Hexa4 actually connects to in the bundled engines and which external components are required.

## Netplay

Netplay launches the configured external RetroArch installation with the Parallel-N64 Libretro core. It supports direct-IP hosting and joining, player nickname, UDP port, and optional room password. All participants must use the same ROM content (matching CRC), compatible RetroArch and Parallel-N64 versions, and compatible core options. The host must allow the selected UDP port through the operating-system firewall and router. Hexa4 does not provide matchmaking, a relay service, or a public lobby.

The bundled Mupen64Plus standalone backend does not gain netplay from this integration. RetroArch and the Parallel-N64 core are external dependencies and are not distributed by Hexa4.

## GameShark cheats

For Mupen64Plus, Hexa4 can load the bundled Mupen cheat database, enable or disable individual entries per ROM CRC, and store custom GameShark pairs in the user data folder. A custom line uses the format `XXXXXXXX YYYY` (eight hexadecimal digits, then four hexadecimal digits). Selected cheats are copied to a per-session database so the bundled source database is not modified.

For Libretro/RetroArch sessions, use **F1 → Quick Menu → Cheats**. Mupen GameShark database entries are not automatically translated to Libretro cheat formats because the address and code semantics are not guaranteed to be interchangeable.

## Analog deadzone

The controller editor stores independent X and Y deadzone percentages for each player. Existing profiles that contain the older single deadzone value remain readable; that legacy value is applied to both axes. The advanced calibration dialog provides a live X/Y stick preview for a directly selected, connected controller. The default is 12%, and the range is 0–80%. The final response curve still depends on the input plugin and controller mapping.

## Runtime monitor and debugger support

The runtime monitor reports the active emulator process, backend, CPU usage, working-set memory, session time, and recent log output. Its pause, save-state, and load-state buttons send keyboard messages to the emulator window.

The bundled Mupen64Plus DLL exports debugger API entry points, but its implementations explicitly report that debugger support was not compiled into this core. Therefore, CPU breakpoints, instruction stepping, register inspection, and N64 RAM editing are **not available** in the bundled build. Those features require a separately built Mupen64Plus core with debugger support enabled; the runtime monitor does not pretend to provide them.

## Nintendo 64DD

The 64DD launcher passes Mupen64Plus' `--dd-ipl-rom` and `--dd-disk` arguments while launching the selected cartridge/base ROM. It accepts an IPL image and a 64DD disk image, and by default creates a writable working copy under `dados/64dd/` so the source disk remains untouched. Previous working copies are backed up before replacement or recreation.

This is an Mupen64Plus-only integration in this Hexa4 build. It is not a universal standalone 64DD boot manager and is not supported by the Parallel-N64/Vulkan path. Compatibility depends on the title, IPL, disk dump format, and the bundled Mupen64Plus build. Only use IPL and disk images you are legally entitled to use.

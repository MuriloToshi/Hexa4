// Atalhos pelo controle: Select+R salva, Select+L carrega, segurar Select+Start sai
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

static class Pads
{
    const string SDL = "SDL2.dll";
    const CallingConvention C = CallingConvention.Cdecl;
    const uint Subsystem = 0x2000;   // SDL_INIT_GAMECONTROLLER
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string file);
    [DllImport(SDL, CallingConvention = C)] static extern uint SDL_WasInit(uint flags);
    [DllImport(SDL, CallingConvention = C)] static extern int SDL_InitSubSystem(uint flags);
    [DllImport(SDL, CallingConvention = C)] static extern void SDL_QuitSubSystem(uint flags);
    [DllImport(SDL, CallingConvention = C)] static extern int SDL_SetHint(string name, string value);
    [DllImport(SDL, CallingConvention = C)] static extern int SDL_NumJoysticks();
    [DllImport(SDL, CallingConvention = C)] static extern int SDL_IsGameController(int index);
    [DllImport(SDL, CallingConvention = C)] static extern IntPtr SDL_GameControllerOpen(int index);
    [DllImport(SDL, CallingConvention = C)] static extern void SDL_GameControllerClose(IntPtr pad);
    [DllImport(SDL, CallingConvention = C)] static extern int SDL_GameControllerGetAttached(IntPtr pad);
    [DllImport(SDL, CallingConvention = C)] static extern void SDL_GameControllerUpdate();
    [DllImport(SDL, CallingConvention = C)] static extern byte SDL_GameControllerGetButton(IntPtr pad, int button);

    const int Back = 4, Start = 6, LeftShoulder = 9, RightShoulder = 10;
    static readonly List<IntPtr> open = new List<IntPtr>();
    static int count = -1;

    public enum Combo { None, Save, Load, Exit }

    public static Combo Read(string engineDir)
    {
        // a janela Controles desliga o SDL ao fechar; nesse caso começa de novo
        if (SDL_WasInitSafe(engineDir) == 0)
        {
            open.Clear(); count = -1;
            SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");
            if (SDL_InitSubSystem(Subsystem) != 0) return Combo.None;
        }
        SDL_GameControllerUpdate();
        // controle ligado ou desligado no meio da partida
        if (SDL_NumJoysticks() != count || open.Exists(p => SDL_GameControllerGetAttached(p) == 0))
        {
            Release();
            count = SDL_NumJoysticks();
            for (int i = 0; i < count; i++)
            {
                if (SDL_IsGameController(i) == 0) continue;
                var pad = SDL_GameControllerOpen(i);
                if (pad != IntPtr.Zero) open.Add(pad);
            }
        }
        foreach (var pad in open)
        {
            if (SDL_GameControllerGetButton(pad, Back) == 0) continue;
            if (SDL_GameControllerGetButton(pad, Start) != 0) return Combo.Exit;
            if (SDL_GameControllerGetButton(pad, RightShoulder) != 0) return Combo.Save;
            if (SDL_GameControllerGetButton(pad, LeftShoulder) != 0) return Combo.Load;
        }
        return Combo.None;
    }
    static uint SDL_WasInitSafe(string engineDir)
    {
        LoadLibrary(Path.Combine(engineDir, SDL));
        return SDL_WasInit(Subsystem);
    }
    static void Release()
    {
        foreach (var pad in open) SDL_GameControllerClose(pad);
        open.Clear();
    }
    public static void Close()
    {
        if (count < 0) return;
        if (SDL_WasInit(Subsystem) != 0) { Release(); SDL_QuitSubSystem(Subsystem); }
        open.Clear(); count = -1;
    }
}

partial class App
{
    Pads.Combo lastCombo;
    DateTime comboSince;
    bool padBroken;

    void CheckPads()
    {
        if (padBroken) return;
        try
        {
            if (engine == null || engine.HasExited) { Pads.Close(); lastCombo = Pads.Combo.None; return; }
            var now = Pads.Read(engineDir);
            if (now != lastCombo)
            {
                lastCombo = now;
                comboSince = DateTime.Now;
                if (loadPending || !Keyboard.Focused(engine.Id)) return;
                if (now == Pads.Combo.Save) Keyboard.Tap(0x74, engine.Id);        // F5
                else if (now == Pads.Combo.Load) Keyboard.Tap(0x76, engine.Id);   // F7
                return;
            }
            // sair exige segurar 1 s, como o Esc
            if (now != Pads.Combo.Exit || (DateTime.Now - comboSince).TotalMilliseconds < 1000 || !Keyboard.Focused(engine.Id)) return;
            comboSince = DateTime.MaxValue;
            Stop();
        }
        catch (DllNotFoundException) { padBroken = true; }   // sem SDL2, os atalhos do teclado continuam
        catch (EntryPointNotFoundException) { padBroken = true; }
    }
}

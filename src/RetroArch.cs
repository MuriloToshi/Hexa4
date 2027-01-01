// Optional Libretro backend: RetroArch + Parallel-N64 (ParaLLEl-RDP/RSP over Vulkan).
// RetroArch and the Parallel-N64 core are external dependencies; Hexa4 does not bundle them.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class App
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr LoadLibrary(string fileName);
    [DllImport("kernel32.dll")]
    static extern bool FreeLibrary(IntPtr module);

    bool HasVulkanLoader
    {
        get
        {
            IntPtr module = IntPtr.Zero;
            try { module = LoadLibrary("vulkan-1.dll"); return module != IntPtr.Zero; }
            catch { return false; }
            finally { if (module != IntPtr.Zero) FreeLibrary(module); }
        }
    }

    bool ParallelPathsConfigured
    {
        get
        {
            return !String.IsNullOrWhiteSpace(retroArchExe) && File.Exists(retroArchExe)
                && !String.IsNullOrWhiteSpace(parallelCorePath) && File.Exists(parallelCorePath)
                && Path.GetFileName(parallelCorePath).IndexOf("parallel_n64", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    bool IsParallelFor(Game game)
    {
        if (game == null) return graphicsBackend == "parallel";
        var profile = PerGame.Load(dataDir, game.Path);
        return String.IsNullOrEmpty(profile.Backend) ? graphicsBackend == "parallel" : profile.Backend == "parallel";
    }

    bool EnsureParallelReady()
    {
        if (!ParallelPathsConfigured) ParallelSetupDialog();
        if (!ParallelPathsConfigured)
        {
            MessageBox.Show(this,
                L.T("Para usar ParaLLEl-RDP/Vulkan, configure o RetroArch e o core Parallel-N64. Selecione retroarch.exe e parallel_n64_libretro.dll em Opções > Gráficos > Configurar RetroArch.") +
                "\n\n" + L.T("Esses componentes são dependências externas e não vêm no pacote do Hexa4."), "Hexa4 — ParaLLEl-RDP");
            return false;
        }
        if (!HasVulkanLoader)
        {
            MessageBox.Show(this,
                L.T("O runtime Vulkan (vulkan-1.dll) não foi encontrado. Instale ou atualize o driver da placa de vídeo compatível com Vulkan e tente novamente."),
                "Hexa4 — Vulkan");
            return false;
        }
        return true;
    }

    void ParallelSetupDialog()
    {
        using (var d = Dialog(L.T("Configurar RetroArch + ParaLLEl-RDP"), 660, 300))
        {
            d.Controls.Add(new Label { Text = L.T("Executável do RetroArch"), Left = 18, Top = 22, Width = 190, ForeColor = Dark.Fg });
            var retro = new TextBox { Left = 210, Top = 18, Width = 350, Text = retroArchExe, BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle };
            var browseRetro = new Button { Text = L.T("Procurar…"), Left = 570, Top = 17, Width = 75, Height = 27, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            browseRetro.Click += (s, e) =>
            {
                using (var f = new OpenFileDialog { Filter = "RetroArch (retroarch.exe)|retroarch.exe|Executáveis (*.exe)|*.exe", Title = L.T("Selecione retroarch.exe") })
                    if (f.ShowDialog(d) == DialogResult.OK) retro.Text = f.FileName;
            };

            d.Controls.Add(new Label { Text = L.T("Core Parallel-N64"), Left = 18, Top = 70, Width = 190, ForeColor = Dark.Fg });
            var core = new TextBox { Left = 210, Top = 66, Width = 350, Text = parallelCorePath, BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle };
            var browseCore = new Button { Text = L.T("Procurar…"), Left = 570, Top = 65, Width = 75, Height = 27, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            browseCore.Click += (s, e) =>
            {
                using (var f = new OpenFileDialog { Filter = "Parallel-N64 Libretro core|parallel_n64_libretro.dll|DLLs (*.dll)|*.dll", Title = L.T("Selecione o core Parallel-N64") })
                    if (f.ShowDialog(d) == DialogResult.OK) core.Text = f.FileName;
            };

            var status = new Label { Left = 18, Top = 116, Width = 625, Height = 70, ForeColor = Dark.Fg, AutoSize = false };
            Action refresh = () =>
            {
                bool exeOk = File.Exists(retro.Text);
                bool coreOk = File.Exists(core.Text) && Path.GetFileName(core.Text).IndexOf("parallel_n64", StringComparison.OrdinalIgnoreCase) >= 0;
                bool vk = HasVulkanLoader;
                status.Text = (exeOk ? "✓ " : "✕ ") + L.T("RetroArch encontrado") + "    " +
                    (coreOk ? "✓ " : "✕ ") + L.T("Core Parallel-N64 encontrado") + "    " +
                    (vk ? "✓ " : "✕ ") + L.T("Runtime Vulkan") + "\n\n" +
                    L.T("O runtime confirma que o loader Vulkan está disponível; a compatibilidade final da GPU será verificada pelo RetroArch ao iniciar o core.");
            };
            retro.TextChanged += (s, e) => refresh();
            core.TextChanged += (s, e) => refresh();
            d.Controls.Add(retro); d.Controls.Add(browseRetro); d.Controls.Add(core); d.Controls.Add(browseCore); d.Controls.Add(status);
            d.Controls.Add(new Label { Left = 18, Top = 195, Width = 625, Height = 35, ForeColor = Dark.Fg,
                Text = L.T("O Hexa4 não instala nem distribui RetroArch ou cores Libretro. Use uma versão do Parallel-N64 que ofereça o plugin gráfico 'parallel' e o RSP 'parallel'.") });
            var cancel = new Button { Text = L.T("Cancelar"), Left = 425, Top = 245, Width = 100, Height = 30, DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            var save = new Button { Text = L.T("Salvar"), Left = 535, Top = 245, Width = 110, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            save.Click += (s, e) =>
            {
                if (!File.Exists(retro.Text)) { MessageBox.Show(d, L.T("Selecione um retroarch.exe válido."), "Hexa4"); return; }
                if (!File.Exists(core.Text) || Path.GetFileName(core.Text).IndexOf("parallel_n64", StringComparison.OrdinalIgnoreCase) < 0)
                { MessageBox.Show(d, L.T("Selecione o arquivo parallel_n64_libretro.dll do core Parallel-N64."), "Hexa4"); return; }
                retroArchExe = Path.GetFullPath(retro.Text);
                parallelCorePath = Path.GetFullPath(core.Text);
                SaveSettings();
                d.DialogResult = DialogResult.OK;
                d.Close();
            };
            d.Controls.Add(cancel); d.Controls.Add(save); d.CancelButton = cancel;
            refresh();
            d.Scale(new SizeF(Zoom, Zoom));
            d.ShowDialog(this);
        }
    }

    static string RetroConfigPath(string path)
    {
        return (path ?? "").Replace("\\", "/").Replace("\"", "");
    }

    static string RetroSafeName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var b = new StringBuilder();
        foreach (char c in value ?? "game") b.Append(Array.IndexOf(invalid, c) >= 0 || c == '/' || c == '\\' ? '_' : c);
        string result = b.ToString().Trim(' ', '.');
        return result.Length == 0 ? "game" : result;
    }


    string ParallelGameFolder(Game game)
    {
        string key = (String.IsNullOrWhiteSpace(game.Crc) ? "" : game.Crc + "_") + RetroSafeName(Path.GetFileNameWithoutExtension(game.Path));
        return Path.Combine(Path.Combine(Path.Combine(dataDir, "libretro"), "games"), key);
    }

    bool HasParallelResumeState(Game game)
    {
        try
        {
            string states = Path.Combine(ParallelGameFolder(game), "states");
            return Directory.Exists(states) && Directory.GetFiles(states, "*.state*").Length > 0;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    string WriteParallelConfig(Game game, bool resume, bool useVsync, string outputResolution, NetplayLaunch netplay)
    {
        string folder = ParallelGameFolder(game);
        string saves = Path.Combine(folder, "saves");
        string states = Path.Combine(folder, "states");
        string shots = Path.Combine(dataDir, "capturas");
        string config = Path.Combine(folder, "retroarch.cfg");
        string optionsFolder = folder;
        Directory.CreateDirectory(saves);
        Directory.CreateDirectory(states);
        Directory.CreateDirectory(shots);

        var cfg = new StringBuilder();
        cfg.AppendLine("# Generated by Hexa4. This file is recreated when the game starts.");
        cfg.AppendLine("config_save_on_exit = \"false\"");
        cfg.AppendLine("video_driver = \"vulkan\"");
        cfg.AppendLine("video_fullscreen = \"" + (fullscreen ? "true" : "false") + "\"");
        cfg.AppendLine("video_vsync = \"" + (useVsync ? "true" : "false") + "\"");
        cfg.AppendLine("video_smooth = \"false\"");
        cfg.AppendLine("video_windowed_fullscreen = \"" + (fullscreen ? "true" : "false") + "\"");
        int windowWidth = 1280, windowHeight = 960;
        var sizeParts = (outputResolution ?? resolution ?? "1280x960").ToLowerInvariant().Split('x');
        if (sizeParts.Length == 2)
        {
            int parsedWidth, parsedHeight;
            if (Int32.TryParse(sizeParts[0], out parsedWidth) && parsedWidth >= 320 && parsedWidth <= 7680) windowWidth = parsedWidth;
            if (Int32.TryParse(sizeParts[1], out parsedHeight) && parsedHeight >= 240 && parsedHeight <= 4320) windowHeight = parsedHeight;
        }
        cfg.AppendLine("video_windowed_width = " + windowWidth);
        cfg.AppendLine("video_windowed_height = " + windowHeight);
        cfg.AppendLine("savestate_auto_save = \"true\"");
        cfg.AppendLine("savestate_auto_load = \"" + (resume ? "true" : "false") + "\"");
        cfg.AppendLine("savefile_directory = \"" + RetroConfigPath(saves) + "\"");
        cfg.AppendLine("savestate_directory = \"" + RetroConfigPath(states) + "\"");
        cfg.AppendLine("screenshot_directory = \"" + RetroConfigPath(shots) + "\"");
        cfg.AppendLine("core_options_path = \"" + RetroConfigPath(optionsFolder) + "\"");
        cfg.AppendLine("libretro_directory = \"" + RetroConfigPath(Path.GetDirectoryName(parallelCorePath)) + "\"");
        cfg.AppendLine("input_enable_hotkey = \"nul\"");
        cfg.AppendLine("input_save_state = \"f5\"");
        cfg.AppendLine("input_load_state = \"f7\"");
        cfg.AppendLine("input_screenshot = \"f12\"");
        cfg.AppendLine("input_pause_toggle = \"p\"");
        cfg.AppendLine("input_exit_emulator = \"nul\"");
        cfg.AppendLine("input_menu_toggle = \"f1\"");
        if (netplay != null)
        {
            cfg.AppendLine("netplay_nickname = \"" + RetroConfigPath(netplay.Nickname).Replace("\"", "") + "\"");
            cfg.AppendLine("netplay_max_connections = \"3\"");
        }
        if (Directory.Exists(Path.Combine(Path.GetDirectoryName(retroArchExe), "system")))
            cfg.AppendLine("system_directory = \"" + RetroConfigPath(Path.Combine(Path.GetDirectoryName(retroArchExe), "system")) + "\"");

        var coreOptions = new StringBuilder();
        coreOptions.AppendLine("# Parallel-N64 core options selected by Hexa4.");
        coreOptions.AppendLine("parallel-n64-gfxplugin = \"parallel\"");
        coreOptions.AppendLine("parallel-n64-rspplugin = \"parallel\"");
        var utf8 = new UTF8Encoding(false);
        // RetroArch versions/core builds may key the options file by the DLL name or
        // the core's display/library name. Identical per-title files cover the common names.
        string[] optionFiles = { "parallel_n64_libretro.opt", "parallel_n64.opt", "Parallel N64.opt" };
        foreach (var optionFile in optionFiles)
            File.WriteAllText(Path.Combine(optionsFolder, optionFile), coreOptions.ToString(), utf8);
        File.WriteAllText(config, cfg.ToString(), utf8);
        return config;
    }

    void StartParallelGame(Game game, string rom, bool resume, bool useVsync, string outputResolution, NetplayLaunch netplay)
    {
        StreamWriter log = null;
        try
        {
            var config = WriteParallelConfig(game, resume, useVsync, outputResolution, netplay);
            string saveFolder = Path.Combine(Path.GetDirectoryName(config), "saves");
            Saves.Backup(saveFolder, Path.Combine(Path.GetDirectoryName(config), "saves_backup"));
            string netplayArgs = "";
            if (netplay != null)
            {
                netplayArgs = (netplay.Host ? " --host" : " --connect " + Q(netplay.Address)) + " --port " + netplay.Port + " --nick " + Q(netplay.Nickname);
                if (!String.IsNullOrEmpty(netplay.Password)) netplayArgs += " --password " + Q(netplay.Password);
            }
            string args = "-L " + Q(parallelCorePath) + " --config " + Q(config) + " --verbose" + netplayArgs + " " + Q(rom);
            var info = new ProcessStartInfo(retroArchExe, args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(retroArchExe),
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            var process = new Process { StartInfo = info, EnableRaisingEvents = true };
            log = new StreamWriter(Path.Combine(dataDir, "registro.txt"), false, new UTF8Encoding(false)) { AutoFlush = true };
            var sync = TextWriter.Synchronized(log);
            DataReceivedEventHandler write = (sender, e) => { if (e.Data != null) try { sync.WriteLine(e.Data); } catch (ObjectDisposedException) { } };
            process.OutputDataReceived += write;
            process.ErrorDataReceived += write;
            process.Exited += (sender, e) =>
            {
                try { process.WaitForExit(); } catch { }
                try { sync.Close(); } catch (ObjectDisposedException) { }
            };
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            UiSounds.Launch();
            engine = process;
            pendingNetplayLaunch = null;
            libretroSession = true;
            loadPending = false; // RetroArch faz auto-load pelo diretório de estados isolado por jogo.
            playingCrt = false; // o filtro CRT do Hexa4 não deve cobrir a janela de outro processo.
            windowSince = null;
            playing = game;
            playStart = DateTime.Now;
            game.Last = playStart.Ticks;
            SaveLibrary();
            string session = netplay == null ? "" : (netplay.Host ? L.T("Netplay hospedando na porta ") + netplay.Port : L.T("Netplay conectado a ") + netplay.Address + ":" + netplay.Port) + " — ";
            status.Text = session + L.T("Jogando com ParaLLEl-RDP / Vulkan: ") + Path.GetFileNameWithoutExtension(game.Path) +
                L.T("  —  Shift+Tab overlay, F5 salva, F7 carrega, F12 captura, P pausa");
        }
        catch
        {
            if (log != null) try { log.Dispose(); } catch { }
            throw;
        }
    }
}

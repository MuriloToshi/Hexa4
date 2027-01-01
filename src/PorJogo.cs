// Ajustes por jogo: vídeo, resolução, formato de tela e controles
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Windows.Forms;

class PerGame
{
    public string Video = "", Resolution = "";   // vazio = segue o padrão
    public string Backend = ""; // empty = global, mupen or parallel
    public int Aspect = -1;
    public int Vsync = -1, Smooth = -1, Fps = -1, Sharp = -1, Crt = -1;
    public int GlideScale = -1, GlideMsaa = -1, GlideAnisotropy = -1, GlideBilinear = -1;
    public int GlideFxaa = -1, GlideNative2D = -1, GlideFix2D = -1, GlideHd = -1;
    public string GlideTexturePath = "";
    // -1 = ask on first launch, 0 = compatibility, 1 = balanced, 2 = performance
    public int OptimizationProfile = -1;

    public static string Folder(string dataDir, string rom) { return Path.Combine(Path.Combine(dataDir, "jogos"), Path.GetFileNameWithoutExtension(rom)); }
    static string FileIn(string dataDir, string rom) { return Path.Combine(Folder(dataDir, rom), "opcoes.txt"); }
    public static bool OwnControls(string dataDir, string rom) { return File.Exists(Path.Combine(Folder(dataDir, rom), "controles4.txt")); }

    public static PerGame Load(string dataDir, string rom)
    {
        var p = new PerGame();
        try
        {
            if (!File.Exists(FileIn(dataDir, rom))) return p;
            var v = File.ReadAllLines(FileIn(dataDir, rom));
            if (v.Length < 3) return p;
            p.Video = v[0]; p.Resolution = v[1];
            if (!int.TryParse(v[2], out p.Aspect) || p.Aspect < -1 || p.Aspect > 2) p.Aspect = -1;
            int value;
            if (v.Length > 3 && int.TryParse(v[3], out value) && value >= -1 && value <= 1) p.Vsync = value;
            if (v.Length > 4 && int.TryParse(v[4], out value) && value >= -1 && value <= 1) p.Smooth = value;
            if (v.Length > 5 && int.TryParse(v[5], out value) && value >= -1 && value <= 1) p.Fps = value;
            if (v.Length > 6 && int.TryParse(v[6], out value) && value >= -1 && value <= 1) p.Sharp = value;
            if (v.Length > 7 && int.TryParse(v[7], out value) && value >= -1 && value <= 1) p.Crt = value;
            if (v.Length > 8 && int.TryParse(v[8], out value) && new[] { -1, 1, 2, 4, 8 }.Contains(value)) p.GlideScale = value;
            if (v.Length > 9 && int.TryParse(v[9], out value) && new[] { -1, 0, 2, 4, 8, 16 }.Contains(value)) p.GlideMsaa = value;
            if (v.Length > 10 && int.TryParse(v[10], out value) && new[] { -1, 0, 2, 4, 8, 16 }.Contains(value)) p.GlideAnisotropy = value;
            if (v.Length > 11 && int.TryParse(v[11], out value) && value >= -1 && value <= 1) p.GlideFxaa = value;
            if (v.Length > 12 && int.TryParse(v[12], out value) && value >= -1 && value <= 1) p.GlideNative2D = value;
            if (v.Length > 13 && int.TryParse(v[13], out value) && value >= -1 && value <= 1) p.GlideFix2D = value;
            if (v.Length > 14 && int.TryParse(v[14], out value) && value >= -1 && value <= 1) p.GlideHd = value;
            if (v.Length > 15) p.GlideTexturePath = v[15];
            if (v.Length > 16 && int.TryParse(v[16], out value) && value >= -1 && value <= 1) p.GlideBilinear = value;
            if (v.Length > 17 && int.TryParse(v[17], out value) && value >= 0 && value <= 2) p.OptimizationProfile = value;
            if (v.Length > 18 && (v[18] == "mupen" || v[18] == "parallel")) p.Backend = v[18];
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return p;
    }
    public void Save(string dataDir, string rom)
    {
        Directory.CreateDirectory(Folder(dataDir, rom));
        Saves.Write(FileIn(dataDir, rom), new[] { Video, Resolution, Aspect.ToString(), Vsync.ToString(), Smooth.ToString(), Fps.ToString(), Sharp.ToString(), Crt.ToString(),
            GlideScale.ToString(), GlideMsaa.ToString(), GlideAnisotropy.ToString(), GlideFxaa.ToString(), GlideNative2D.ToString(), GlideFix2D.ToString(), GlideHd.ToString(), GlideTexturePath, GlideBilinear.ToString(), OptimizationProfile.ToString(), Backend });
    }
    // controles do jogo, se houver; o Transfer Pak continua vindo da tela principal
    public static Profile Controls(string dataDir, string rom)
    {
        if (!OwnControls(dataDir, rom)) return Profile.Load(dataDir);
        var own = Profile.Load(Folder(dataDir, rom));
        var general = Profile.Load(dataDir);
        for (int i = 0; i < 4; i++) { own.Players[i].GbRom = general.Players[i].GbRom; own.Players[i].GbSave = general.Players[i].GbSave; }
        return own;
    }
}

partial class App
{
    void GameSettingsDialog() { GameSettingsDialog(null); }
    void GameSettingsDialog(Game specific)
    {
        var g = specific ?? Selected;
        if (g == null) { MessageBox.Show(this, L.T("Selecione um jogo primeiro."), "Hexa4"); return; }
        var now = PerGame.Load(dataDir, g.Path);
        var folder = PerGame.Folder(dataDir, g.Path);
        var controls = Path.Combine(folder, "controles4.txt");
        var standard = L.T("Padrão");
        bool existed = File.Exists(controls);
        string[] states = { standard, L.T("Ativado"), L.T("Desativado") };
        Func<int, string> stateText = value => value < 0 ? states[0] : value == 1 ? states[1] : states[2];
        using (var d = Dialog(L.T("Ajustes deste jogo"), 410, 570))
        {
            var backends = new[] { standard, L.T("Mupen64Plus / GLideN64 (OpenGL)"), L.T("RetroArch / ParaLLEl-RDP (Vulkan)") };
            int backendIndex = String.IsNullOrEmpty(now.Backend) ? 0 : now.Backend == "parallel" ? 2 : 1;
            var backend = Combo(d, L.T("Motor gráfico"), 15, backends, backends[backendIndex]);
            var videos = new List<string> { standard, "glide64mk2", "rice" };
            if (HasGliden) videos.Add("GLideN64");
            var vid = Combo(d, L.T("Plugin de vídeo Mupen"), 51, videos.ToArray(), now.Video == "" ? standard : now.Video);
            vid.Enabled = backendIndex != 2;
            backend.SelectedIndexChanged += (s, e) => { vid.Enabled = backend.SelectedIndex != 2; };
            var resolutionItems = new List<string> { standard, "640x480", "960x720", "1280x960", "1440x1080", "1920x1440", "2560x1920", "1280x720", "1920x1080", "2560x1440" };
            if (now.Resolution != "" && !resolutionItems.Contains(now.Resolution)) resolutionItems.Add(now.Resolution);
            var res = Combo(d, L.T("Resolução"), 87, resolutionItems.ToArray(), now.Resolution == "" ? standard : now.Resolution);
            res.DropDownStyle = ComboBoxStyle.DropDown;
            res.AutoCompleteMode = AutoCompleteMode.SuggestAppend; res.AutoCompleteSource = AutoCompleteSource.ListItems;
            var aspects = new List<string> { standard };
            aspects.AddRange(Aspects);
            var asp = Combo(d, L.T("Formato de tela"), 123, aspects.ToArray(), aspects[now.Aspect + 1]);
            var v = Combo(d, L.T("Sincronização vertical"), 159, states, stateText(now.Vsync));
            var sm = Combo(d, L.T("Suavização"), 195, states, stateText(now.Smooth));
            var sh = Combo(d, L.T("Texturas nítidas"), 231, states, stateText(now.Sharp));
            var fp = Combo(d, L.T("Mostrar FPS"), 267, states, stateText(now.Fps));
            var cr = Combo(d, L.T("Filtro CRT"), 303, states, stateText(now.Crt));
            var own = Check(d, L.T("Controles só deste jogo"), 339, File.Exists(controls));
            var edit = new Button { Text = L.T("Editar controles…"), Left = 130, Top = 366, Width = 250, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg, Enabled = own.Checked };
            own.CheckedChanged += (s, e) => edit.Enabled = own.Checked && backend.SelectedIndex != 2;
            edit.Click += (s, e) =>
            {
                Directory.CreateDirectory(folder);
                using (var m = new Mapping(engineDir, File.Exists(controls) ? folder : CopyControls(folder))) m.ShowDialog(d);
            };
            d.Controls.Add(edit);
            var advanced = new Button { Text = L.T("Gráficos avançados GLideN64…"), Left = 130, Top = 401, Width = 250, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg, Enabled = HasGliden && backend.SelectedIndex != 2 };
            advanced.Click += (s, e) => AdvancedGlideDialog(g, now, d);
            d.Controls.Add(advanced);
            Action updateBackend = () =>
            {
                bool mupen = backend.SelectedIndex != 2;
                vid.Enabled = asp.Enabled = sm.Enabled = sh.Enabled = fp.Enabled = cr.Enabled = mupen;
                res.Enabled = true; // também define o tamanho da janela do RetroArch.
                own.Enabled = edit.Enabled = mupen && own.Checked;
                advanced.Enabled = mupen && HasGliden;
            };
            backend.SelectedIndexChanged += (s, e) => updateBackend();
            updateBackend();
            d.Controls.Add(new Label { Text = L.T("As opções Mupen/GLideN64 não se aplicam ao core Libretro."), Left = 15, Top = 436, AutoSize = true, ForeColor = Dark.Fg });
            string[] optimizationNames = { L.T("Perguntar na próxima execução"), L.T("Compatibilidade"), L.T("Equilibrado"), L.T("Desempenho") };
            var optimization = Combo(d, L.T("Perfil de otimização"), 474, optimizationNames, optimizationNames[Math.Max(0, Math.Min(3, now.OptimizationProfile + 1))]);
            optimization.Enabled = backend.SelectedIndex != 2;
            backend.SelectedIndexChanged += (s, e) => optimization.Enabled = backend.SelectedIndex != 2;
            var ok = new Button { Text = L.T("Salvar"), Left = 290, Top = 529, Width = 100, Height = 28, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            d.Controls.Add(ok); d.AcceptButton = ok;
            d.Scale(new SizeF(Zoom, Zoom));
            if (d.ShowDialog(this) != DialogResult.OK)
            {
                if (!existed && File.Exists(controls)) File.Delete(controls);
                return;
            }
            if (res.SelectedIndex != 0 && !String.IsNullOrWhiteSpace(res.Text) && !ValidOutputResolution(res.Text))
            {
                MessageBox.Show(this, L.T("Digite a resolução no formato largura x altura (por exemplo, 1920x1080). Use largura de 320 a 7680 e altura de 240 a 4320."), "Hexa4");
                return;
            }
            now.Backend = backend.SelectedIndex == 0 ? "" : backend.SelectedIndex == 2 ? "parallel" : "mupen";
            now.Video = vid.SelectedIndex == 0 ? "" : vid.Text;
            now.Resolution = res.SelectedIndex == 0 || String.IsNullOrWhiteSpace(res.Text) ? "" : NormalizeOutputResolution(res.Text);
            now.Aspect = asp.SelectedIndex - 1;
            now.Vsync = v.SelectedIndex == 0 ? -1 : v.SelectedIndex == 1 ? 1 : 0;
            now.Smooth = sm.SelectedIndex == 0 ? -1 : sm.SelectedIndex == 1 ? 1 : 0;
            now.Sharp = sh.SelectedIndex == 0 ? -1 : sh.SelectedIndex == 1 ? 1 : 0;
            now.Fps = fp.SelectedIndex == 0 ? -1 : fp.SelectedIndex == 1 ? 1 : 0;
            now.Crt = cr.SelectedIndex == 0 ? -1 : cr.SelectedIndex == 1 ? 1 : 0;
            now.OptimizationProfile = optimization.SelectedIndex - 1;
            now.Save(dataDir, g.Path);
            if (own.Checked && !File.Exists(controls)) CopyControls(folder);
            if (!own.Checked && File.Exists(controls)) File.Delete(controls);
        }
    }
    // começa os controles do jogo como cópia dos gerais
    string CopyControls(string folder)
    {
        Directory.CreateDirectory(folder);
        Profile.Load(dataDir).Save(folder);
        return folder;
    }
}

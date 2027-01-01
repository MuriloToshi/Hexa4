// Slots de save (0 a 8) com miniatura e data, e comandos enviados ao jogo aberto
// O slot 9 continua reservado para o botão "Continuar"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Slots
{
    public const int Count = 9;
    [StructLayout(LayoutKind.Sequential)] struct XY { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32")] static extern bool GetClientRect(IntPtr window, out Rect rect);
    [DllImport("user32")] static extern bool ClientToScreen(IntPtr window, ref XY point);

    public static string Folder(string dataDir, string rom) { return Path.Combine(Path.Combine(dataDir, "slots"), Path.GetFileNameWithoutExtension(rom)); }
    public static string State(string folder, int slot) { return Path.Combine(folder, "slot" + slot + ".st"); }
    public static string Picture(string folder, int slot) { return Path.Combine(folder, "slot" + slot + ".png"); }
    // nome que o motor usa para este slot
    public static string EngineName(string folder, int slot)
    {
        var file = State(folder, slot) + ".nome";
        return File.Exists(file) ? Path.GetFileName(File.ReadAllText(file).Trim()) : "";
    }

    static bool Keep(string folder, int slot, FileInfo source)
    {
        var target = State(folder, slot);
        if (File.Exists(target) && File.GetLastWriteTime(target) >= source.LastWriteTime) return false;
        Directory.CreateDirectory(folder);
        source.CopyTo(target, true);
        File.WriteAllText(target + ".nome", source.Name);
        File.Delete(Picture(folder, slot));   // a miniatura antiga não vale para o save novo
        return true;
    }

    // durante a partida: guarda os saves novos e fotografa a tela do jogo
    public static void Watch(string dataDir, string rom, DateTime since, IntPtr window, bool focused, bool finished = false)
    {
        var saves = new DirectoryInfo(Path.Combine(dataDir, "saves"));
        var folder = Folder(dataDir, rom);
        for (int slot = 0; slot < Count; slot++)
            foreach (var f in saves.GetFiles("*.st" + slot))
            {
                // espera 1 s para o motor terminar de gravar
                if (f.Length == 0 || f.LastWriteTime < since || (!finished && (DateTime.Now - f.LastWriteTime).TotalSeconds < 1)) continue;
                if (Keep(folder, slot, f) && focused) Shot(window, Picture(folder, slot));
            }
    }
    // saves feitos antes desta tela existir (sem miniatura)
    public static void Import(string dataDir, string rom)
    {
        var old = new DirectoryInfo(Path.Combine(Path.Combine(dataDir, "meus_saves"), Path.GetFileNameWithoutExtension(rom)));
        if (!old.Exists) return;
        var folder = Folder(dataDir, rom);
        for (int slot = 0; slot < Count; slot++)
        {
            if (File.Exists(State(folder, slot))) continue;
            var f = old.GetFiles("*.st" + slot).OrderByDescending(x => x.LastWriteTime).FirstOrDefault();
            if (f != null) Keep(folder, slot, f);
        }
    }

    static void Shot(IntPtr window, string file)
    {
        Rect r;
        if (window == IntPtr.Zero || !GetClientRect(window, out r) || r.Right < 100 || r.Bottom < 100) return;
        var corner = new XY();
        ClientToScreen(window, ref corner);
        try
        {
            using (var full = new Bitmap(r.Right, r.Bottom))
            {
                using (var g = Graphics.FromImage(full)) g.CopyFromScreen(corner.X, corner.Y, 0, 0, full.Size);
                using (var small = new Bitmap(full, 160, 120)) small.Save(file, ImageFormat.Png);
            }
        }
        catch (ExternalException) { }   // sem miniatura, o save continua valendo
    }
}

partial class App
{
    [DllImport("user32")] static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32")] static extern bool IsIconic(IntPtr window);

    // traz o jogo para a frente e aperta as teclas nele
    bool SendToGame(params byte[] keys)
    {
        if (engine == null || engine.HasExited) { MessageBox.Show(this, L.T("Abra um jogo primeiro."), "Hexa4"); return false; }
        if (loadPending) return false;
        engine.Refresh();
        var window = engine.MainWindowHandle;
        if (window == IntPtr.Zero) return false;
        if (IsIconic(window)) ShowWindow(window, 9);   // restaura da tela cheia minimizada
        Keyboard.SetForegroundWindow(window);
        System.Threading.Thread.Sleep(400);
        foreach (var key in keys)
            if (!Keyboard.Tap(key, engine.Id)) return false;
        return true;
    }
    void PauseGame() { SendToGame(0x50); }     // P
    void ShotGame() { SendToGame(0x7B); }      // F12
    void OpenShots()
    {
        var dir = Path.Combine(dataDir, "capturas");
        Directory.CreateDirectory(dir);
        System.Diagnostics.Process.Start(dir);
    }
    void WatchSlots()
    {
        if (libretroSession || engine == null || engine.HasExited || playing == null || loadPending) return;
        try
        {
            engine.Refresh();
            Slots.Watch(dataDir, playing.Path, playStart, engine.MainWindowHandle, Keyboard.Focused(engine.Id));
        }
        catch (IOException) { }   // arquivo ainda em uso: tenta no próximo ciclo
        catch (UnauthorizedAccessException) { }
    }

    void SlotsDialog() { SlotsDialog(null); }
    void SlotsDialog(Game specific)
    {
        var g = engine != null ? playing : specific ?? Selected;
        if (g == null) { MessageBox.Show(this, L.T("Selecione um jogo primeiro."), "Hexa4"); return; }
        if (libretroSession || (engine == null && IsParallelFor(g)))
        {
            MessageBox.Show(this, L.T("Os estados do RetroArch são separados dos slots Mupen64Plus. Use F5 para salvar e F7 para carregar; ao escolher Continuar, o Hexa4 pede ao RetroArch para carregar o estado automático do jogo."), "Hexa4 — Libretro");
            return;
        }
        var folder = Slots.Folder(dataDir, g.Path);
        int chosen = -1;
        bool save = false;
        try
        {
            Slots.Import(dataDir, g.Path);
            using (var d = Dialog(L.T("Slots de save"), 590, 520))
            using (var pictures = new ImageList { ImageSize = new Size(160, 120), ColorDepth = ColorDepth.Depth32Bit })
            {
                var list = new ListView { Left = 10, Top = 10, Width = 570, Height = 456, View = View.LargeIcon, MultiSelect = false, HideSelection = false,
                    LargeImageList = pictures, BackColor = Dark.Bg, ForeColor = Dark.Fg };
                for (int i = 0; i < Slots.Count; i++)
                {
                    var state = Slots.State(folder, i);
                    var picture = Slots.Picture(folder, i);
                    if (File.Exists(picture))
                        using (var stream = new MemoryStream(File.ReadAllBytes(picture)))
                        using (var image = Image.FromStream(stream)) pictures.Images.Add(new Bitmap(image));
                    else
                    {
                        var blank = new Bitmap(160, 120);
                        using (var gr = Graphics.FromImage(blank)) gr.Clear(Dark.Card);
                        pictures.Images.Add(blank);
                    }
                    list.Items.Add("Slot " + i + " — " + (File.Exists(state) ? File.GetLastWriteTime(state).ToString("g") : L.T("vazio")), i);
                }
                Action<string, int, bool> button = (text, left, saving) =>
                {
                    var b = new Button { Text = text, Left = left, Top = 478, Width = 120, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, Enabled = !saving || engine != null };
                    b.Click += (s, e) =>
                    {
                        if (list.SelectedIndices.Count == 0) return;
                        int slot = list.SelectedIndices[0];
                        if (!saving && !File.Exists(Slots.State(folder, slot))) return;
                        chosen = slot; save = saving;
                        d.Close();
                    };
                    d.Controls.Add(b);
                };
                button(L.T("Salvar aqui"), 330, true);
                button(L.T("Carregar"), 460, false);
                d.Controls.Add(list);
                d.Scale(new SizeF(Zoom, Zoom));
                d.ShowDialog(this);
            }
            if (chosen < 0) return;
            var digit = (byte)(0x30 + chosen);
            if (save) { SendToGame(digit, 0x74, 0x30); return; }   // slot, F5, volta ao 0
            var source = Slots.State(folder, chosen);
            var name = Slots.EngineName(folder, chosen);
            if (name == "") return;
            if (engine != null)
            {
                File.Copy(source, Path.Combine(Path.Combine(dataDir, "saves"), name), true);
                SendToGame(digit, 0x76, 0x30);   // slot, F7, volta ao 0
                return;
            }
            // jogo fechado: usa o mesmo caminho do botão Continuar
            var target = Saves.ContinueFile(dataDir, g.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(source, target, true);
            File.WriteAllText(target + ".nome", Path.ChangeExtension(name, ".st9"));
            Resume();
        }
        catch (IOException ex) { MessageBox.Show(this, L.T("Não foi possível concluir:\n") + ex.Message, "Hexa4"); }
        catch (UnauthorizedAccessException ex) { MessageBox.Show(this, L.T("Não foi possível concluir:\n") + ex.Message, "Hexa4"); }
    }
}

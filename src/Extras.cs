// Recursos extras: saves, saída segura, cheats e capas
using System.Drawing.Drawing2D;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Keyboard
{
    [DllImport("user32")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32")] static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32")] static extern uint MapVirtualKey(uint code, uint type);
    [StructLayout(LayoutKind.Sequential)] struct WindowRect { public int Left, Top, Right, Bottom; }
    delegate bool EnumWindowsProc(IntPtr window, IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc callback, IntPtr data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out WindowRect rect);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    public static bool Down(int key) { return (GetAsyncKeyState(key) & 0x8000) != 0; }
    public static bool EscDown { get { return Down(0x1B); } }
    public static bool Focused(int processId)
    {
        uint id;
        GetWindowThreadProcessId(GetForegroundWindow(), out id);
        return id == processId;
    }
    // só envia a tecla se o jogo ainda estiver em foco
    public static bool Tap(byte key, int processId)
    {
        if (!Focused(processId)) return false;
        var scan = (byte)MapVirtualKey(key, 0);
        keybd_event(key, scan, 0, UIntPtr.Zero);
        Thread.Sleep(80);
        keybd_event(key, scan, 2, UIntPtr.Zero);
        Thread.Sleep(80);
        return true;
    }

    // Sends a key directly to the largest visible top-level window owned by the
    // emulator process. This lets the Hexa4 runtime monitor operate while its
    // own dialog has focus, without stealing focus from the monitor.
    public static bool TapBackground(byte key, int processId)
    {
        IntPtr target = IntPtr.Zero;
        long largest = 0;
        EnumWindows(delegate(IntPtr window, IntPtr data)
        {
            uint owner;
            GetWindowThreadProcessId(window, out owner);
            if (owner != (uint)processId || !IsWindowVisible(window)) return true;
            WindowRect rect;
            if (!GetWindowRect(window, out rect)) return true;
            long area = Math.Max(0, rect.Right - rect.Left) * (long)Math.Max(0, rect.Bottom - rect.Top);
            if (area > largest) { largest = area; target = window; }
            return true;
        }, IntPtr.Zero);
        if (target == IntPtr.Zero) return false;
        uint scan = MapVirtualKey(key, 0);
        int down = unchecked(1 | ((int)scan << 16));
        int up = unchecked(down | (int)0xC0000000);
        bool sentDown = PostMessage(target, 0x0100, new IntPtr((int)key), new IntPtr(down)); // WM_KEYDOWN
        bool sentUp = PostMessage(target, 0x0101, new IntPtr((int)key), new IntPtr(up));     // WM_KEYUP
        return sentDown && sentUp;
    }
}

static class Saves
{
    const int Keep = 5;

    // uma pasta por cópia; só cria quando algo mudou, para não descartar cópias boas
    public static void Backup(string saves, string backup)
    {
        var files = Directory.GetFiles(saves);
        if (files.Length == 0) return;
        Directory.CreateDirectory(backup);
        var old = Directory.GetDirectories(backup, "????????-??????").OrderBy(x => x, StringComparer.Ordinal).ToList();
        if (old.Count > 0 && files.All(f => Same(f, Path.Combine(old[old.Count - 1], Path.GetFileName(f))))) return;
        var dir = Path.Combine(backup, DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(dir);
        foreach (var f in files) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)), true);
        if (!old.Contains(dir)) old.Add(dir);
        for (int i = 0; i < old.Count - Keep; i++) Directory.Delete(old[i], true);
    }
    // cópias datadas de um único arquivo (save de Game Boy), ao lado dele; só quando mudou
    public static void BackupFile(string file)
    {
        if (!File.Exists(file)) return;
        var full = Path.GetFullPath(file);
        var dir = Path.GetDirectoryName(full);
        var name = Path.GetFileName(full);
        var length = name.Length + ".yyyyMMdd-HHmmss.bak".Length;
        var old = Directory.GetFiles(dir, name + ".????????-??????.bak").Where(f => Path.GetFileName(f).Length == length)
            .OrderBy(x => x, StringComparer.Ordinal).ToList();
        if (old.Count > 0 && Same(full, old[old.Count - 1])) return;
        var copy = Path.Combine(dir, name + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bak");
        File.Copy(full, copy, true);
        if (!old.Contains(copy)) old.Add(copy);
        for (int i = 0; i < old.Count - Keep; i++) File.Delete(old[i]);
    }
    static bool Same(string a, string b)
    {
        return File.Exists(b) && new FileInfo(a).Length == new FileInfo(b).Length && File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b));
    }

    // grava num temporário antes, para uma queda no meio não apagar o arquivo bom
    public static void Write(string file, string[] lines)
    {
        var temp = file + ".tmp";
        File.WriteAllLines(temp, lines);
        if (!File.Exists(file)) { File.Move(temp, file); return; }
        try { File.Replace(temp, file, file + ".bak"); }
        catch (IOException) { File.Copy(temp, file, true); File.Delete(temp); }   // ex.: pendrive em FAT32
        catch (PlatformNotSupportedException) { File.Copy(temp, file, true); File.Delete(temp); }
    }

    public static string ContinueFile(string dataDir, string romPath)
    {
        using (var md5 = MD5.Create())
        {
            var key = BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(romPath.ToLowerInvariant()))).Replace("-", "");
            return Path.Combine(Path.Combine(dataDir, "continuar"), key + ".st9");
        }
    }
    // o slot 9 foi gravado agora? (folga de 2 s: é a precisão de data do FAT32)
    public static bool StateSince(string saves, DateTime since)
    {
        return new DirectoryInfo(saves).GetFiles("*.st9").Any(f => f.Length > 0 && f.LastWriteTime >= since.AddSeconds(-2));
    }
    // guarda o estado gravado no slot 9 durante a saída
    public static bool Capture(string saves, DateTime since, string target)
    {
        var state = new DirectoryInfo(saves).GetFiles("*.st9").Where(f => f.LastWriteTime >= since).OrderByDescending(f => f.LastWriteTime).FirstOrDefault();
        if (state == null) return false;
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        state.CopyTo(target, true);
        File.WriteAllText(target + ".nome", state.Name);   // nome que o motor usa no slot 9
        return true;
    }
    // devolve o ponto ao slot 9 para ser carregado com o jogo já rodando
    public static bool Restore(string saves, string state)
    {
        if (File.Exists(state + ".nome"))
        {
            var name = Path.GetFileName(File.ReadAllText(state + ".nome").Trim());
            if (name.EndsWith(".st9", StringComparison.OrdinalIgnoreCase)) { File.Copy(state, Path.Combine(saves, name), true); return true; }
        }
        // pontos criados pela versão anterior: procura o arquivo igual no slot 9
        return Directory.GetFiles(saves, "*.st9").Any(f => Same(state, f));
    }
}

class Cheat
{
    public string Id, Label;
    public List<string> Lines = new List<string>();
    public override string ToString() { return Label ?? Id ?? ""; }
}

static class Cheats
{
    static readonly Regex Option = new Regex("([0-9A-Fa-f]{4}):\"([^\"]*)\"");

    public static List<Cheat> Load(string file, string crc, out string gameName)
    {
        gameName = "";
        var result = new List<Cheat>();
        if (crc == "" || !File.Exists(file)) return result;
        bool inside = false;
        string name = null;
        var block = new List<string>();
        Action flush = () => { if (name != null) Expand(result, name, block); name = null; block = new List<string>(); };
        foreach (var raw in File.ReadLines(file))
        {
            var line = raw.Trim();
            if (line.StartsWith("crc "))
            {
                if (inside) break;
                inside = line.Substring(4).Trim().Equals(crc, StringComparison.OrdinalIgnoreCase);
            }
            else if (!inside || line == "" || line.StartsWith("//")) continue;
            else if (line.StartsWith("gn ")) gameName = line.Substring(3);
            else if (line.StartsWith("cn ")) { flush(); name = line.Substring(3); }
            else if (name != null) block.Add(line);
        }
        flush();
        return result;
    }
    // um cheat com várias opções vira um item para cada opção
    static void Expand(List<Cheat> list, string name, List<string> block)
    {
        var label = name.StartsWith("CUSTOM|", StringComparison.Ordinal) ? name.Substring(name.LastIndexOf('|') + 1) : name.Replace("\\", " › ");
        var withOptions = block.FirstOrDefault(l => l.Contains("????"));
        if (withOptions == null)
        {
            list.Add(new Cheat { Id = name, Label = label, Lines = block });
            return;
        }
        foreach (Match m in Option.Matches(withOptions))
        {
            var value = m.Groups[1].Value;
            var lines = block.Select(l => l.Contains("????") ? l.Substring(0, l.IndexOf("????")) + value : l).ToList();
            list.Add(new Cheat { Id = name + "=" + value, Label = label + ": " + m.Groups[2].Value, Lines = lines });
        }
    }

    static string SelectionFile(string dataDir, string crc) { return Path.Combine(Path.Combine(dataDir, "cheats"), crc.Replace(":", "") + ".txt"); }
    static string CustomFile(string dataDir, string crc) { return Path.Combine(Path.Combine(Path.Combine(dataDir, "cheats"), "custom"), crc.Replace(":", "") + ".txt"); }

    public static List<Cheat> LoadAll(string engineDir, string dataDir, string crc, out string gameName)
    {
        var result = Load(Path.Combine(engineDir, "mupencheat.txt"), crc, out gameName);
        string ignored;
        var custom = Load(CustomFile(dataDir, crc), crc, out ignored);
        result.AddRange(custom);
        return result;
    }

    static Cheat AddCustomDialog(IWin32Window owner, string dataDir, string crc, string title)
    {
        using (var d = new Form { Text = L.T("Novo código GameShark"), ClientSize = new Size(470, 320), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowIcon = false, Font = new Font("Segoe UI", 9.5f) })
        {
            Dark.Apply(d);
            d.Controls.Add(new Label { Text = L.T("Nome do código"), Left = 16, Top = 18, Width = 430, ForeColor = Dark.Fg });
            var name = new TextBox { Left = 16, Top = 42, Width = 438, BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle };
            d.Controls.Add(name);
            d.Controls.Add(new Label { Text = L.T("Códigos (um par hexadecimal por linha: 80000000 0001)"), Left = 16, Top = 82, Width = 438, ForeColor = Dark.Fg });
            var code = new TextBox { Left = 16, Top = 106, Width = 438, Height = 145, Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 10f) };
            d.Controls.Add(code);
            var cancel = new Button { Text = L.T("Cancelar"), Left = 274, Top = 270, Width = 82, Height = 28, DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            var add = new Button { Text = L.T("Adicionar"), Left = 364, Top = 270, Width = 90, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            Cheat created = null;
            add.Click += (sender, args) =>
            {
                string label = name.Text.Trim().Replace("|", " ").Replace("\r", " ").Replace("\n", " ");
                var lines = code.Text.Replace("\r", "").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
                if (label.Length == 0 || lines.Count == 0) { MessageBox.Show(d, L.T("Informe o nome e pelo menos uma linha de código."), "Hexa4"); return; }
                if (lines.Any(x => !Regex.IsMatch(x, "^[0-9A-Fa-f]{8}\\s+[0-9A-Fa-f]{4}$")))
                { MessageBox.Show(d, L.T("Cada linha precisa ter 8 dígitos hexadecimais, um espaço e 4 dígitos hexadecimais."), "Hexa4"); return; }
                string id = "CUSTOM|" + Guid.NewGuid().ToString("N") + "|" + label;
                var file = CustomFile(dataDir, crc);
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                var existing = File.Exists(file) ? File.ReadAllLines(file).ToList() : new List<string> { "crc " + crc, "gn " + title };
                if (!existing.Any(x => x.StartsWith("crc "))) existing.Insert(0, "crc " + crc);
                existing.Add("cn " + id);
                existing.AddRange(lines.Select(x => "  " + x.ToUpperInvariant()));
                Saves.Write(file, existing.ToArray());
                created = new Cheat { Id = id, Label = label, Lines = lines.Select(x => x.ToUpperInvariant()).ToList() };
                d.DialogResult = DialogResult.OK; d.Close();
            };
            d.Controls.AddRange(new Control[] { cancel, add }); d.AcceptButton = add; d.CancelButton = cancel;
            d.Scale(new SizeF(App.Zoom, App.Zoom));
            return d.ShowDialog(owner) == DialogResult.OK ? created : null;
        }
    }
    public static HashSet<string> Selected(string dataDir, string crc)
    {
        var file = SelectionFile(dataDir, crc);
        return new HashSet<string>(File.Exists(file) ? File.ReadAllLines(file) : new string[0]);
    }

    // monta uma pasta de dados com um mupencheat.txt só com os cheats marcados
    public static string Prepare(string engineDir, string dataDir, string crc)
    {
        if (crc == "") return null;
        var chosen = Selected(dataDir, crc);
        if (chosen.Count == 0) return null;
        string name;
        var active = LoadAll(engineDir, dataDir, crc, out name).Where(c => chosen.Contains(c.Id)).ToList();
        if (active.Count == 0) return null;
        var dir = Path.Combine(dataDir, "motor_dados");
        Directory.CreateDirectory(dir);
        foreach (var f in Directory.GetFiles(engineDir))
        {
            var ext = Path.GetExtension(f).ToLowerInvariant();
            if (ext == ".ini" || ext == ".ttf") File.Copy(f, Path.Combine(dir, Path.GetFileName(f)), true);
        }
        var lines = new List<string> { "crc " + crc, "gn " + name };
        foreach (var c in active)
        {
            lines.Add(" cn " + c.Id);
            lines.AddRange(c.Lines.Select(l => "  " + l));
        }
        File.WriteAllLines(Path.Combine(dir, "mupencheat.txt"), lines.ToArray(), new UTF8Encoding(false));
        return dir;
    }

    public static void Dialog(IWin32Window owner, string engineDir, string dataDir, string crc, string title)
    {
        string name;
        var cheats = LoadAll(engineDir, dataDir, crc, out name);
        if (String.IsNullOrEmpty(crc)) { MessageBox.Show(owner, L.T("Não foi possível identificar o CRC deste jogo para selecionar cheats."), "Hexa4"); return; }
        var selected = Selected(dataDir, crc);
        using (var d = new Form { Text = "GameShark — " + title, ClientSize = new Size(560, 470), StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowIcon = false, Font = new Font("Segoe UI", 9.5f) })
        {
            Dark.Apply(d);
            var searchPanel = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Dark.Bg, Padding = new Padding(10, 8, 10, 4) };
            var search = new TextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, BackColor = Dark.Field, ForeColor = Dark.Fg };
            searchPanel.Controls.Add(search);
            var list = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, BorderStyle = BorderStyle.None, IntegralHeight = false, HorizontalScrollbar = true, BackColor = Dark.Bg, ForeColor = Dark.Fg };
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6), WrapContents = false, BackColor = Dark.Bg };
            var ok = new Button { Text = L.T("Salvar"), DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg, Width = 90, Height = 28 };
            var clear = new Button { Text = L.T("Desmarcar"), FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg, Width = 90, Height = 28 };
            var add = new Button { Text = L.T("Adicionar GameShark…"), FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg, Width = 170, Height = 28 };
            Action refill = () =>
            {
                string term = search.Text.Trim();
                list.BeginUpdate();
                list.Items.Clear();
                foreach (var c in cheats.Where(c => term.Length == 0 || c.Label.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0))
                    list.Items.Add(c, selected.Contains(c.Id));
                list.EndUpdate();
            };
            list.ItemCheck += (s, e) =>
            {
                var item = list.Items[e.Index] as Cheat;
                if (item == null) return;
                if (e.NewValue == CheckState.Checked) selected.Add(item.Id); else selected.Remove(item.Id);
            };
            search.TextChanged += (s, e) => refill();
            clear.Click += (s, e) =>
            {
                selected.Clear();
                for (int i = 0; i < list.Items.Count; i++) list.SetItemChecked(i, false);
            };
            add.Click += (s, e) =>
            {
                var custom = AddCustomDialog(d, dataDir, crc, String.IsNullOrEmpty(name) ? title : name);
                if (custom == null) return;
                cheats.Add(custom);
                selected.Add(custom.Id);
                refill();
            };
            bottom.Controls.Add(ok); bottom.Controls.Add(clear); bottom.Controls.Add(add);
            d.Controls.Add(list); d.Controls.Add(bottom); d.Controls.Add(searchPanel);
            d.AcceptButton = ok;
            d.Scale(new SizeF(App.Zoom, App.Zoom));
            refill();
            if (d.ShowDialog(owner) != DialogResult.OK) return;
            var file = SelectionFile(dataDir, crc);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            Saves.Write(file, selected.ToArray());
        }
    }
}

static class Covers
{
    public static int Width = 160, Height = 120;
    static readonly string[] Ext = { ".png", ".jpg", ".jpeg", ".bmp" };
    static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();

    static string Base(string dataDir, string rom) { return Path.Combine(Path.Combine(dataDir, "capas"), Path.GetFileNameWithoutExtension(rom)); }
    static string BackgroundBase(string dataDir, string rom) { return Path.Combine(Path.Combine(dataDir, "fundos"), Path.GetFileNameWithoutExtension(rom)); }
    public static Bitmap LoadBackground(string dataDir, string rom)
    {
        var file = Ext.Select(e => BackgroundBase(dataDir, rom) + e).FirstOrDefault(File.Exists);
        if (file == null) return null;
        try { using (var image = Image.FromFile(file)) return new Bitmap(image); }
        catch (OutOfMemoryException) { return null; }
        catch (IOException) { return null; }
    }
    public static bool HasBackground(string dataDir, string rom)
    {
        return Ext.Any(e => File.Exists(BackgroundBase(dataDir, rom) + e));
    }
    public static bool ChooseBackground(IWin32Window owner, string dataDir, string rom)
    {
        using (var d = new OpenFileDialog { Filter = L.T("Imagens|*.png;*.jpg;*.jpeg;*.bmp"), Title = L.T("Escolha a imagem de fundo") })
        {
            if (d.ShowDialog(owner) != DialogResult.OK) return false;
            var target = BackgroundBase(dataDir, rom);
            var ext = Path.GetExtension(d.FileName).ToLowerInvariant();
            var chosen = target + ext;
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            foreach (var e in Ext) if (!e.Equals(ext, StringComparison.OrdinalIgnoreCase)) File.Delete(target + e);
            if (!Path.GetFullPath(d.FileName).Equals(Path.GetFullPath(chosen), StringComparison.OrdinalIgnoreCase)) File.Copy(d.FileName, chosen, true);
            return true;
        }
    }
    public static void RemoveBackground(string dataDir, string rom)
    {
        var target = BackgroundBase(dataDir, rom);
        foreach (var e in Ext) if (File.Exists(target + e)) File.Delete(target + e);
    }

    public static bool SetSize(int width)
    {
        if (width == Width) return false;
        Width = width; Height = width * 3 / 4;
        foreach (var image in cache.Values) image.Dispose();
        cache.Clear();
        return true;
    }
    public static void Forget(string rom)
    {
        Bitmap old;
        if (cache.TryGetValue(rom, out old)) { cache.Remove(rom); old.Dispose(); }
    }

    public static Bitmap Get(string dataDir, string rom)
    {
        Bitmap bmp;
        if (cache.TryGetValue(rom, out bmp)) return bmp;
        bmp = new Bitmap(Width, Height);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Dark.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var file = Ext.Select(e => Base(dataDir, rom) + e).FirstOrDefault(File.Exists);
            bool drawn = false;
            if (file != null)
            {
                try
                {
                    using (var img = Image.FromFile(file))
                    {
                        // folga de 3 px para o contorno do destaque
                        int boxW = Width - 6, boxH = Height - 10;
                        // formato parecido com o da caixa: preenche tudo (corta um pouco) para as capas ficarem iguais
                        var shape = (float)img.Width / img.Height / ((float)boxW / boxH);
                        bool fill = shape > 0.85f && shape < 1.18f;
                        var scale = fill ? Math.Max((float)boxW / img.Width, (float)boxH / img.Height) : Math.Min((float)boxW / img.Width, (float)boxH / img.Height);
                        int w = fill ? boxW : Math.Max(1, (int)(img.Width * scale)), h = fill ? boxH : Math.Max(1, (int)(img.Height * scale));
                        var art = new Rectangle((Width - w) / 2, (Height - 4 - h) / 2, w, h);
                        Shadow(g, art);
                        // pintar com pincel de textura deixa a borda arredondada suave
                        using (var small = new Bitmap(w, h))
                        {
                            using (var sg = Graphics.FromImage(small))
                            {
                                sg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                sg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                                float dw = img.Width * scale, dh = img.Height * scale;
                                sg.DrawImage(img, (w - dw) / 2, (h - dh) / 2, dw, dh);
                            }
                            using (var brush = new TextureBrush(small))
                            using (var path = Mapping.Round(art, App.Px(6)))
                            {
                                brush.TranslateTransform(art.X, art.Y);
                                g.FillPath(brush, path);
                            }
                        }
                        bmp.Tag = art;
                        drawn = true;
                    }
                }
                catch (OutOfMemoryException) { }   // arquivo de imagem inválido
                catch (IOException) { }
            }
            if (!drawn)
            {
                var art = new Rectangle(3, 3, Width - 6, Height - 10);
                Shadow(g, art);
                using (var back = new SolidBrush(Dark.Hi))
                using (var path = Mapping.Round(art, App.Px(6))) g.FillPath(back, path);
                using (var font = new Font("Segoe UI", 10f, FontStyle.Bold))
                using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(Path.GetFileNameWithoutExtension(rom), font, Brushes.White, new RectangleF(8, 8, Width - 16, Height - 16), center);
                bmp.Tag = art;
            }
        }
        cache[rom] = bmp;
        return bmp;
    }
    // camadas translúcidas, cada vez mais baixas, fazem a sombra suave
    static void Shadow(Graphics g, Rectangle art)
    {
        using (var ink = new SolidBrush(Color.FromArgb(Dark.On ? 34 : 16, Color.Black)))
            for (int i = 1; i <= 5; i++)
                using (var path = Mapping.Round(new Rectangle(art.X, art.Y + i, art.Width, art.Height), App.Px(6))) g.FillPath(ink, path);
    }
    // cópia um pouco mais clara e com contorno, para o mouse em cima
    public static Bitmap Highlight(Bitmap card)
    {
        var lit = new Bitmap(card);
        using (var g = Graphics.FromImage(lit))
        using (var path = Mapping.Round((Rectangle)card.Tag, App.Px(6)))
        using (var glow = new SolidBrush(Color.FromArgb(14, Color.White)))
        using (var pen = new Pen(Color.FromArgb(90, Dark.On ? Color.White : Color.Black), 1.5f))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillPath(glow, path);
            g.DrawPath(pen, path);
        }
        return lit;
    }
    public static void Choose(IWin32Window owner, string dataDir, string rom)
    {
        using (var d = new OpenFileDialog { Filter = L.T("Imagens|*.png;*.jpg;*.jpeg;*.bmp"), Title = L.T("Escolha a capa") })
        {
            if (d.ShowDialog(owner) != DialogResult.OK) return;
            var target = Base(dataDir, rom);
            var chosen = target + Path.GetExtension(d.FileName).ToLowerInvariant();
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            if (!Path.GetFullPath(d.FileName).Equals(Path.GetFullPath(chosen), StringComparison.OrdinalIgnoreCase))
            {
                foreach (var e in Ext) File.Delete(target + e);
                File.Copy(d.FileName, chosen);
            }
            cache.Remove(rom);
        }
    }
}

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

    public static bool EscDown { get { return (GetAsyncKeyState(0x1B) & 0x8000) != 0; } }
    public static bool Focused(int processId)
    {
        uint id;
        GetWindowThreadProcessId(GetForegroundWindow(), out id);
        return id == processId;
    }
    public static void Tap(byte key)
    {
        var scan = (byte)MapVirtualKey(key, 0);
        keybd_event(key, scan, 0, UIntPtr.Zero);
        Thread.Sleep(80);
        keybd_event(key, scan, 2, UIntPtr.Zero);
        Thread.Sleep(80);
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
        var label = name.Replace("\\", " › ");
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
        var active = Load(Path.Combine(engineDir, "mupencheat.txt"), crc, out name).Where(c => chosen.Contains(c.Id)).ToList();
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
        var cheats = Load(Path.Combine(engineDir, "mupencheat.txt"), crc, out name);
        if (cheats.Count == 0)
        {
            MessageBox.Show(owner, "Não há cheats cadastrados para este jogo.", "Hexa4");
            return;
        }
        var chosen = Selected(dataDir, crc);
        using (var d = new Form { Text = "Cheats — " + title, ClientSize = new Size(520, 430), StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowIcon = false, Font = new Font("Segoe UI", 9.5f) })
        {
            Dark.Apply(d);
            var list = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, BorderStyle = BorderStyle.None, IntegralHeight = false, HorizontalScrollbar = true, BackColor = Dark.Bg, ForeColor = Dark.Fg };
            foreach (var c in cheats) list.Items.Add(c.Label, chosen.Contains(c.Id));
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6) };
            var ok = new Button { Text = "Salvar", DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field };
            var clear = new Button { Text = "Desmarcar", FlatStyle = FlatStyle.Flat, BackColor = Dark.Field };
            clear.Click += (s, e) => { for (int i = 0; i < list.Items.Count; i++) list.SetItemChecked(i, false); };
            bottom.Controls.Add(ok); bottom.Controls.Add(clear);
            d.Controls.Add(list); d.Controls.Add(bottom);
            d.AcceptButton = ok;
            d.Scale(new SizeF(App.Zoom, App.Zoom));
            if (d.ShowDialog(owner) != DialogResult.OK) return;
            var file = SelectionFile(dataDir, crc);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllLines(file, list.CheckedIndices.Cast<int>().Select(i => cheats[i].Id).ToArray());
        }
    }
}

static class Covers
{
    public static int Width = 160, Height = 120;
    static readonly string[] Ext = { ".png", ".jpg", ".jpeg", ".bmp" };
    static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();

    static string Base(string dataDir, string rom) { return Path.Combine(Path.Combine(dataDir, "capas"), Path.GetFileNameWithoutExtension(rom)); }

    public static bool SetSize(int width)
    {
        if (width == Width) return false;
        Width = width; Height = width * 3 / 4;
        cache.Clear();
        return true;
    }
    public static void Forget(string rom) { cache.Remove(rom); }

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
        using (var d = new OpenFileDialog { Filter = "Imagens|*.png;*.jpg;*.jpeg;*.bmp", Title = "Escolha a capa" })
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

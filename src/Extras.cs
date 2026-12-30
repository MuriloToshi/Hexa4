// Recursos extras: saves, saída segura, cheats e capas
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
        return true;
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
        using (var d = new Form { Text = "Cheats — " + title, ClientSize = new Size(520, 430), StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowIcon = false, Font = new Font("Segoe UI", 9.5f), BackColor = Dark.Bg })
        {
            var list = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, BorderStyle = BorderStyle.None, IntegralHeight = false, HorizontalScrollbar = true };
            foreach (var c in cheats) list.Items.Add(c.Label, chosen.Contains(c.Id));
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6) };
            var ok = new Button { Text = "Salvar", DialogResult = DialogResult.OK };
            var clear = new Button { Text = "Desmarcar" };
            clear.Click += (s, e) => { for (int i = 0; i < list.Items.Count; i++) list.SetItemChecked(i, false); };
            bottom.Controls.Add(ok); bottom.Controls.Add(clear);
            d.Controls.Add(list); d.Controls.Add(bottom);
            d.AcceptButton = ok;
            if (d.ShowDialog(owner) != DialogResult.OK) return;
            var file = SelectionFile(dataDir, crc);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllLines(file, list.CheckedIndices.Cast<int>().Select(i => cheats[i].Id).ToArray());
        }
    }
}

static class Covers
{
    public const int Width = 160, Height = 120;
    static readonly string[] Ext = { ".png", ".jpg", ".jpeg", ".bmp" };
    static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();

    static string Base(string dataDir, string rom) { return Path.Combine(Path.Combine(dataDir, "capas"), Path.GetFileNameWithoutExtension(rom)); }

    public static Bitmap Get(string dataDir, string rom)
    {
        Bitmap bmp;
        if (cache.TryGetValue(rom, out bmp)) return bmp;
        bmp = new Bitmap(Width, Height);
        using (var g = Graphics.FromImage(bmp))
        {
            var file = Ext.Select(e => Base(dataDir, rom) + e).FirstOrDefault(File.Exists);
            bool drawn = false;
            if (file != null)
            {
                try
                {
                    using (var img = Image.FromFile(file))
                    {
                        var scale = Math.Min((float)Width / img.Width, (float)Height / img.Height);
                        float w = img.Width * scale, h = img.Height * scale;
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.DrawImage(img, (Width - w) / 2, (Height - h) / 2, w, h);
                        drawn = true;
                    }
                }
                catch (OutOfMemoryException) { }   // arquivo de imagem inválido
                catch (IOException) { }
            }
            if (!drawn)
            {
                using (var back = new SolidBrush(Dark.Hi)) g.FillRectangle(back, 0, 0, Width, Height);
                using (var font = new Font("Segoe UI", 10f, FontStyle.Bold))
                using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(Path.GetFileNameWithoutExtension(rom), font, Brushes.White, new RectangleF(8, 8, Width - 16, Height - 16), center);
            }
        }
        cache[rom] = bmp;
        return bmp;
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

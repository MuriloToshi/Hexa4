// Configuração de teclado e controle (jogador 1)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Player
{
    public int Device = -2, DeadX = 12, DeadY = 12, Sens = 100, Pak;
    public int Dead { get { return DeadX; } set { DeadX = DeadY = value; } } // Device: -2 automático, -1 teclado, 0+ controle
    public string Name = "", GbRom = "", GbSave = ""; // Transfer Pak
    public string[] Keys = Profile.Defaults.Select(x => "key(" + x + ")").ToArray();
    public string[] Pad = Enumerable.Repeat("", 18).ToArray();
    public string[] Binds { get { return Device == -1 ? Keys : Pad; } }
}

class Profile
{
    static readonly string[] Ids = { "A Button", "B Button", "Z Trig", "Start", "L Trig", "R Trig", "C Button U", "C Button D", "C Button L", "C Button R", "DPad U", "DPad D", "DPad L", "DPad R" };
    public static readonly int[] Defaults = { 304, 306, 122, 13, 120, 99, 105, 107, 106, 108, 119, 115, 97, 100, 273, 274, 276, 275 };
    public Player[] Players = { new Player(), new Player(), new Player(), new Player() };
    static string FileIn(string dir) { return Path.Combine(dir, "controles4.txt"); }

    static string GbFile(string dir) { return Path.Combine(dir, "transferpak.txt"); }
    // duas linhas por jogador: jogo de Game Boy e save
    void LoadGb(string dir)
    {
        try
        {
            if (!File.Exists(GbFile(dir))) return;
            var v = File.ReadAllLines(GbFile(dir));
            for (int i = 0; i < 4 && i * 2 + 1 < v.Length; i++) { Players[i].GbRom = v[i * 2]; Players[i].GbSave = v[i * 2 + 1]; }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static Profile Load(string dir)
    {
        var p = new Profile();
        try { if (File.Exists(FileIn(dir))) p = Parse(File.ReadAllLines(FileIn(dir))); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (FormatException) { }   // arquivo danificado: volta ao padrão
        p.LoadGb(dir);
        return p;
    }
    static Profile Parse(string[] v)
    {
        var p = new Profile();
        if (v.Length < 12) throw new FormatException();
        for (int i = 0; i < 4; i++)
        {
            var h = v[i * 3].Split('|');
            var x = p.Players[i];
            if (h.Length < 5 || !int.TryParse(h[0], out x.Device)) throw new FormatException();
            x.Name = h[1];
            int parsed; if (int.TryParse(h[2], out parsed)) x.Dead = Math.Max(0, Math.Min(80, parsed));
            int.TryParse(h[3], out x.Sens); int.TryParse(h[4], out x.Pak);
            if (h.Length > 5 && int.TryParse(h[5], out parsed)) x.DeadY = Math.Max(0, Math.Min(80, parsed));
            x.Keys = v[i * 3 + 1].Split('|');
            x.Pad = v[i * 3 + 2].Split('|');
            if (x.Keys.Length != 18 || x.Pad.Length != 18 || x.Keys.Concat(x.Pad).Any(b => b.Count(c => c == '(') != b.Count(c => c == ')')))
                throw new FormatException();
        }
        return p;
    }
    public void Save(string dir)
    {
        Saves.Write(GbFile(dir), Players.SelectMany(x => new[] { x.GbRom, x.GbSave }).ToArray());
        Saves.Write(FileIn(dir), Players.SelectMany(x => new[] {
            string.Join("|", new[] { x.Device.ToString(), x.Name, x.DeadX.ToString(), x.Sens.ToString(), x.Pak.ToString(), x.DeadY.ToString() }),
            string.Join("|", x.Keys), string.Join("|", x.Pad) }).ToArray());
    }
    // conteúdo de "tipo(...)" dentro de um atalho
    static string Part(string bind, string type)
    {
        int i = bind.IndexOf(type + "(");
        if (i < 0) return null;
        i += type.Length + 1;
        int end = bind.IndexOf(')', i);
        return end < 0 ? null : bind.Substring(i, end - i);
    }
    static string Axis(string low, string high)
    {
        var r = new List<string>();
        foreach (var t in new[] { "key", "button", "axis", "hat" })
        {
            string a = Part(low, t), b = Part(high, t);
            if (a == null || b == null) continue;
            if (t == "hat" && b.IndexOf(' ') < 0) continue;
            r.Add(t == "hat" ? "hat(" + a + " " + b.Split(' ')[1] + ")" : t + "(" + a + "," + b + ")");
        }
        return r.Count == 0 ? "key(0,0)" : string.Join(" ", r.ToArray());
    }
    // jogadores com um eixo do analógico preenchido de um jeito que o motor não aceita
    public string[] BrokenSticks()
    {
        var r = new List<string>();
        for (int n = 0; n < 4; n++)
        {
            if (Players[n].Device == -2) continue;
            var b = Players[n].Binds;
            if (Broken(b[16], b[17]) || Broken(b[14], b[15])) r.Add(L.T("Jogador ") + (n + 1));
        }
        return r.ToArray();
    }
    static bool Broken(string low, string high) { return (low != "" || high != "") && Axis(low, high) == "key(0,0)"; }
    public string Args()
    {
        var a = new List<string>();
        for (int n = 0; n < 4; n++)
        {
            var p = Players[n];
            if (p.Device != -2 && p.Pak == 3 && File.Exists(p.GbRom))
            {
                var save = p.GbSave != "" ? p.GbSave : Path.ChangeExtension(p.GbRom, ".sav");
                // cópia de segurança: o jogo do N64 pode gravar no save do Game Boy
                try { Saves.BackupFile(save); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                a.Add("--gb-rom-" + (n + 1) + " \"" + p.GbRom + "\"");
                a.Add("--gb-ram-" + (n + 1) + " \"" + save + "\"");
            }
            Action<string, object> set = (k, v) => a.Add("--set \"Input-SDL-Control" + (n + 1) + "[" + k + "]=" + v + "\"");
            int deadX = 32768 * p.DeadX / 100, deadY = 32768 * p.DeadY / 100;
            int peak = Math.Min(65535, 3276800 / Math.Max(50, p.Sens));
            if (p.Device == -2) { set("mode", 2); set("AnalogDeadzone", deadX + "," + deadY); set("AnalogPeak", peak + "," + peak); continue; }
            var b = p.Binds;
            // controle escolhido sem nenhum botão: mapeamento automático nesse controle (modo 1)
            if (p.Device >= 0 && b.All(x => x == ""))
            {
                set("version", "2.0"); set("mode", 1); set("device", p.Device);
                set("name", p.Name.Replace("\"", "").Replace("\\", ""));
                set("plugin", p.Pak == 1 ? 5 : p.Pak == 2 ? 1 : p.Pak == 3 ? 4 : 2);
                set("AnalogDeadzone", deadX + "," + deadY);
                set("AnalogPeak", peak + "," + peak);
                continue;
            }
            set("version", "2.0"); set("mode", 0); set("device", p.Device);
            set("name", p.Device < 0 ? "Keyboard" : p.Name.Replace("\"", "").Replace("\\", ""));
            set("plugged", "True"); set("mouse", "False");
            set("plugin", p.Pak == 1 ? 5 : p.Pak == 2 ? 1 : p.Pak == 3 ? 4 : 2);
            set("AnalogDeadzone", deadX + "," + deadY); set("AnalogPeak", peak + "," + peak);
            for (int i = 0; i < 14; i++) set(Ids[i], b[i] == "" ? "key(0)" : b[i]);
            set("X Axis", Axis(b[16], b[17])); set("Y Axis", Axis(b[14], b[15]));
        }
        return string.Join(" ", a.ToArray());
    }
}

// Controles próprios para manter o contraste no tema escuro, inclusive quando
// estão desabilitados. Os controles nativos do Windows ignoram ForeColor nesse estado.
class ThemeButton : Button
{
    bool hot, pressed;
    static readonly Color DisabledText = Color.FromArgb(166, 170, 180);

    public ThemeButton()
    {
        FlatStyle = FlatStyle.Flat;
        UseVisualStyleBackColor = false;
        FlatAppearance.BorderSize = 1;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Color background = !Enabled ? Dark.Field : pressed ? Dark.Soft :
            hot ? ControlPaint.Light(BackColor, 0.10f) : BackColor;
        Color foreground = Enabled ? ForeColor : DisabledText;
        Rectangle area = ClientRectangle;
        if (area.Width <= 0 || area.Height <= 0) return;
        using (var fill = new SolidBrush(background)) e.Graphics.FillRectangle(fill, area);
        using (var border = new Pen(Dark.Line)) e.Graphics.DrawRectangle(border, 0, 0, area.Width - 1, area.Height - 1);
        TextRenderer.DrawText(e.Graphics, Text, Font, Rectangle.Inflate(area, -4, -1), foreground,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if (Focused && ShowFocusCues && Enabled)
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(area, -4, -4), foreground, background);
    }

    protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hot = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Enabled) pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
    protected override void OnBackColorChanged(EventArgs e) { Invalidate(); base.OnBackColorChanged(e); }
    protected override void OnForeColorChanged(EventArgs e) { Invalidate(); base.OnForeColorChanged(e); }
}

class ThemeComboBox : ComboBox
{
    static readonly Color DisabledText = Color.FromArgb(166, 170, 180);

    public ThemeComboBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = 20;
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < -1 || e.Bounds.Width <= 0 || e.Bounds.Height <= 0) return;
        string itemText = e.Index >= 0 && e.Index < Items.Count ? GetItemText(Items[e.Index]) : Text;
        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected && Enabled;
        Color background = selected ? Dark.Hi : BackColor;
        Color foreground = Enabled ? ForeColor : DisabledText;
        using (var fill = new SolidBrush(background)) e.Graphics.FillRectangle(fill, e.Bounds);
        TextRenderer.DrawText(e.Graphics, itemText, Font, Rectangle.Inflate(e.Bounds, -5, 0), foreground,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if ((e.State & DrawItemState.Focus) == DrawItemState.Focus) e.DrawFocusRectangle();
    }
}

class Mapping : Form
{
    const string SDL = "SDL2.dll";
    const CallingConvention C = CallingConvention.Cdecl;
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string file);
    [DllImport("user32")] static extern short GetKeyState(int key);
    [DllImport(SDL, CallingConvention = C)] static extern int SDL_Init(uint flags);
    [DllImport(SDL, CallingConvention = C)] static extern void SDL_Quit();
    [DllImport(SDL, CallingConvention = C)] static extern int SDL_SetHint(string name, string value);
    [DllImport(SDL, CallingConvention = C)] static extern int SDL_NumJoysticks();
    [DllImport(SDL, CallingConvention = C)] static extern IntPtr SDL_JoystickOpen(int index);
    [DllImport(SDL, CallingConvention = C)] static extern IntPtr SDL_JoystickName(IntPtr j);
    [DllImport(SDL, CallingConvention = C)] static extern void SDL_JoystickUpdate();
    [DllImport(SDL, CallingConvention = C)] static extern int SDL_JoystickNumAxes(IntPtr j);
    [DllImport(SDL, CallingConvention = C)] static extern int SDL_JoystickNumButtons(IntPtr j);
    [DllImport(SDL, CallingConvention = C)] static extern int SDL_JoystickNumHats(IntPtr j);
    [DllImport(SDL, CallingConvention = C)] static extern short SDL_JoystickGetAxis(IntPtr j, int i);
    [DllImport(SDL, CallingConvention = C)] static extern byte SDL_JoystickGetButton(IntPtr j, int i);
    [DllImport(SDL, CallingConvention = C)] static extern byte SDL_JoystickGetHat(IntPtr j, int i);


    static Color Back { get { return Dark.Bg; } }
    static Color Field { get { return Dark.Field; } }
    // posição de cada botão no desenho, na mesma ordem dos atalhos
    static readonly Point[] Spots = { new Point(262,108), new Point(238,84), new Point(175,205), new Point(175,72), new Point(88,16), new Point(262,16),
        new Point(290,46), new Point(290,78), new Point(274,62), new Point(306,62), new Point(65,50), new Point(65,90), new Point(45,70), new Point(85,70),
        new Point(175,112), new Point(175,158), new Point(152,135), new Point(198,135) };

    readonly Profile profile;
    readonly Button[] fields = new Button[18], tabs = new Button[4];
    readonly List<Control> editors = new List<Control>();
    readonly ComboBox devices = Box(312, 74, 274), pak = Box(20, 74, 126);
    Button gbButton;
    readonly List<int> deviceIds = new List<int>();
    readonly TrackBar dead = Bar(793, 74, 0, 80), sens = Bar(42, 450, 50, 150);
    readonly Label deadText = Lbl("", 770, 52, 216), sensText = Lbl("", 14, 427, 226), info = Lbl("", 12, 525, 760);
    readonly Panel art = new Panel { Left = 325, Top = 166, Width = 350, Height = 270 };
    readonly Timer timer = new Timer { Interval = 33 };
    IntPtr joy;
    int current, index = -1, still;
    bool all, armed, adding, loading;
    int[] rest;

    Player P { get { return profile.Players[current]; } }

    static Color Card { get { return Dark.Card; } }
    static readonly Rectangle[] Cards = { new Rectangle(12, 46, 220, 66), new Rectangle(302, 46, 396, 66), new Rectangle(768, 46, 220, 66),
        new Rectangle(12, 122, 230, 148), new Rectangle(12, 278, 230, 138), new Rectangle(12, 422, 230, 66),
        new Rectangle(758, 122, 230, 148), new Rectangle(758, 278, 230, 72) };
    static string[] Titles { get { return new[] { L.T("Acessório"), L.T("Controle"), "", L.T("Direcional digital"), L.T("Analógico"), "", L.T("Botões C"), "" }; } }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.ScaleTransform(App.Zoom, App.Zoom);
        using (var fill = new SolidBrush(Card))
        using (var line = new Pen(Dark.Line))
        using (var text = new SolidBrush(Dark.Fg))
        using (var bold = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var center = new StringFormat { Alignment = StringAlignment.Center })
            for (int i = 0; i < Cards.Length; i++)
            {
                var r = Cards[i];
                using (var path = Round(r, 8)) { g.FillPath(fill, path); g.DrawPath(line, path); }
                g.DrawString(Titles[i], bold, text, new RectangleF(r.X, r.Y + 6, r.Width, 18), center);
            }
    }
    public static System.Drawing.Drawing2D.GraphicsPath Round(Rectangle r, int radius)
    {
        var p = new System.Drawing.Drawing2D.GraphicsPath();
        int d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static ComboBox Box(int x, int y, int w) { return new ThemeComboBox { Left = x, Top = y, Width = w, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Field, ForeColor = Dark.Fg, FlatStyle = FlatStyle.Flat }; }
    static TrackBar Bar(int x, int y, int min, int max) { return new TrackBar { Left = x, Top = y, Width = 170, Minimum = min, Maximum = max, TickStyle = TickStyle.None, AutoSize = false, Height = 30, BackColor = Card, ForeColor = Dark.Fg }; }
    static Label Lbl(string t, int x, int y, int w) { return new Label { Text = t, Left = x, Top = y, Width = w, Height = 20, ForeColor = Dark.Fg, BackColor = Color.Transparent }; }
    Button Btn(string text, int x, int y, int w, Action act)
    {
        var b = new ThemeButton { Text = text, Left = x, Top = y, Width = w, Height = 26, FlatStyle = FlatStyle.Flat, BackColor = Field, ForeColor = Dark.Fg, AutoEllipsis = true, UseVisualStyleBackColor = false };
        b.FlatAppearance.BorderColor = Color.Gray;
        b.Click += (s, e) => act();
        Controls.Add(b);
        return b;
    }
    void Row(int id, string label, int x, int y, int lw, int w)
    {
        Controls.Add(Lbl(label, x, y + 4, lw));
        fields[id] = Btn("", x + lw, y, w, () => Begin(id, false, false));
        editors.Add(fields[id]);
        editors.Add(Btn("+", x + lw + w + 3, y, 26, () => Begin(id, false, true)));
        editors.Add(Btn("×", x + lw + w + 32, y, 26, () => { index = -1; P.Binds[id] = ""; Show_(); }));
    }

    public Mapping(string engineDir, string dataDir)
    {
        profile = Profile.Load(dataDir);
        Text = L.T("Controles");
        ShowIcon = false;
        ClientSize = new Size(1000, 560);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9f);
        Dark.Apply(this);
        LoadLibrary(Path.Combine(engineDir, SDL));

        for (int i = 0; i < 4; i++)
        {
            int n = i;
            tabs[i] = Btn(L.T("Jogador ") + (i + 1), 12 + i * 92, 8, 88, () => { current = n; index = -1; Scan(); });
        }
        int[] left = { 10, 11, 12, 13, 14, 15, 16, 17 };
        string[] dirs = { L.T("Cima"), L.T("Baixo"), L.T("Esq."), L.T("Dir.") };
        for (int i = 0; i < 8; i++) Row(left[i], dirs[i % 4], 22, (i < 4 ? 148 : 301) + (i % 4) * (i < 4 ? 29 : 28), 42, 108);
        for (int i = 0; i < 4; i++) Row(6 + i, dirs[i], 768, 148 + i * 29, 42, 108);
        Row(1, "B", 768, 286, 42, 108); Row(0, "A", 768, 318, 42, 108);
        Row(4, "L", 262, 126, 16, 100); Row(5, "R", 564, 126, 16, 100);
        Row(2, "Z", 270, 450, 16, 100); Row(3, "Start", 544, 450, 36, 100);
        foreach (Control c in Controls)
        {
            var at = new Point(c.Left + 1, c.Top + 1);
            if (c is Label && Cards.Any(r => r.Contains(at))) c.BackColor = Card;
        }

        pak.Items.AddRange(new object[] { "Memory Pak", "Rumble Pak", L.T("Sem acessório"), "Transfer Pak" });
        pak.SelectedIndexChanged += (s, e) => { if (loading) return; P.Pak = pak.SelectedIndex; Show_(); if (P.Pak == 3 && P.GbRom == "") TransferPak.Pick(this, P, current + 1); };
        gbButton = Btn(L.T("Jogo GB…"), 150, 72, 76, () => TransferPak.Pick(this, P, current + 1));
        gbButton.BackColor = Field;
        gbButton.ForeColor = Dark.Fg;
        devices.SelectedIndexChanged += (s, e) => { if (loading) return; index = -1; P.Device = deviceIds[devices.SelectedIndex]; Open(); Show_(); };
        dead.ValueChanged += (s, e) => { if (!loading) { P.Dead = dead.Value; Show_(); } };
        sens.ValueChanged += (s, e) => { if (!loading) { P.Sens = sens.Value; Show_(); } };
        art.Paint += (s, e) => Draw(e.Graphics);
        art.MouseClick += (s, e) =>
        {
            float x = e.X / App.Zoom, y = e.Y / App.Zoom;
            for (int i = 0; i < 18; i++)
                if (Math.Abs(x - Spots[i].X) < 12 && Math.Abs(y - Spots[i].Y) < 12) { Begin(i, false, false); return; }
        };
        Controls.AddRange(new Control[] { pak, devices, dead, sens, deadText, sensText, info, art });
        dead.BackColor = sens.BackColor = deadText.BackColor = sensText.BackColor = Card;
        dead.ForeColor = sens.ForeColor = Dark.Fg;
        info.ForeColor = Dark.Fg;
        deadText.TextAlign = sensText.TextAlign = ContentAlignment.TopCenter;
        Btn(L.T("Atualizar"), 596, 72, 90, () => { index = -1; SDL_Quit(); Scan(); });
        Btn(L.T("Deadzone avançada…"), 350, 450, 220, () => DeadzoneDialog());
        editors.Add(Btn(L.T("Configurar tudo"), 758, 362, 230, () => Begin(0, true, false)));
        editors.Add(Btn(L.T("Restaurar / limpar"), 758, 394, 230, () =>
        {
            index = -1;
            if (P.Device == -1) P.Keys = new Player().Keys; else P.Pad = new Player().Pad;
            Show_();
        }));
        Btn("OK", 802, 518, 90, () =>
        {
            var broken = profile.BrokenSticks();
            if (broken.Length > 0 && MessageBox.Show(this, L.T("Analógico incompleto: ") + string.Join(", ", broken) +
                L.T(".\nAs duas direções de cada eixo precisam ser do mesmo tipo (duas teclas, dois botões ou dois eixos). Do contrário, o eixo não funciona.\n\nSalvar mesmo assim?"),
                "Hexa4", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            profile.Save(dataDir); Close();
        });
        CancelButton = Btn(L.T("Cancelar"), 898, 518, 90, Close);
        timer.Tick += (s, e) => Poll();
        timer.Start();
        FormClosed += (s, e) => { timer.Dispose(); SDL_Quit(); };
        Scale(new SizeF(App.Zoom, App.Zoom));
        Scan();
    }

    void DeadzoneDialog()
    {
        using (var d = new Form { Text = L.T("Calibração da zona morta"), ClientSize = new Size(500, 390), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowIcon = false, Font = Font })
        {
            Dark.Apply(d);
            var xText = new Label { Left = 18, Top = 44, Width = 135, ForeColor = Dark.Fg };
            var yText = new Label { Left = 18, Top = 96, Width = 135, ForeColor = Dark.Fg };
            var xBar = Bar(160, 34, 0, 80); xBar.Width = 315; xBar.Value = Math.Max(0, Math.Min(80, P.DeadX));
            var yBar = Bar(160, 86, 0, 80); yBar.Width = 315; yBar.Value = Math.Max(0, Math.Min(80, P.DeadY));
            var preview = new Panel { Left = 18, Top = 140, Width = 178, Height = 178, BackColor = Dark.Field };
            var previewInfo = new Label { Left = 212, Top = 148, Width = 260, Height = 55, ForeColor = Dark.Fg, AutoEllipsis = true };
            float rawX = 0f, rawY = 0f;
            bool axisAvailable = false;
            Action update = () => { xText.Text = L.T("Eixo X: ") + xBar.Value + "%"; yText.Text = L.T("Eixo Y: ") + yBar.Value + "%"; };
            Action refreshSample = () =>
            {
                axisAvailable = P.Device >= 0 && joy != IntPtr.Zero && SDL_JoystickNumAxes(joy) >= 2;
                if (axisAvailable)
                {
                    SDL_JoystickUpdate();
                    rawX = Math.Max(-1f, Math.Min(1f, SDL_JoystickGetAxis(joy, 0) / 32767f));
                    rawY = Math.Max(-1f, Math.Min(1f, SDL_JoystickGetAxis(joy, 1) / 32767f));
                    bool inside = Math.Abs(rawX) <= xBar.Value / 100f && Math.Abs(rawY) <= yBar.Value / 100f;
                    previewInfo.Text = L.T("Leitura ao vivo") + "\nX: " + (rawX * 100f).ToString("0.0") + "%\nY: " + (rawY * 100f).ToString("0.0") + "%\n" +
                        (inside ? L.T("Dentro da zona morta") : L.T("Fora da zona morta"));
                }
                else previewInfo.Text = L.T("Selecione um controle conectado (não Automático ou Teclado) para testar os eixos X/Y.");
                preview.Invalidate();
            };
            xBar.ValueChanged += (s, e) => { update(); refreshSample(); };
            yBar.ValueChanged += (s, e) => { update(); refreshSample(); };
            update();
            preview.Paint += (sender, args) =>
            {
                var g = args.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                float cx = preview.Width / 2f, cy = preview.Height / 2f, radius = Math.Min(preview.Width, preview.Height) / 2f - 12;
                using (var gridPen = new Pen(Dark.Line))
                using (var deadFill = new SolidBrush(Color.FromArgb(55, Dark.Hi)))
                using (var deadPen = new Pen(Dark.Hi, 1.5f))
                using (var dotFill = new SolidBrush(Color.FromArgb(255, 190, 40)))
                using (var dotPen = new Pen(Color.White, 1.2f))
                {
                    g.DrawLine(gridPen, cx, 8, cx, preview.Height - 8);
                    g.DrawLine(gridPen, 8, cy, preview.Width - 8, cy);
                    g.DrawEllipse(gridPen, cx - radius, cy - radius, radius * 2, radius * 2);
                    float dx = radius * xBar.Value / 100f, dy = radius * yBar.Value / 100f;
                    var dead = new RectangleF(cx - dx, cy - dy, dx * 2, dy * 2);
                    g.FillRectangle(deadFill, dead); g.DrawRectangle(deadPen, dead.X, dead.Y, dead.Width, dead.Height);
                    if (axisAvailable)
                    {
                        float px = cx + rawX * radius, py = cy - rawY * radius;
                        g.FillEllipse(dotFill, px - 6, py - 6, 12, 12);
                        g.DrawEllipse(dotPen, px - 6, py - 6, 12, 12);
                    }
                    else
                    {
                        using (var font = new Font("Segoe UI", 8f))
                        using (var brush = new SolidBrush(Dark.Fg)) g.DrawString("N/A", font, brush, cx - 12, cy - 8);
                    }
                }
            };
            var hint = new Label { Left = 212, Top = 212, Width = 260, Height = 90, ForeColor = Dark.Fg,
                Text = L.T("A área sombreada representa a zona morta. Mova o analógico para ver o ponto amarelo. Se houver drift, aumente o valor do eixo correspondente. A visualização é uma referência de calibração; o comportamento final depende do plugin de entrada.") };
            var reset = new Button { Text = L.T("Restaurar 12%"), Left = 18, Top = 334, Width = 115, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            reset.Click += (s, e) => { xBar.Value = yBar.Value = 12; };
            var cancel = new Button { Text = L.T("Cancelar"), Left = 350, Top = 334, Width = 62, Height = 28, DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            var ok = new Button { Text = L.T("Aplicar"), Left = 420, Top = 334, Width = 64, Height = 28, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            d.Controls.AddRange(new Control[] { xText, yText, xBar, yBar, preview, previewInfo, hint, reset, cancel, ok });
            d.AcceptButton = ok; d.CancelButton = cancel;
            var sample = new Timer { Interval = 33 };
            sample.Tick += (s, e) => refreshSample();
            d.Shown += (s, e) => { refreshSample(); sample.Start(); };
            d.FormClosed += (s, e) => sample.Dispose();
            d.Scale(new SizeF(App.Zoom, App.Zoom));
            if (d.ShowDialog(this) == DialogResult.OK)
            {
                P.DeadX = xBar.Value; P.DeadY = yBar.Value;
                loading = true; dead.Value = P.DeadX; loading = false;
                Show_();
            }
        }
    }

    void Scan()
    {
        SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");
        SDL_Init(0x200);
        loading = true;
        devices.Items.Clear(); deviceIds.Clear();
        devices.Items.Add(L.T("Automático")); deviceIds.Add(-2);
        devices.Items.Add(L.T("Teclado")); deviceIds.Add(-1);
        for (int i = 0; i < SDL_NumJoysticks(); i++)
        {
            var j = SDL_JoystickOpen(i);
            devices.Items.Add(Marshal.PtrToStringAnsi(SDL_JoystickName(j)) + " (" + i + ")"); deviceIds.Add(i);
        }
        if (!deviceIds.Contains(P.Device)) { devices.Items.Add(P.Name + L.T(" (desconectado)")); deviceIds.Add(P.Device); }
        devices.SelectedIndex = deviceIds.IndexOf(P.Device);
        pak.SelectedIndex = Math.Max(0, Math.Min(3, P.Pak));
        dead.Value = Math.Max(0, Math.Min(80, P.DeadX));
        sens.Value = Math.Max(50, Math.Min(150, P.Sens));
        loading = false;
        Open(); Show_();
    }
    void Open()
    {
        joy = IntPtr.Zero;
        if (P.Device < 0 || P.Device >= SDL_NumJoysticks()) return;
        joy = SDL_JoystickOpen(P.Device);
        if (joy == IntPtr.Zero) return;   // controle desconectado no meio do caminho
        P.Name = Marshal.PtrToStringAnsi(SDL_JoystickName(joy)).Replace("|", "");
    }
    void Show_()
    {
        for (int i = 0; i < 4; i++) { tabs[i].BackColor = i == current ? Dark.Hi : Field; tabs[i].ForeColor = i == current ? Color.White : Dark.Fg; }
        for (int i = 0; i < 18; i++) fields[i].Text = string.Join(", ", P.Binds[i].Replace("hat(0 ", "hat(").Split(new[] { ") " }, StringSplitOptions.RemoveEmptyEntries).Select(Nice).ToArray());
        foreach (var c in editors) c.Enabled = P.Device != -2;
        pak.Enabled = P.Device != -2;
        gbButton.Enabled = P.Device != -2 && P.Pak == 3;
        deadText.Text = L.T("Zona morta: ") + (P.DeadX == P.DeadY ? P.DeadX + "%" : "X " + P.DeadX + "% / Y " + P.DeadY + "%");
        sensText.Text = L.T("Sensibilidade: ") + P.Sens + "%";
        info.Text = P.Device == -2 ? L.T("Automático: escolha um controle ou o teclado para personalizar.") : P.Device >= 0 && P.Pad.All(b => b == "") ? L.T("Sem botões definidos: será usado o mapeamento automático.")
            : L.T("Clique em um campo ou no desenho. + adiciona um segundo atalho.");
        art.Invalidate();
    }
    static string Nice(string spec)
    {
        var p = spec.TrimEnd(')').Split('(');
        if (p.Length < 2) return "";
        if (p[0] == "key") return KeyName(p[1]);
        if (p[0] == "button") return L.T("Botão ") + p[1];
        if (p[0] == "axis") return L.T("Eixo ") + p[1];
        return L.T("Cruz ") + p[1].Replace("0 ", "").Replace("Up", L.T("cima")).Replace("Down", L.T("baixo")).Replace("Left", L.T("esq.")).Replace("Right", L.T("dir."));
    }
    // desenho do controle; as posições dos botões seguem a lista Spots
    void Draw(Graphics g)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.ScaleTransform(App.Zoom, App.Zoom);
        Action<Brush, int, int, int> dot = (b, x, y, r) => g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
        using (var edge = new Pen(Color.FromArgb(80, 82, 88), 2))
        using (var body = new SolidBrush(Color.FromArgb(188, 189, 193)))
        using (var soft = new SolidBrush(Color.FromArgb(166, 167, 172)))
        using (var dark = new SolidBrush(Color.FromArgb(78, 80, 86)))
        using (var light = new SolidBrush(Color.FromArgb(150, 152, 158)))
        using (var ink = new SolidBrush(Color.FromArgb(40, 40, 44)))
        using (var yellow = new SolidBrush(Color.FromArgb(240, 195, 20)))
        using (var mark = new Pen(Dark.Red, 3))
        using (var bold = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var small = new Font("Segoe UI", 7f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            Action<string, Font, Brush, int, int> write = (t, f, b, x, y) => g.DrawString(t, f, b, new RectangleF(x - 20, y - 10, 40, 20), center);
            Action<int, int, int, int, int, Brush> arrow = (x, y, dx, dy, r, b) =>
                g.FillPolygon(b, new[] { new Point(x + dx * r, y + dy * r), new Point(x - dx * r + dy * r, y - dy * r + dx * r), new Point(x - dx * r - dy * r, y - dy * r - dx * r) });

            // formato de três pontas do controle original; metade direita, espelhada para a esquerda
            int[] half = { 175,18, 215,18, 250,19, 276,25,  312,33, 332,58, 335,94,  340,135, 350,188, 346,216,  343,242, 318,249, 304,233,
                           286,211, 274,166, 252,148,  238,136, 216,139, 212,160,  207,188, 205,222, 201,242,  198,259, 188,265, 175,265 };
            using (var shape = new System.Drawing.Drawing2D.GraphicsPath())
            using (var shoulder = new System.Drawing.Drawing2D.GraphicsPath())
            {
                // gatilhos L e R curvos, atrás do corpo
                shoulder.AddBezier(226, 24, 242, 2, 296, 6, 318, 46);
                shoulder.CloseFigure();
                g.FillPath(soft, shoulder); g.DrawPath(edge, shoulder);
                var state = g.Save();
                g.TranslateTransform(350, 0); g.ScaleTransform(-1, 1);
                g.FillPath(soft, shoulder); g.DrawPath(edge, shoulder);
                g.Restore(state);

                Func<int, int, Point> at = (k, side) => new Point(side > 0 ? half[k * 2] : 350 - half[k * 2], half[k * 2 + 1]);
                int parts = (half.Length / 2) / 4;
                for (int n = 0; n < parts; n++) shape.AddBezier(at(n * 4, 1), at(n * 4 + 1, 1), at(n * 4 + 2, 1), at(n * 4 + 3, 1));
                for (int n = parts - 1; n >= 0; n--) shape.AddBezier(at(n * 4 + 3, -1), at(n * 4 + 2, -1), at(n * 4 + 1, -1), at(n * 4, -1));
                shape.CloseFigure();
                g.FillPath(body, shape); g.DrawPath(edge, shape);
            }

            // direcional com setas
            dot(soft, 65, 70, 36);
            g.FillRectangle(dark, 55, 40, 20, 60); g.FillRectangle(dark, 35, 60, 60, 20);
            arrow(65, 48, 0, -1, 5, light); arrow(65, 92, 0, 1, 5, light); arrow(43, 70, -1, 0, 5, light); arrow(87, 70, 1, 0, 5, light);

            dot(Brushes.Firebrick, 175, 72, 14); write("START", small, Brushes.White, 175, 72);
            dot(Brushes.SeaGreen, 238, 84, 13); write("B", bold, Brushes.White, 238, 84);
            dot(Brushes.RoyalBlue, 262, 108, 13); write("A", bold, Brushes.White, 262, 108);

            dot(soft, 290, 62, 30);
            for (int i = 6; i < 10; i++) dot(yellow, Spots[i].X, Spots[i].Y, 9);
            arrow(290, 46, 0, -1, 4, ink); arrow(290, 78, 0, 1, 4, ink); arrow(274, 62, -1, 0, 4, ink); arrow(306, 62, 1, 0, 4, ink);
            write("C", bold, ink, 290, 62);

            // analógico com a trava de oito lados
            dot(soft, 175, 135, 34);
            var gate = Enumerable.Range(0, 8).Select(i => new Point(175 + (int)Math.Round(21 * Math.Cos(i * Math.PI / 4)), 135 + (int)Math.Round(21 * Math.Sin(i * Math.PI / 4)))).ToArray();
            g.FillPolygon(dark, gate);
            dot(light, 175, 135, 13); g.DrawEllipse(edge, 168, 128, 14, 14);

            g.FillRectangle(dark, 160, 188, 30, 36); write("Z", bold, Brushes.White, 175, 206);
            write("L", bold, ink, 88, 16); write("R", bold, ink, 262, 16);
            if (index >= 0) g.DrawEllipse(mark, Spots[index].X - 13, Spots[index].Y - 13, 26, 26);
        }
    }
    void Begin(int i, bool sequence, bool add)
    {
        if (P.Device == -2 || P.Device >= 0 && joy == IntPtr.Zero) return;
        index = i; all = sequence; adding = add; armed = false; still = 0; rest = null;
        fields[i].Text = "...";
        info.Text = P.Device >= 0 ? L.T("Solte tudo no controle...") : L.T("Pressione uma tecla (Esc cancela)");
        art.Invalidate();
    }
    void Done(string value)
    {
        int i = index;
        if (adding)
        {
            var type = value.Split('(')[0] + "(";
            var kept = P.Binds[i].Replace(") ", ")\n").Split('\n').Where(x => x != "" && !x.StartsWith(type));
            value = string.Join(" ", kept.Concat(new[] { value }).ToArray());
        }
        P.Binds[i] = value;
        index = -1;
        Show_();
        if (all && i < 17) Begin(i + 1, true, false);
    }
    void Poll()
    {
        if (index < 0 || P.Device < 0) return;
        SDL_JoystickUpdate();
        string hit = null;
        for (int b = 0; b < SDL_JoystickNumButtons(joy); b++)
            if (SDL_JoystickGetButton(joy, b) != 0) hit = "button(" + b + ")";
        for (int h = 0; h < SDL_JoystickNumHats(joy); h++)
        {
            int v = SDL_JoystickGetHat(joy, h);
            string dir = v == 1 ? "Up" : v == 2 ? "Right" : v == 4 ? "Down" : v == 8 ? "Left" : null;
            if (dir != null) hit = "hat(" + h + " " + dir + ")";
        }
        var now = new int[SDL_JoystickNumAxes(joy)];
        for (int a = 0; a < now.Length; a++) now[a] = SDL_JoystickGetAxis(joy, a);
        if (!armed)
        {
            // espera o controle ficar parado por meio segundo
            bool same = rest != null && now.Zip(rest, (x, y) => Math.Abs(x - y) < 3000).All(x => x);
            still = hit == null && same ? still + 1 : 0;
            rest = now;
            if (still >= 15) { armed = true; info.Text = L.T("Agora: aperte o botão ou mova o analógico (Esc cancela)"); }
            return;
        }
        for (int a = 0; a < now.Length && hit == null; a++)
        {
            int d = now[a] - rest[a];
            if (Math.Abs(d) > 20000) hit = "axis(" + a + (d > 0 ? "+" : "-") + ")";
        }
        if (hit != null) Done(hit);
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (index < 0) return base.ProcessCmdKey(ref msg, keyData);
        var k = keyData & Keys.KeyCode;
        if (k == Keys.Escape) { index = -1; Show_(); }
        else if (P.Device == -1 && (msg.LParam.ToInt64() & 0x40000000) == 0)
        {
            int c = Code(k);
            if (c == 0) info.Text = L.T("Tecla reservada ou não suportada. Escolha outra.");
            else Done("key(" + c + ")");
        }
        return true;
    }
    static int Code(Keys k)
    {
        // P, M, F, G, números e F1–F12 são atalhos do emulador
        if (k >= Keys.A && k <= Keys.Z) return k == Keys.P || k == Keys.M || k == Keys.F || k == Keys.G ? 0 : 97 + (k - Keys.A);
        if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return 256 + (k - Keys.NumPad0);
        switch (k)
        {
            case Keys.Back: return 8;
            case Keys.Tab: return 9;
            case Keys.Return: return 13;
            case Keys.Space: return 32;
            case Keys.Oemcomma: return 44;
            case Keys.OemMinus: return 45;
            case Keys.OemPeriod: return 46;
            case Keys.Up: return 273;
            case Keys.Down: return 274;
            case Keys.Right: return 275;
            case Keys.Left: return 276;
            case Keys.Insert: return 277;
            case Keys.Home: return 278;
            case Keys.End: return 279;
            case Keys.PageUp: return 280;
            case Keys.PageDown: return 281;
            case Keys.ShiftKey: return GetKeyState(0xA1) < 0 ? 303 : 304;
            case Keys.ControlKey: return GetKeyState(0xA3) < 0 ? 305 : 306;
        }
        return 0;
    }
    static string KeyName(string code)
    {
        int c;
        int.TryParse(code, out c);
        if (c >= 97 && c <= 122) return ((char)(c - 32)).ToString();
        if (c >= 256 && c <= 265) return "Num " + (c - 256);
        var names = new Dictionary<int, string> { { 8, "Backspace" }, { 9, "Tab" }, { 13, "Enter" }, { 32, L.T("Espaço") }, { 44, L.T("Vírgula") }, { 45, L.T("Hífen") }, { 46, L.T("Ponto") },
            { 273, L.T("Seta cima") }, { 274, L.T("Seta baixo") }, { 275, L.T("Seta direita") }, { 276, L.T("Seta esquerda") }, { 277, "Insert" }, { 278, "Home" }, { 279, "End" },
            { 280, "Page Up" }, { 281, "Page Down" }, { 303, L.T("Shift direito") }, { 304, L.T("Shift esquerdo") }, { 305, L.T("Ctrl direito") }, { 306, L.T("Ctrl esquerdo") } };
        return names.ContainsKey(c) ? names[c] : "—";
    }
}

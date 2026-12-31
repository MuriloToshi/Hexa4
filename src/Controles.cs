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
    public int Device = -2, Dead = 12, Sens = 100, Pak; // Device: -2 automático, -1 teclado, 0+ controle
    public string Name = "";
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

    public static Profile Load(string dir)
    {
        var p = new Profile();
        if (!File.Exists(FileIn(dir))) return p;
        try { return Parse(File.ReadAllLines(FileIn(dir))); }
        catch (IOException) { return p; }
        catch (UnauthorizedAccessException) { return p; }
        catch (FormatException) { return new Profile(); }   // arquivo danificado: volta ao padrão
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
            int.TryParse(h[2], out x.Dead); int.TryParse(h[3], out x.Sens); int.TryParse(h[4], out x.Pak);
            x.Keys = v[i * 3 + 1].Split('|');
            x.Pad = v[i * 3 + 2].Split('|');
            if (x.Keys.Length != 18 || x.Pad.Length != 18 || x.Keys.Concat(x.Pad).Any(b => b.Count(c => c == '(') != b.Count(c => c == ')')))
                throw new FormatException();
        }
        return p;
    }
    public void Save(string dir)
    {
        Saves.Write(FileIn(dir), Players.SelectMany(x => new[] {
            string.Join("|", new[] { x.Device.ToString(), x.Name, x.Dead.ToString(), x.Sens.ToString(), x.Pak.ToString() }),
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
            if (Broken(b[16], b[17]) || Broken(b[14], b[15])) r.Add("Jogador " + (n + 1));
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
            Action<string, object> set = (k, v) => a.Add("--set \"Input-SDL-Control" + (n + 1) + "[" + k + "]=" + v + "\"");
            if (p.Device == -2) { set("mode", 2); continue; }
            var b = p.Binds;
            // controle escolhido sem nenhum botão: mapeamento automático nesse controle (modo 1)
            if (p.Device >= 0 && b.All(x => x == ""))
            {
                set("version", "2.0"); set("mode", 1); set("device", p.Device);
                set("name", p.Name.Replace("\"", "").Replace("\\", ""));
                set("plugin", p.Pak == 1 ? 5 : p.Pak == 2 ? 1 : 2);
                continue;
            }
            int dead = 32768 * p.Dead / 100, peak = Math.Min(65535, 3276800 / Math.Max(50, p.Sens));
            set("version", "2.0"); set("mode", 0); set("device", p.Device);
            set("name", p.Device < 0 ? "Keyboard" : p.Name.Replace("\"", "").Replace("\\", ""));
            set("plugged", "True"); set("mouse", "False");
            set("plugin", p.Pak == 1 ? 5 : p.Pak == 2 ? 1 : 2);
            set("AnalogDeadzone", dead + "," + dead); set("AnalogPeak", peak + "," + peak);
            for (int i = 0; i < 14; i++) set(Ids[i], b[i] == "" ? "key(0)" : b[i]);
            set("X Axis", Axis(b[16], b[17])); set("Y Axis", Axis(b[14], b[15]));
        }
        return string.Join(" ", a.ToArray());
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
    readonly ComboBox devices = Box(312, 74, 274), pak = Box(32, 74, 180);
    readonly List<int> deviceIds = new List<int>();
    readonly TrackBar dead = Bar(793, 74, 0, 50), sens = Bar(42, 450, 50, 150);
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
    static readonly string[] Titles = { "Acessório", "Controle", "", "Direcional digital", "Analógico", "", "Botões C", "" };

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

    static ComboBox Box(int x, int y, int w) { return new ComboBox { Left = x, Top = y, Width = w, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Field, ForeColor = Dark.Fg, FlatStyle = FlatStyle.Flat }; }
    static TrackBar Bar(int x, int y, int min, int max) { return new TrackBar { Left = x, Top = y, Width = 170, Minimum = min, Maximum = max, TickStyle = TickStyle.None, AutoSize = false, Height = 30 }; }
    static Label Lbl(string t, int x, int y, int w) { return new Label { Text = t, Left = x, Top = y, Width = w, Height = 20 }; }
    Button Btn(string text, int x, int y, int w, Action act)
    {
        var b = new Button { Text = text, Left = x, Top = y, Width = w, Height = 26, FlatStyle = FlatStyle.Flat, BackColor = Field, AutoEllipsis = true };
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
        Text = "Controles";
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
            tabs[i] = Btn("Jogador " + (i + 1), 12 + i * 92, 8, 88, () => { current = n; index = -1; Scan(); });
        }
        int[] left = { 10, 11, 12, 13, 14, 15, 16, 17 };
        string[] dirs = { "Cima", "Baixo", "Esq.", "Dir." };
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

        pak.Items.AddRange(new object[] { "Memory Pak", "Rumble Pak", "Sem acessório" });
        pak.SelectedIndexChanged += (s, e) => { if (!loading) P.Pak = pak.SelectedIndex; };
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
        deadText.TextAlign = sensText.TextAlign = ContentAlignment.TopCenter;
        Btn("Atualizar", 596, 72, 90, () => { index = -1; SDL_Quit(); Scan(); });
        editors.Add(Btn("Configurar tudo", 758, 362, 230, () => Begin(0, true, false)));
        editors.Add(Btn("Restaurar / limpar", 758, 394, 230, () =>
        {
            index = -1;
            if (P.Device == -1) P.Keys = new Player().Keys; else P.Pad = new Player().Pad;
            Show_();
        }));
        Btn("OK", 802, 518, 90, () =>
        {
            var broken = profile.BrokenSticks();
            if (broken.Length > 0 && MessageBox.Show(this, "Analógico incompleto: " + string.Join(", ", broken) +
                ".\nAs duas direções de cada eixo precisam ser do mesmo tipo (duas teclas, dois botões ou dois eixos). Do contrário, o eixo não funciona.\n\nSalvar mesmo assim?",
                "Hexa4", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            profile.Save(dataDir); Close();
        });
        CancelButton = Btn("Cancelar", 898, 518, 90, Close);
        timer.Tick += (s, e) => Poll();
        timer.Start();
        FormClosed += (s, e) => { timer.Dispose(); SDL_Quit(); };
        Scale(new SizeF(App.Zoom, App.Zoom));
        Scan();
    }

    void Scan()
    {
        SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");
        SDL_Init(0x200);
        loading = true;
        devices.Items.Clear(); deviceIds.Clear();
        devices.Items.Add("Automático"); deviceIds.Add(-2);
        devices.Items.Add("Teclado"); deviceIds.Add(-1);
        for (int i = 0; i < SDL_NumJoysticks(); i++)
        {
            var j = SDL_JoystickOpen(i);
            devices.Items.Add(Marshal.PtrToStringAnsi(SDL_JoystickName(j)) + " (" + i + ")"); deviceIds.Add(i);
        }
        if (!deviceIds.Contains(P.Device)) { devices.Items.Add(P.Name + " (desconectado)"); deviceIds.Add(P.Device); }
        devices.SelectedIndex = deviceIds.IndexOf(P.Device);
        pak.SelectedIndex = Math.Max(0, Math.Min(2, P.Pak));
        dead.Value = Math.Max(0, Math.Min(50, P.Dead));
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
        deadText.Text = "Zona morta: " + P.Dead + "%";
        sensText.Text = "Sensibilidade: " + P.Sens + "%";
        info.Text = P.Device == -2 ? "Automático: escolha um controle ou o teclado para personalizar." : P.Device >= 0 && P.Pad.All(b => b == "") ? "Sem botões definidos: será usado o mapeamento automático."
            : "Clique em um campo ou no desenho. + adiciona um segundo atalho.";
        art.Invalidate();
    }
    static string Nice(string spec)
    {
        var p = spec.TrimEnd(')').Split('(');
        if (p.Length < 2) return "";
        if (p[0] == "key") return KeyName(p[1]);
        if (p[0] == "button") return "Botão " + p[1];
        if (p[0] == "axis") return "Eixo " + p[1];
        return "Cruz " + p[1].Replace("0 ", "").Replace("Up", "cima").Replace("Down", "baixo").Replace("Left", "esq.").Replace("Right", "dir.");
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
        info.Text = P.Device >= 0 ? "Solte tudo no controle..." : "Pressione uma tecla (Esc cancela)";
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
            if (still >= 15) { armed = true; info.Text = "Agora: aperte o botão ou mova o analógico (Esc cancela)"; }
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
            if (c == 0) info.Text = "Tecla reservada ou não suportada. Escolha outra.";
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
        var names = new Dictionary<int, string> { { 8, "Backspace" }, { 9, "Tab" }, { 13, "Enter" }, { 32, "Espaço" }, { 44, "Vírgula" }, { 45, "Hífen" }, { 46, "Ponto" },
            { 273, "Seta cima" }, { 274, "Seta baixo" }, { 275, "Seta direita" }, { 276, "Seta esquerda" }, { 277, "Insert" }, { 278, "Home" }, { 279, "End" },
            { 280, "Page Up" }, { 281, "Page Down" }, { 303, "Shift direito" }, { 304, "Shift esquerdo" }, { 305, "Ctrl direito" }, { 306, "Ctrl esquerdo" } };
        return names.ContainsKey(c) ? names[c] : "—";
    }
}

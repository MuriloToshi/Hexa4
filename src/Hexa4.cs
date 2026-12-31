// Hexa4 — interface para o Mupen64Plus (Windows, .NET Framework 4)
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows.Forms;

class Game
{
    public string Path, Code = "—", Region = "—", Crc = "";
    public long Size, Seconds, Last;
    public bool Fav;
}

class Dark : ToolStripProfessionalRenderer
{
    public static bool On;
    public static Color Bg, Alt, Fg, Soft, Field, Card, Line;
    public static Color Hi = Color.FromArgb(10, 100, 220);
    public static readonly Color Yellow = Color.FromArgb(240, 180, 0), Red = Color.FromArgb(235, 60, 50);
    [System.Runtime.InteropServices.DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
    // chamar antes de criar qualquer janela
    public static void Use(bool dark)
    {
        On = dark;
        Bg = dark ? Color.FromArgb(30, 31, 36) : Color.FromArgb(246, 246, 248);
        Alt = dark ? Color.FromArgb(39, 41, 47) : Color.FromArgb(236, 237, 241);
        Fg = dark ? Color.FromArgb(232, 233, 237) : Color.FromArgb(30, 30, 34);
        Soft = dark ? Color.FromArgb(45, 68, 105) : Color.FromArgb(206, 224, 250);
        Field = dark ? Color.FromArgb(48, 50, 57) : Color.White;
        Card = dark ? Color.FromArgb(40, 42, 49) : Color.FromArgb(234, 235, 240);
        Line = dark ? Color.FromArgb(70, 73, 82) : Color.FromArgb(205, 207, 214);
    }
    // cores e barra de título de uma janela
    public static void Apply(Form f)
    {
        f.BackColor = Bg; f.ForeColor = Fg;
        if (!On) return;
        f.HandleCreated += (s, e) => TitleBar(f.Handle);
        if (f.IsHandleCreated) TitleBar(f.Handle);
    }
    static void TitleBar(IntPtr window) { int yes = 1; DwmSetWindowAttribute(window, 20, ref yes, 4); }
    static void Paint(ToolStripItemRenderEventArgs e) { var on = e.Item is ToolStripButton && ((ToolStripButton)e.Item).Checked;
        using (var b = new SolidBrush(e.ToolStrip.Name == "side" ? (on || e.Item.Selected && e.Item.Enabled ? Pal.SideHover : Pal.Side)
            : on || e.Item.Selected && e.Item.Enabled ? Soft : e.Item.IsOnDropDown ? Alt : Bg)) e.Graphics.FillRectangle(b, new Rectangle(Point.Empty, e.Item.Size));
        if (on && e.ToolStrip.Name == "side") using (var p = new Pen(Yellow, 2)) e.Graphics.DrawRectangle(p, 1, 1, e.Item.Width - 3, e.Item.Height - 3); }
    static readonly Color StatusBg = Color.FromArgb(24, 25, 29), StatusFg = Color.FromArgb(180, 183, 192);
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { e.Graphics.Clear(e.ToolStrip.Name == "side" ? Pal.Side : e.ToolStrip is StatusStrip && On ? StatusBg : e.ToolStrip.IsDropDown ? Alt : Bg); }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        if (e.ToolStrip.IsDropDown) using (var p = new Pen(Line)) e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
    }
    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) { Paint(e); }
    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e) { Paint(e); }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = e.ToolStrip != null && e.ToolStrip.Name == "side" ? (e.Item.Enabled || !Pal.Colored ? Pal.SideText : Color.FromArgb(160, 170, 190))
            : !e.Item.Enabled ? Color.Gray : e.ToolStrip is StatusStrip && On ? StatusFg : Fg; base.OnRenderItemText(e); }
}

class App : Form
{
    // 1 = escala de 100% do Windows, 1.5 = 150%
    public static float Zoom = 1;
    public static int Px(int v) { return (int)Math.Round(v * Zoom); }
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool SetProcessDPIAware();

    [System.Runtime.InteropServices.DllImport("user32")] static extern IntPtr SendMessage(IntPtr window, int message, IntPtr w, IntPtr l);

    readonly string baseDir, dataDir, engineDir;
    readonly List<Game> games = new List<Game>();
    readonly DataGridView grid = new DataGridView();
    readonly ToolStripTextBox search = new ToolStripTextBox();
    readonly ToolStripStatusLabel status = new ToolStripStatusLabel();
    ToolStripButton playButton, stopButton;
    Process engine;
    ToolStripButton lightButton, viewButton;
    readonly ListView covers = new ListView();
    readonly Panel coversHost = new Panel();
    ListViewItem hovered;
    readonly BackgroundWorker scanner = new BackgroundWorker();
    readonly Queue<string> folders = new Queue<string>();
    DateTime? escSince;
    bool showCovers;

    // preferências
    string resolution = "1280x960", video = "GLideN64";   // sem a DLL, Start usa o glide64mk2
    bool fullscreen = true, smooth = true, vsync = true, fps, sharp, crt;
    Tube tube;
    int aspect, volume = 80;   // 80 é o padrão do plugin de áudio
    static readonly string[] Aspects = { "4:3 (original)", "16:9 (panorâmico)", "Esticar" };
    readonly List<string> missing = new List<string>();
    Game playing;
    DateTime playStart;
    bool loadPending;          // L.T("Continuar") ainda não carregou o ponto
    DateTime? windowSince;

    static readonly string[] Ext = { ".z64", ".n64", ".v64", ".zip" };

    App(string shortcutRom)
    {
        baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
        dataDir = Path.Combine(baseDir, "dados");
        engineDir = Path.Combine(baseDir, "motor");
        Directory.CreateDirectory(Path.Combine(dataDir, "saves"));
        LoadSettings();

        Text = "Hexa4";
        var appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ((Form)this).Icon = appIcon;
        Size = new Size(Px(1080), Px(640));
        MinimumSize = new Size(Px(640), Px(500));
        StartPosition = FormStartPosition.CenterScreen;
        Font = UiFont(9.75f);
        Dark.Apply(this);
        AllowDrop = true;
        KeyPreview = true;

        // lista
        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToResizeRows = false;
        grid.RowHeadersVisible = false;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.BackgroundColor = Dark.Bg;
        grid.DefaultCellStyle.BackColor = Dark.Bg;
        grid.DefaultCellStyle.ForeColor = Dark.Fg;
        grid.DefaultCellStyle.SelectionBackColor = Dark.Hi;
        grid.DefaultCellStyle.SelectionForeColor = Color.White;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Dark.Alt;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Dark.Fg;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.None;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Dark.Alt;
        grid.RowTemplate.Height = Px(30);
        grid.ColumnHeadersHeight = Px(30);
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.Columns.Add("title", L.T("Título"));
        grid.Columns.Add("code", L.T("Código"));
        grid.Columns.Add("region", L.T("Região"));
        grid.Columns.Add("size", L.T("Tamanho"));
        grid.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        grid.Columns[1].Width = Px(90);
        grid.Columns[2].Width = Px(90);
        grid.Columns[3].Width = Px(100);
        grid.Columns[3].ValueType = typeof(double);
        grid.Columns[3].DefaultCellStyle.Format = "0.0' MB'";
        grid.Columns.Add("played", L.T("Jogado"));
        grid.Columns.Add("last", L.T("Último"));
        grid.Columns[4].Width = Px(80);
        grid.Columns[4].ValueType = typeof(double);
        grid.Columns[4].DefaultCellStyle.Format = "0.0' h'";
        grid.Columns[5].Width = Px(100);
        grid.Columns[5].ValueType = typeof(DateTime);
        grid.Columns[5].DefaultCellStyle.Format = "d";
        var context = new ContextMenuStrip();
        context.Items.AddRange(new ToolStripItem[] { Item(L.T("Jogar"), Play), Item(L.T("Continuar save"), Resume), Item(L.T("Cheats…"), CheatsDialog), Item(L.T("Trocar capa…"), ChooseCover), Item(L.T("Baixar capas que faltam"), DownloadCovers), Item(L.T("Este jogo: sempre em modo PC fraco"), () => SetGameMode("leve")), Item(L.T("Este jogo: sempre em modo normal"), () => SetGameMode("normal")), Item(L.T("Este jogo: seguir o botão PC fraco"), () => SetGameMode(null)), Item(L.T("Favoritar / desfavoritar"), ToggleFav), Item(L.T("Criar atalho na área de trabalho"), CreateShortcut), Item(L.T("Abrir pasta da ROM"), ShowInFolder), Item(L.T("Remover da lista"), RemoveSelected), new ToolStripSeparator(), Item(L.T("Propriedades…"), Properties) });
        grid.ContextMenuStrip = context;
        grid.CellMouseDown += (s, e) => { if (e.Button == MouseButtons.Right && e.RowIndex >= 0) grid.CurrentCell = grid.Rows[e.RowIndex].Cells[0]; };
        grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Play(); };
        grid.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.Handled = true; Play(); }
            if (e.KeyCode == Keys.Delete) RemoveSelected();
        };
        Controls.Add(grid);

        // grade de capas
        covers.Dock = DockStyle.Fill;
        covers.View = View.Tile;
        covers.OwnerDraw = true;
        covers.TileSize = new Size(Covers.Width + Px(16), Covers.Height + Px(34));
        covers.DrawItem += DrawCover;
        covers.SizeChanged += (s, e) => FitCovers();
        covers.MultiSelect = false;
        covers.HideSelection = false;
        covers.BorderStyle = BorderStyle.None;
        covers.BackColor = Dark.Bg;
        covers.ForeColor = Dark.Fg;
        covers.ContextMenuStrip = context;
        covers.ItemActivate += (s, e) => Play();
        // clicar no fundo desmarcava o jogo: devolve a marca ao último escolhido
        Game picked = null;
        covers.SelectedIndexChanged += (s, e) =>
        {
            if (covers.SelectedItems.Count > 0) { picked = covers.SelectedItems[0].Tag as Game; return; }
            if (!IsHandleCreated) return;
            BeginInvoke((Action)(() =>
            {
                if (covers.SelectedItems.Count > 0 || covers.Items.Count == 0) return;
                var back = covers.Items.Cast<ListViewItem>().FirstOrDefault(it => it.Tag == picked) ?? covers.Items[0];
                back.Selected = true;
            }));
        };
        covers.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete) RemoveSelected(); };
        showCovers = !File.Exists(ViewFile);
        covers.Visible = showCovers;
        grid.Visible = !showCovers;
        // margem da grade (o ListView não tem padding próprio)
        coversHost.Dock = DockStyle.Fill;
        coversHost.BackColor = Dark.Bg;
        coversHost.Padding = new Padding(Px(18), Px(16), 0, 0);
        coversHost.Visible = showCovers;
        coversHost.Controls.Add(covers);
        Controls.Add(coversHost);
        // sem buffer duplo a capa pisca na troca do destaque
        typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(covers, true, null);
        covers.MouseMove += (s, e) => Hover(covers.GetItemAt(e.X, e.Y));
        covers.MouseLeave += (s, e) => Hover(null);

        scanner.DoWork += (s, e) => e.Result = Scan((string)e.Argument);
        scanner.RunWorkerCompleted += ScanDone;

        // barra de ícones
        var bar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, ImageScalingSize = new Size(Px(32), Px(32)), Padding = new Padding(Px(6), Px(4), Px(6), Px(4)) };
        // botões na lateral; busca e grade/lista ficam na faixa de cima
        var side = new ToolStrip { Name = "side", Dock = DockStyle.Left, LayoutStyle = ToolStripLayoutStyle.VerticalStackWithOverflow, GripStyle = ToolStripGripStyle.Hidden,
            ImageScalingSize = new Size(Px(32), Px(32)), AutoSize = false, Width = Px(142), Padding = new Padding(Px(6), Px(8), Px(6), 0) };
        side.Items.Add(Tool(L.T("Abrir"), "open", OpenFiles));
        playButton = Tool(L.T("Jogar"), "play", Play);
        stopButton = Tool(L.T("Parar"), "stop", Stop);
        side.Items.Add(playButton);
        side.Items.Add(stopButton);
        side.Items.Add(Tool(L.T("Continuar"), "resume", Resume));
        side.Items.Add(Tool(L.T("Capas"), "covers", ToggleView));
        side.Items.Add(Tool("Saves", "saves", SavesDialog));
        side.Items.Add(new ToolStripSeparator());
        lightButton = Tool(L.T("PC fraco"), "light", ToggleLight);
        lightButton.Checked = File.Exists(LightFile);
        ShowLight();
        lightButton.ToolTipText = "Ajustes leves: vídeo Rice, 640x480 e pulo de quadros";
        side.Items.Add(lightButton);
        side.Items.Add(Tool(L.T("Gráficos"), "gfx", GraphicsDialog));
        side.Items.Add(Tool(L.T("Controles"), "pad", ControlsDialog));
        viewButton = new ToolStripButton(showCovers ? L.T("☰ Lista") : L.T("▦ Grade"), null, (s, e) => ToggleView());
        viewButton.Alignment = ToolStripItemAlignment.Right;
        viewButton.ToolTipText = L.T("Alternar entre capas e lista");
        bar.Items.Add(viewButton);
        search.Alignment = ToolStripItemAlignment.Right;
        search.BorderStyle = BorderStyle.None;   // a borda do Windows era coberta pela lupa e pela dica
        search.Margin = new Padding(Px(10), Px(8), Px(14), Px(8));
        Shown += (s, e) => bar.Invalidate(true);   // a caixa muda de lugar depois da primeira pintura
        bar.Paint += (s, e) =>
        {
            if (search.TextBox.Width < Px(20)) return;   // ainda sem tamanho
            var box = Rectangle.Inflate(search.TextBox.Bounds, Px(6), Px(5));
            using (var fill = new SolidBrush(Dark.Field)) e.Graphics.FillRectangle(fill, box);
            using (var line = new Pen(Dark.Line)) e.Graphics.DrawRectangle(line, box);
        };
        search.AutoSize = false;
        search.Width = Px(180);
        search.ToolTipText = L.T("Buscar jogo");
        search.TextChanged += (s, e) => Fill();
        search.BackColor = Dark.Field;
        search.ForeColor = Dark.Fg;
        search.KeyDown += (s, e) => { if (e.KeyCode != Keys.Enter || grid.Rows.Count == 0) return;
            e.SuppressKeyPress = true;
            if (showCovers && covers.Items.Count > 0) covers.Items[0].Selected = true;
            Play(); };
        bar.Items.Add(search);
        // dica própria: a do Windows não deixa escolher a cor
        var hint = new Label { Text = L.T("Buscar jogo…"), AutoSize = true, Left = Px(20), Top = 0, Cursor = Cursors.IBeam, BackColor = Dark.Field,
            ForeColor = Dark.On ? Color.FromArgb(172, 176, 188) : Color.FromArgb(105, 108, 118) };
        hint.Click += (s, e) => search.TextBox.Focus();
        search.TextBox.Controls.Add(hint);
        var lens = new Panel { Dock = DockStyle.Left, Width = Px(18), BackColor = Dark.Field, Cursor = Cursors.IBeam };
        lens.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int top = (lens.Height - Px(12)) / 2;
            using (var p = new Pen(hint.ForeColor, Px(1) + 0.5f))
            {
                e.Graphics.DrawEllipse(p, Px(4), top, Px(8), Px(8));
                e.Graphics.DrawLine(p, Px(11), top + Px(7), Px(15), top + Px(11));
            }
        };
        lens.Click += (s, e) => search.TextBox.Focus();
        search.TextBox.Controls.Add(lens);
        var clear = new Label { Text = "×", Dock = DockStyle.Right, Width = Px(18), TextAlign = ContentAlignment.MiddleCenter, Visible = false,
            Cursor = Cursors.Hand, BackColor = Dark.Field, ForeColor = hint.ForeColor };
        clear.Click += (s, e) => { search.Text = ""; search.TextBox.Focus(); };
        search.TextBox.Controls.Add(clear);
        // o texto digitado não passa por baixo da lupa nem do ×
        Shown += (s, e) => SendMessage(search.TextBox.Handle, 0xD3, (IntPtr)3, (IntPtr)(Px(18) | Px(18) << 16));
        search.TextChanged += (s, e) => { hint.Visible = search.Text.Length == 0; clear.Visible = search.Text.Length > 0; };
        Controls.Add(bar);

        Controls.Add(new Panel { Dock = DockStyle.Left, Width = Px(1), BackColor = Pal.Detail });
        Controls.Add(side);

        // menus
        var menu = new MenuStrip();
        menu.Items.Add(Menu(L.T("&Arquivo"),
            Item(L.T("Abrir jogo…"), OpenFiles, Keys.Control | Keys.O),
            Item(L.T("Adicionar pasta…"), OpenFolder),
            Item(L.T("Baixar capas que faltam"), DownloadCovers),
            Item(L.T("Favoritar / desfavoritar"), ToggleFav, Keys.Control | Keys.D),
            Item(L.T("Remover da lista"), RemoveSelected),
            Item(L.T("Abrir pasta de saves"), () => Process.Start(Path.Combine(dataDir, "saves"))),
            Item(L.T("Sair"), Close)));
        menu.Items.Add(Menu(L.T("&Emulação"), Item(L.T("Jogar"), Play), Item(L.T("Continuar de onde parou"), Resume), Item(L.T("Parar"), Stop), Item(L.T("Cheats…"), CheatsDialog), Item(L.T("Criar atalho na área de trabalho"), CreateShortcut)));
        var darkItem = Item(L.T("Modo escuro"), ToggleDark);
        darkItem.Checked = Dark.On;
        menu.Items.Add(Menu(L.T("&Opções"), Item(L.T("Gráficos…"), GraphicsDialog), Item(L.T("Controles…"), ControlsDialog), darkItem));
        var languages = Menu("Idioma / Language");
        for (int i = 0; i < L.Names.Length; i++)
        {
            int id = i;
            var choice = Item(L.Names[i], () => ChangeLanguage(id));
            choice.Checked = L.Id == id;
            languages.DropDownItems.Add(choice);
        }
        ((ToolStripMenuItem)menu.Items[2]).DropDownItems.Add(languages);
        var palettes = Menu(L.T("Paleta de cores"));
        for (int i = 0; i < Pal.Names.Length; i++)
        {
            int id = i;
            var choice = Item(L.T(Pal.Names[i]), () => ChangePalette(id));
            choice.Checked = Pal.Id == id;
            palettes.DropDownItems.Add(choice);
        }
        ((ToolStripMenuItem)menu.Items[2]).DropDownItems.Add(palettes);
        menu.Items.Add(Menu(L.T("Aj&uda"), Item(L.T("Sobre"), () => MessageBox.Show(this,
            "Hexa4 — emulador de Nintendo 64\nMotor: Mupen64Plus (GPL). Licenças na pasta motor\\doc.\n\nO Hexa4 é apenas um emulador: não fornece ROMs nem jogos.\nUse cópias que você tem o direito de usar.\nProjeto sem vínculo com a Nintendo.", L.T("Sobre")))));
        MainMenuStrip = menu;
        Controls.Add(menu);

        var statusBar = new StatusStrip();
        statusBar.Renderer = new Dark();   // o StatusStrip não segue o tema sozinho
        if (Dark.On) statusBar.BackColor = Color.FromArgb(24, 25, 29);
        statusBar.Items.Add(status);
        bar.Font = side.Font = menu.Font = statusBar.Font = Font;   // as barras não herdam a fonte
        Controls.Add(statusBar);

        DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
        DragDrop += (s, e) =>
        {
            foreach (var p in (string[])e.Data.GetData(DataFormats.FileDrop))
                if (Directory.Exists(p)) AddFolder(p); else Add(p);
            SaveLibrary(); Fill(); DownloadCovers();
        };
        FormClosing += (s, e) => { Stop(); CheckEngine(); };

        var timer = new Timer { Interval = 500 };
        timer.Tick += (s, e) => CheckEngine();
        timer.Start();
        var escape = new Timer { Interval = 50 };
        escape.Tick += (s, e) => { CheckResume(); CheckEscape(); CheckTube(); };
        escape.Start();

        LoadLibrary();
        Fill();
        Shown += (s, e) => DownloadCovers();
        Shown += (s, e) => FocusGames();   // setas e Enter funcionam desde a abertura
        if (shortcutRom != null) Shown += (s, e) => OpenFromShortcut(shortcutRom);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F)) { search.TextBox.Focus(); search.TextBox.SelectAll(); return true; }
        // da busca, seta para baixo (ou Esc) volta para os jogos
        if (search.TextBox.Focused && (keyData == Keys.Down || keyData == Keys.Escape))
        {
            if (keyData == Keys.Escape) search.Text = "";
            FocusGames();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }
    void FocusGames()
    {
        if (!showCovers) { grid.Focus(); return; }
        covers.Focus();
        if (covers.SelectedItems.Count > 0) covers.SelectedItems[0].Focused = true;
    }

    /* ---------- menus e ícones ---------- */
    // Inter se estiver instalada; senão a Segoe UI nova do Windows 11; senão a Segoe UI
    static Font UiFont(float size)
    {
        foreach (var name in new[] { "Inter", "Segoe UI Variable Text" })
        {
            var font = new Font(name, size);
            if (font.Name == name) return font;
            font.Dispose();
        }
        return new Font("Segoe UI", size);
    }
    static ToolStripMenuItem Menu(string text, params ToolStripItem[] items)
    {
        var m = new ToolStripMenuItem(text);
        m.DropDownItems.AddRange(items);
        return m;
    }
    static ToolStripMenuItem Item(string text, Action act, Keys keys = Keys.None)
    {
        var i = new ToolStripMenuItem(text, null, (s, e) => act());
        if (keys != Keys.None) i.ShortcutKeys = keys;
        return i;
    }
    static ToolStripButton Tool(string text, string icon, Action act)
    {
        var b = new ToolStripButton(text, Glyph(icon), (s, e) => act());
        b.TextImageRelation = TextImageRelation.ImageBeforeText;
        b.ImageAlign = b.TextAlign = ContentAlignment.MiddleLeft;
        b.AutoSize = false;
        b.Size = new Size(Px(128), Px(42));
        return b;
    }
    // quadro arredondado colorido com o símbolo em branco
    static Bitmap Glyph(string name)
    {
        // Parar em vermelho; na paleta Grafite o Jogar é o único destacado
        bool red = name == "stop" && Pal.Id == 0;
        var color = red ? Dark.Red : name == "play" && !Pal.Colored ? Dark.Hi : Pal.Tile;
        var ink = red ? Color.White : Pal.Symbol;
        var bmp = new Bitmap(Px(32), Px(32));
        using (var g = Graphics.FromImage(bmp))
        using (var tile = Mapping.Round(new Rectangle(1, 1, 30, 30), 8))
        using (var back = new LinearGradientBrush(new Rectangle(0, 0, 32, 32), ControlPaint.Light(color, 0.5f), color, 90f))
        using (var hole = new SolidBrush(color))
        using (var w = new SolidBrush(ink))
        using (var p = new Pen(ink, 2))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(Zoom, Zoom);   // desenha já no tamanho final, sem ampliar depois
            g.FillPath(back, tile);
            if (name == "open") { g.FillRectangle(w, 7, 9, 8, 4); g.FillRectangle(w, 7, 12, 18, 12); g.FillRectangle(hole, 7, 14, 18, 1); }
            if (name == "play") g.FillPolygon(w, new[] { new Point(11, 8), new Point(25, 16), new Point(11, 24) });
            if (name == "stop") g.FillRectangle(w, 10, 10, 12, 12);
            if (name == "resume") { g.FillRectangle(w, 8, 9, 3, 14); g.FillPolygon(w, new[] { new Point(14, 9), new Point(25, 16), new Point(14, 23) }); }
            if (name == "covers") for (int x = 0; x < 2; x++) for (int y = 0; y < 2; y++) g.FillRectangle(w, 8 + x * 9, 8 + y * 9, 7, 7);
            if (name == "light") g.FillPolygon(w, new[] { new Point(18, 5), new Point(9, 18), new Point(15, 18), new Point(13, 27), new Point(23, 13), new Point(17, 13) });
            if (name == "saves") { g.FillRectangle(w, 8, 8, 16, 16); g.FillRectangle(hole, 11, 8, 10, 6); g.FillRectangle(hole, 11, 17, 10, 7); g.FillRectangle(w, 13, 19, 6, 2); }
            if (name == "gfx") { g.DrawRectangle(p, 7, 8, 18, 12); g.FillRectangle(w, 14, 21, 4, 3); g.FillRectangle(w, 11, 23, 10, 2); }
            if (name == "pad")
            {
                g.FillEllipse(w, 4, 11, 12, 12); g.FillEllipse(w, 16, 11, 12, 12); g.FillRectangle(w, 10, 11, 12, 8);
                g.FillRectangle(hole, 8, 16, 6, 2); g.FillRectangle(hole, 10, 14, 2, 6);
                g.FillEllipse(hole, 19, 14, 3, 3); g.FillEllipse(hole, 22, 17, 3, 3);
            }
        }
        return bmp;
    }

    /* ---------- biblioteca ---------- */
    static ZipArchiveEntry RomEntry(ZipArchive z)
    {
        return z.Entries.FirstOrDefault(e => Ext.Take(3).Contains(Path.GetExtension(e.Name).ToLowerInvariant()));
    }
    static bool ReadHeader(Stream s, byte[] b)
    {
        int n = 0, r;
        while (n < b.Length && (r = s.Read(b, n, b.Length - n)) > 0) n += r;
        return n == b.Length;
    }
    static Game Read(string path)
    {
        var game = new Game { Path = path, Size = new FileInfo(path).Length };
        var b = new byte[64];
        if (path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            using (var z = ZipFile.OpenRead(path))
            {
                var entry = RomEntry(z);
                if (entry == null) throw new InvalidDataException("O .zip não contém um jogo de N64.");
                using (var s = entry.Open()) if (!ReadHeader(s, b)) return game;
            }
        }
        else using (var s = File.OpenRead(path)) if (!ReadHeader(s, b)) return game;
        if (b[0] == 0x37) for (int i = 0; i < 64; i += 2) { var t = b[i]; b[i] = b[i + 1]; b[i + 1] = t; }
        else if (b[0] == 0x40) for (int i = 0; i < 64; i += 4) Array.Reverse((Array)b, i, 4);
        if (b[0] != 0x80) return game;
        game.Crc = BitConverter.ToString(b, 16, 4).Replace("-", "") + "-" + BitConverter.ToString(b, 20, 4).Replace("-", "") + "-C:" + b[62].ToString("X");
        var code = new string(Encoding.ASCII.GetString(b, 59, 4).Where(char.IsLetterOrDigit).ToArray());
        if (code.Length > 0) game.Code = code;
        switch ((char)b[62])
        {
            case 'E': game.Region = "EUA"; break;
            case 'J': game.Region = "Japão"; break;
            case 'P': game.Region = "Europa"; break;
            case 'B': game.Region = "Brasil"; break;
            case 'U': game.Region = "Austrália"; break;
        }
        return game;
    }
    bool Add(string path)
    {
        if (!Ext.Contains(Path.GetExtension(path).ToLowerInvariant())) return false;
        if (games.Any(g => g.Path.Equals(path, StringComparison.OrdinalIgnoreCase))) return true;
        try { var game = Read(path); Recover(game); games.Add(game); return true; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (InvalidDataException) { return false; }
    }
    static void ApplyRecord(Game game, string[] f)
    {
        if (f.Length < 4) return;
        game.Fav = f[1] == "1";
        long.TryParse(f[2], out game.Seconds);
        long.TryParse(f[3], out game.Last);
        if (game.Last < 0 || game.Last > DateTime.MaxValue.Ticks) game.Last = 0;
    }
    // jogo que estava ausente e voltou: recupera favorito, tempo e última partida
    void Recover(Game game)
    {
        int i = missing.FindIndex(m => m.Split('\t')[0].Equals(game.Path, StringComparison.OrdinalIgnoreCase));
        if (i < 0) return;
        ApplyRecord(game, missing[i].Split('\t'));
        missing.RemoveAt(i);
    }
    void AddFolder(string dir)
    {
        folders.Enqueue(dir);
        NextFolder();
    }
    void NextFolder()
    {
        if (scanner.IsBusy || folders.Count == 0) return;
        status.Text = L.T("Procurando jogos…");
        scanner.RunWorkerAsync(folders.Dequeue());
    }
    // roda fora da janela principal para ela não congelar
    static List<Game> Scan(string root)
    {
        var found = new List<Game>();
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var dir = pending.Pop();
            try
            {
                foreach (var f in Directory.GetFiles(dir))
                {
                    if (!Ext.Contains(Path.GetExtension(f).ToLowerInvariant())) continue;
                    try { found.Add(Read(f)); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    catch (InvalidDataException) { }
                }
                foreach (var d in Directory.GetDirectories(dir)) pending.Push(d);
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }
        return found;
    }
    void ScanDone(object sender, RunWorkerCompletedEventArgs e)
    {
        if (IsDisposed) return;
        if (e.Error == null)
            foreach (var g in (List<Game>)e.Result)
                if (!games.Any(x => x.Path.Equals(g.Path, StringComparison.OrdinalIgnoreCase))) { Recover(g); games.Add(g); }
        SaveLibrary(); Fill(); NextFolder(); DownloadCovers();
    }
    string LibraryFile { get { return Path.Combine(dataDir, "biblioteca.txt"); } }
    void LoadLibrary()
    {
        var file = File.Exists(LibraryFile) ? LibraryFile : Path.Combine(dataDir, "jogos.txt");
        if (!File.Exists(file)) return;
        foreach (var line in File.ReadAllLines(file))
        {
            var f = line.Split('\t');
            if (!File.Exists(f[0]) || !Add(f[0])) { missing.Add(line); continue; }
            var g = games.First(x => x.Path.Equals(f[0], StringComparison.OrdinalIgnoreCase));
            ApplyRecord(g, f);
        }
    }
    void SaveLibrary()
    {
        var lines = games.Select(g => string.Join("\t", new[] { g.Path, g.Fav ? "1" : "0", g.Seconds.ToString(), g.Last.ToString() }))
            .Concat(missing.Where(m => !games.Any(g => g.Path.Equals(m.Split('\t')[0], StringComparison.OrdinalIgnoreCase))));
        Saves.Write(LibraryFile, lines.ToArray());
    }
    void Fill()
    {
        var keep = Selected;
        var sorted = grid.SortedColumn;
        var order = grid.SortOrder;
        var q = search.Text.Trim().ToLowerInvariant();
        grid.Rows.Clear();
        hovered = null;
        covers.BeginUpdate();
        covers.Items.Clear();
        FitCovers();
        foreach (var g in games.OrderByDescending(x => x.Fav).ThenBy(x => Path.GetFileName(x.Path), StringComparer.CurrentCultureIgnoreCase))
        {
            var title = Path.GetFileNameWithoutExtension(g.Path);
            if (!title.ToLowerInvariant().Contains(q)) continue;
            int i = grid.Rows.Add((g.Fav ? "★ " : "") + title, g.Code, g.Region, g.Size / 1048576.0,
                g.Seconds == 0 ? null : (object)(g.Seconds / 3600.0), g.Last == 0 ? null : (object)new DateTime(g.Last));
            grid.Rows[i].Tag = g;
            if (!showCovers) continue;
var item = covers.Items.Add(new ListViewItem((g.Fav ? "★ " : "") + title) { Tag = g });
            if (g == keep) item.Selected = true;
        }
        covers.EndUpdate();
        // sem nada marcado, o botão Jogar usa o primeiro jogo
        if (covers.Items.Count > 0 && !covers.Items.Cast<ListViewItem>().Any(it => it.Selected)) covers.Items[0].Selected = true;
        if (sorted != null) grid.Sort(sorted, order == SortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending);
        foreach (DataGridViewRow r in grid.Rows) if (r.Tag == keep) { grid.CurrentCell = r.Cells[0]; break; }
        status.Text = games.Count == 0 ? L.T("Clique em Abrir ou arraste seus jogos para cá.") : games.Count + (games.Count == 1 ? L.T(" jogo") : L.T(" jogos"));
    }
    void Hover(ListViewItem item)
    {
        if (item == hovered) return;
        hovered = item;
        covers.Cursor = item == null ? Cursors.Default : Cursors.Hand;
        covers.Invalidate();
    }
    // maior capa em que a biblioteca inteira cabe sem rolar; com muitos jogos fica no mínimo
    void FitCovers()
    {
        int wide = covers.Width - SystemInformation.VerticalScrollBarWidth, high = covers.Height;
        if (wide <= 0 || high <= 0) return;
        int count = Math.Max(1, games.Count), w = Px(360);
        for (; w > Px(160); w -= Px(10))
        {
            int cols = wide / (w + Px(16));
            if (cols > 0 && (count + cols - 1) / cols * (w * 3 / 4 + Px(38)) <= high) break;
        }
        if (!Covers.SetSize(w)) return;
        covers.TileSize = new Size(Covers.Width + Px(16), Covers.Height + Px(34));
        covers.Invalidate();
    }
    void DrawCover(object sender, DrawListViewItemEventArgs e)
    {
        var g = e.Graphics;
        var game = (Game)e.Item.Tag;
        var card = Covers.Get(dataDir, game.Path);
        var cell = e.Bounds;
        int x = cell.X + (cell.Width - card.Width) / 2;
        using (var back = new SolidBrush(Dark.Bg)) g.FillRectangle(back, cell);
        if (e.Item == hovered) using (var lit = Covers.Highlight(card)) g.DrawImage(lit, x, cell.Y, card.Width, card.Height);
        else g.DrawImage(card, x, cell.Y, card.Width, card.Height);
        if (e.Item.Selected)
        {
            var art = (Rectangle)card.Tag;
            art.Offset(x, cell.Y);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Mapping.Round(art, Px(6)))
            using (var pen = new Pen(Pal.Id == 0 ? Dark.Yellow : Pal.Select, Px(4))) g.DrawPath(pen, path);
        }
        TextRenderer.DrawText(g, e.Item.Text, covers.Font, new Rectangle(cell.X, cell.Y + card.Height + Px(4), cell.Width, Px(24)), Dark.Fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
    void Properties()
    {
        var g = Selected;
        if (g == null) return;
        MessageBox.Show(this, L.T("Arquivo: ") + g.Path + L.T("\nCódigo: ") + g.Code + L.T("\nRegião: ") + g.Region
            + L.T("\nTamanho: ") + (g.Size / 1048576.0).ToString("0.0") + " MB\nCRC: " + (g.Crc.Length > 0 ? g.Crc : "—")
            + L.T("\nTempo jogado: ") + (g.Seconds / 3600.0).ToString("0.0") + " h" + L.T("\nÚltima vez: ") + (g.Last == 0 ? L.T("nunca") : new DateTime(g.Last).ToString("g")),
            L.T("Propriedades"));
    }
    void ToggleFav()
    {
        var g = Selected;
        if (g == null) return;
        g.Fav = !g.Fav; SaveLibrary(); Fill();
    }
    void ShowInFolder()
    {
        if (Selected != null) Process.Start("explorer.exe", "/select,\"" + Selected.Path + "\"");
    }
    Game Selected
    {
        get
        {
            if (showCovers) return covers.SelectedItems.Count == 0 ? null : covers.SelectedItems[0].Tag as Game;
            return grid.CurrentRow == null ? null : grid.CurrentRow.Tag as Game;
        }
    }
    string ViewFile { get { return Path.Combine(dataDir, "vista_lista.txt"); } }
    void ToggleView()
    {
        var keep = Selected;
        showCovers = !showCovers;
        coversHost.Visible = covers.Visible = showCovers;
        grid.Visible = !showCovers;
        viewButton.Text = showCovers ? L.T("☰ Lista") : L.T("▦ Grade");
        if (showCovers) File.Delete(ViewFile); else File.WriteAllText(ViewFile, "");
        Fill();
        foreach (ListViewItem item in covers.Items) if (item.Tag == keep) item.Selected = true;
        foreach (DataGridViewRow r in grid.Rows) if (grid.Visible && r.Tag == keep) grid.CurrentCell = r.Cells[0];
    }
    void ChooseCover()
    {
        var g = Selected;
        if (g == null) return;
        try { Covers.Choose(this, dataDir, g.Path); }
        catch (IOException ex) { MessageBox.Show(this, "Não foi possível salvar a capa:\n" + ex.Message, "Hexa4"); }
        catch (UnauthorizedAccessException ex) { MessageBox.Show(this, "Não foi possível salvar a capa:\n" + ex.Message, "Hexa4"); }
        Fill();
    }
    bool downloading, downloadAgain;
    void DownloadCovers()
    {
        if (downloading) { downloadAgain = true; return; }
        if (games.Count == 0) return;
        downloading = true;
        status.Text = L.T("Baixando capas…");
        AutoCovers.Run(engineDir, dataDir, games.Select(g => new KeyValuePair<string, string>(g.Path, g.Crc)).ToList(), message =>
        {
            downloading = false;
            if (IsDisposed) return;
            Fill();
            if (engine == null && message != null) status.Text = message;
            if (downloadAgain) { downloadAgain = false; DownloadCovers(); }
        });
    }
    void CheatsDialog()
    {
        var g = Selected;
        if (g != null) Cheats.Dialog(this, engineDir, dataDir, g.Crc, Path.GetFileNameWithoutExtension(g.Path));
    }
    void OpenFiles()
    {
        using (var d = new OpenFileDialog { Multiselect = true, Filter = "Jogos de N64|*.z64;*.n64;*.v64;*.zip" })
            if (d.ShowDialog(this) == DialogResult.OK)
            {
                int bad = 0;
                foreach (var f in d.FileNames) if (!Add(f)) bad++;
                SaveLibrary(); search.Text = ""; Fill(); DownloadCovers();
                if (bad > 0) MessageBox.Show(this, bad + " arquivo(s) não puderam ser adicionados.", "Hexa4");
            }
    }
    void OpenFolder()
    {
        using (var d = new FolderBrowserDialog { Description = "Escolha a pasta com os jogos" })
            if (d.ShowDialog(this) == DialogResult.OK) { AddFolder(d.SelectedPath); SaveLibrary(); Fill(); }
    }
    void RemoveSelected()
    {
        var g = Selected;
        if (g == null) return;
        if (MessageBox.Show(this, L.T("Remover da lista? O arquivo do jogo não será apagado."), "Hexa4", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        games.Remove(g); SaveLibrary(); Fill();
    }

    /* ---------- emulação ---------- */
    static string Q(string s) { return "\"" + s + "\""; }
    string Unzip(string zip)
    {
        using (var z = ZipFile.OpenRead(zip))
        {
            var entry = RomEntry(z);
            if (entry == null) throw new InvalidDataException("O .zip não contém um jogo de N64.");
            var dir = Path.Combine(dataDir, "temp");
            Directory.CreateDirectory(dir);
            var target = Path.Combine(dir, "jogo" + Path.GetExtension(entry.Name));
            entry.ExtractToFile(target, true);
            return target;
        }
    }
    // apaga a cópia extraída do .zip depois da partida
    void DeleteTemp()
    {
        var dir = Path.Combine(dataDir, "temp");
        if (!Directory.Exists(dir)) return;
        foreach (var f in Directory.GetFiles(dir, "jogo.*"))
            try { File.Delete(f); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
    }
    string LightFile { get { return Path.Combine(dataDir, "pc_fraco.txt"); } }
    void ShowLight() { lightButton.Text = L.T("PC fraco") + (lightButton.Checked ? " ✓" : ""); }
    void ToggleLight()
    {
        lightButton.Checked = !lightButton.Checked;
        ShowLight();
        Directory.CreateDirectory(dataDir);
        if (lightButton.Checked) File.WriteAllText(LightFile, ""); else File.Delete(LightFile);
        status.Text = lightButton.Checked ? L.T("Modo PC fraco ligado. Vale a partir da próxima partida.") : L.T("Modo PC fraco desligado.");
    }
    string GameModeFile(Game g)
    {
        return Path.Combine(Path.Combine(dataDir, "desempenho"), Path.GetFileNameWithoutExtension(Saves.ContinueFile(dataDir, g.Path)) + ".txt");
    }
    void SetGameMode(string mode)
    {
        var g = Selected;
        if (g == null) return;
        var file = GameModeFile(g);
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        if (mode == null) File.Delete(file); else File.WriteAllText(file, mode);
        status.Text = mode == null ? "Este jogo segue o botão PC fraco." : mode == "leve" ? "Este jogo sempre abre em modo PC fraco." : "Este jogo sempre abre em modo normal.";
    }
    // o ajuste do jogo vale mais que o botão geral
    bool UseLight(Game g)
    {
        var file = GameModeFile(g);
        return File.Exists(file) ? File.ReadAllText(file).Trim() == "leve" : lightButton.Checked;
    }
    void ToggleDark()
    {
        if (engine != null) { MessageBox.Show(this, L.T("Feche o jogo antes de trocar o tema."), "Hexa4"); return; }
        var file = Path.Combine(dataDir, "tema_escuro.txt");
        if (Dark.On) File.Delete(file); else File.WriteAllText(file, "");
        Reopen();   // o tema vale a partir da abertura
    }
    void ChangeLanguage(int id)
    {
        if (id == L.Id) return;
        if (engine != null) { MessageBox.Show(this, L.T("Feche o jogo antes de trocar o idioma."), "Hexa4"); return; }
        L.Save(id);
        Reopen();
    }
    // abre outra cópia e encerra esta na hora, sem desmontar a janela (era aí que dava erro).
    // Só é chamado sem jogo aberto, e a biblioteca já foi gravada a cada mudança
    void Reopen()
    {
        Process.Start(Application.ExecutablePath);
        Environment.Exit(0);
    }
    void ChangePalette(int id)
    {
        if (id == Pal.Id) return;
        if (engine != null) { MessageBox.Show(this, L.T("Feche o jogo antes de trocar o tema."), "Hexa4"); return; }
        Pal.Save(id);
        Reopen();
    }
    void SavesDialog()
    {
        var g = Selected;
        var load = MySaves.Dialog(this, dataDir, engine != null, g == null ? null : Path.GetFileNameWithoutExtension(g.Path));
        if (load == null) return;
        if (load == "") { Play(); return; }
        // usa o mesmo caminho do botão Continuar
        var target = Saves.ContinueFile(dataDir, g.Path);
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        File.Copy(load, target, true);
        File.WriteAllText(target + ".nome", Path.ChangeExtension(Path.GetFileName(load), ".st9"));
        Resume();
    }
    // atalho que abre o Hexa4 já no jogo escolhido
    void CreateShortcut()
    {
        var g = Selected;
        if (g == null) { MessageBox.Show(this, L.T("Selecione um jogo primeiro."), "Hexa4"); return; }
        try
        {
            var title = Path.GetFileNameWithoutExtension(g.Path);
            var file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), title + ".lnk");
            var type = Type.GetTypeFromProgID("WScript.Shell");
            var shell = Activator.CreateInstance(type);
            var link = type.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { file });
            Action<string, string> set = (name, value) => link.GetType().InvokeMember(name, System.Reflection.BindingFlags.SetProperty, null, link, new object[] { value });
            set("TargetPath", Application.ExecutablePath);
            set("Arguments", Q(g.Path));
            set("WorkingDirectory", baseDir);
            set("IconLocation", Application.ExecutablePath + ",0");
            link.GetType().InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, link, null);
            status.Text = "Atalho criado na área de trabalho: " + title;
        }
        catch (Exception ex) { MessageBox.Show(this, "Não foi possível criar o atalho:\n" + ex.Message, "Hexa4"); }
    }
    void OpenFromShortcut(string rom)
    {
        if (!File.Exists(rom) || !Add(rom)) { MessageBox.Show(this, "O jogo deste atalho não foi encontrado:\n" + rom, "Hexa4"); return; }
        SaveLibrary(); Fill();
        foreach (ListViewItem item in covers.Items)
            if (((Game)item.Tag).Path.Equals(rom, StringComparison.OrdinalIgnoreCase)) item.Selected = true;
        foreach (DataGridViewRow r in grid.Rows)
            if (!showCovers && ((Game)r.Tag).Path.Equals(rom, StringComparison.OrdinalIgnoreCase)) grid.CurrentCell = r.Cells[0];
        var g = Selected;
        if (g != null && g.Path.Equals(rom, StringComparison.OrdinalIgnoreCase)) Play();
    }
    void Play() { Start(false); }
    void Resume() { Start(true); }
    void Start(bool resume)
    {
        var g = Selected;
        if (g == null) { OpenFiles(); return; }
        if (engine != null) return;
        var state = Saves.ContinueFile(dataDir, g.Path);
        if (resume && !File.Exists(state))
        {
            MessageBox.Show(this, "Este jogo ainda não tem um ponto para continuar.\nSaia segurando Esc ou pelo botão Parar para criar um.", "Hexa4");
            return;
        }
        var exe = Path.Combine(engineDir, "mupen64plus-ui-console.exe");
        if (!File.Exists(exe))
        {
            MessageBox.Show(this, "A pasta \"motor\" não foi encontrada. Extraia o .zip inteiro antes de abrir o programa.", "Hexa4");
            return;
        }
        StreamWriter log = null;
        try
        {
            var rom = g.Path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? Unzip(g.Path) : g.Path;
            var saves = Path.Combine(dataDir, "saves");
            var backup = Path.Combine(dataDir, "saves_backup");
            var cheatData = Cheats.Prepare(engineDir, dataDir, g.Crc);
            var shots = Path.Combine(dataDir, "capturas");
            Directory.CreateDirectory(shots);
            Saves.Backup(saves, backup);
            bool light = UseLight(g);
            // carregar na abertura deixa a tela preta; só usa esse caminho se não der para usar o slot 9
            bool later = resume && Saves.Restore(saves, state);
            var args = string.Join(" ", new[] {
                "--nosaveoptions",
                fullscreen ? "--fullscreen" : "--windowed",
                "--resolution", light ? "640x480" : resolution,
                "--gfx", "mupen64plus-video-" + (light ? "rice" : video == "GLideN64" && !HasGliden ? "glide64mk2" : video) + ".dll",
                light ? "--emumode 2 --rsp mupen64plus-rsp-hle.dll" : "",
                "--plugindir", Q(engineDir), "--datadir", Q(cheatData ?? engineDir), "--configdir", Q(dataDir),
                "--sshotdir", Q(shots),
                "--set", "Video-General[VerticalSync]=" + (vsync && !light),
                // sem a versão, o Rice apaga os ajustes abaixo ao iniciar
                "--set", "Video-Rice[Version]=1.0",
                "--set", "Video-Rice[SkipFrame]=" + light,
                "--set", "Video-Rice[FastTextureLoading]=" + light,
                "--set", "Video-Rice[ShowFPS]=" + fps,
                "--set", "Video-Glide64mk2[vsync]=" + vsync,
                "--set", "Video-Glide64mk2[aspect]=" + aspect,
                "--set", "Video-Glide64mk2[show_fps]=" + (fps ? 1 : 0),
                "--set", "Video-Glide64mk2[wrpAntiAliasing]=" + (smooth ? 4 : 0),
                "--set", "Video-Glide64mk2[wrpAnisotropic]=" + smooth,
                "--set", "Video-Rice[MultiSampling]=" + (smooth && !light ? 4 : 0),
                "--set", "Video-Rice[AnisotropicFiltering]=" + (smooth && !light ? 4 : 0),
                "--set", "Video-GLideN64[AspectRatio]=" + (aspect == 0 ? 1 : aspect == 1 ? 2 : 0),
                "--set", "Video-GLideN64[MultiSampling]=" + (smooth ? 4 : 0),
                "--set", "Video-GLideN64[ShowFPS]=" + fps,
                "--set", Q("Core[SaveStatePath]=" + saves),
                "--set", Q("Core[SaveSRAMPath]=" + saves),
                "--set", "Audio-SDL[VOLUME_DEFAULT]=" + volume,
                "--set", "Video-Glide64mk2[filtering]=" + (sharp ? 2 : -1),
                "--set", "Video-Rice[ForceTextureFilter]=" + (sharp ? 1 : 0),
                Profile.Load(dataDir).Args(),
                "--set", Q("CoreEvents[Kbd Mapping Stop]=0"),
                cheatData == null ? "" : "--cheats all",
                resume && !later ? "--savestate " + Q(state) : "",
                Q(rom) });
            var info = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = engineDir, RedirectStandardOutput = true, RedirectStandardError = true };
            var p = new Process { StartInfo = info };
            log = new StreamWriter(Path.Combine(dataDir, "registro.txt")) { AutoFlush = true };
            var sync = TextWriter.Synchronized(log);
            DataReceivedEventHandler write = (s, e) => { if (e.Data != null) try { sync.WriteLine(e.Data); } catch (ObjectDisposedException) { } };
            p.OutputDataReceived += write;
            p.ErrorDataReceived += write;
            p.EnableRaisingEvents = true;
            p.Exited += (s, e) => { p.WaitForExit();   // espera as últimas linhas chegarem
                try { sync.Close(); } catch (ObjectDisposedException) { } };
            p.Start();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            engine = p;
            loadPending = later;
            windowSince = null;
            playing = g;
            playStart = DateTime.Now;
            g.Last = playStart.Ticks;
            SaveLibrary();
            status.Text = "Jogando" + (light ? " (PC fraco)" : "") + (aspect != 0 && (light || video == "rice") ? " (o vídeo Rice ignora o formato de tela)" : "") + ": " + Path.GetFileNameWithoutExtension(g.Path) + "  —  segure Esc para sair, Alt+Enter alterna tela cheia, F5 salva, F7 carrega";
        }
        catch (Exception ex)
        {
            if (log != null) log.Dispose();
            MessageBox.Show(this, "Não foi possível abrir o jogo:\n" + ex.Message, "Hexa4");
        }
    }
    void Stop()
    {
        if (engine == null || engine.HasExited) return;
        if (!loadPending) SaveState();   // sem carregar o ponto, salvar apagaria o progresso
        engine.CloseMainWindow();                       // fecha normalmente para gravar o save
        if (!engine.WaitForExit(5000)) { engine.Kill(); engine.WaitForExit(2000); }
    }
    // grava o ponto de L.T("Continuar") no slot 9 (só se o jogo estiver em foco)
    void SaveState()
    {
        engine.Refresh();
        if (!Keyboard.Focused(engine.Id))
        {
            Keyboard.SetForegroundWindow(engine.MainWindowHandle);
            System.Threading.Thread.Sleep(300);
            if (!Keyboard.Focused(engine.Id)) return;
        }
        Keyboard.Tap(0x39);
        Keyboard.Tap(0x74);
        System.Threading.Thread.Sleep(900);
    }
    // espera a janela do jogo aparecer e carrega o slot 9
    void CheckResume()
    {
        if (!loadPending || engine == null || engine.HasExited) return;
        engine.Refresh();
        if (engine.MainWindowHandle == IntPtr.Zero) return;
        if (windowSince == null) windowSince = DateTime.Now;
        if ((DateTime.Now - windowSince.Value).TotalMilliseconds < 3000) return;
        if (!Keyboard.Focused(engine.Id)) return;   // tenta de novo quando o jogo voltar ao foco
        loadPending = false;
        Keyboard.Tap(0x39);
        Keyboard.Tap(0x76);   // F7
        Keyboard.Tap(0x30);   // volta ao slot 0, o padrão do F5/F7
    }
    void CheckTube()
    {
        if (engine == null || engine.HasExited || !crt)
        {
            if (tube != null) { tube.Dispose(); tube = null; }
            return;
        }
        engine.Refresh();
        if (tube == null) tube = new Tube();
        tube.Follow(engine.MainWindowHandle, Keyboard.Focused(engine.Id));
    }
    void CheckEscape()
    {
        if (engine == null || engine.HasExited || !Keyboard.EscDown || !Keyboard.Focused(engine.Id)) { escSince = null; return; }
        if (escSince == null) escSince = DateTime.Now;
        if ((DateTime.Now - escSince.Value).TotalMilliseconds < 1000) return;
        escSince = null;
        Stop();
    }
    void CheckEngine()
    {
        playButton.Enabled = engine == null;
        stopButton.Enabled = engine != null;
        if (engine == null || !engine.HasExited) return;
        int code = engine.ExitCode;
        engine = null;
        bool captured = true;
        if (playing != null)
        {
            captured = false;
            try { captured = Saves.Capture(Path.Combine(dataDir, "saves"), playStart, Saves.ContinueFile(dataDir, playing.Path)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        if (playing != null)
            try { MySaves.Collect(dataDir, playing.Path, playStart); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        if (playing != null) { playing.Seconds += (long)(DateTime.Now - playStart).TotalSeconds; playing = null; SaveLibrary(); }
        Fill();
        DeleteTemp();
        if (!captured) status.Text = "O ponto de \"Continuar\" não foi salvo nesta partida. Saia com Esc ou pelo botão Parar.";
        if (code != 0) status.Text = "O jogo fechou com erro " + code + ". Detalhes em dados\\registro.txt";
    }

    /* ---------- janelas ---------- */
    bool HasGliden { get { return File.Exists(Path.Combine(engineDir, "mupen64plus-video-GLideN64.dll")); } }
    void GraphicsDialog()
    {
        using (var d = Dialog("Gráficos e som", 380, 462))
        {
            var videoBox = Group(d, "Vídeo", 10, 215);
            var imageBox = Group(d, "Imagem", 235, 108);
            var soundBox = Group(d, "Som", 353, 62);
            var videos = new List<string> { "glide64mk2", "rice" };
            if (HasGliden) videos.Add("GLideN64");
            var vid = Combo(videoBox, "Vídeo", 24, videos.ToArray(), video);
            var res = Combo(videoBox, "Resolução", 60, new[] { "640x480", "960x720", "1280x960", "1440x1080", "1920x1440", "2560x1920", "1280x720", "1920x1080", "2560x1440" }, resolution);
            var asp = Combo(videoBox, "Formato de tela", 96, Aspects, Aspects[aspect]);
            var full = Check(videoBox, "Tela cheia", 132, fullscreen);
            var sync = Check(videoBox, "Sincronização vertical", 157, vsync);
            var rate = Check(videoBox, "Mostrar FPS", 182, fps);
            var soft = Check(imageBox, "Suavizar serrilhado e texturas", 24, smooth);
            var crisp = Check(imageBox, "Texturas nítidas (pixeladas)", 49, sharp);
            var tv = Check(imageBox, "TV de tubo", 74, crt);
            var levels = new[] { "100%", "90%", "80%", "70%", "60%", "50%", "40%", "30%", "20%", "10%", "0%" };
            var vol = Combo(soundBox, "Volume", 24, levels, volume + "%");
            var ok = new Button { Text = "Salvar", Left = 270, Top = 426, Width = 100, Height = 28, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field };
            d.Controls.Add(ok); d.AcceptButton = ok;
            d.Scale(new SizeF(Zoom, Zoom));
            if (d.ShowDialog(this) != DialogResult.OK) return;
            resolution = res.Text; video = vid.Text; aspect = asp.SelectedIndex;
            fullscreen = full.Checked; smooth = soft.Checked; vsync = sync.Checked; fps = rate.Checked;
            volume = int.Parse(vol.Text.TrimEnd('%'));
            sharp = crisp.Checked; crt = tv.Checked;
            SaveSettings();
        }
    }
    static GroupBox Group(Form d, string title, int top, int height)
    {
        var g = new GroupBox { Text = title, Left = 10, Top = top, Width = 360, Height = height, ForeColor = Dark.Fg };
        d.Controls.Add(g);
        return g;
    }
    static CheckBox Check(Control d, string text, int top, bool value)
    {
        var c = new CheckBox { Text = text, Checked = value, Left = 130, Top = top, AutoSize = true };
        d.Controls.Add(c);
        return c;
    }
    static Form Dialog(string title, int w, int h)
    {
        var f = new Form { Text = title, ClientSize = new Size(w, h), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 9.5f) };
        Dark.Apply(f);
        return f;
    }
    static ComboBox Combo(Control d, string label, int top, string[] items, string value)
    {
        d.Controls.Add(new Label { Text = label, Left = 15, Top = top + 3, AutoSize = true });
        var c = new ComboBox { Left = 130, Top = top, Width = 210, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
        c.Items.AddRange(items);
        c.SelectedIndex = Math.Max(0, Array.IndexOf(items, value));
        d.Controls.Add(c);
        return c;
    }
    void ControlsDialog()
    {
        using (var d = new Mapping(engineDir, dataDir)) d.ShowDialog(this);
    }

    /* ---------- preferências ---------- */
    string SettingsFile { get { return Path.Combine(dataDir, "opcoes.txt"); } }
    void LoadSettings()
    {
        if (!File.Exists(SettingsFile)) return;
        var v = File.ReadAllLines(SettingsFile);
        if (v.Length < 3) return;
        resolution = v[0]; video = v[1]; fullscreen = v[2] == "True";
        if (v.Length < 7) return;
        int.TryParse(v[3], out aspect);
        aspect = Math.Max(0, Math.Min(2, aspect));
        smooth = v[4] == "True"; vsync = v[5] == "True"; fps = v[6] == "True";
        int saved;
        if (v.Length > 7 && int.TryParse(v[7], out saved)) volume = Math.Max(0, Math.Min(100, saved));
        if (v.Length > 9) { sharp = v[8] == "True"; crt = v[9] == "True"; }
    }
    void SaveSettings() { Saves.Write(SettingsFile, new[] { resolution, video, fullscreen.ToString(), aspect.ToString(), smooth.ToString(), vsync.ToString(), fps.ToString(), volume.ToString(), sharp.ToString(), crt.ToString() }); }

    [STAThread]
    static void Main(string[] args)
    {
        SetProcessDPIAware();   // sem isto o Windows estica a janela e borra o texto
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) Zoom = g.DpiX / 96f;
        Covers.Width = Math.Min(256, Px(200));   // 256 é o máximo de uma ImageList
        Covers.Height = Covers.Width * 3 / 4;
        Dark.Use(File.Exists(Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dados"), "tema_escuro.txt")));
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Pal.Load();
        ToolStripManager.Renderer = new Dark();
        L.Load();
        // erro inesperado fica gravado em dados\\erro.txt, com a linha onde aconteceu
        Application.ThreadException += (s, e) =>
        {
            var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dados");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "erro.txt"), e.Exception.ToString());
            MessageBox.Show(e.Exception.ToString(), "Hexa4");
        };
        Application.Run(new App(args.Length > 0 ? args[0] : null));
    }
}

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
using System.Text.RegularExpressions;
using System.Windows.Forms;

class Game
{
    public string Path, Code = "—", Region = "—", Crc = "";
    public string Collection = "", Genre = "", Developer = "", Year = "", Notes = "";
    public long Size, Seconds, Last;
    public bool Fav, Pinned;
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
    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
    {
        bool play = Pal.Neutral && e.Item.Name == "play" && e.Item.Enabled;
        if (e.Item.Name != "update" && !play) { Paint(e); return; }
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (Pal.Neutral && !play)   // Atualizar discreto: só o contorno
        {
            using (var path = Mapping.Round(new Rectangle(1, 1, e.Item.Width - 3, e.Item.Height - 3), App.Px(8)))
            using (var fill = new SolidBrush(e.Item.Selected ? Pal.SideHover : Pal.Side))
            using (var line = new Pen(Line)) { e.Graphics.FillPath(fill, path); e.Graphics.DrawPath(line, path); }
            return;
        }
        using (var path = Mapping.Round(new Rectangle(1, 1, e.Item.Width - 3, e.Item.Height - 3), App.Px(8)))
        using (var fill = new SolidBrush(e.Item.Selected ? ControlPaint.Light(Pal.Tile, 0.4f) : Pal.Tile)) e.Graphics.FillPath(fill, path);
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = e.Item.Name == "head" ? (Pal.Colored ? Color.FromArgb(170, 180, 205) : Color.FromArgb(134, 136, 144))
            : Pal.Neutral && e.ToolStrip != null && e.ToolStrip.Name == "side" ? (!e.Item.Enabled ? Color.Gray : e.Item.Name == "play" ? Pal.Symbol : Fg)
            : e.Item.Name == "update" ? Pal.Symbol : e.ToolStrip != null && e.ToolStrip.Name == "side" ? (e.Item.Enabled || !Pal.Colored ? Pal.SideText : Color.FromArgb(160, 170, 190))
            : !e.Item.Enabled ? Color.Gray : e.ToolStrip is StatusStrip && On ? StatusFg : Fg; base.OnRenderItemText(e); }
}

class BufferedPanel : Panel
{
    public BufferedPanel() { DoubleBuffered = true; ResizeRedraw = true; TabStop = true; }
}

// Native WinForms scrollbars inherit the Windows light scrollbar theme even when
// the parent panel is dark. Apply the Windows dark Explorer theme to this panel
// so its non-client scrollbar matches the Hexa4 dark palette.
class DarkScrollPanel : BufferedPanel
{
    [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr hwnd, string appName, string idList);
    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOZORDER = 0x0004,
        SWP_NOACTIVATE = 0x0010, SWP_FRAMECHANGED = 0x0020;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyScrollTheme();
    }

    public void ApplyScrollTheme()
    {
        if (!IsHandleCreated) return;
        try
        {
            // DarkMode_Explorer is provided by modern Windows visual styles.
            // On older Windows builds SetWindowTheme simply leaves the OS default.
            SetWindowTheme(Handle, Dark.On ? "DarkMode_Explorer" : null, null);
            SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
            Invalidate();
        }
        catch (System.DllNotFoundException) { /* Keep the standard scrollbar on unsupported systems. */ }
        catch (System.EntryPointNotFoundException) { /* Keep the standard scrollbar on unsupported systems. */ }
    }
}

partial class App : Form
{
    // 1 = escala de 100% do Windows, 1.5 = 150%
    public static float Zoom = 1;
    public static int Px(int v) { return (int)Math.Round(v * Zoom); }
    public static int Px(float v) { return (int)Math.Round(v * Zoom); }
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool SetProcessDPIAware();

    [System.Runtime.InteropServices.DllImport("user32")] static extern IntPtr SendMessage(IntPtr window, int message, IntPtr w, IntPtr l);

    readonly string baseDir, dataDir, engineDir;
    readonly List<Game> games = new List<Game>();
    readonly DataGridView grid = new DataGridView();
    readonly ToolStripTextBox search = new ToolStripTextBox();
    readonly ToolStripComboBox regionFilter = new ToolStripComboBox();
    readonly ToolStripComboBox collectionFilter = new ToolStripComboBox();
    readonly ToolStripComboBox genreFilter = new ToolStripComboBox();
    readonly ToolStripComboBox sortFilter = new ToolStripComboBox();
    ToolStripButton favoritesFilter;
    bool refreshingFilters;
    readonly ToolStripStatusLabel status = new ToolStripStatusLabel();
    ToolStripButton playButton, stopButton;
    ToolStrip sideBar;
    readonly Panel sideSplitter = new Panel();
    bool resizingSidebar;
    int sidebarDragStartX, sidebarDragStartWidth;
    Process engine;
    DdLaunch pendingDdLaunch;
    NetplayLaunch pendingNetplayLaunch;
    ToolStripButton viewButton;
    ToolStripMenuItem lightButton;
    readonly ListView covers = new ListView();   // mantém a seleção e os itens para menus/atalhos
    readonly Panel coversHost = new Panel();
    readonly DarkScrollPanel coverGrid = new DarkScrollPanel();
    ListViewItem hovered;
    float hoverAlpha;
    Timer coverAnimation;
    readonly BackgroundWorker scanner = new BackgroundWorker();
    readonly Queue<string> folders = new Queue<string>();
    readonly List<string> monitoredFolders = new List<string>();
    readonly List<FileSystemWatcher> romWatchers = new List<FileSystemWatcher>();
    readonly Timer romScanDebounce = new Timer { Interval = 1100 };
    int saveHotkey = 0x74, loadHotkey = 0x76;
    bool wasSaveHotkey, wasLoadHotkey, wasQuickMenuHotkey, quickMenuOpen;
    DateTime? escSince;
    bool showCovers;

    // Preferências padrão: janela, 4:3 original, imagem nítida e volume máximo.
    string resolution = "1280x960", video = "GLideN64";   // sem a DLL, Start usa o glide64mk2
    string graphicsBackend = "mupen"; // mupen or parallel (RetroArch + ParaLLEl-RDP/Vulkan)
    string retroArchExe = "", parallelCorePath = "";
    bool libretroSession;
    bool fullscreen = false, smooth = false, vsync = false, fps, sharp = true, crt;
    // Opções avançadas confirmadas pelo GLideN64 distribuído com o Hexa4.
    int glideScale = 1, glideMsaa = -1, glideAnisotropy = 0, glideBilinear = 0;
    bool glideFxaa, glideNative2D = true, glideFix2D = true, glideHdTextures;
    string glideTexturePath = "";
    Tube tube;
    int aspect = 0, volume = 100;
    const string SettingsVersion = "2";
    Game selectedCover;
    static string[] Aspects { get { return new[] { "4:3 (original)", L.T("16:9 (panorâmico)"), L.T("Esticar") }; } }
    readonly List<string> missing = new List<string>();
    Game playing;
    DateTime playStart;
    bool loadPending;          // L.T("Continuar") ainda não carregou o ponto
    bool playingCrt;
    DateTime? windowSince;

    static readonly string[] Ext = { ".z64", ".n64", ".v64", ".zip" };

    App(string shortcutRom)
    {
        baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
        dataDir = Path.Combine(baseDir, "dados");
        engineDir = Path.Combine(baseDir, "motor");
        Directory.CreateDirectory(Path.Combine(dataDir, "saves"));
        LoadSettings();
        LoadSaveHotkeys();

        Text = "Hexa4";
        var appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ((Form)this).Icon = appIcon;
        Size = new Size(Px(1080), Px(640));
        MinimumSize = new Size(Px(640), Px(560));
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
        grid.SortCompare += (s, e) =>
        {
            var a = grid.Rows[e.RowIndex1].Tag as Game;
            var b = grid.Rows[e.RowIndex2].Tag as Game;
            if (a != null && b != null && a.Pinned != b.Pinned)
            { e.SortResult = a.Pinned ? -1 : 1; e.Handled = true; }
        };
        var context = new ContextMenuStrip();
        // O texto da ação muda conforme o estado atual do jogo.
        var favoriteContextItem = Item(L.T("Adicionar aos favoritos"), ToggleFav);
        var pinContextItem = Item(L.T("Fixar no topo"), TogglePin);
        var removeBackgroundContextItem = Item(L.T("Remover imagem de fundo"), RemoveBackground);
        context.Items.AddRange(new ToolStripItem[] { Item(L.T("Jogar"), Play), Item(L.T("Continuar save"), Resume), Item(L.T("Cheats…"), CheatsDialog), Item(L.T("Slots de save…"), SlotsDialog), Item(L.T("Ajustes deste jogo…"), GameSettingsDialog), Item(L.T("Trocar capa…"), ChooseCover), Item(L.T("Trocar imagem de fundo…"), ChooseBackground), removeBackgroundContextItem, Item(L.T("Baixar capas que faltam"), DownloadCovers), Item(L.T("Este jogo: sempre em modo desempenho"), () => SetGameMode("leve")), Item(L.T("Este jogo: sempre em modo normal"), () => SetGameMode("normal")), Item(L.T("Este jogo: seguir a opção Modo desempenho"), () => SetGameMode(null)), favoriteContextItem, pinContextItem, Item(L.T("Criar atalho na área de trabalho"), CreateShortcut), Item(L.T("Abrir pasta da ROM"), ShowInFolder), Item(L.T("Remover da lista"), RemoveSelected), new ToolStripSeparator(), Item(L.T("Detalhes do jogo…"), Properties) });
        context.Opening += (sender, e) =>
        {
            // Evita aplicar ações ao jogo anterior quando o clique direito foi no espaço vazio.
            if (context.SourceControl == coverGrid && CoverAt(coverGrid.PointToClient(Cursor.Position)) == null)
            { e.Cancel = true; return; }
            if (context.SourceControl == grid)
            {
                var point = grid.PointToClient(Cursor.Position);
                if (grid.HitTest(point.X, point.Y).RowIndex < 0) { e.Cancel = true; return; }
            }
            var game = Selected;
            favoriteContextItem.Text = L.T(game != null && game.Fav ? "Remover dos favoritos" : "Adicionar aos favoritos");
            favoriteContextItem.Enabled = game != null;
            pinContextItem.Text = L.T(game != null && game.Pinned ? "Desafixar do topo" : "Fixar no topo");
            pinContextItem.Enabled = game != null;
            removeBackgroundContextItem.Enabled = game != null && Covers.HasBackground(dataDir, game.Path);
        };
        grid.ContextMenuStrip = context;
        grid.CellMouseDown += (s, e) => { if (e.Button == MouseButtons.Right && e.RowIndex >= 0) grid.CurrentCell = grid.Rows[e.RowIndex].Cells[0]; };
        grid.CellPainting += (s, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 0) return;
            var game = grid.Rows[e.RowIndex].Tag as Game;
            if (game == null || !flagged.Contains(game)) return;
            e.Paint(e.CellBounds, DataGridViewPaintParts.All);
            Flags.Draw(e.Graphics, game.Region, FlagBox(e.CellBounds.X + Px(4), e.CellBounds));
            e.Handled = true;
        };
        grid.CellClick += (s, e) => { if (e.RowIndex >= 0) UiSounds.Selection(); };
        grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Play(); };
        grid.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.Handled = true; Play(); }
            if (e.KeyCode == Keys.Delete) RemoveSelected();
        };
        Controls.Add(grid);

        // grade de capas desenhada num painel próprio. O Tile do ListView nativo muda a
        // altura/posição dos itens conforme a janela e fazia os cards se sobreporem.
        covers.MultiSelect = false;
        covers.HideSelection = false;
        covers.BorderStyle = BorderStyle.None;
        covers.Font = Font;
        covers.Visible = false;
        coversHost.Dock = DockStyle.Fill;
        coversHost.BackColor = Dark.Bg;
        coversHost.Padding = new Padding(Px(18), Px(16), Px(18), Px(12));
        coversHost.Visible = showCovers;
        coverGrid.Dock = DockStyle.Fill;
        coverGrid.AutoScroll = true;
        coverGrid.BackColor = Dark.Bg;
        coverGrid.ContextMenuStrip = context;
        coverGrid.Paint += DrawCoverGrid;
        coverGrid.SizeChanged += (s, e) => FitCovers();
        coverGrid.Scroll += (s, e) => coverGrid.Invalidate();
        coverGrid.MouseMove += (s, e) => Hover(CoverAt(e.Location));
        coverGrid.MouseLeave += (s, e) => Hover(null);
        coverAnimation = new Timer { Interval = 24 };
        coverAnimation.Tick += (s, e) =>
        {
            float target = hovered == null ? 0f : 1f;
            hoverAlpha += (target - hoverAlpha) * 0.28f;
            if (Math.Abs(target - hoverAlpha) < 0.025f) { hoverAlpha = target; coverAnimation.Stop(); }
            coverGrid.Invalidate();
        };
        coverGrid.MouseDown += (s, e) =>
        {
            var item = CoverAt(e.Location);
            if (item == null) return;
            SelectCover(item);
            UiSounds.Selection();
            coverGrid.Focus();
        };
        // Um clique apenas seleciona a capa; dois cliques iniciam o jogo.
        coverGrid.MouseDoubleClick += (s, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            var item = CoverAt(e.Location);
            if (item == null) return;
            SelectCover(item);
            Play();
        };
        coverGrid.KeyDown += CoverGridKeyDown;
        coversHost.Controls.Add(coverGrid);
        coversHost.Controls.Add(covers);  // invisível, apenas como armazenamento dos ListViewItems
        // Cria o handle do ListView mesmo oculto para manter SelectedItems funcional.
        covers.CreateControl();
        showCovers = !File.Exists(ViewFile);
        coversHost.Visible = showCovers;
        coverGrid.Visible = showCovers;
        grid.Visible = !showCovers;
        Controls.Add(coversHost);

        scanner.DoWork += (s, e) => e.Result = Scan((string)e.Argument);
        scanner.RunWorkerCompleted += ScanDone;
        romScanDebounce.Tick += (s, e) =>
        {
            romScanDebounce.Stop();
            foreach (var folder in monitoredFolders.ToArray()) if (Directory.Exists(folder)) AddFolder(folder);
        };

        // barra de ícones
        var bar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, ImageScalingSize = new Size(Px(32), Px(32)), Padding = new Padding(Px(6), Px(4), Px(6), Px(4)) };
        // botões na lateral; busca e grade/lista ficam na faixa de cima
        var side = new ToolStrip { Name = "side", Dock = DockStyle.Left, LayoutStyle = ToolStripLayoutStyle.VerticalStackWithOverflow, GripStyle = ToolStripGripStyle.Hidden,
            ImageScalingSize = new Size(Px(32), Px(32)), AutoSize = false, Width = Px(LoadSidebarWidth()), Padding = new Padding(Px(6), Px(8), Px(6), 0) };
        sideBar = side;
        side.Items.Add(Head(L.T("JOGO")));
        side.Items.Add(Tool(L.T("Abrir"), "open", OpenFiles));
        playButton = Tool(L.T("Jogar"), "play", Play);
        stopButton = Tool(L.T("Parar"), "stop", Stop);
        playButton.Name = "play";
        side.Items.Add(playButton);
        side.Items.Add(Tool(L.T("Continuar"), "resume", Resume));
        side.Items.Add(stopButton);
        side.Items.Add(Tool("Saves", "saves", SavesDialog));
        side.Items.Add(Head(L.T("AJUSTES")));
        lightButton = Item(L.T("Modo desempenho"), ToggleLight);   // fica no menu Opções
        lightButton.Checked = File.Exists(LightFile);
        lightButton.ToolTipText = L.T("Ajustes leves: vídeo Rice, 640x480 e pulo de quadros");
        side.Items.Add(Tool(L.T("Gráficos"), "gfx", GraphicsDialog));
        side.Items.Add(Tool(L.T("Controles"), "pad", ControlsDialog));
        side.Items.Add(Tool("Transfer Pak", "tpak", () => TransferPak.Show(this, dataDir)));
        // botão amarelo no rodapé da barra (na barra vertical, "Right" alinha embaixo)
        var update = Tool(L.Id == 0 ? "Atualizar" : L.Id == 1 ? "Update" : "Actualizar", "update", () => Updates.Check(this));
        update.Name = "update";
        update.Visible = false;   // só aparece depois de confirmar uma versão mais nova
        update.ToolTipText = L.T("Nova versão disponível");
        update.Alignment = ToolStripItemAlignment.Right;
        update.ImageAlign = update.TextAlign = ContentAlignment.MiddleCenter;
        update.Margin = new Padding(0, 0, 0, Px(10));
        update.Font = new Font(Font, FontStyle.Bold);
        side.Items.Add(update);
        // Os itens acompanham a largura da barra, não ficam estreitos no centro dela.
        Action fitSidebarItems = () =>
        {
            int itemWidth = Math.Max(Px(128), side.ClientSize.Width - side.Padding.Horizontal - Px(1));
            foreach (ToolStripItem item in side.Items)
                if (item is ToolStripButton || item is ToolStripLabel)
                    item.Size = new Size(itemWidth, item.Height);
        };
        side.SizeChanged += (s, e) => fitSidebarItems();
        fitSidebarItems();
        viewButton = new ToolStripButton(showCovers ? L.T("☰ Lista") : L.T("▦ Grade"), null, (s, e) => ToggleView());
        viewButton.Alignment = ToolStripItemAlignment.Right;
        viewButton.ToolTipText = L.T("Alternar entre capas e lista");
        bar.Items.Add(viewButton);
        ConfigureFilter(regionFilter, 132, new[] { L.T("Todas as regiões"), "EUA", "Japão", "Europa", "Brasil", "Austrália", "Alemanha", "França", "Itália", "Espanha", "Holanda", "Canadá", "China", "Coreia" });
        ConfigureFilter(collectionFilter, 160, new[] { L.T("Todas as coleções") });
        ConfigureFilter(genreFilter, 150, new[] { L.T("Todos os gêneros") });
        ConfigureFilter(sortFilter, 188, new[] { L.T("Favoritos e nome"), L.T("Nome A–Z"), L.T("Mais recentes"), L.T("Mais jogados") });
        regionFilter.ToolTipText = L.T("Filtrar por região da ROM");
        collectionFilter.ToolTipText = L.T("Filtrar por coleção personalizada");
        genreFilter.ToolTipText = L.T("Filtrar por gênero");
        sortFilter.ToolTipText = L.T("Ordenar biblioteca");
        favoritesFilter = new ToolStripButton("★") { CheckOnClick = true, ToolTipText = L.T("Mostrar somente favoritos") };
        favoritesFilter.CheckedChanged += (s, e) => { if (!refreshingFilters) Fill(); };
        regionFilter.SelectedIndexChanged += (s, e) => { if (!refreshingFilters) Fill(); };
        collectionFilter.SelectedIndexChanged += (s, e) => { if (!refreshingFilters) Fill(); };
        genreFilter.SelectedIndexChanged += (s, e) => { if (!refreshingFilters) Fill(); };
        sortFilter.SelectedIndexChanged += (s, e) => { if (!refreshingFilters) Fill(); };
        bar.Items.Add(new ToolStripLabel(L.T("Biblioteca")) { Font = new Font(UiFont(11f), FontStyle.Bold) });
        bar.Items.Add(FilterMenu());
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

        // Divisória arrastável: a barra começa um pouco mais larga e a preferência
        // fica salva em dados/largura_barra.txt para as próximas execuções.
        sideSplitter.Dock = DockStyle.Left;
        sideSplitter.Width = Px(8);
        sideSplitter.BackColor = Dark.Bg;
        sideSplitter.Cursor = Cursors.VSplit;
        sideSplitter.TabStop = true;
        sideSplitter.AccessibleRole = AccessibleRole.Separator;
        sideSplitter.AccessibleName = L.T("Largura da barra lateral");
        sideSplitter.AccessibleDescription = L.T("Arraste para ajustar a largura da barra lateral. Use as setas para ajustes finos.");
        sideSplitter.Paint += (s, e) =>
        {
            int x = sideSplitter.Width / 2;
            using (var pen = new Pen(Pal.Detail, Px(1))) e.Graphics.DrawLine(pen, x, 0, x, sideSplitter.Height);
            if (sideSplitter.ClientRectangle.Contains(sideSplitter.PointToClient(Cursor.Position)) || resizingSidebar)
                using (var pen = new Pen(Dark.Line, Px(1))) e.Graphics.DrawLine(pen, x - Px(1), 0, x - Px(1), sideSplitter.Height);
        };
        sideSplitter.MouseEnter += (s, e) => { sideSplitter.BackColor = Dark.Alt; sideSplitter.Invalidate(); };
        sideSplitter.MouseLeave += (s, e) => { if (!resizingSidebar) { sideSplitter.BackColor = Dark.Bg; sideSplitter.Invalidate(); } };
        sideSplitter.MouseDown += (s, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            resizingSidebar = true;
            sidebarDragStartX = Cursor.Position.X;
            sidebarDragStartWidth = sideBar.Width;
            sideSplitter.Capture = true;
            sideSplitter.Invalidate();
        };
        sideSplitter.MouseMove += (s, e) =>
        {
            if (!resizingSidebar) return;
            int delta = Cursor.Position.X - sidebarDragStartX;
            int next = Math.Max(Px(142), Math.Min(Px(280), sidebarDragStartWidth + delta));
            if (next != sideBar.Width) sideBar.Width = next;
        };
        sideSplitter.MouseUp += (s, e) => EndSidebarResize();
        sideSplitter.KeyDown += (s, e) =>
        {
            if (e.KeyCode != Keys.Left && e.KeyCode != Keys.Right) return;
            int step = Px(8) * (e.KeyCode == Keys.Right ? 1 : -1);
            sideBar.Width = Math.Max(Px(142), Math.Min(Px(280), sideBar.Width + step));
            SaveSidebarWidth();
            e.Handled = true;
        };
        sideSplitter.DoubleClick += (s, e) => { sideBar.Width = Px(166); SaveSidebarWidth(); };
        Controls.Add(sideSplitter);
        Controls.Add(side);

        // menus
        var menu = new MenuStrip();
        menu.Items.Add(MakeMenu(L.T("&Arquivo"),
            Item(L.T("Abrir jogo…"), OpenFiles, Keys.Control | Keys.O),
            Item(L.T("Adicionar pasta…"), OpenFolder),
            MakeMenu(L.T("Scanner automático"), Item(L.T("Monitorar pasta de ROMs…"), AddMonitoredFolder), Item(L.T("Procurar novas ROMs agora"), ScanMonitoredFoldersNow), Item(L.T("Desativar monitoramento automático"), DisableMonitoredFolders)),
            Item(L.T("Baixar capas que faltam"), DownloadCovers),
            Item(L.T("Favoritar / desfavoritar"), ToggleFav, Keys.Control | Keys.D),
            Item(L.T("Remover da lista"), RemoveSelected),
            Item(L.T("Abrir pasta de saves"), () => Process.Start(Path.Combine(dataDir, "saves"))),
            Item(L.T("Sair"), Close)));
        menu.Items.Add(MakeMenu(L.T("&Emulação"), Item(L.T("Jogar"), Play), Item(L.T("Continuar de onde parou"), Resume), Item(L.T("Parar"), Stop), Item(L.T("Cheats…"), CheatsDialog), Item(L.T("Criar atalho na área de trabalho"), CreateShortcut),
            new ToolStripSeparator(),
            Item(L.T("Netplay — jogar online…"), NetplayDialog),
            Item(L.T("Iniciar expansão Nintendo 64DD…"), Start64DdDialog),
            Item(L.T("Debugger / monitor de execução…"), RuntimeDebuggerDialog),
            new ToolStripSeparator(),
            Item(L.T("Slots de save…"), SlotsDialog),
            Item(L.T("Ajustes deste jogo…"), GameSettingsDialog),
            Item(L.T("Pausar / continuar (P)"), PauseGame),
            Item(L.T("Capturar tela (F12)"), ShotGame),
            Item(L.T("Abrir pasta de capturas"), OpenShots),
            Item(L.T("Galeria de capturas…"), ScreenshotsDialog),
            Item(L.T("Gerenciar backups de saves…"), BackupsDialog),
            Item(L.T("Acelerar: segure F durante o jogo"), () => { }),
            new ToolStripSeparator(), Item(L.T("Overlay durante o jogo (Shift+Tab)"), ShowQuickMenu), Item(L.T("Atalhos para saves…"), SaveHotkeysDialog)));
        var darkItem = Item(L.T("Modo escuro"), ToggleDark);
        darkItem.Checked = Dark.On;
        var soundItem = new ToolStripMenuItem(L.T("Sons discretos da interface")) { CheckOnClick = true, Checked = UiSounds.Enabled };
        soundItem.CheckedChanged += (s, e) => UiSounds.SetEnabled(soundItem.Checked);
        menu.Items.Add(MakeMenu(L.T("&Opções"), Item(L.T("Gráficos…"), GraphicsDialog), Item(L.T("Configurar RetroArch / ParaLLEl-RDP…"), ParallelSetupDialog), Item(L.T("Controles…"), ControlsDialog),
            Item(L.T("Cor de destaque…"), AccentDialog), Item(L.T("Restaurar cor da paleta"), ResetAccentDialog), soundItem, lightButton, darkItem));
        var languages = MakeMenu("Idioma / Language");
        for (int i = 0; i < L.Names.Length; i++)
        {
            int id = i;
            var choice = Item(L.Names[i], () => ChangeLanguage(id));
            choice.Checked = L.Id == id;
            languages.DropDownItems.Add(choice);
        }
        ((ToolStripMenuItem)menu.Items[2]).DropDownItems.Add(languages);
        var autoCovers = Item(L.T("Baixar capas automaticamente"), () => { });
        autoCovers.Checked = !File.Exists(NoCoversFile);
        autoCovers.Click += (s, e) =>
        {
            if (autoCovers.Checked) File.WriteAllText(NoCoversFile, ""); else File.Delete(NoCoversFile);
            autoCovers.Checked = !autoCovers.Checked;
            AutoDownloadCovers();
        };
        ((ToolStripMenuItem)menu.Items[2]).DropDownItems.Add(autoCovers);
        var palettes = MakeMenu(L.T("Paleta de cores"));
        foreach (int i in new[] { 4, 0, 1, 2, 3 })
        {
            int id = i;
            var choice = Item(L.T(Pal.Names[i]), () => ChangePalette(id));
            choice.Checked = Pal.Id == id;
            palettes.DropDownItems.Add(choice);
        }
        ((ToolStripMenuItem)menu.Items[2]).DropDownItems.Add(palettes);
        menu.Items.Add(MakeMenu(L.T("Aj&uda"), Item(L.T("Sobre"), () => MessageBox.Show(this,
            L.T("Hexa4 — emulador de Nintendo 64\nMotor: Mupen64Plus (GPL). Licenças na pasta motor\\doc.\n\nO Hexa4 é apenas um emulador: não fornece ROMs nem jogos.\nUse cópias que você tem o direito de usar.\nProjeto sem vínculo com a Nintendo."), L.T("Sobre")))));
        menu.Items.Add(MakeMenu(L.T("&Biblioteca"), Item(L.T("Estatísticas da biblioteca…"), LibraryStatsDialog)));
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
            SaveLibrary(); Fill(); AutoDownloadCovers();
        };
        FormClosing += (s, e) =>
        {
            Stop(); CheckEngine();
            romScanDebounce.Stop();
            foreach (var watcher in romWatchers) { watcher.EnableRaisingEvents = false; watcher.Dispose(); }
            romWatchers.Clear();
        };

        var timer = new Timer { Interval = 500 };
        timer.Tick += (s, e) => CheckEngine();
        timer.Start();
        var escape = new Timer { Interval = 50 };
        escape.Tick += (s, e) => { CheckResume(); CheckEscape(); CheckPads(); CheckCustomSaveHotkeys(); CheckQuickMenuHotkey(); CheckTube(); };
        escape.Start();

        LoadLibrary();
        Fill();
        Shown += (s, e) => AutoDownloadCovers();
        Shown += (s, e) => LoadMonitoredFolders();
        Shown += (s, e) => Updates.CheckAvailable(this, available => update.Visible = available);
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
        coverGrid.Focus();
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
    static ToolStripMenuItem MakeMenu(string text, params ToolStripItem[] items)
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
    static ToolStripLabel Head(string text)
    {
        return new ToolStripLabel(text) { Name = "head", Font = new Font(UiFont(8f), FontStyle.Bold), AutoSize = false, Size = new Size(Px(128), Px(28)), TextAlign = ContentAlignment.BottomLeft };
    }
    // ícones de linha, de uma cor só (paleta Cinza e branco); desenhados numa área de 16x16
    static Bitmap LineGlyph(string name)
    {
        var ink = name == "play" ? Pal.Symbol : Dark.Fg;
        var bmp = new Bitmap(Px(32), Px(32));
        using (var g = Graphics.FromImage(bmp))
        using (var w = new SolidBrush(ink))
        using (var p = new Pen(ink, 1.6f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(Zoom, Zoom);
            g.TranslateTransform(8, 8);
            Action<int, int, int, int, int> box = (x, y, bw, bh, r) =>
            {
                using (var path = Mapping.Round(new Rectangle(x, y, bw, bh), r)) g.DrawPath(p, path);
            };
            if (name == "open") g.DrawPolygon(p, new[] { new Point(0, 13), new Point(0, 2), new Point(5, 2), new Point(7, 4), new Point(15, 4), new Point(15, 13) });
            if (name == "play") g.FillPolygon(w, new[] { new Point(3, 1), new Point(14, 8), new Point(3, 15) });
            if (name == "resume") { g.DrawLine(p, 2, 2, 2, 14); g.DrawPolygon(p, new[] { new Point(6, 2), new Point(14, 8), new Point(6, 14) }); }
            if (name == "stop") box(2, 2, 12, 12, 2);
            if (name == "saves") { box(1, 1, 14, 14, 2); g.DrawRectangle(p, 4, 9, 8, 6); g.DrawLine(p, 5, 4, 11, 4); }
            if (name == "gfx") { box(0, 1, 16, 11, 2); g.DrawLine(p, 8, 12, 8, 15); g.DrawLine(p, 4, 15, 12, 15); }
            if (name == "pad")
            {
                box(-1, 3, 18, 11, 5);
                g.DrawLine(p, 2, 8.5f, 7, 8.5f); g.DrawLine(p, 4.5f, 6, 4.5f, 11);
                g.FillEllipse(w, 11, 6, 2, 2); g.FillEllipse(w, 12, 9, 2, 2);
            }
            if (name == "tpak") { box(4, 0, 8, 6, 1); box(1, 6, 14, 10, 2); }
            if (name == "update")
            {
                g.DrawLine(p, 8, 1, 8, 10);
                g.DrawLines(p, new[] { new Point(4, 7), new Point(8, 11), new Point(12, 7) });
                g.DrawLines(p, new[] { new Point(2, 12), new Point(2, 15), new Point(14, 15), new Point(14, 12) });
            }
        }
        return bmp;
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
    const string TpakMask =
        "iVBORw0KGgoAAAANSUhEUgAAAGAAAABgCAAAAADH8yjkAAAKlElEQVR42q1aa3BdVRlde+9zk6ZJG5K2eTa0uQl59N2GFoe+hiJUaGHKCDIgFh+jFsQRR4cZ" +
        "kBEHdRwdfqgDM9hxHAcUkcFhkD9QpKgg9AVpxTRpk5DHbdPm1SY0TZucvffyxzn35tzcV5rb/Ss5OWevvb739+0IZFrKNC49+fm7mhYCAEZHJ7t7hzs+7T51" +
        "GQCUsDb95yLT/o5+4LdF43OnP7505mTL4ZaOy4BQmTDS74/HSUtjLEmS1lqjtfZ/63rlwTAA4YjZ7q9wB7Whv59xXe0jWaNdTZITB57cAEDNDkPK0iFrGL/s" +
        "FIzRmiQ/fLICgCOvXAfK7P2mdryfjXrs0MrqxprKfAAALSGFAGkdYPRfH7xwBor2ygAkq47nCf8VmrouAKqsuq62sbaq0IclhCAdYOil33+SFCKthn9D1xeM" +
        "4YmQcmJiWLT+/h+/3Dzs/1G72iUv/+EGQF2JBkTpZ9bXL12+DAVASOU40V2KV+164k+HB4ynGtK82ADnSgg8ESNAl3uC34oATGHjjudpSKvJ8ftnjiBEUX+M" +
        "AC2bEukLqRwlADzun8Qlvz5jKTl4dIqAYd/cVBYhHPkBtX8OwydmiCCEapvyAc3XU34nUXYh6ou0LrcF35RpnHhnvY39mXg/pUlL3FhgRMzu+SQ4EwDwe3Gb" +
        "NCuR0mm2BLZU2NxgZWYJhbCDU0HC8AwASMeRiShCHQ28SpcPBSwplVxD7srX5gSF8plaaMa0tYRU8SCS4aeDT6zsfFPaKVNJqmDlbv/zAkJDCCEACFT+CjrS" +
        "1tza0nHBeqmGJAFA2hsco4LRZ2lAYkkBBPXDvw4ZKRwAsBZCCBjhVFffBvR1fnL0RNuA8VBgCdwa2NDSKBln7MkibOGzD8Co3T3L6htrKvMkAFhQC0KoiorN" +
        "wGhXy9G2logGAJu7OWArEipO7skMQzrvbNJK2Ip+ALll1fXLG+rLQ/DZABRSAsBEpO3Ysbausep26e9jZcueazc+vPfbjk7DwNH3bZrMIcaWYchgoqfnn0BB" +
        "eXV9Y0O4PMdjYw0AmVtbuxM43U5FEdXvyfeRh6H0IrLYbRUE5u8fibS3trZHBjXG2tv3AXPLww3LGsNlIQ/GJSCdysqgHPqUWI6ctADS1m3yXeqaa1YCGI10" +
        "tB5r7x0Cxjs73wYKysP1jQ3VPhtjKAMu2G9QgkgGgPty/DRJkkIWFq7YBQz3nGht6zg1RIy1t78FFJSF61asrC5TCgBM1BEiQBkupAUwubujRuEdjCSFWrBg" +
        "HYDhnvbW1o7IEDHW0bEPKKysaWisX1qqoibTh5wyjKYvVIIhIlBLGNf1QzKHm//61D1rFsS+KVy+499Wk7R6NYoGuDlgqEmU/CCSxSohJADSQqji4jUAhnr/" +
        "19rWeeo8MDra8oggQOEOo7jIXkwjImkqd6ZJGEGYhQvXAejvOXm8taO/BhKgOD+KImdyME2okPbuPO1kzEVTMKWlGwAMFnt6GxhHOcYm0jCw4gGImeZsCRCW" +
        "EGqRn5XOGlTg/PnUDJRZ32SvpLQRUADoHYo4DVRh0AimymgCXxKzKMZjjjYAlKAvaCTTAHToi5CY/eoFKtAfFLKc5gTbqu3sAQROQ5XhdHxFEP/GvZh9u0KJ" +
        "M5hbgvaUVYXQ+bdlIyFhzqFwQRoGElvKbDYqGDmH4tyJSJq6aDezaOiIwYsoVUPDqQCEmb9dqGwA+idRjlPjIgWAwsYiI7IBOAssRjdlCh0QdwfJzWKdAUpw" +
        "PC7WyKCECm6HygogAlThv0hhRRJNZTYLCUHgNFCJ7jgxBBngrmxsyEuYcxaPd8f5qgxIyNkhZFYA5hzyy9pGRHIGkutqsvIyiouDKJLH4/UYYICdIisJEcOj" +
        "KBXNSKFko3ZlFakB9E+gEh/Fm7oMtBHLKLNjMABU25ZUALhNGY+KNpazAugDlvQNxQvamSp57/Q9UEWHKX53M/PVB4QPQelkAMKWfg4SAMUrI9dVVeYpf8SC" +
        "GeMINKOg9rmEdj5acG3M9xot9/t9cMoWV9fWhqtK8pxY3yFF+nqGauQAQgsPTgtnU2XLnSAAK7sHHepTpw4AyC1ZXF9TU724xKvU0+NY9eEQNoaOTcu5TsyN" +
        "vUaL+NhVxpOKnYhEPgSQV1oVrquvrlyoojhOUh3vB3advCiTAkjTtNR6AAch4PWnnvRpL3V3vwdgXnlVuKbmuoqFUiYvy98Bbn4d0iafrDztTVYsNySEbG8G" +
        "FRXMNY3bfzCeWN4btocQjh+ExO1xmJqk4dD8lFOb2KyrKkkD4XIvsMcWJY8GEksm/anNvkw5R4TU7uh0KLA07wLePoSQSBaLJLaFjKepQ5mKa9KsSsysVBcP" +
        "IH/zEbiMH9FK3wJu976RODiDkLAs8RAWH53BDbm739ihNBNGtEKokzQkLS9WZmIgEOpK7OJc/gj4KQ15ZE8hINU0Gqu0tSQNj2YedmLJ5dgAbapH5AaIg9Ta" +
        "kJFnGgEEJeXgEc9IXf4u41RSYUeijg2752DpZVrSaHLyjTty/P5felLdEhXMf2YQ05Yn6thi/2VszdUCkIo6tPPvH/9wHqfmeDndnlStWZGxMlJ4KZGB5peB" +
        "v8SeW23IA/nRKCzR4N04GPbmyJCjpEjL4KMknfqlazGnJ/jcTPBmKC8WSbtVaceLdNa7LxFSgDZZISlYUptgaEYd7cWaa4MpVyo7PxrsiI1R9jefiLR1tnac" +
        "HTH+BQWik7kpgPB8igTXeAu4FcaJs7Yu0AOwal00ghQUhLcCdrinu7W1q3tIx+jYKIy0K5DQ6Eq8DdwaR8yoQ8ekBRxA2nBDFIAkIdSiRdcDuHD209bOtt7T" +
        "Fz06SoAksCJBclaeasbipmml+otUHoDAKhUdS/oDHJAUct6867YD5mxX9/GOjp5zxpfjmgQVWPn+OLbMCc426Yy9CgsfIDztTH5WJElIVVm5CcC5M+2drSci" +
        "ZydQlyQi/wPYFreJUW+dVSaa0SaYpn/3pVZcvBzARF/vwKLpDKgm30XOTXG4UvwxoKH1dC0zLGu0m+ItzSMSTXHXYcZ0+7dLErDy8PMOTKYIIZXjCFpjksTv" +
        "fRa3TBV0tFrLX15SnPoWz0zQGM5yGW4D3vVSrut6QeFwnozv1Na+SWo7q/0tBwpRPkZr/AuZCx+/sHt6ZlfAnUdmSUDzNWAXJy3JY68+de/15clm1lJCPjJg" +
        "Z8PB5R7gOU0efmx19LwqSbh0BI4kqRYyS8hO1kF18L2dABCsoBLi/FZrZiWhowrXn/sOIJLdxwbjnxZWCwgQUacUyFy6k/sNVt10TAqjM2Tz0C+SikC7Jr2R" +
        "3iHybkyZyuPPd8s9dXn5OefF0HkzMgiR31haWhHyyKmUzevAksvznJFUU4748sW7/gn66pyK4tWbVq8FLJMnUiuav9I5MdMmSzlSAEJIx1tRg1j73Q/IlAHL" +
        "dq29ohGBiA9B0quov/CKSybVhmFkbjYzFABCOgJYu/ccqRMhtP3qldxSp5SeAhb/pD0RwthISAhchSUdYO6jJ6brwuXPrwYB/2YamPO1TgYjijGflV4dAjGI" +
        "4p9NkN6/blijyW9lOYdLuEcFmv42GWPQ/9DV3d9nsf7ZA8OWpuv1b5Rl2P//tkMsqAuKkUoAAAAASUVORK5CYII=";

    static Bitmap Glyph(string name)
    {
        if (Pal.Neutral) return LineGlyph(name);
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
            if (name != "update") g.FillPath(back, tile);   // o Atualizar já tem o fundo do próprio botão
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
            if (name == "update")
                using (var line = new Pen(ink, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    g.DrawLine(line, 16, 7, 16, 20);
                    g.DrawLines(line, new[] { new Point(10, 15), new Point(16, 21), new Point(22, 15) });
                    g.DrawLines(line, new[] { new Point(8, 21), new Point(8, 26), new Point(24, 26), new Point(24, 21) });
                }
            if (name == "tpak")   // silhueta do Transfer Pak, pintada com a cor de símbolo da paleta
                using (var data = new MemoryStream(Convert.FromBase64String(TpakMask)))
                using (var mask = new Bitmap(data))
                using (var shape = new Bitmap(mask.Width, mask.Height))
                {
                    for (int x = 0; x < mask.Width; x++)
                        for (int y = 0; y < mask.Height; y++) shape.SetPixel(x, y, Color.FromArgb(mask.GetPixel(x, y).R, ink));
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(shape, new Rectangle(4, 4, 24, 24));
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
                if (entry == null) throw new InvalidDataException(L.T("O .zip não contém um jogo de N64."));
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
        // O byte de país da ROM identifica a região; não depende do nome do arquivo.
        switch (char.ToUpperInvariant((char)b[62]))
        {
            case 'E': game.Region = "EUA"; break;
            case 'J': game.Region = "Japão"; break;
            case 'P': case 'W': case 'X': case 'Y': case 'Z': game.Region = "Europa"; break;
            case 'B': game.Region = "Brasil"; break;
            case 'U': game.Region = "Austrália"; break;
            case 'D': game.Region = "Alemanha"; break;
            case 'F': game.Region = "França"; break;
            case 'I': game.Region = "Itália"; break;
            case 'S': game.Region = "Espanha"; break;
            case 'H': game.Region = "Holanda"; break;
            case 'N': game.Region = "Canadá"; break;
            case 'C': game.Region = "China"; break;
            case 'K': game.Region = "Coreia"; break;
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
        if (f.Length > 4) game.Collection = f[4];
        if (f.Length > 5) game.Genre = f[5];
        if (f.Length > 6) game.Notes = f[6];
        if (f.Length > 7) game.Developer = f[7];
        if (f.Length > 8) game.Year = f[8];
        if (f.Length > 9) game.Pinned = f[9] == "1";
    }
    // jogo que estava ausente e voltou: recupera favorito, tempo e última partida
    void Recover(Game game)
    {
        int i = missing.FindIndex(m => m.Split('\t')[0].Equals(game.Path, StringComparison.OrdinalIgnoreCase));
        if (i < 0) return;
        ApplyRecord(game, missing[i].Split('\t'));
        missing.RemoveAt(i);
    }
    string MonitoredFoldersFile { get { return Path.Combine(dataDir, "pastas_monitoradas.txt"); } }
    void LoadMonitoredFolders()
    {
        monitoredFolders.Clear();
        try
        {
            if (File.Exists(MonitoredFoldersFile))
                foreach (var line in File.ReadAllLines(MonitoredFoldersFile))
                {
                    var folder = (line ?? "").Trim();
                    if (folder.Length > 0 && Directory.Exists(folder) && !monitoredFolders.Contains(folder, StringComparer.OrdinalIgnoreCase)) monitoredFolders.Add(folder);
                }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        SaveMonitoredFolders();
        SetupRomWatchers();
        foreach (var folder in monitoredFolders) AddFolder(folder);
    }
    void SaveMonitoredFolders()
    {
        try { Saves.Write(MonitoredFoldersFile, monitoredFolders.ToArray()); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    void SetupRomWatchers()
    {
        foreach (var watcher in romWatchers) { watcher.EnableRaisingEvents = false; watcher.Dispose(); }
        romWatchers.Clear();
        foreach (var folder in monitoredFolders)
        {
            if (!Directory.Exists(folder)) continue;
            try
            {
                var watcher = new FileSystemWatcher(folder, "*.*");
                watcher.IncludeSubdirectories = true;
                watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite;
                watcher.Created += RomFolderChanged;
                watcher.Changed += RomFolderChanged;
                watcher.Renamed += RomFolderRenamed;
                watcher.Error += (sender, e) => QueueRomFolderScan();
                watcher.EnableRaisingEvents = true;
                romWatchers.Add(watcher);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
        }
    }
    void RomFolderChanged(object sender, FileSystemEventArgs e)
    {
        if (!Ext.Contains(Path.GetExtension(e.FullPath).ToLowerInvariant()) && !Directory.Exists(e.FullPath)) return;
        QueueRomFolderScan();
    }
    void RomFolderRenamed(object sender, RenamedEventArgs e)
    {
        if (!Ext.Contains(Path.GetExtension(e.FullPath).ToLowerInvariant()) && !Directory.Exists(e.FullPath)) return;
        QueueRomFolderScan();
    }
    void QueueRomFolderScan()
    {
        if (IsDisposed || !IsHandleCreated) return;
        try
        {
            BeginInvoke((Action)delegate { romScanDebounce.Stop(); romScanDebounce.Start(); });
        }
        catch (InvalidOperationException) { }
    }
    void AddMonitoredFolder()
    {
        using (var d = new FolderBrowserDialog { Description = L.T("Escolha a pasta de ROMs para monitorar automaticamente."), ShowNewFolderButton = false })
        {
            if (d.ShowDialog(this) != DialogResult.OK || !Directory.Exists(d.SelectedPath)) return;
            if (!monitoredFolders.Contains(d.SelectedPath, StringComparer.OrdinalIgnoreCase)) monitoredFolders.Add(d.SelectedPath);
            SaveMonitoredFolders(); SetupRomWatchers(); AddFolder(d.SelectedPath);
        }
    }
    void ScanMonitoredFoldersNow()
    {
        if (monitoredFolders.Count == 0) { AddMonitoredFolder(); return; }
        romScanDebounce.Stop();
        foreach (var folder in monitoredFolders) if (Directory.Exists(folder)) AddFolder(folder);
    }
    void DisableMonitoredFolders()
    {
        if (MessageBox.Show(this, L.T("Desativar o monitoramento automático das pastas de ROMs?"), "Hexa4", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        monitoredFolders.Clear(); SaveMonitoredFolders(); SetupRomWatchers(); romScanDebounce.Stop();
        status.Text = L.T("Monitoramento automático desativado.");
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
        SaveLibrary(); Fill(); NextFolder(); AutoDownloadCovers();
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
    static string CleanField(string value)
    {
        return (value ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ").Trim();
    }
    void SaveLibrary()
    {
        var lines = games.Select(g => string.Join("\t", new[] { g.Path, g.Fav ? "1" : "0", g.Seconds.ToString(), g.Last.ToString(), CleanField(g.Collection), CleanField(g.Genre), CleanField(g.Notes), CleanField(g.Developer), CleanField(g.Year), g.Pinned ? "1" : "0" }))
            .Concat(missing.Where(m => !games.Any(g => g.Path.Equals(m.Split('\t')[0], StringComparison.OrdinalIgnoreCase))));
        Saves.Write(LibraryFile, lines.ToArray());
    }
    // nome para mostrar: sem "(USA)", "(Rev 1)", "[!]"; o arquivo não muda
    static string CleanTitle(string path)
    {
        var full = Path.GetFileNameWithoutExtension(path);
        var clean = Regex.Replace(full, @"\s*(\([^)]*\)|\[[^\]]*\])", "").Trim();
        return clean.Length > 0 ? clean : full;
    }
    readonly HashSet<Game> flagged = new HashSet<Game>();
    // um botão só no lugar das quatro caixas; elas continuam guardando o que foi escolhido
    ToolStripDropDownButton FilterMenu()
    {
        var button = new ToolStripDropDownButton(L.T("Filtrar")) { Margin = new Padding(Px(12), 0, 0, 0), ToolTipText = L.T("Filtrar e ordenar a biblioteca") };
        Action rebuild = () =>
        {
            button.DropDownItems.Clear();
            button.DropDownItems.Add(FilterChoices(L.T("Região"), regionFilter));
            button.DropDownItems.Add(FilterChoices(L.T("Coleção"), collectionFilter));
            button.DropDownItems.Add(FilterChoices(L.T("Gênero"), genreFilter));
            button.DropDownItems.Add(FilterChoices(L.T("Ordenar"), sortFilter));
            var favorites = new ToolStripMenuItem(L.T("Somente favoritos")) { Checked = favoritesFilter.Checked };
            favorites.Click += (s, e) => favoritesFilter.Checked = !favoritesFilter.Checked;
            button.DropDownItems.Add(favorites);
            button.DropDownItems.Add(new ToolStripSeparator());
            var clear = new ToolStripMenuItem(L.T("Limpar filtros")) { Enabled = ActiveFilters() > 0 };
            clear.Click += (s, e) =>
            {
                refreshingFilters = true;
                regionFilter.SelectedIndex = 0; collectionFilter.SelectedIndex = 0; genreFilter.SelectedIndex = 0;
                favoritesFilter.Checked = false;
                refreshingFilters = false;
                Fill();
            };
            button.DropDownItems.Add(clear);
        };
        Action count = () =>
        {
            int n = ActiveFilters();
            button.Text = n == 0 ? L.T("Filtrar") : L.T("Filtrar") + " (" + n + ")";
        };
        regionFilter.SelectedIndexChanged += (s, e) => count();
        collectionFilter.SelectedIndexChanged += (s, e) => count();
        genreFilter.SelectedIndexChanged += (s, e) => count();
        favoritesFilter.CheckedChanged += (s, e) => count();
        rebuild();   // sem itens, o menu não abriria na primeira vez
        button.DropDownOpening += (s, e) => rebuild();
        return button;
    }
    int ActiveFilters()
    {
        return (regionFilter.SelectedIndex > 0 ? 1 : 0) + (collectionFilter.SelectedIndex > 0 ? 1 : 0)
            + (genreFilter.SelectedIndex > 0 ? 1 : 0) + (favoritesFilter.Checked ? 1 : 0);
    }
    static ToolStripMenuItem FilterChoices(string title, ToolStripComboBox source)
    {
        var menu = new ToolStripMenuItem(title);
        for (int i = 0; i < source.Items.Count; i++)
        {
            int index = i;
            var item = new ToolStripMenuItem(L.T(source.Items[i].ToString())) { Checked = source.SelectedIndex == i };
            item.Click += (s, e) => source.SelectedIndex = index;
            menu.DropDownItems.Add(item);
        }
        return menu;
    }
    static void ConfigureFilter(ToolStripComboBox combo, int width, string[] values)
    {
        combo.AutoSize = false;
        combo.Width = Px(width);
        combo.DropDownStyle = ComboBoxStyle.DropDownList;
        combo.ComboBox.FlatStyle = FlatStyle.Flat; // mantém a seta e a área do botão no tema escuro
        combo.ComboBox.BackColor = Dark.Field;
        combo.ComboBox.ForeColor = Dark.Fg;
        combo.ComboBox.IntegralHeight = false;
        combo.ComboBox.DropDownHeight = Px(280);
        combo.Items.AddRange(values);
        combo.SelectedIndex = 0;
    }
    void RefreshFilterOptions()
    {
        if (refreshingFilters || collectionFilter.Items.Count == 0) return;
        refreshingFilters = true;
        string oldCollection = collectionFilter.SelectedItem == null ? L.T("Todas as coleções") : collectionFilter.SelectedItem.ToString();
        string oldGenre = genreFilter.SelectedItem == null ? L.T("Todos os gêneros") : genreFilter.SelectedItem.ToString();
        collectionFilter.Items.Clear();
        collectionFilter.Items.Add(L.T("Todas as coleções"));
        foreach (var value in games.Select(x => (x.Collection ?? "").Trim()).Where(x => x.Length > 0).Distinct(StringComparer.CurrentCultureIgnoreCase).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase)) collectionFilter.Items.Add(value);
        genreFilter.Items.Clear();
        genreFilter.Items.Add(L.T("Todos os gêneros"));
        foreach (var value in games.Select(x => (x.Genre ?? "").Trim()).Where(x => x.Length > 0).Distinct(StringComparer.CurrentCultureIgnoreCase).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase)) genreFilter.Items.Add(value);
        int ci = collectionFilter.Items.IndexOf(oldCollection), gi = genreFilter.Items.IndexOf(oldGenre);
        collectionFilter.SelectedIndex = ci >= 0 ? ci : 0;
        genreFilter.SelectedIndex = gi >= 0 ? gi : 0;
        refreshingFilters = false;
    }
    static Rectangle FlagBox(int x, Rectangle line) { return new Rectangle(x, line.Y + (line.Height - Px(14)) / 2, Px(21), Px(14)); }
    void Fill(Game preferred = null)
    {
        var keep = preferred ?? Selected;
        var sorted = grid.SortedColumn;
        var order = grid.SortOrder;
        RefreshFilterOptions();
        var q = search.Text.Trim().ToLowerInvariant();
        grid.Rows.Clear();
        hovered = null;
        hoverAlpha = 0f;
        selectedCover = null;
        covers.BeginUpdate();
        covers.Items.Clear();
        FitCovers();
        // mesmo jogo mais de uma vez: ganha a bandeira da região
        var same = games.ToLookup(x => CleanTitle(x.Path), StringComparer.CurrentCultureIgnoreCase);
        flagged.Clear();
        var region = regionFilter.SelectedItem == null ? L.T("Todas as regiões") : regionFilter.SelectedItem.ToString();
        var collection = collectionFilter.SelectedItem == null ? L.T("Todas as coleções") : collectionFilter.SelectedItem.ToString();
        var genre = genreFilter.SelectedItem == null ? L.T("Todos os gêneros") : genreFilter.SelectedItem.ToString();
        IEnumerable<Game> visible = games;
        if (favoritesFilter != null && favoritesFilter.Checked) visible = visible.Where(x => x.Fav);
        if (region != L.T("Todas as regiões")) visible = visible.Where(x => string.Equals(x.Region, region, StringComparison.CurrentCultureIgnoreCase));
        if (collection != L.T("Todas as coleções")) visible = visible.Where(x => string.Equals(x.Collection, collection, StringComparison.CurrentCultureIgnoreCase));
        if (genre != L.T("Todos os gêneros")) visible = visible.Where(x => string.Equals(x.Genre, genre, StringComparison.CurrentCultureIgnoreCase));
        if (q.Length > 0) visible = visible.Where(x => (Path.GetFileNameWithoutExtension(x.Path) + " " + x.Code + " " + x.Region + " " + x.Collection + " " + x.Genre + " " + x.Developer + " " + x.Year + " " + x.Notes).ToLowerInvariant().Contains(q));
        int sortMode = sortFilter.SelectedIndex;
        if (sortMode == 1) visible = visible.OrderByDescending(x => x.Pinned).ThenBy(x => Path.GetFileNameWithoutExtension(x.Path), StringComparer.CurrentCultureIgnoreCase);
        else if (sortMode == 2) visible = visible.OrderByDescending(x => x.Pinned).ThenByDescending(x => x.Last).ThenBy(x => Path.GetFileNameWithoutExtension(x.Path), StringComparer.CurrentCultureIgnoreCase);
        else if (sortMode == 3) visible = visible.OrderByDescending(x => x.Pinned).ThenByDescending(x => x.Seconds).ThenBy(x => Path.GetFileNameWithoutExtension(x.Path), StringComparer.CurrentCultureIgnoreCase);
        else visible = visible.OrderByDescending(x => x.Pinned).ThenByDescending(x => x.Fav).ThenBy(x => Path.GetFileName(x.Path), StringComparer.CurrentCultureIgnoreCase);
        var visibleGames = visible.ToList();
        foreach (var g in visibleGames)
        {
            var title = Path.GetFileNameWithoutExtension(g.Path);
            var clean = CleanTitle(g.Path);
            var copies = same[clean].ToList();
            // Toda ROM com país conhecido mostra sua bandeira, mesmo sem outra edição na biblioteca.
            if (Flags.Has(g.Region)) flagged.Add(g);
            // mesma região (ou região desconhecida): só o nome completo diferencia
            if (copies.Count == 1 || Flags.Has(g.Region) && copies.Count(x => x.Region == g.Region) == 1) title = clean;
            int i = grid.Rows.Add((g.Pinned ? "📌 " : "") + (g.Fav ? "★ " : "") + title, g.Code, L.T(g.Region), g.Size / 1048576.0,
                g.Seconds == 0 ? null : (object)(g.Seconds / 3600.0), g.Last == 0 ? null : (object)new DateTime(g.Last));
            grid.Rows[i].Tag = g;
            if (flagged.Contains(g)) grid.Rows[i].Cells[0].Style.Padding = new Padding(Px(28), 0, 0, 0);
            if (!showCovers) continue;
var item = covers.Items.Add(new ListViewItem((g.Pinned ? "📌 " : "") + (g.Fav ? "★ " : "") + title) { Tag = g });
            if (g == keep) { item.Selected = true; selectedCover = g; }
        }
        covers.EndUpdate();
        FitCovers();
        coverGrid.Invalidate();
        // Sem nada marcado, a primeira capa fica selecionada como destino do botão Jogar.
        if (covers.Items.Count > 0 && selectedCover == null)
        {
            covers.Items[0].Selected = true;
            selectedCover = covers.Items[0].Tag as Game;
        }
        if (sorted != null && sortFilter.SelectedIndex == 0) grid.Sort(sorted, order == SortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending);
        foreach (DataGridViewRow r in grid.Rows) if (r.Tag == keep) { grid.CurrentCell = r.Cells[0]; break; }
        status.Text = games.Count == 0 ? L.T("Clique em Abrir ou arraste seus jogos para cá.")
            : visibleGames.Count + L.T(" de ") + games.Count + (games.Count == 1 ? L.T(" jogo") : L.T(" jogos"));
    }
    void Hover(ListViewItem item)
    {
        if (item == hovered) return;
        hovered = item;
        coverGrid.Cursor = item == null ? Cursors.Default : Cursors.Hand;
        if (coverAnimation != null) coverAnimation.Start();
        coverGrid.Invalidate();
    }
    // Grade de cards com colunas calculadas pelo espaço real da janela.
    int CoverGap { get { return Px(18); } }
    int CoverColumns
    {
        get
        {
            int wide = Math.Max(1, coverGrid.ClientSize.Width);
            int target = Px(250), gap = CoverGap;
            return Math.Max(1, (wide + gap) / (target + gap));
        }
    }
    int CoverCardWidth
    {
        get
        {
            int gap = CoverGap, cols = CoverColumns;
            int width = (coverGrid.ClientSize.Width - gap * (cols + 1)) / cols;
            return Math.Max(Px(90), Math.Min(Px(250), width));
        }
    }
    void FitCovers()
    {
        int wide = coverGrid.ClientSize.Width, high = coverGrid.ClientSize.Height;
        if (wide <= 0 || high <= 0) return;
        int w = CoverCardWidth;
        Covers.SetSize(w);
        int gap = CoverGap, cols = CoverColumns;
        int count = Math.Max(1, covers.Items.Count);
        int rows = (count + cols - 1) / cols;
        int itemHeight = Covers.Height + Px(36);
        coverGrid.AutoScrollMinSize = new Size(0, gap + rows * (itemHeight + gap));
        coverGrid.Invalidate();
    }
    Rectangle CoverBounds(int index)
    {
        int gap = CoverGap, cols = CoverColumns, width = CoverCardWidth;
        int itemHeight = Covers.Height + Px(36);
        var scroll = coverGrid.AutoScrollPosition;
        int x = gap + (index % cols) * (width + gap) + scroll.X;
        int y = gap + (index / cols) * (itemHeight + gap) + scroll.Y;
        return new Rectangle(x, y, width, itemHeight);
    }
    ListViewItem CoverAt(Point point)
    {
        for (int i = 0; i < covers.Items.Count; i++)
            if (CoverBounds(i).Contains(point)) return covers.Items[i];
        return null;
    }
    void SelectCover(ListViewItem item)
    {
        if (item == null) return;
        foreach (ListViewItem other in covers.Items) if (other.Selected && other != item) other.Selected = false;
        item.Selected = true;
        item.Focused = true;
        selectedCover = item.Tag as Game;
        coverGrid.Invalidate();
    }
    void CoverGridKeyDown(object sender, KeyEventArgs e)
    {
        if (covers.Items.Count == 0) return;
        int current = covers.SelectedItems.Count == 0 ? 0 : covers.Items.IndexOf(covers.SelectedItems[0]);
        int next = current, cols = CoverColumns;
        switch (e.KeyCode)
        {
            case Keys.Left: next = Math.Max(0, current - 1); break;
            case Keys.Right: next = Math.Min(covers.Items.Count - 1, current + 1); break;
            case Keys.Up: next = Math.Max(0, current - cols); break;
            case Keys.Down: next = Math.Min(covers.Items.Count - 1, current + cols); break;
            case Keys.Home: next = 0; break;
            case Keys.End: next = covers.Items.Count - 1; break;
            case Keys.Enter: Play(); e.Handled = true; return;
            case Keys.Delete: RemoveSelected(); e.Handled = true; return;
            default: return;
        }
        SelectCover(covers.Items[next]);
        var bounds = CoverBounds(next);
        if (bounds.Top < 0) coverGrid.AutoScrollPosition = new Point(0, Math.Max(0, next / cols * (Covers.Height + Px(36))));
        else if (bounds.Bottom > coverGrid.ClientSize.Height) coverGrid.AutoScrollPosition = new Point(0, Math.Max(0, next / cols * (Covers.Height + Px(36)) - coverGrid.ClientSize.Height + bounds.Height));
        coverGrid.Invalidate();
        e.Handled = true;
    }
    void DrawCoverGrid(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Dark.Bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 0; i < covers.Items.Count; i++)
        {
            var item = covers.Items[i];
            var game = item.Tag as Game;
            if (game == null) continue;
            var cell = CoverBounds(i);
            if (!e.ClipRectangle.IntersectsWith(cell)) continue;
            var card = Covers.Get(dataDir, game.Path);
            int x = cell.X + (cell.Width - card.Width) / 2;
            g.DrawImage(card, x, cell.Y, card.Width, card.Height);
            if (item == hovered && hoverAlpha > 0f)
            {
                var hoverArt = (Rectangle)card.Tag;
                hoverArt.Offset(x, cell.Y);
                using (var path = Mapping.Round(hoverArt, Px(6)))
                using (var overlay = new SolidBrush(Color.FromArgb((int)(30 * hoverAlpha), Color.White)))
                using (var pen = new Pen(Color.FromArgb((int)(110 * hoverAlpha), Pal.Accent), Px(1.5f)))
                { g.FillPath(overlay, path); g.DrawPath(pen, path); }
            }
            if (item.Selected)
            {
                var art = (Rectangle)card.Tag;
                art.Offset(x, cell.Y);
                using (var path = Mapping.Round(art, Px(6)))
                using (var pen = new Pen(Pal.Id == 0 ? Dark.Yellow : Pal.Select, Px(4))) g.DrawPath(pen, path);
            }
            var line = new Rectangle(cell.X, cell.Y + card.Height + Px(4), cell.Width, Px(28));
            if (flagged.Contains(game))
            {
                int text = TextRenderer.MeasureText(g, item.Text, covers.Font, line.Size, TextFormatFlags.NoPrefix).Width;
                int width = Math.Min(text, line.Width - Px(27));
                int left = line.X + (line.Width - width - Px(27)) / 2;
                Flags.Draw(g, game.Region, FlagBox(left, line));
                line = new Rectangle(left + Px(27), line.Y, width, line.Height);
            }
            TextRenderer.DrawText(g, item.Text, covers.Font, line, Dark.Fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
        }
    }
    void Properties() { GameDetailsDialog(); }
    void ToggleFav()
    {
        var g = Selected;
        if (g == null) return;
        g.Fav = !g.Fav; SaveLibrary(); Fill();
    }
    void TogglePin()
    {
        var g = Selected;
        if (g == null) return;
        g.Pinned = !g.Pinned;
        SaveLibrary(); Fill(g);
        status.Text = g.Pinned ? L.T("Jogo fixado no topo.") : L.T("Jogo desafixado.");
    }
    void ShowInFolder()
    {
        if (Selected != null) Process.Start("explorer.exe", "/select,\"" + Selected.Path + "\"");
    }
    Game Selected
    {
        get
        {
            if (showCovers)
            {
                if (selectedCover != null) return selectedCover;
                var item = covers.Items.Cast<ListViewItem>().FirstOrDefault(x => x.Selected);
                return item == null ? null : item.Tag as Game;
            }
            return grid.CurrentRow == null ? null : grid.CurrentRow.Tag as Game;
        }
    }
    string ViewFile { get { return Path.Combine(dataDir, "vista_lista.txt"); } }
    void ToggleView()
    {
        var keep = Selected;
        showCovers = !showCovers;
        coversHost.Visible = coverGrid.Visible = showCovers;
        grid.Visible = !showCovers;
        viewButton.Text = showCovers ? L.T("☰ Lista") : L.T("▦ Grade");
        if (showCovers) File.Delete(ViewFile); else File.WriteAllText(ViewFile, "");
        Fill(keep);
        foreach (ListViewItem item in covers.Items) if (item.Tag == keep) { SelectCover(item); break; }
        foreach (DataGridViewRow r in grid.Rows) if (grid.Visible && r.Tag == keep) grid.CurrentCell = r.Cells[0];
    }
    void ChooseCover() { ChooseCover(null); }
    void ChooseCover(Game specific)
    {
        var g = specific ?? Selected;
        if (g == null) return;
        try { Covers.Choose(this, dataDir, g.Path); }
        catch (IOException ex) { MessageBox.Show(this, L.T("Não foi possível salvar a capa:\n") + ex.Message, "Hexa4"); }
        catch (UnauthorizedAccessException ex) { MessageBox.Show(this, L.T("Não foi possível salvar a capa:\n") + ex.Message, "Hexa4"); }
        Fill();
    }
    void ChooseBackground() { ChooseBackground(null); }
    void ChooseBackground(Game specific)
    {
        var g = specific ?? Selected;
        if (g == null) return;
        try
        {
            if (Covers.ChooseBackground(this, dataDir, g.Path)) status.Text = L.T("Imagem de fundo atualizada.");
        }
        catch (IOException ex) { MessageBox.Show(this, L.T("Não foi possível salvar a imagem de fundo:\n") + ex.Message, "Hexa4"); }
        catch (UnauthorizedAccessException ex) { MessageBox.Show(this, L.T("Não foi possível salvar a imagem de fundo:\n") + ex.Message, "Hexa4"); }
    }
    void RemoveBackground()
    {
        var g = Selected;
        if (g == null) return;
        try { Covers.RemoveBackground(dataDir, g.Path); status.Text = L.T("Imagem de fundo removida."); }
        catch (IOException ex) { MessageBox.Show(this, L.T("Não foi possível remover a imagem de fundo:\n") + ex.Message, "Hexa4"); }
        catch (UnauthorizedAccessException ex) { MessageBox.Show(this, L.T("Não foi possível remover a imagem de fundo:\n") + ex.Message, "Hexa4"); }
    }
    bool downloading, downloadAgain;
    string NoCoversFile { get { return Path.Combine(dataDir, "sem_capas_auto.txt"); } }
    void AutoDownloadCovers() { if (!File.Exists(NoCoversFile)) DownloadCovers(); }
    void DownloadCovers()
    {
        if (downloading) { downloadAgain = true; return; }
        if (games.Count == 0) return;
        downloading = true;
        status.Text = L.T("Baixando capas…");
        AutoCovers.Run(engineDir, dataDir, games.Select(g => new CoverRequest(g.Path, g.Crc, g.Region)).ToList(), (rom, count, total) =>
        {
            if (IsDisposed) return;
            if (rom != null) coverGrid.Invalidate();   // a capa aparece assim que chega
            if (engine == null) status.Text = L.T("Baixando capas…") + " " + count + "/" + total;
        }, message =>
        {
            downloading = false;
            if (IsDisposed) return;
            Fill();
            if (engine == null && message != null) status.Text = message;
            if (downloadAgain) { downloadAgain = false; AutoDownloadCovers(); }
        });
    }
    void CheatsDialog()
    {
        var g = engine != null ? playing : Selected;
        if (g != null && (libretroSession || (engine == null && IsParallelFor(g))))
        {
            MessageBox.Show(this, L.T("Para esta sessão Libretro, abra o menu do RetroArch com F1 e use Quick Menu > Cheats. Os códigos GameShark do banco Mupen não são convertidos automaticamente entre cores."), "Hexa4 — Libretro");
            return;
        }
        if (g != null) Cheats.Dialog(this, engineDir, dataDir, g.Crc, Path.GetFileNameWithoutExtension(g.Path));
    }
    void OpenFiles()
    {
        using (var d = new OpenFileDialog { Multiselect = true, Filter = L.T("Jogos de N64|*.z64;*.n64;*.v64;*.zip") })
            if (d.ShowDialog(this) == DialogResult.OK)
            {
                int bad = 0;
                foreach (var f in d.FileNames) if (!Add(f)) bad++;
                SaveLibrary(); search.Text = ""; Fill(); AutoDownloadCovers();
                if (bad > 0) MessageBox.Show(this, bad + L.T(" arquivo(s) não puderam ser adicionados."), "Hexa4");
            }
    }
    void OpenFolder()
    {
        using (var d = new FolderBrowserDialog { Description = L.T("Escolha a pasta com os jogos") })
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
            if (entry == null) throw new InvalidDataException(L.T("O .zip não contém um jogo de N64."));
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
    void ToggleLight()
    {
        lightButton.Checked = !lightButton.Checked;
        Directory.CreateDirectory(dataDir);
        if (lightButton.Checked) File.WriteAllText(LightFile, ""); else File.Delete(LightFile);
        status.Text = lightButton.Checked ? L.T("Modo desempenho ligado. Vale a partir da próxima partida.") : L.T("Modo desempenho desligado.");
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
        status.Text = mode == null ? L.T("Este jogo segue a opção Modo desempenho.") : mode == "leve" ? L.T("Este jogo sempre abre em modo desempenho.") : L.T("Este jogo sempre abre em modo normal.");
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
        var g = engine != null ? playing : Selected;
        if (g != null && (libretroSession || (engine == null && IsParallelFor(g))))
        {
            MessageBox.Show(this, L.T("O RetroArch mantém saves e estados em uma pasta própria por jogo. SRAM é gravada ao sair; use F5/F7 para estados. Os saves Libretro não podem ser importados nos slots Mupen64Plus."), "Hexa4 — Libretro");
            return;
        }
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
            status.Text = L.T("Atalho criado na área de trabalho: ") + title;
        }
        catch (Exception ex) { MessageBox.Show(this, L.T("Não foi possível criar o atalho:\n") + ex.Message, "Hexa4"); }
    }
    void OpenFromShortcut(string rom)
    {
        if (!File.Exists(rom) || !Add(rom)) { MessageBox.Show(this, L.T("O jogo deste atalho não foi encontrado:\n") + rom, "Hexa4"); return; }
        SaveLibrary(); Fill();
        foreach (ListViewItem item in covers.Items)
            if (((Game)item.Tag).Path.Equals(rom, StringComparison.OrdinalIgnoreCase)) { SelectCover(item); break; }
        foreach (DataGridViewRow r in grid.Rows)
            if (!showCovers && ((Game)r.Tag).Path.Equals(rom, StringComparison.OrdinalIgnoreCase)) grid.CurrentCell = r.Cells[0];
        var g = Selected;
        if (g != null && g.Path.Equals(rom, StringComparison.OrdinalIgnoreCase)) Play();
    }
    void Play() { Start(false); }
    void Play(Game game) { Start(false, game); }
    void Resume() { Start(true); }
    void Start(bool resume, Game specific = null)
    {
        var g = specific ?? Selected;
        if (g == null) { pendingDdLaunch = null; pendingNetplayLaunch = null; OpenFiles(); return; }
        if (engine != null) { pendingDdLaunch = null; pendingNetplayLaunch = null; return; }
        var mine = PerGame.Load(dataDir, g.Path);
        string useBackend = String.IsNullOrEmpty(mine.Backend) ? graphicsBackend : mine.Backend;
        bool useParallel = pendingNetplayLaunch != null || (pendingDdLaunch == null && useBackend == "parallel");
        var state = Saves.ContinueFile(dataDir, g.Path);
        if (resume && !useParallel && !File.Exists(state))
        {
            MessageBox.Show(this, L.T("Este jogo ainda não tem um ponto para continuar.\nSaia segurando Esc ou pelo botão Parar para criar um."), "Hexa4");
            pendingDdLaunch = null; pendingNetplayLaunch = null;
            return;
        }
        if (useParallel)
        {
            if (resume && !HasParallelResumeState(g))
            {
                MessageBox.Show(this, L.T("Este jogo ainda não tem um estado do RetroArch para continuar. Inicie o jogo normalmente pelo motor Libretro e feche-o para criar um estado automático."), "Hexa4 — Libretro");
                pendingDdLaunch = null; pendingNetplayLaunch = null;
                return;
            }
            if (!EnsureParallelReady()) { pendingNetplayLaunch = null; pendingDdLaunch = null; return; }
        }
        var mupenExe = Path.Combine(engineDir, "mupen64plus-ui-console.exe");
        if (!useParallel)
        {
            if (!File.Exists(mupenExe))
            {
                MessageBox.Show(this, L.T("A pasta \"motor\" não foi encontrada. Extraia o .zip inteiro antes de abrir o programa."), "Hexa4");
                pendingDdLaunch = null; pendingNetplayLaunch = null;
                return;
            }
        }
        if (!useParallel && pendingDdLaunch == null && mine.OptimizationProfile < 0)
        {
            int chosenProfile;
            if (!AskOptimizationProfile(g, out chosenProfile)) { pendingDdLaunch = null; pendingNetplayLaunch = null; return; }
            mine.OptimizationProfile = chosenProfile;
            try { mine.Save(dataDir, g.Path); }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.T("Não foi possível salvar o perfil de otimização:\n") + ex.Message, "Hexa4");
                pendingDdLaunch = null; pendingNetplayLaunch = null;
                return;
            }
        }
        StreamWriter log = null;
        try
        {
            var rom = g.Path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? Unzip(g.Path) : g.Path;
            var saves = Path.Combine(dataDir, "saves");
            var backup = Path.Combine(dataDir, "saves_backup");
            var cheatData = useParallel ? null : Cheats.Prepare(engineDir, dataDir, g.Crc);
            var shots = Path.Combine(dataDir, "capturas");
            Directory.CreateDirectory(shots);
            if (!useParallel) Saves.Backup(saves, backup); // Libretro keeps its own per-game SRAM/state folders.
            bool light = pendingDdLaunch == null && UseLight(g);
            // Mupen64Plus e Libretro usam formatos de save-state diferentes.
            // O caminho Libretro usa savestate_auto_load e diretórios isolados por jogo.
            bool later = !useParallel && resume && Saves.Restore(saves, state);
            // ajustes próprios do jogo por cima dos gerais
            var useVideo = mine.Video != "" ? mine.Video : video;
            var useResolution = mine.Resolution != "" ? mine.Resolution : resolution;
            int useAspect = mine.Aspect >= 0 ? mine.Aspect : aspect;
            bool useVsync = mine.Vsync < 0 ? vsync : mine.Vsync == 1;
            bool useSmooth = mine.Smooth < 0 ? smooth : mine.Smooth == 1;
            bool useFps = mine.Fps < 0 ? fps : mine.Fps == 1;
            bool useSharp = mine.Sharp < 0 ? sharp : mine.Sharp == 1;
            playingCrt = mine.Crt < 0 ? crt : mine.Crt == 1;
            int useGlideScale = mine.GlideScale > 0 ? mine.GlideScale : glideScale;
            int useGlideMsaa = mine.GlideMsaa >= 0 ? mine.GlideMsaa : (glideMsaa >= 0 ? glideMsaa : (useSmooth ? 4 : 0));
            int useGlideAnisotropy = mine.GlideAnisotropy >= 0 ? mine.GlideAnisotropy : glideAnisotropy;
            int useGlideBilinear = mine.GlideBilinear >= 0 ? mine.GlideBilinear : glideBilinear;
            bool useGlideFxaa = mine.GlideFxaa < 0 ? glideFxaa : mine.GlideFxaa == 1;
            bool useGlideNative2D = mine.GlideNative2D < 0 ? glideNative2D : mine.GlideNative2D == 1;
            bool useGlideFix2D = mine.GlideFix2D < 0 ? glideFix2D : mine.GlideFix2D == 1;
            bool useGlideHd = mine.GlideHd < 0 ? glideHdTextures : mine.GlideHd == 1;
            string useGlideTexturePath = !String.IsNullOrEmpty(mine.GlideTexturePath) ? mine.GlideTexturePath : glideTexturePath;
            ApplyOptimizationProfile(mine.OptimizationProfile, useVideo, ref useGlideScale, ref useGlideMsaa, ref useGlideAnisotropy, ref useSmooth, ref useGlideFxaa, ref useGlideHd);
            if (String.IsNullOrEmpty(useGlideTexturePath)) useGlideTexturePath = Path.Combine(dataDir, "texturas-hd");
            if (useGlideHd) Directory.CreateDirectory(useGlideTexturePath);
            if (useParallel)
            {
                StartParallelGame(g, rom, resume, useVsync, useResolution, pendingNetplayLaunch);
                log = null; // o processo e seus handlers passam a controlar o arquivo de log
                return;
            }
            libretroSession = false;
            // Só passa estes parâmetros ao GLideN64; outros plugins não reconhecem estas opções.
            string glideArgs = useVideo == "GLideN64" && HasGliden && !light ? String.Join(" ", new[] {
                "--set", "Video-GLideN64[UseNativeResolutionFactor]=" + useGlideScale,
                "--set", "Video-GLideN64[MultiSampling]=" + useGlideMsaa,
                "--set", "Video-GLideN64[FXAA]=" + useGlideFxaa,
                "--set", "Video-GLideN64[anisotropy]=" + useGlideAnisotropy,
                "--set", "Video-GLideN64[bilinearMode]=" + useGlideBilinear,
                "--set", "Video-GLideN64[EnableNativeResTexrects]=" + (useGlideNative2D ? 1 : 0),
                "--set", "Video-GLideN64[CorrectTexrectCoords]=" + (useGlideFix2D ? 1 : 0),
                "--set", "Video-GLideN64[EnableFBEmulation]=True",
                "--set", "Video-GLideN64[txHiresEnable]=" + useGlideHd,
                "--set", "Video-GLideN64[txHiresTextureFileStorage]=True",
                "--set", Q("Video-GLideN64[txPath]=" + useGlideTexturePath)
            }) : "";
            string ddArgs = pendingDdLaunch == null ? "" : "--dd-ipl-rom " + Q(pendingDdLaunch.Ipl) + " --dd-disk " + Q(pendingDdLaunch.WorkingDisk);
            var args = string.Join(" ", new[] {
                "--nosaveoptions",
                fullscreen ? "--fullscreen" : "--windowed",
                "--resolution", light ? "640x480" : useResolution,
                "--gfx", "mupen64plus-video-" + (light ? "rice" : useVideo == "GLideN64" && !HasGliden ? "glide64mk2" : useVideo) + ".dll",
                light ? "--emumode 2 --rsp mupen64plus-rsp-hle.dll" : "",
                "--plugindir", Q(engineDir), "--datadir", Q(cheatData ?? engineDir), "--configdir", Q(dataDir),
                "--sshotdir", Q(shots),
                "--set", "Video-General[VerticalSync]=" + (useVsync && !light),
                // sem a versão, o Rice apaga os ajustes abaixo ao iniciar
                "--set", "Video-Rice[Version]=1.0",
                "--set", "Video-Rice[SkipFrame]=" + light,
                "--set", "Video-Rice[FastTextureLoading]=" + light,
                "--set", "Video-Rice[ShowFPS]=" + useFps,
                "--set", "Video-Glide64mk2[vsync]=" + useVsync,
                "--set", "Video-Glide64mk2[aspect]=" + useAspect,
                "--set", "Video-Glide64mk2[show_fps]=" + (useFps ? 1 : 0),
                "--set", "Video-Glide64mk2[wrpAntiAliasing]=" + (useSmooth ? 4 : 0),
                "--set", "Video-Glide64mk2[wrpAnisotropic]=" + useSmooth,
                "--set", "Video-Rice[MultiSampling]=" + (useSmooth && !light ? 4 : 0),
                "--set", "Video-Rice[AnisotropicFiltering]=" + (useSmooth && !light ? 4 : 0),
                "--set", "Video-GLideN64[AspectRatio]=" + (useAspect == 0 ? 1 : useAspect == 1 ? 2 : 0),
                "--set", "Video-GLideN64[MultiSampling]=" + useGlideMsaa,
                "--set", "Video-GLideN64[ShowFPS]=" + useFps,
                "--set", Q("Core[SaveStatePath]=" + saves),
                "--set", Q("Core[SaveSRAMPath]=" + saves),
                "--set", "Audio-SDL[VOLUME_DEFAULT]=" + volume,
                "--set", "Video-Glide64mk2[filtering]=" + (useSharp ? 2 : -1),
                "--set", "Video-Rice[ForceTextureFilter]=" + (useSharp ? 1 : 0),
                PerGame.Controls(dataDir, g.Path).Args(),
                "--set", Q("CoreEvents[Kbd Mapping Stop]=0"),
                cheatData == null ? "" : "--cheats all",
                resume && !later ? "--savestate " + Q(state) : "",
                ddArgs,
                glideArgs,
                Q(rom) });
            var info = new ProcessStartInfo(mupenExe, args) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = engineDir, RedirectStandardOutput = true, RedirectStandardError = true };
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
            pendingDdLaunch = null;
            pendingNetplayLaunch = null;
            UiSounds.Launch();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            engine = p;
            loadPending = later;
            windowSince = null;
            playing = g;
            playStart = DateTime.Now;
            g.Last = playStart.Ticks;
            SaveLibrary();
            status.Text = L.T("Jogando") + (light ? L.T(" (desempenho)") : "") + (useAspect != 0 && (light || useVideo == "rice") ? L.T(" (o vídeo Rice ignora o formato de tela)") : "") + ": " + Path.GetFileNameWithoutExtension(g.Path) + L.T("  —  segure Esc para sair, Alt+Enter alterna tela cheia, F5 salva, F7 carrega, P pausa, F acelera, Shift+Tab overlay, F12 captura");
        }
        catch (Exception ex)
        {
            if (log != null) log.Dispose();
            pendingDdLaunch = null;
            pendingNetplayLaunch = null;
            MessageBox.Show(this, L.T("Não foi possível abrir o jogo:\n") + ex.Message, "Hexa4");
        }
    }
    void Stop()
    {
        if (engine == null || engine.HasExited) return;
        if (!loadPending) SaveState();   // sem carregar o ponto, salvar apagaria o progresso
        engine.CloseMainWindow();                       // fecha normalmente para gravar o save
        if (!engine.WaitForExit(5000)) { engine.Kill(); engine.WaitForExit(2000); }
    }
    // grava o ponto de "Continuar" no slot 9 e confere se o arquivo apareceu; tenta até 3 vezes
    void SaveState()
    {
        if (libretroSession)
        {
            engine.Refresh();
            if (!Keyboard.Focused(engine.Id)) { Keyboard.SetForegroundWindow(engine.MainWindowHandle); System.Threading.Thread.Sleep(250); }
            Keyboard.Tap(0x74, engine.Id); // F5 configurado no RetroArch
            System.Threading.Thread.Sleep(700);
            return;
        }
        var saves = Path.Combine(dataDir, "saves");
        for (int attempt = 0; attempt < 3 && !engine.HasExited; attempt++)
        {
            engine.Refresh();
            if (!Keyboard.Focused(engine.Id))
            {
                Keyboard.SetForegroundWindow(engine.MainWindowHandle);
                System.Threading.Thread.Sleep(300);
            }
            var since = DateTime.Now;
            if (!Keyboard.Tap(0x39, engine.Id) || !Keyboard.Tap(0x74, engine.Id)) continue;   // 9, F5
            for (int i = 0; i < 20; i++)
            {
                System.Threading.Thread.Sleep(100);
                if (!Saves.StateSince(saves, since)) continue;
                System.Threading.Thread.Sleep(500);   // deixa o motor terminar de gravar
                return;
            }
        }
    }
    // espera a janela do jogo aparecer e carrega o slot 9
    void CheckResume()
    {
        if (!loadPending || libretroSession || engine == null || engine.HasExited) return;
        engine.Refresh();
        if (engine.MainWindowHandle == IntPtr.Zero) return;
        if (windowSince == null) windowSince = DateTime.Now;
        if ((DateTime.Now - windowSince.Value).TotalMilliseconds < 3000) return;
        if (!Keyboard.Focused(engine.Id)) return;   // tenta de novo quando o jogo voltar ao foco
        // perdeu o foco no meio: continua pendente e tenta de novo
        if (!Keyboard.Tap(0x39, engine.Id) || !Keyboard.Tap(0x76, engine.Id)) return;   // 9, F7
        loadPending = false;
        Keyboard.Tap(0x30, engine.Id);   // volta ao slot 0, o padrão do F5/F7
    }
    void CheckTube()
    {
        if (engine == null || engine.HasExited || !playingCrt)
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
        if (quickOverlay != null || ignoreEscAfterOverlay)
        {
            if (!Keyboard.EscDown) ignoreEscAfterOverlay = false;
            escSince = null;
            return;
        }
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
        WatchSlots();
        if (engine == null || !engine.HasExited) return;
        int code = engine.ExitCode;
        engine = null;
        bool captured = true;
        if (playing != null && !libretroSession)
        {
            captured = false;
            try { captured = Saves.Capture(Path.Combine(dataDir, "saves"), playStart, Saves.ContinueFile(dataDir, playing.Path)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        if (playing != null && !libretroSession)
            try { Slots.Watch(dataDir, playing.Path, playStart, IntPtr.Zero, false, true); }   // save feito logo antes de sair
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        if (playing != null && !libretroSession)
            try { MySaves.Collect(dataDir, playing.Path, playStart); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        if (playing != null) { playing.Seconds += (long)(DateTime.Now - playStart).TotalSeconds; playing = null; SaveLibrary(); }
        bool wasLibretro = libretroSession;
        libretroSession = false;
        Fill();
        DeleteTemp();
        if (!captured && !wasLibretro) status.Text = L.T("O ponto de \"Continuar\" não foi salvo nesta partida. Saia com Esc ou pelo botão Parar.");
        if (code != 0) status.Text = L.T("O jogo fechou com erro ") + code + L.T(". Detalhes em dados\\registro.txt");
    }

    /* ---------- janelas ---------- */
    bool HasGliden { get { return File.Exists(Path.Combine(engineDir, "mupen64plus-video-GLideN64.dll")); } }
    void GraphicsDialog()
    {
        using (var d = Dialog(L.T("Gráficos e som"), 380, 555))
        {
            var videoBox = Group(d, L.T("Vídeo"), 10, 252);
            var imageBox = Group(d, L.T("Imagem"), 270, 108);
            var soundBox = Group(d, "Som", 385, 62);
            var backendItems = new[] { L.T("Mupen64Plus + GLideN64 (OpenGL)"), L.T("RetroArch + ParaLLEl-RDP (Vulkan)") };
            var backend = Combo(videoBox, L.T("Motor gráfico"), 22, backendItems, graphicsBackend == "parallel" ? backendItems[1] : backendItems[0]);
            var videos = new List<string> { "glide64mk2", "rice" };
            if (HasGliden) videos.Add("GLideN64");
            var vid = Combo(videoBox, L.T("Plugin de vídeo Mupen"), 58, videos.ToArray(), video);
            var resolutionItems = new List<string> { "640x480", "960x720", "1280x960", "1440x1080", "1920x1440", "2560x1920", "1280x720", "1920x1080", "2560x1440" };
            if (!resolutionItems.Contains(resolution)) resolutionItems.Add(resolution);
            var res = Combo(videoBox, L.T("Resolução"), 94, resolutionItems.ToArray(), resolution);
            res.DropDownStyle = ComboBoxStyle.DropDown;
            res.AutoCompleteMode = AutoCompleteMode.SuggestAppend; res.AutoCompleteSource = AutoCompleteSource.ListItems;
            var asp = Combo(videoBox, L.T("Formato de tela"), 130, Aspects, Aspects[aspect]);
            var full = Check(videoBox, L.T("Tela cheia"), 166, fullscreen);
            var sync = Check(videoBox, L.T("Sincronização vertical"), 191, vsync);
            var rate = Check(videoBox, "Mostrar FPS", 216, fps);
            Action updateBackend = () =>
            {
                bool mupen = backend.SelectedIndex == 0;
                vid.Enabled = mupen; res.Enabled = true; asp.Enabled = mupen; rate.Enabled = mupen;
            };
            backend.SelectedIndexChanged += (s, e) => updateBackend();
            updateBackend();
            var soft = Check(imageBox, L.T("Suavizar serrilhado e texturas"), 24, smooth);
            var crisp = Check(imageBox, L.T("Texturas nítidas (pixeladas)"), 49, sharp);
            var tv = Check(imageBox, "CRT", 74, crt);
            soft.Enabled = backend.SelectedIndex == 0; crisp.Enabled = backend.SelectedIndex == 0; tv.Enabled = backend.SelectedIndex == 0;
            backend.SelectedIndexChanged += (s, e) => { soft.Enabled = crisp.Enabled = tv.Enabled = backend.SelectedIndex == 0; };
            var levels = new[] { "100%", "90%", "80%", "70%", "60%", "50%", "40%", "30%", "20%", "10%", "0%" };
            var vol = Combo(soundBox, L.T("Volume"), 24, levels, volume + "%");
            vol.Enabled = backend.SelectedIndex == 0;
            backend.SelectedIndexChanged += (s, e) => vol.Enabled = backend.SelectedIndex == 0;
            var advanced = new Button { Text = L.T("Avançado GLideN64…"), Left = 12, Top = 455, Width = 205, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg, Enabled = HasGliden && backend.SelectedIndex == 0 };
            advanced.Click += (s, e) => AdvancedGlideDialog(null, null, d);
            backend.SelectedIndexChanged += (s, e) => advanced.Enabled = HasGliden && backend.SelectedIndex == 0;
            var setup = new Button { Text = L.T("Configurar RetroArch…"), Left = 222, Top = 455, Width = 145, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            setup.Click += (s, e) => ParallelSetupDialog();
            d.Controls.Add(advanced); d.Controls.Add(setup);
            var ok = new Button { Text = L.T("Salvar"), Left = 270, Top = 510, Width = 100, Height = 28, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field };
            d.Controls.Add(ok); d.AcceptButton = ok;
            d.Scale(new SizeF(Zoom, Zoom));
            if (d.ShowDialog(this) != DialogResult.OK) return;
            if (!ValidOutputResolution(res.Text))
            {
                MessageBox.Show(this, L.T("Digite a resolução no formato largura x altura (por exemplo, 1920x1080). Use largura de 320 a 7680 e altura de 240 a 4320."), "Hexa4");
                return;
            }
            graphicsBackend = backend.SelectedIndex == 1 ? "parallel" : "mupen";
            resolution = NormalizeOutputResolution(res.Text);
            video = vid.Text; aspect = asp.SelectedIndex;
            fullscreen = full.Checked; smooth = soft.Checked; vsync = sync.Checked; fps = rate.Checked;
            if (backend.SelectedIndex == 0) volume = int.Parse(vol.Text.TrimEnd('%'));
            sharp = crisp.Checked; crt = tv.Checked;
            SaveSettings();
        }
    }
    static bool ValidOutputResolution(string text)
    {
        if (String.IsNullOrWhiteSpace(text)) return false;
        var parts = text.Trim().ToLowerInvariant().Split('x');
        int width, height;
        return parts.Length == 2 && int.TryParse(parts[0].Trim(), out width) && int.TryParse(parts[1].Trim(), out height)
            && width >= 320 && width <= 7680 && height >= 240 && height <= 4320;
    }
    static string NormalizeOutputResolution(string text)
    {
        var parts = text.Trim().ToLowerInvariant().Split('x');
        return int.Parse(parts[0].Trim()).ToString() + "x" + int.Parse(parts[1].Trim()).ToString();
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
        if (libretroSession)
        {
            MessageBox.Show(this, L.T("O mapeamento de controles desta janela pertence ao Mupen64Plus. Para esta sessão Libretro, configure os controles no menu do RetroArch (F1)."), "Hexa4 — Libretro");
            return;
        }
        using (var d = new Mapping(engineDir, dataDir)) d.ShowDialog(this);
    }

    /* ---------- preferências ---------- */
    string SidebarWidthFile { get { return Path.Combine(dataDir, "largura_barra.txt"); } }
    int LoadSidebarWidth()
    {
        try
        {
            int saved;
            if (File.Exists(SidebarWidthFile) && int.TryParse(File.ReadAllText(SidebarWidthFile).Trim(), out saved))
                return Math.Max(142, Math.Min(280, saved));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return 166;
    }
    void SaveSidebarWidth()
    {
        try
        {
            Directory.CreateDirectory(dataDir);
            int logicalWidth = (int)Math.Round(sideBar.Width / Math.Max(Zoom, 0.1f));
            File.WriteAllText(SidebarWidthFile, Math.Max(142, Math.Min(280, logicalWidth)).ToString());
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    void EndSidebarResize()
    {
        if (!resizingSidebar) return;
        resizingSidebar = false;
        sideSplitter.Capture = false;
        sideSplitter.BackColor = Dark.Bg;
        sideSplitter.Invalidate();
        SaveSidebarWidth();
    }
    string SettingsFile { get { return Path.Combine(dataDir, "opcoes.txt"); } }
    void LoadSettings()
    {
        if (!File.Exists(SettingsFile))
        {
            SaveSettings();
            return;
        }
        var v = File.ReadAllLines(SettingsFile);
        // Instalações anteriores não tinham versão de esquema. Migra uma única vez
        // para os padrões pedidos, sem redefinir as preferências em inicializações futuras.
        if (v.Length < 11 || v[10] != SettingsVersion)
        {
            resolution = "1280x960"; video = "GLideN64"; fullscreen = false;
            aspect = 0; smooth = false; vsync = false; fps = false;
            volume = 100; sharp = true; crt = false;
            SaveSettings();
            return;
        }
        if (v.Length < 10) return;
        resolution = v[0]; video = v[1]; fullscreen = v[2] == "True";
        int.TryParse(v[3], out aspect);
        aspect = Math.Max(0, Math.Min(2, aspect));
        smooth = v[4] == "True"; vsync = v[5] == "True"; fps = v[6] == "True";
        int saved;
        if (int.TryParse(v[7], out saved)) volume = Math.Max(0, Math.Min(100, saved));
        sharp = v[8] == "True"; crt = v[9] == "True";
        int advancedValue;
        if (v.Length > 11 && int.TryParse(v[11], out advancedValue) && new[] { 1, 2, 4, 8 }.Contains(advancedValue)) glideScale = advancedValue;
        if (v.Length > 12 && int.TryParse(v[12], out advancedValue) && new[] { -1, 0, 2, 4, 8, 16 }.Contains(advancedValue)) glideMsaa = advancedValue;
        if (v.Length > 13 && int.TryParse(v[13], out advancedValue) && new[] { 0, 2, 4, 8, 16 }.Contains(advancedValue)) glideAnisotropy = advancedValue;
        if (v.Length > 14) glideFxaa = v[14] == "True";
        if (v.Length > 15) glideNative2D = v[15] == "True";
        if (v.Length > 16) glideFix2D = v[16] == "True";
        if (v.Length > 17) glideHdTextures = v[17] == "True";
        if (v.Length > 18) glideTexturePath = v[18];
        if (v.Length > 19 && int.TryParse(v[19], out advancedValue) && advancedValue >= 0 && advancedValue <= 1) glideBilinear = advancedValue;
        if (v.Length > 20 && (v[20] == "mupen" || v[20] == "parallel")) graphicsBackend = v[20];
        if (v.Length > 21) retroArchExe = v[21];
        if (v.Length > 22) parallelCorePath = v[22];
    }
    void SaveSettings()
    {
        Saves.Write(SettingsFile, new[] { resolution, video, fullscreen.ToString(), aspect.ToString(), smooth.ToString(), vsync.ToString(), fps.ToString(), volume.ToString(), sharp.ToString(), crt.ToString(), SettingsVersion,
            glideScale.ToString(), glideMsaa.ToString(), glideAnisotropy.ToString(), glideFxaa.ToString(), glideNative2D.ToString(), glideFix2D.ToString(), glideHdTextures.ToString(), glideTexturePath, glideBilinear.ToString(),
            graphicsBackend, retroArchExe, parallelCorePath });
    }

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

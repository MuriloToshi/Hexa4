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
    public static readonly Color Bg = Color.FromArgb(246, 246, 248), Alt = Color.FromArgb(236, 237, 241), Hi = Color.FromArgb(10, 100, 220), Fg = Color.FromArgb(30, 30, 34),
        Soft = Color.FromArgb(206, 224, 250), Yellow = Color.FromArgb(240, 180, 0), Red = Color.FromArgb(235, 60, 50);
    public static readonly Brush Cut = new SolidBrush(Bg);
    static void Paint(ToolStripItemRenderEventArgs e) { using (var b = new SolidBrush(e.Item.Selected && e.Item.Enabled ? Soft : Bg)) e.Graphics.FillRectangle(b, new Rectangle(Point.Empty, e.Item.Size)); }
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { e.Graphics.Clear(Bg); }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { }
    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) { Paint(e); }
    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e) { Paint(e); }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = e.Item.Enabled ? Fg : Color.Gray; base.OnRenderItemText(e); }
}

class App : Form
{
    readonly string baseDir, dataDir, engineDir;
    readonly List<Game> games = new List<Game>();
    readonly DataGridView grid = new DataGridView();
    readonly ToolStripTextBox search = new ToolStripTextBox();
    readonly ToolStripStatusLabel status = new ToolStripStatusLabel();
    ToolStripButton playButton, stopButton;
    Process engine;
    ToolStripButton lightButton;
    readonly ListView covers = new ListView();
    readonly BackgroundWorker scanner = new BackgroundWorker();
    readonly Queue<string> folders = new Queue<string>();
    DateTime? escSince;

    // preferências
    string resolution = "1280x960", video = "glide64mk2";
    bool fullscreen = true, smooth = true, vsync = true, fps;
    int aspect;
    static readonly string[] Aspects = { "4:3 (original)", "16:9 (panorâmico)", "Esticar" };
    readonly List<string> missing = new List<string>();
    Game playing;
    DateTime playStart;

    static readonly string[] Ext = { ".z64", ".n64", ".v64", ".zip" };

    App()
    {
        baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
        dataDir = Path.Combine(baseDir, "dados");
        engineDir = Path.Combine(baseDir, "motor");
        Directory.CreateDirectory(Path.Combine(dataDir, "saves"));
        LoadSettings();

        Text = "Hexa4";
        var appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ((Form)this).Icon = appIcon;
        Size = new Size(960, 620);
        MinimumSize = new Size(640, 400);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);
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
        grid.RowTemplate.Height = 30;
        grid.ColumnHeadersHeight = 30;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.Columns.Add("title", "Título");
        grid.Columns.Add("code", "Código");
        grid.Columns.Add("region", "Região");
        grid.Columns.Add("size", "Tamanho");
        grid.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        grid.Columns[1].Width = 90;
        grid.Columns[2].Width = 90;
        grid.Columns[3].Width = 100;
        grid.Columns[3].ValueType = typeof(double);
        grid.Columns[3].DefaultCellStyle.Format = "0.0' MB'";
        grid.Columns.Add("played", "Jogado");
        grid.Columns.Add("last", "Último");
        grid.Columns[4].Width = 80;
        grid.Columns[4].ValueType = typeof(double);
        grid.Columns[4].DefaultCellStyle.Format = "0.0' h'";
        grid.Columns[5].Width = 100;
        grid.Columns[5].ValueType = typeof(DateTime);
        grid.Columns[5].DefaultCellStyle.Format = "d";
        var context = new ContextMenuStrip();
        context.Items.AddRange(new ToolStripItem[] { Item("Jogar", Play), Item("Continuar de onde parou", Resume), Item("Cheats…", CheatsDialog), Item("Escolher capa…", ChooseCover), Item("Este jogo: sempre em modo PC fraco", () => SetGameMode("leve")), Item("Este jogo: sempre em modo normal", () => SetGameMode("normal")), Item("Este jogo: seguir o botão PC fraco", () => SetGameMode(null)), Item("Favoritar / desfavoritar", ToggleFav), Item("Mostrar na pasta", ShowInFolder), Item("Remover da lista", RemoveSelected) });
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
        covers.View = View.LargeIcon;
        covers.MultiSelect = false;
        covers.HideSelection = false;
        covers.BorderStyle = BorderStyle.None;
        covers.BackColor = Dark.Bg;
        covers.ForeColor = Dark.Fg;
        covers.LargeImageList = new ImageList { ImageSize = new Size(Covers.Width, Covers.Height), ColorDepth = ColorDepth.Depth32Bit };
        covers.ContextMenuStrip = context;
        covers.ItemActivate += (s, e) => Play();
        covers.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete) RemoveSelected(); };
        covers.Visible = File.Exists(ViewFile);
        grid.Visible = !covers.Visible;
        Controls.Add(covers);

        scanner.DoWork += (s, e) => e.Result = Scan((string)e.Argument);
        scanner.RunWorkerCompleted += ScanDone;

        // barra de ícones
        var bar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, ImageScalingSize = new Size(32, 32), Padding = new Padding(6, 4, 6, 4) };
        bar.Items.Add(Tool("Abrir", "open", OpenFiles));
        playButton = Tool("Jogar", "play", Play);
        stopButton = Tool("Parar", "stop", Stop);
        bar.Items.Add(playButton);
        bar.Items.Add(stopButton);
        bar.Items.Add(Tool("Continuar", "resume", Resume));
        bar.Items.Add(Tool("Capas", "covers", ToggleView));
        bar.Items.Add(new ToolStripSeparator());
        lightButton = new ToolStripButton("PC fraco") { Checked = File.Exists(LightFile), ToolTipText = "Ajustes leves: vídeo Rice, 640x480 e pulo de quadros" };
        lightButton.Click += (s, e) => ToggleLight();
        bar.Items.Add(lightButton);
        bar.Items.Add(Tool("Gráficos", "gfx", GraphicsDialog));
        bar.Items.Add(Tool("Controles", "pad", ControlsDialog));
        search.Alignment = ToolStripItemAlignment.Right;
        search.BorderStyle = BorderStyle.FixedSingle;
        search.AutoSize = false;
        search.Width = 180;
        search.ToolTipText = "Buscar jogo";
        search.TextChanged += (s, e) => Fill();
        search.BackColor = Dark.Alt;
        search.ForeColor = Dark.Fg;
        search.KeyDown += (s, e) => { if (e.KeyCode != Keys.Enter || grid.Rows.Count == 0) return;
            e.SuppressKeyPress = true;
            if (covers.Visible && covers.Items.Count > 0) covers.Items[0].Selected = true;
            Play(); };
        bar.Items.Add(search);
        bar.Items.Add(new ToolStripLabel("Buscar:") { Alignment = ToolStripItemAlignment.Right });
        Controls.Add(bar);

        // menus
        var menu = new MenuStrip();
        menu.Items.Add(Menu("&Arquivo",
            Item("Abrir jogo…", OpenFiles, Keys.Control | Keys.O),
            Item("Adicionar pasta…", OpenFolder),
            Item("Favoritar / desfavoritar", ToggleFav, Keys.Control | Keys.D),
            Item("Remover da lista", RemoveSelected),
            Item("Abrir pasta de saves", () => Process.Start(Path.Combine(dataDir, "saves"))),
            Item("Sair", Close)));
        menu.Items.Add(Menu("&Emulação", Item("Jogar", Play), Item("Continuar de onde parou", Resume), Item("Parar", Stop), Item("Cheats…", CheatsDialog)));
        menu.Items.Add(Menu("&Opções", Item("Gráficos…", GraphicsDialog), Item("Controles…", ControlsDialog)));
        menu.Items.Add(Menu("Aj&uda", Item("Sobre", () => MessageBox.Show(this,
            "Hexa4 — emulador de Nintendo 64\nMotor: Mupen64Plus (GPL). Licenças na pasta motor\\doc.\n\nO Hexa4 é apenas um emulador: não fornece ROMs nem jogos.\nUse cópias que você tem o direito de usar.\nProjeto sem vínculo com a Nintendo.", "Sobre"))));
        MainMenuStrip = menu;
        Controls.Add(menu);

        var statusBar = new StatusStrip();
        statusBar.Items.Add(status);
        Controls.Add(statusBar);

        DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
        DragDrop += (s, e) =>
        {
            foreach (var p in (string[])e.Data.GetData(DataFormats.FileDrop))
                if (Directory.Exists(p)) AddFolder(p); else Add(p);
            SaveLibrary(); Fill();
        };
        FormClosing += (s, e) => { Stop(); CheckEngine(); };

        var timer = new Timer { Interval = 500 };
        timer.Tick += (s, e) => CheckEngine();
        timer.Start();
        var escape = new Timer { Interval = 50 };
        escape.Tick += (s, e) => CheckEscape();
        escape.Start();

        LoadLibrary();
        Fill();
    }

    /* ---------- menus e ícones ---------- */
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
        b.TextImageRelation = TextImageRelation.ImageAboveText;
        b.AutoSize = false;
        b.Size = new Size(76, 58);
        return b;
    }
    static Bitmap Glyph(string name)
    {
        var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        using (var f = new SolidBrush(name == "open" ? Dark.Yellow : name == "stop" ? Dark.Red : Dark.Hi))
        using (var p = new Pen(f, 3))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (name == "open") { g.FillRectangle(f, 3, 7, 12, 5); g.FillRectangle(f, 3, 10, 26, 17); g.FillEllipse(Dark.Cut, 11, 13, 10, 10); g.FillEllipse(f, 14, 16, 4, 4); }
            if (name == "play") g.FillPolygon(f, new[] { new Point(8, 5), new Point(27, 16), new Point(8, 27) });
            if (name == "stop") g.FillRectangle(f, 7, 7, 18, 18);
            if (name == "resume") { g.FillRectangle(f, 5, 6, 4, 20); g.FillPolygon(f, new[] { new Point(12, 6), new Point(28, 16), new Point(12, 26) }); }
            if (name == "covers") for (int x = 0; x < 2; x++) for (int y = 0; y < 2; y++) g.FillRectangle(f, 4 + x * 13, 4 + y * 13, 11, 11);
            if (name == "gfx") { g.DrawRectangle(p, 4, 5, 24, 17); g.FillRectangle(f, 14, 22, 4, 4); g.FillRectangle(f, 9, 26, 14, 3); }
            if (name == "pad")
            {
                g.FillEllipse(f, 1, 9, 17, 17); g.FillEllipse(f, 14, 9, 17, 17); g.FillRectangle(f, 9, 9, 14, 12);
                g.FillRectangle(Dark.Cut, 6, 16, 8, 2); g.FillRectangle(Dark.Cut, 9, 13, 2, 8);
                g.FillEllipse(Dark.Cut, 20, 13, 3, 3); g.FillEllipse(Dark.Cut, 23, 17, 3, 3);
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
        try { games.Add(Read(path)); return true; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (InvalidDataException) { return false; }
    }
    void AddFolder(string dir)
    {
        folders.Enqueue(dir);
        NextFolder();
    }
    void NextFolder()
    {
        if (scanner.IsBusy || folders.Count == 0) return;
        status.Text = "Procurando jogos…";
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
                if (!games.Any(x => x.Path.Equals(g.Path, StringComparison.OrdinalIgnoreCase))) games.Add(g);
        SaveLibrary(); Fill(); NextFolder();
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
            if (f.Length < 4) continue;
            g.Fav = f[1] == "1";
            long.TryParse(f[2], out g.Seconds);
            long.TryParse(f[3], out g.Last);
            if (g.Last < 0 || g.Last > DateTime.MaxValue.Ticks) g.Last = 0;
        }
    }
    void SaveLibrary()
    {
        var lines = games.Select(g => string.Join("\t", new[] { g.Path, g.Fav ? "1" : "0", g.Seconds.ToString(), g.Last.ToString() }))
            .Concat(missing.Where(m => !games.Any(g => g.Path.Equals(m.Split('\t')[0], StringComparison.OrdinalIgnoreCase))));
        File.WriteAllLines(LibraryFile, lines.ToArray());
    }
    void Fill()
    {
        var keep = Selected;
        var sorted = grid.SortedColumn;
        var order = grid.SortOrder;
        var q = search.Text.Trim().ToLowerInvariant();
        grid.Rows.Clear();
        covers.BeginUpdate();
        covers.Items.Clear();
        covers.LargeImageList.Images.Clear();
        foreach (var g in games.OrderByDescending(x => x.Fav).ThenBy(x => Path.GetFileName(x.Path), StringComparer.CurrentCultureIgnoreCase))
        {
            var title = Path.GetFileNameWithoutExtension(g.Path);
            if (!title.ToLowerInvariant().Contains(q)) continue;
            int i = grid.Rows.Add((g.Fav ? "★ " : "") + title, g.Code, g.Region, g.Size / 1048576.0,
                g.Seconds == 0 ? null : (object)(g.Seconds / 3600.0), g.Last == 0 ? null : (object)new DateTime(g.Last));
            grid.Rows[i].Tag = g;
            if (!covers.Visible) continue;
            covers.LargeImageList.Images.Add(Covers.Get(dataDir, g.Path));
            var item = covers.Items.Add(new ListViewItem((g.Fav ? "★ " : "") + title, covers.LargeImageList.Images.Count - 1) { Tag = g });
            if (g == keep) item.Selected = true;
        }
        covers.EndUpdate();
        if (sorted != null) grid.Sort(sorted, order == SortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending);
        foreach (DataGridViewRow r in grid.Rows) if (r.Tag == keep) { grid.CurrentCell = r.Cells[0]; break; }
        status.Text = games.Count == 0 ? "Clique em Abrir ou arraste seus jogos para cá." : games.Count + (games.Count == 1 ? " jogo" : " jogos");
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
            if (covers.Visible) return covers.SelectedItems.Count == 0 ? null : covers.SelectedItems[0].Tag as Game;
            return grid.CurrentRow == null ? null : grid.CurrentRow.Tag as Game;
        }
    }
    string ViewFile { get { return Path.Combine(dataDir, "vista_capas.txt"); } }
    void ToggleView()
    {
        var keep = Selected;
        covers.Visible = !covers.Visible;
        grid.Visible = !covers.Visible;
        if (covers.Visible) File.WriteAllText(ViewFile, ""); else File.Delete(ViewFile);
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
                SaveLibrary(); search.Text = ""; Fill();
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
        if (MessageBox.Show(this, "Remover da lista? O arquivo do jogo não será apagado.", "Hexa4", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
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
    string LightFile { get { return Path.Combine(dataDir, "pc_fraco.txt"); } }
    void ToggleLight()
    {
        lightButton.Checked = !lightButton.Checked;
        Directory.CreateDirectory(dataDir);
        if (lightButton.Checked) File.WriteAllText(LightFile, ""); else File.Delete(LightFile);
        status.Text = lightButton.Checked ? "Modo PC fraco ligado. Vale a partir da próxima partida." : "Modo PC fraco desligado.";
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
            var args = string.Join(" ", new[] {
                "--nosaveoptions",
                fullscreen ? "--fullscreen" : "--windowed",
                "--resolution", light ? "640x480" : resolution,
                "--gfx", "mupen64plus-video-" + (light ? "rice" : video) + ".dll",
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
                "--set", Q("Core[SaveStatePath]=" + saves),
                "--set", Q("Core[SaveSRAMPath]=" + saves),
                Profile.Load(dataDir).Args(),
                "--set", Q("CoreEvents[Kbd Mapping Stop]=0"),
                cheatData == null ? "" : "--cheats all",
                resume ? "--savestate " + Q(state) : "",
                Q(rom) });
            var info = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = engineDir, RedirectStandardOutput = true, RedirectStandardError = true };
            var p = new Process { StartInfo = info };
            log = new StreamWriter(Path.Combine(dataDir, "registro.txt")) { AutoFlush = true };
            var sync = TextWriter.Synchronized(log);
            DataReceivedEventHandler write = (s, e) => { if (e.Data != null) try { sync.WriteLine(e.Data); } catch (ObjectDisposedException) { } };
            p.OutputDataReceived += write;
            p.ErrorDataReceived += write;
            p.EnableRaisingEvents = true;
            p.Exited += (s, e) => { try { sync.Close(); } catch (ObjectDisposedException) { } };
            p.Start();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            engine = p;
            playing = g;
            playStart = DateTime.Now;
            g.Last = playStart.Ticks;
            SaveLibrary();
            status.Text = "Jogando" + (light ? " (PC fraco)" : "") + ": " + Path.GetFileNameWithoutExtension(g.Path) + "  —  segure Esc para sair, Alt+Enter alterna tela cheia, F5 salva, F7 carrega";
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
        SaveState();
        engine.CloseMainWindow();                       // fecha normalmente para gravar o save
        if (!engine.WaitForExit(5000)) { engine.Kill(); engine.WaitForExit(2000); }
    }
    // grava o ponto de "Continuar" no slot 9 (só se o jogo estiver em foco)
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
        if (playing != null)
        {
            try { Saves.Capture(Path.Combine(dataDir, "saves"), playStart, Saves.ContinueFile(dataDir, playing.Path)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        if (playing != null) { playing.Seconds += (long)(DateTime.Now - playStart).TotalSeconds; playing = null; SaveLibrary(); }
        Fill();
        if (code != 0) status.Text = "O jogo fechou com erro " + code + ". Detalhes em dados\\registro.txt";
    }

    /* ---------- janelas ---------- */
    void GraphicsDialog()
    {
        using (var d = Dialog("Gráficos", 380, 320))
        {
            var res = Combo(d, "Resolução", 20, new[] { "640x480", "960x720", "1280x960", "1440x1080", "1920x1440", "2560x1920", "1280x720", "1920x1080", "2560x1440" }, resolution);
            var vid = Combo(d, "Vídeo", 60, new[] { "glide64mk2", "rice" }, video);
            var asp = Combo(d, "Formato (Glide)", 100, Aspects, Aspects[aspect]);
            var full = Check(d, "Tela cheia", 140, fullscreen);
            var soft = Check(d, "Suavizar serrilhado e texturas", 170, smooth);
            var sync = Check(d, "Sincronização vertical", 200, vsync);
            var rate = Check(d, "Mostrar FPS", 230, fps);
            var ok = new Button { Text = "Salvar", Left = 260, Top = 275, DialogResult = DialogResult.OK };
            d.Controls.Add(ok); d.AcceptButton = ok;
            if (d.ShowDialog(this) != DialogResult.OK) return;
            resolution = res.Text; video = vid.Text; aspect = asp.SelectedIndex;
            fullscreen = full.Checked; smooth = soft.Checked; vsync = sync.Checked; fps = rate.Checked;
            SaveSettings();
        }
    }
    static CheckBox Check(Form d, string text, int top, bool value)
    {
        var c = new CheckBox { Text = text, Checked = value, Left = 140, Top = top, AutoSize = true };
        d.Controls.Add(c);
        return c;
    }
    static Form Dialog(string title, int w, int h)
    {
        return new Form { Text = title, ClientSize = new Size(w, h), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 9.5f) };
    }
    static ComboBox Combo(Form d, string label, int top, string[] items, string value)
    {
        d.Controls.Add(new Label { Text = label, Left = 20, Top = top + 3, AutoSize = true });
        var c = new ComboBox { Left = 140, Top = top, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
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
    }
    void SaveSettings() { File.WriteAllLines(SettingsFile, new[] { resolution, video, fullscreen.ToString(), aspect.ToString(), smooth.ToString(), vsync.ToString(), fps.ToString() }); }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        ToolStripManager.Renderer = new Dark();
        Application.Run(new App());
    }
}

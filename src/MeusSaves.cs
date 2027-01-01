// Janela "Saves": capas dos jogos, saves por jogo e exportação/importação em .zip
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows.Forms;

static class MySaves
{
    static string Root(string dataDir) { return Path.Combine(dataDir, "meus_saves"); }
    static bool IsSave(string name)
    {
        var e = Path.GetExtension(name).ToLowerInvariant();
        return e == ".eep" || e == ".mpk" || e == ".sra" || e == ".fla" || (e.Length == 4 && e.StartsWith(".st") && char.IsDigit(e[3]));
    }

    // depois da partida: copia o que mudou para a pasta do jogo
    public static void Collect(string dataDir, string rom, DateTime since)
    {
        var changed = new DirectoryInfo(Path.Combine(dataDir, "saves")).GetFiles()
            .Where(f => IsSave(f.Name) && f.LastWriteTime >= since).ToList();
        if (changed.Count == 0) return;
        var dir = Path.Combine(Root(dataDir), Path.GetFileNameWithoutExtension(rom));
        Directory.CreateDirectory(dir);
        foreach (var f in changed) f.CopyTo(Path.Combine(dir, f.Name), true);
    }

    static void FillFiles(TreeView tree, string title, string dir)
    {
        tree.BeginUpdate();
        tree.Nodes.Clear();
        var root = tree.Nodes.Add(title);
        root.Tag = dir;
        if (Directory.Exists(dir))
        {
            foreach (var f in new DirectoryInfo(dir).GetFiles().Where(x => IsSave(x.Name)).OrderByDescending(x => x.LastWriteTime))
                root.Nodes.Add(f.Name + "   (" + f.LastWriteTime.ToString("g") + ")").Tag = f.FullName;
        }
        if (root.Nodes.Count == 0) root.Nodes.Add(L.T("Nenhum save encontrado."));
        root.Expand();
        tree.EndUpdate();
    }

    static Panel GameCard(string dataDir, string title, string dir, bool allSaves, Action<string, string> select)
    {
        var card = new Panel
        {
            Width = 148, Height = 142, Margin = new Padding(6), Padding = new Padding(3),
            BackColor = Dark.Card, BorderStyle = BorderStyle.FixedSingle, Cursor = Cursors.Hand, Tag = dir
        };
        var cover = new PictureBox
        {
            Left = 8, Top = 7, Width = 128, Height = 96,
            SizeMode = PictureBoxSizeMode.Zoom, BackColor = Dark.Bg, Cursor = Cursors.Hand,
            Image = new Bitmap(Covers.Get(dataDir, allSaves ? "Todos os saves.z64" : title + ".z64"))
        };
        var label = new Label
        {
            Left = 4, Top = 105, Width = 136, Height = 31, Text = title,
            ForeColor = Dark.Fg, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 8.5f), AutoEllipsis = true, Cursor = Cursors.Hand
        };
        card.Controls.Add(cover);
        card.Controls.Add(label);
        card.Disposed += (s, e) => { if (cover.Image != null) cover.Image.Dispose(); };
        EventHandler click = (s, e) => select(dir, title);
        card.Click += click;
        cover.Click += click;
        label.Click += click;
        return card;
    }

    static void Export(IWin32Window owner, string dir, string title)
    {
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
        {
            MessageBox.Show(owner, L.T("Escolha uma pasta de jogo."), "Hexa4");
            return;
        }
        var files = Directory.GetFiles(dir).Where(IsSave).ToList();
        if (files.Count == 0) { MessageBox.Show(owner, L.T("Esta pasta ainda não tem saves."), "Hexa4"); return; }
        using (var d = new SaveFileDialog { Filter = L.T("Arquivo de save (*.zip)|*.zip"), FileName = title + " - save.zip" })
        {
            if (d.ShowDialog(owner) != DialogResult.OK) return;
            if (File.Exists(d.FileName)) File.Delete(d.FileName);
            using (var z = ZipFile.Open(d.FileName, ZipArchiveMode.Create))
                foreach (var f in files) z.CreateEntryFromFile(f, Path.GetFileName(f));
            MessageBox.Show(owner, L.T("Arquivo criado."), "Hexa4");
        }
    }

    static string Import(IWin32Window owner, string dataDir)
    {
        using (var d = new OpenFileDialog { Filter = L.T("Arquivo de save (*.zip)|*.zip") })
        {
            if (d.ShowDialog(owner) != DialogResult.OK) return null;
            using (var z = ZipFile.OpenRead(d.FileName))
            {
                var entries = z.Entries.Where(e => IsSave(e.Name)).ToList();
                if (entries.Count == 0) { MessageBox.Show(owner, L.T("Este arquivo não contém saves."), "Hexa4"); return null; }
                if (MessageBox.Show(owner, L.T("Saves com o mesmo nome serão substituídos. Continuar?"), "Hexa4", MessageBoxButtons.YesNo) != DialogResult.Yes) return null;
                var saves = Path.Combine(dataDir, "saves");
                Saves.Backup(saves, Path.Combine(dataDir, "saves_backup"));
                var title = Path.GetFileNameWithoutExtension(d.FileName).Replace(" - save", "").Trim();
                if (title == "" || title == L.T("Todos os saves")) title = L.T("Importados");
                var dir = Path.Combine(Root(dataDir), title);
                Directory.CreateDirectory(dir);
                foreach (var e in entries)
                {
                    e.ExtractToFile(Path.Combine(saves, e.Name), true);
                    e.ExtractToFile(Path.Combine(dir, e.Name), true);
                }
                var state = entries.Where(e => Path.GetExtension(e.Name).StartsWith(".st", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(e => e.LastWriteTime).FirstOrDefault();
                return state == null ? "" : Path.Combine(dir, state.Name);
            }
        }
    }

    static string AskSaveName(IWin32Window owner, string current)
    {
        using (var d = new Form { Text = L.T("Renomear save"), ClientSize = new Size(360, 126), FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, Font = new Font("Segoe UI", 9.5f) })
        {
            Dark.Apply(d);
            var input = new TextBox { Left = 14, Top = 16, Width = 330, Text = current, BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle };
            var ok = new Button { Text = L.T("OK"), Left = 166, Top = 66, Width = 84, Height = 30, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            var cancel = new Button { Text = L.T("Cancelar"), Left = 258, Top = 66, Width = 86, Height = 30, DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            d.Controls.Add(input); d.Controls.Add(ok); d.Controls.Add(cancel);
            d.AcceptButton = ok; d.CancelButton = cancel;
            d.Shown += (s, e) => { input.Focus(); input.SelectAll(); };
            return d.ShowDialog(owner) == DialogResult.OK ? input.Text : null;
        }
    }

    public static string Dialog(IWin32Window owner, string dataDir, bool playing, string game)
    {
        string load = null;
        using (var d = new Form { Text = "Saves", ClientSize = new Size(700, 470), MinimumSize = new Size(570, 390), StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowIcon = false, Font = new Font("Segoe UI", 9.5f) })
        {
            Dark.Apply(d);
            var main = new Panel { Dock = DockStyle.Fill, BackColor = Dark.Bg, Padding = new Padding(8) };
            var games = new FlowLayoutPanel
            {
                Dock = DockStyle.Left, Width = 166, AutoScroll = true,
                FlowDirection = FlowDirection.TopDown, WrapContents = false,
                BackColor = Dark.Bg, Padding = new Padding(0, 0, 4, 0)
            };
            var tree = new TreeView
            {
                Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, HideSelection = false,
                FullRowSelect = true, BackColor = Dark.Bg, ForeColor = Dark.Fg,
                Indent = 20, ItemHeight = 25
            };
            var previewPanel = new Panel { Dock = DockStyle.Bottom, Height = 168, BackColor = Dark.Bg, Padding = new Padding(8) };
            var preview = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Dark.Card };
            var previewTitle = new Label { Dock = DockStyle.Bottom, Height = 24, Text = L.T("Miniatura do save"), TextAlign = ContentAlignment.MiddleLeft, ForeColor = Dark.Fg };
            previewPanel.Controls.Add(preview);
            previewPanel.Controls.Add(previewTitle);
            var rightPane = new Panel { Dock = DockStyle.Fill, BackColor = Dark.Bg };
            rightPane.Controls.Add(tree);
            rightPane.Controls.Add(previewPanel);
            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(6), BackColor = Dark.Bg, WrapContents = false };
            string selectedDir = null;
            string selectedTitle = null;
            // A árvore também permite administrar arquivos individuais pelo botão direito.
            var saveMenu = new ContextMenuStrip();
            var renameSave = new ToolStripMenuItem(L.T("Renomear save"));
            var deleteSave = new ToolStripMenuItem(L.T("Excluir save"));
            saveMenu.Items.Add(renameSave);
            saveMenu.Items.Add(deleteSave);
            tree.ContextMenuStrip = saveMenu;
            tree.NodeMouseClick += (s, e) => { if (e.Button == MouseButtons.Right) tree.SelectedNode = e.Node; };
            saveMenu.Opening += (s, e) =>
            {
                string file = tree.SelectedNode == null ? null : tree.SelectedNode.Tag as string;
                bool valid = !string.IsNullOrEmpty(file) && File.Exists(file);
                renameSave.Enabled = deleteSave.Enabled = valid;
            };
            renameSave.Click += (s, e) =>
            {
                string file = tree.SelectedNode == null ? null : tree.SelectedNode.Tag as string;
                if (string.IsNullOrEmpty(file) || !File.Exists(file)) return;
                string extension = Path.GetExtension(file);
                string current = Path.GetFileNameWithoutExtension(file);
                string requested = AskSaveName(d, current);
                if (requested == null) return;
                requested = requested.Trim();
                foreach (char invalid in Path.GetInvalidFileNameChars()) requested = requested.Replace(invalid, '_');
                if (requested.Length == 0) { MessageBox.Show(d, L.T("Digite um nome válido."), "Hexa4"); return; }
                string target = Path.Combine(Path.GetDirectoryName(file), requested + extension);
                if (target.Equals(file, StringComparison.OrdinalIgnoreCase)) return;
                if (File.Exists(target)) { MessageBox.Show(d, L.T("Já existe um save com esse nome."), "Hexa4"); return; }
                try
                {
                    string activeSaves = Path.GetFullPath(Path.Combine(dataDir, "saves")).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    if (string.Equals(Path.GetFullPath(Path.GetDirectoryName(file)).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), activeSaves, StringComparison.OrdinalIgnoreCase))
                        Saves.Backup(activeSaves, Path.Combine(dataDir, "saves_backup"));
                    File.Move(file, target);
                    FillFiles(tree, selectedTitle ?? "Saves", selectedDir ?? Path.GetDirectoryName(target));
                    foreach (TreeNode rootNode in tree.Nodes)
                        foreach (TreeNode child in rootNode.Nodes)
                            if (string.Equals(child.Tag as string, target, StringComparison.OrdinalIgnoreCase)) tree.SelectedNode = child;
                }
                catch (Exception ex) { MessageBox.Show(d, L.T("Não foi possível renomear o save:\n") + ex.Message, "Hexa4"); }
            };
            deleteSave.Click += (s, e) =>
            {
                string file = tree.SelectedNode == null ? null : tree.SelectedNode.Tag as string;
                if (string.IsNullOrEmpty(file) || !File.Exists(file)) return;
                if (MessageBox.Show(d, L.T("Excluir este arquivo de save permanentemente?"), L.T("Saves"), MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                try
                {
                    string activeSaves = Path.GetFullPath(Path.Combine(dataDir, "saves")).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    if (string.Equals(Path.GetFullPath(Path.GetDirectoryName(file)).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), activeSaves, StringComparison.OrdinalIgnoreCase))
                        Saves.Backup(activeSaves, Path.Combine(dataDir, "saves_backup"));
                    File.Delete(file);
                    FillFiles(tree, selectedTitle ?? "Saves", selectedDir ?? Path.GetDirectoryName(file));
                    if (preview.Image != null) { preview.Image.Dispose(); preview.Image = null; }
                    previewTitle.Text = L.T("Miniatura do save");
                }
                catch (Exception ex) { MessageBox.Show(d, L.T("Não foi possível excluir o save:\n") + ex.Message, "Hexa4"); }
            };
            tree.AfterSelect += (s, e) =>
            {
                if (preview.Image != null) { preview.Image.Dispose(); preview.Image = null; }
                var file = e.Node == null ? null : e.Node.Tag as string;
                if (string.IsNullOrEmpty(file) || !File.Exists(file)) { previewTitle.Text = L.T("Miniatura do save"); return; }
                var extension = Path.GetExtension(file);
                if (extension.Length == 4 && extension.StartsWith(".st", StringComparison.OrdinalIgnoreCase) && char.IsDigit(extension[3]) && !string.IsNullOrEmpty(selectedTitle))
                {
                    int slot = extension[3] - '0';
                    var picturePath = Slots.Picture(Path.Combine(dataDir, "slots", selectedTitle), slot);
                    if (File.Exists(picturePath))
                    {
                        try { using (var stream = new MemoryStream(File.ReadAllBytes(picturePath))) using (var image = Image.FromStream(stream)) preview.Image = new Bitmap(image); }
                        catch { preview.Image = null; }
                    }
                }
                previewTitle.Text = Path.GetFileName(file);
            };

            Action<string, string> select = (dir, title) =>
            {
                selectedDir = dir;
                selectedTitle = title;
                FillFiles(tree, title, dir);
                foreach (Control c in games.Controls)
                {
                    var card = c as Panel;
                    if (card != null) card.BackColor = string.Equals(card.Tag as string, dir, StringComparison.OrdinalIgnoreCase) ? Dark.Soft : Dark.Card;
                }
            };

            Action<string> fillCards = preferred =>
            {
                games.SuspendLayout();
                games.Controls.Clear();
                Directory.CreateDirectory(Root(dataDir));
                Directory.CreateDirectory(Path.Combine(dataDir, "saves"));

                var allDir = Path.Combine(dataDir, "saves");
                games.Controls.Add(GameCard(dataDir, L.T("Todos os saves"), allDir, true, select));
                foreach (var dir in Directory.GetDirectories(Root(dataDir)).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase))
                {
                    var title = Path.GetFileName(dir);
                    games.Controls.Add(GameCard(dataDir, title, dir, false, select));
                }
                games.ResumeLayout(true);

                var wanted = Directory.GetDirectories(Root(dataDir))
                    .FirstOrDefault(x => string.Equals(Path.GetFileName(x), preferred, StringComparison.OrdinalIgnoreCase));
                if (wanted != null) select(wanted, Path.GetFileName(wanted));
                else if (games.Controls.Count > 0)
                {
                    var first = games.Controls[0] as Panel;
                    select(first.Tag as string, first.Controls.OfType<Label>().First().Text);
                }
            };

            Action<string, Action> button = (text, act) =>
            {
                var b = new Button { Text = text, AutoSize = true, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg, Margin = new Padding(3, 2, 3, 2) };
                b.Click += (s, e) =>
                {
                    try { act(); }
                    catch (Exception ex) { MessageBox.Show(d, L.T("Não foi possível concluir:\n") + ex.Message, "Hexa4"); }
                };
                bar.Controls.Add(b);
            };

            button(L.T("Criar arquivo do save"), () => Export(d, selectedDir, selectedTitle ?? "save"));
            button(L.T("Importar arquivo"), () =>
            {
                if (playing) { MessageBox.Show(d, L.T("Feche o jogo antes de importar."), "Hexa4"); return; }
                var imported = Import(d, dataDir);
                if (imported != null) fillCards(selectedTitle);
            });
            button(L.T("Carregar arquivo"), () =>
            {
                if (playing) { MessageBox.Show(d, L.T("Feche o jogo antes de carregar."), "Hexa4"); return; }
                if (game == null) { MessageBox.Show(d, L.T("Antes, selecione o jogo na tela principal."), "Hexa4"); return; }
                if (MessageBox.Show(d, L.T("O arquivo será carregado em \"") + game + L.T("\". Use só um save desse mesmo jogo. Continuar?"), "Hexa4", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                var state = Import(d, dataDir);
                if (state == null) return;
                if (state != "" && MessageBox.Show(d, L.T("Voltar ao ponto exato guardado no arquivo?\n\nSim: continua daquele momento.\nNão: abre o jogo e usa o save normal dele."), "Hexa4", MessageBoxButtons.YesNo) != DialogResult.Yes) state = "";
                load = state;
                d.Close();
            });

            main.Controls.Add(rightPane);
            main.Controls.Add(games);
            d.Controls.Add(main);
            d.Controls.Add(bar);
            fillCards(game);
            d.Scale(new SizeF(App.Zoom, App.Zoom));
            d.ShowDialog(owner);
            if (preview.Image != null) preview.Image.Dispose();
        }
        return load;
    }
}

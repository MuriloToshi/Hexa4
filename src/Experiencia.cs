// Camada de biblioteca: ficha do jogo, estatísticas, capturas, backups e destaque visual.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class App
{
    void GameDetailsDialog()
    {
        var game = Selected;
        if (game == null) return;
        string next = "";
        using (var d = Dialog(L.T("Detalhes do jogo"), 760, 575))
        {
            d.StartPosition = FormStartPosition.CenterParent;
            // Cabeçalho usa a arte do próprio jogo como fundo, com uma camada escura para manter o texto legível.
            var bannerImage = Covers.LoadBackground(dataDir, game.Path) ?? new Bitmap(Covers.Get(dataDir, game.Path));
            var banner = new Panel { Left = 22, Top = 54, Width = 710, Height = 142, BackColor = Dark.Card };
            banner.Paint += (s, e) =>
            {
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float scale = Math.Max((float)banner.Width / bannerImage.Width, (float)banner.Height / bannerImage.Height);
                int w = (int)(bannerImage.Width * scale), h = (int)(bannerImage.Height * scale);
                e.Graphics.DrawImage(bannerImage, (banner.Width - w) / 2, (banner.Height - h) / 2, w, h);
                using (var shade = new SolidBrush(Color.FromArgb(158, 8, 10, 15))) e.Graphics.FillRectangle(shade, banner.ClientRectangle);
            };
            var art = new PictureBox { Left = 10, Top = 9, Width = 92, Height = 124, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Dark.Card, Image = new Bitmap(Covers.Get(dataDir, game.Path)) };
            banner.Controls.Add(art);
            string meta = L.T("Nintendo 64") + "  •  " + L.T("Região: ") + L.T(game.Region) + "\n"
                + L.T("Código: ") + game.Code + "  •  " + L.T("Tamanho: ") + (game.Size / 1048576.0).ToString("0.0") + " MB  •  CRC: " + (game.Crc.Length > 0 ? game.Crc : "—") + "\n"
                + L.T("Tempo jogado: ") + FormatGameTime(game.Seconds)
                + "  •  " + L.T("Última partida: ") + (game.Last == 0 ? L.T("Nunca") : new DateTime(game.Last).ToString("g")) + "\n"
                + L.T("Desenvolvedora: ") + (string.IsNullOrWhiteSpace(game.Developer) ? "—" : game.Developer) + "  •  " + L.T("Ano: ") + (string.IsNullOrWhiteSpace(game.Year) ? "—" : game.Year);
            banner.Controls.Add(new Label { Text = Path.GetFileNameWithoutExtension(game.Path), Left = 116, Top = 22, Width = 575, Height = 32, ForeColor = Color.White, Font = new Font("Segoe UI", 15f, FontStyle.Bold), AutoEllipsis = true });
            banner.Controls.Add(new Label { Text = meta, Left = 118, Top = 60, Width = 575, Height = 70, ForeColor = Color.White, Font = new Font("Segoe UI", 9f), AutoEllipsis = true });
            d.Controls.Add(banner);

            Action<string, int> label = (text, top) => d.Controls.Add(new Label { Text = text, Left = 22, Top = top + 4, Width = 112, Height = 23, ForeColor = Dark.Fg });
            label(L.T("Coleção"), 214);
            var collection = new TextBox { Left = 140, Top = 212, Width = 230, Text = game.Collection ?? "", BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle, MaxLength = 48 };
            d.Controls.Add(collection);
            label(L.T("Gênero"), 250);
            var genre = new TextBox { Left = 140, Top = 248, Width = 230, Text = game.Genre ?? "", BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle, MaxLength = 48 };
            d.Controls.Add(genre);
            label(L.T("Desenvolvedora"), 286);
            var developer = new TextBox { Left = 140, Top = 284, Width = 230, Text = game.Developer ?? "", BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle, MaxLength = 64 };
            d.Controls.Add(developer);
            label(L.T("Ano"), 322);
            var year = new TextBox { Left = 140, Top = 320, Width = 90, Text = game.Year ?? "", BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle, MaxLength = 4 };
            d.Controls.Add(year);
            label(L.T("Anotações"), 358);
            var notes = new TextBox { Left = 140, Top = 356, Width = 590, Height = 82, Text = game.Notes ?? "", Multiline = true, ScrollBars = ScrollBars.Vertical, BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle, MaxLength = 800 };
            d.Controls.Add(notes);
            d.Controls.Add(new Label { Text = L.T("Arquivo da ROM: ") + game.Path, Left = 22, Top = 445, Width = 710, Height = 28, ForeColor = Dark.Fg, AutoEllipsis = true });

            Action<string, int, int> actionButton = (text, x, width) =>
            {
                var b = new Button { Text = text, Left = x, Top = 493, Width = width, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
                b.Click += (s, e) =>
                {
                    game.Collection = collection.Text.Trim();
                    game.Genre = genre.Text.Trim();
                    game.Developer = developer.Text.Trim();
                    game.Year = year.Text.Trim();
                    game.Notes = notes.Text.Trim();
                    SaveLibrary();
                    next = text;
                    d.Close();
                };
                d.Controls.Add(b);
            };
            actionButton(L.T("Jogar"), 22, 100);
            actionButton(L.T("Ajustes"), 132, 100);
            actionButton(L.T("Slots"), 242, 90);
            actionButton(L.T("Trocar capa"), 342, 120);
            actionButton(L.T("Trocar fundo"), 472, 125);
            actionButton(L.T("Salvar"), 612, 118);
            d.FormClosed += (s, e) => { bannerImage.Dispose(); art.Image.Dispose(); };
            d.Scale(new SizeF(Zoom, Zoom));
            d.ShowDialog(this);
        }
        Fill(game);
        if (next == L.T("Jogar")) Play(game);
        else if (next == L.T("Ajustes")) GameSettingsDialog(game);
        else if (next == L.T("Slots")) SlotsDialog(game);
        else if (next == L.T("Trocar capa")) { ChooseCover(game); Fill(game); }
        else if (next == L.T("Trocar fundo")) ChooseBackground(game);
    }

    // Avoid TimeSpan custom format strings: .NET Framework rejects quoted literal
    // patterns such as "h\'h \'m\'m\'" and would crash the game details dialog.
    static string FormatGameTime(long seconds)
    {
        if (seconds < 0) seconds = 0;
        long totalMinutes = seconds / 60;
        if (seconds >= 3600) return (totalMinutes / 60) + "h " + (totalMinutes % 60) + "m";
        return totalMinutes + "m " + (seconds % 60) + "s";
    }

    static string FormatTotalPlayTime(long seconds)
    {
        if (seconds < 0) seconds = 0;
        long days = seconds / 86400;
        long hours = (seconds / 3600) % 24;
        long minutes = (seconds / 60) % 60;
        return days + "d " + hours + "h " + minutes + "m";
    }

    void ScreenshotsDialog() { ScreenshotGallery.Show(this, dataDir); }
    void BackupsDialog()
    {
        if (engine != null && !engine.HasExited)
        {
            MessageBox.Show(this, L.T("Feche o jogo antes de restaurar ou gerenciar backups de saves."), "Hexa4");
            return;
        }
        var g = Selected;
        if (g != null && IsParallelFor(g))
        {
            MessageBox.Show(this, L.T("Os backups de SRAM do Libretro são mantidos separadamente na pasta do jogo em dados/libretro/games. O gerenciador atual é exclusivo dos saves Mupen64Plus."), "Hexa4 — Libretro");
            return;
        }
        SaveBackupManager.Show(this, dataDir);
    }

    void LibraryStatsDialog()
    {
        long seconds = games.Sum(x => x.Seconds);
        var most = games.OrderByDescending(x => x.Seconds).FirstOrDefault();
        string top = most == null || most.Seconds == 0 ? L.T("Ainda não há tempo registrado.")
            : Path.GetFileNameWithoutExtension(most.Path) + " — " + FormatGameTime(most.Seconds);
        using (var d = Dialog(L.T("Estatísticas da biblioteca"), 430, 250))
        {
            d.Controls.Add(new Label { Left = 24, Top = 24, Width = 380, Height = 170, ForeColor = Dark.Fg, Font = new Font("Segoe UI", 11f), Text =
                L.T("Jogos na biblioteca: ") + games.Count + "\n" +
                L.T("Favoritos: ") + games.Count(x => x.Fav) + "\n" +
                L.T("Tempo total: ") + FormatTotalPlayTime(seconds) + "\n\n" +
                L.T("Mais jogado: ") + top });
            var close = new Button { Text = L.T("Fechar"), Left = 310, Top = 205, Width = 95, Height = 28, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            d.Controls.Add(close); d.AcceptButton = close;
            d.Scale(new SizeF(Zoom, Zoom));
            d.ShowDialog(this);
        }
    }

    void AccentDialog()
    {
        using (var d = new ColorDialog { Color = Pal.Accent, FullOpen = true, AnyColor = true })
        {
            if (d.ShowDialog(this) != DialogResult.OK) return;
            Pal.SetAccent(d.Color);
            ApplyAccentRefresh();
        }
    }

    void ResetAccentDialog()
    {
        if (MessageBox.Show(this, L.T("Deseja restaurar a cor de destaque da paleta atual?"), L.T("Cor de destaque"), MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        Pal.ResetAccent();
        ApplyAccentRefresh();
    }

    void ApplyAccentRefresh()
    {
        Dark.Hi = Pal.Accent;
        grid.DefaultCellStyle.SelectionBackColor = Dark.Hi;
        coverGrid.Invalidate();
        sideBar.Invalidate(true);
        sideSplitter.Invalidate();
        status.Text = L.T("Cor de destaque atualizada.");
        Invalidate(true);
    }

}

static class ScreenshotGallery
{
    static Image LoadImage(string file, int width, int height)
    {
        try
        {
            using (var stream = new MemoryStream(File.ReadAllBytes(file)))
            using (var image = Image.FromStream(stream))
            {
                var thumb = new Bitmap(width, height);
                using (var g = Graphics.FromImage(thumb))
                {
                    g.Clear(Dark.Card);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    float scale = Math.Min((float)width / image.Width, (float)height / image.Height);
                    int w = Math.Max(1, (int)(image.Width * scale)), h = Math.Max(1, (int)(image.Height * scale));
                    g.DrawImage(image, (width - w) / 2, (height - h) / 2, w, h);
                }
                return thumb;
            }
        }
        catch { return null; }
    }

    public static void Show(IWin32Window owner, string dataDir)
    {
        string folder = Path.Combine(dataDir, "capturas");
        Directory.CreateDirectory(folder);
        using (var d = new Form { Text = L.T("Galeria de capturas"), ClientSize = new Size(820, 560), MinimumSize = new Size(620, 420), StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 9.5f) })
        {
            Dark.Apply(d);
            var items = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Dark.Bg, Padding = new Padding(12) };
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 48, BackColor = Dark.Bg };
            string selected = null;
            var hint = new Label { Text = L.T("Selecione uma captura para abrir ou excluir."), Left = 12, Top = 14, Width = 300, AutoEllipsis = true, ForeColor = Dark.Fg };
            footer.Controls.Add(hint);
            var openFolder = new Button { Text = L.T("Abrir pasta"), Left = 690, Top = 8, Width = 105, Height = 30, Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            openFolder.Click += (s, e) => { try { Process.Start(folder); } catch (Exception ex) { MessageBox.Show(d, ex.Message, "Hexa4"); } };
            var open = new Button { Text = L.T("Abrir"), Left = 600, Top = 8, Width = 82, Height = 30, Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg, Enabled = false };
            open.Click += (s, e) =>
            {
                if (selected != null && File.Exists(selected))
                {
                    try { Process.Start(selected); }
                    catch (Exception ex) { MessageBox.Show(d, ex.Message, "Hexa4"); }
                }
            };
            var remove = new Button { Text = L.T("Excluir"), Left = 510, Top = 8, Width = 82, Height = 30, Anchor = AnchorStyles.Top | AnchorStyles.Right, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg, Enabled = false };
            Action fill = null;
            Action<string> choose = file =>
            {
                selected = file;
                hint.Text = Path.GetFileName(file);
                open.Enabled = remove.Enabled = File.Exists(file);
                foreach (Control x in items.Controls)
                {
                    var card = x as Panel;
                    if (card != null) card.BackColor = string.Equals(card.Tag as string, file, StringComparison.OrdinalIgnoreCase) ? Dark.Soft : Dark.Card;
                }
            };
            remove.Click += (s, e) =>
            {
                if (selected == null || !File.Exists(selected)) return;
                if (MessageBox.Show(d, L.T("Excluir esta captura?"), L.T("Galeria"), MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                File.Delete(selected); selected = null; fill();
            };
            footer.Controls.Add(remove); footer.Controls.Add(open); footer.Controls.Add(openFolder);
            fill = () =>
            {
                foreach (Control c in items.Controls) c.Dispose();
                items.Controls.Clear();
                var files = Directory.GetFiles(folder).Where(x => new[] { ".png", ".jpg", ".jpeg", ".bmp" }.Contains(Path.GetExtension(x).ToLowerInvariant())).OrderByDescending(File.GetLastWriteTime).ToList();
                if (files.Count == 0) items.Controls.Add(new Label { Text = L.T("Nenhuma captura ainda. Durante o jogo, pressione F12."), ForeColor = Dark.Fg, AutoSize = true, Margin = new Padding(12) });
                foreach (var file in files)
                {
                    var card = new Panel { Width = 190, Height = 160, BackColor = Dark.Card, Margin = new Padding(8), BorderStyle = BorderStyle.FixedSingle, Tag = file, Cursor = Cursors.Hand };
                    var picture = new PictureBox { Left = 8, Top = 8, Width = 172, Height = 116, SizeMode = PictureBoxSizeMode.Zoom, Image = LoadImage(file, 172, 116), Cursor = Cursors.Hand, BackColor = Dark.Bg };
                    var caption = new Label { Left = 8, Top = 128, Width = 172, Height = 24, Text = Path.GetFileName(file), ForeColor = Dark.Fg, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand };
                    EventHandler selectCard = (s, e) => choose(file);
                    card.Click += selectCard; picture.Click += selectCard; caption.Click += selectCard;
                    card.DoubleClick += (s, e) => Process.Start(file);
                    picture.DoubleClick += (s, e) => Process.Start(file);
                    caption.DoubleClick += (s, e) => Process.Start(file);
                    card.Controls.Add(picture); card.Controls.Add(caption);
                    card.Disposed += (s, e) => { if (picture.Image != null) picture.Image.Dispose(); };
                    items.Controls.Add(card);
                }
                open.Enabled = remove.Enabled = false;
            };
            d.Controls.Add(items); d.Controls.Add(footer);
            fill();
            d.Scale(new SizeF(App.Zoom, App.Zoom));
            d.ShowDialog(owner);
            foreach (Control c in items.Controls) c.Dispose();
        }
    }

}

static class SaveBackupManager
{
    public static void Show(IWin32Window owner, string dataDir)
    {
        string source = Path.Combine(dataDir, "saves");
        string backup = Path.Combine(dataDir, "saves_backup");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(backup);
        using (var d = new Form { Text = L.T("Backups de saves"), ClientSize = new Size(600, 410), MinimumSize = new Size(500, 330), StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 9.5f) })
        {
            Dark.Apply(d);
            var list = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false, BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.None };
            list.Columns.Add(L.T("Data do backup"), 190);
            list.Columns.Add(L.T("Arquivos"), 100);
            list.Columns.Add(L.T("Tamanho"), 120);
            foreach (var dir in Directory.GetDirectories(backup).OrderByDescending(x => x, StringComparer.Ordinal))
            {
                var files = Directory.GetFiles(dir);
                long bytes = files.Sum(f => new FileInfo(f).Length);
                var item = new ListViewItem(Directory.GetLastWriteTime(dir).ToString("g"));
                item.SubItems.Add(files.Length.ToString());
                item.SubItems.Add((bytes / 1048576.0).ToString("0.0") + " MB");
                item.Tag = dir; list.Items.Add(item);
            }
            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6), BackColor = Dark.Bg };
            var close = new Button { Text = L.T("Fechar"), Width = 90, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg, DialogResult = DialogResult.Cancel };
            var restore = new Button { Text = L.T("Restaurar selecionado"), Width = 160, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            restore.Click += (s, e) =>
            {
                if (list.SelectedItems.Count == 0) return;
                string chosen = list.SelectedItems[0].Tag as string;
                if (!Directory.Exists(chosen)) return;
                if (MessageBox.Show(d, L.T("O conteúdo atual da pasta de saves será substituído. O Hexa4 fará uma cópia de segurança antes de restaurar. Continuar?"), L.T("Restaurar backup"), MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                try
                {
                    Saves.Backup(source, backup);
                    foreach (var f in Directory.GetFiles(source)) File.Delete(f);
                    foreach (var f in Directory.GetFiles(chosen)) File.Copy(f, Path.Combine(source, Path.GetFileName(f)), true);
                    MessageBox.Show(d, L.T("Backup restaurado."), "Hexa4");
                    d.Close();
                }
                catch (Exception ex) { MessageBox.Show(d, L.T("Não foi possível restaurar:\n") + ex.Message, "Hexa4"); }
            };
            var delete = new Button { Text = L.T("Excluir backup"), Width = 115, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            delete.Click += (s, e) =>
            {
                if (list.SelectedItems.Count == 0) return;
                string chosen = list.SelectedItems[0].Tag as string;
                if (String.IsNullOrEmpty(chosen) || !Directory.Exists(chosen)) return;
                if (MessageBox.Show(d, L.T("Excluir permanentemente este backup?"), L.T("Backups de saves"), MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                try { Directory.Delete(chosen, true); list.SelectedItems[0].Remove(); }
                catch (Exception ex) { MessageBox.Show(d, L.T("Não foi possível excluir o backup:\n") + ex.Message, "Hexa4"); }
            };
            var open = new Button { Text = L.T("Abrir pasta"), Width = 100, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            open.Click += (s, e) => { try { Process.Start(backup); } catch (Exception ex) { MessageBox.Show(d, ex.Message, "Hexa4"); } };
            bar.Controls.Add(close); bar.Controls.Add(restore); bar.Controls.Add(delete); bar.Controls.Add(open);
            d.Controls.Add(list); d.Controls.Add(bar); d.CancelButton = close;
            d.Scale(new SizeF(App.Zoom, App.Zoom));
            d.ShowDialog(owner);
        }
    }
}

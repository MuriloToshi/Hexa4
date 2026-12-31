// Janela "Saves": uma pasta por jogo, com exportação e importação em .zip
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

    static void Fill(TreeView tree, string dataDir)
    {
        tree.Nodes.Clear();
        Directory.CreateDirectory(Root(dataDir));
        foreach (var dir in Directory.GetDirectories(Root(dataDir)).OrderBy(x => x)) AddFolder(tree, Path.GetFileName(dir), dir);
        // inclui os saves feitos antes de existirem as pastas por jogo
        AddFolder(tree, "Todos os saves", Path.Combine(dataDir, "saves"));
    }
    static void AddFolder(TreeView tree, string title, string dir)
    {
        var node = tree.Nodes.Add(title);
        node.Tag = dir;
        foreach (var f in new DirectoryInfo(dir).GetFiles().Where(x => IsSave(x.Name)).OrderByDescending(x => x.LastWriteTime))
            node.Nodes.Add(f.Name + "   (" + f.LastWriteTime.ToString("g") + ")");
    }

    static void Export(IWin32Window owner, TreeNode node)
    {
        var dir = (string)node.Tag;
        var files = Directory.GetFiles(dir).Where(IsSave).ToList();
        if (files.Count == 0) { MessageBox.Show(owner, "Esta pasta ainda não tem saves.", "Hexa4"); return; }
        using (var d = new SaveFileDialog { Filter = "Arquivo de save (*.zip)|*.zip", FileName = node.Text + " - save.zip" })
        {
            if (d.ShowDialog(owner) != DialogResult.OK) return;
            File.Delete(d.FileName);
            using (var z = ZipFile.Open(d.FileName, ZipArchiveMode.Create))
                foreach (var f in files) z.CreateEntryFromFile(f, Path.GetFileName(f));
            MessageBox.Show(owner, "Arquivo criado.", "Hexa4");
        }
    }

    static string Import(IWin32Window owner, string dataDir)
    {
        using (var d = new OpenFileDialog { Filter = "Arquivo de save (*.zip)|*.zip" })
        {
            if (d.ShowDialog(owner) != DialogResult.OK) return null;
            using (var z = ZipFile.OpenRead(d.FileName))
            {
                var entries = z.Entries.Where(e => IsSave(e.Name)).ToList();
                if (entries.Count == 0) { MessageBox.Show(owner, "Este arquivo não contém saves.", "Hexa4"); return null; }
                if (MessageBox.Show(owner, "Saves com o mesmo nome serão substituídos. Continuar?", "Hexa4", MessageBoxButtons.YesNo) != DialogResult.Yes) return null;
                var saves = Path.Combine(dataDir, "saves");
                Saves.Backup(saves, Path.Combine(dataDir, "saves_backup"));
                var title = Path.GetFileNameWithoutExtension(d.FileName).Replace(" - save", "").Trim();
                if (title == "" || title == "Todos os saves") title = "Importados";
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

    public static string Dialog(IWin32Window owner, string dataDir, bool playing, string game)
    {
        string load = null;
        using (var d = new Form { Text = "Saves", ClientSize = new Size(560, 420), StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowIcon = false, Font = new Font("Segoe UI", 9.5f) })
        {
            Dark.Apply(d);
            var tree = new TreeView { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, HideSelection = false, BackColor = Dark.Bg, ForeColor = Dark.Fg };
            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(6) };
            Action<string, Action> button = (text, act) =>
            {
                var b = new Button { Text = text, AutoSize = true, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field };
                b.Click += (s, e) =>
                {
                    try { act(); }
                    catch (Exception ex) { MessageBox.Show(d, "Não foi possível concluir:\n" + ex.Message, "Hexa4"); }
                };
                bar.Controls.Add(b);
            };
            Func<TreeNode> folder = () => tree.SelectedNode == null ? null : tree.SelectedNode.Parent ?? tree.SelectedNode;
            button("Criar arquivo do save", () =>
            {
                if (folder() == null) MessageBox.Show(d, "Escolha uma pasta.", "Hexa4");
                else Export(d, folder());
            });
            button("Importar arquivo", () =>
            {
                if (playing) { MessageBox.Show(d, "Feche o jogo antes de importar.", "Hexa4"); return; }
                Import(d, dataDir);
                Fill(tree, dataDir);
            });
            button("Carregar arquivo", () =>
            {
                if (playing) { MessageBox.Show(d, "Feche o jogo antes de carregar.", "Hexa4"); return; }
                if (game == null) { MessageBox.Show(d, "Antes, selecione o jogo na tela principal.", "Hexa4"); return; }
                if (MessageBox.Show(d, "O arquivo será carregado em \"" + game + "\". Use só um save desse mesmo jogo. Continuar?", "Hexa4", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                var state = Import(d, dataDir);
                if (state == null) return;
                if (state != "" && MessageBox.Show(d, "Voltar ao ponto exato guardado no arquivo?\n\nSim: continua daquele momento.\nNão: abre o jogo e usa o save normal dele.", "Hexa4", MessageBoxButtons.YesNo) != DialogResult.Yes) state = "";
                load = state;
                d.Close();
            });
            button("Abrir pasta", () => Process.Start(folder() == null ? Root(dataDir) : (string)folder().Tag));
            d.Controls.Add(tree); d.Controls.Add(bar);
            Fill(tree, dataDir);
            d.Scale(new SizeF(App.Zoom, App.Zoom));
            d.ShowDialog(owner);
        }
        return load;
    }
}

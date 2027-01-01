// Botão Atualizar: pergunta ao GitHub se saiu uma versão mais nova
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Windows.Forms;

static class Updates
{
    public static string Current
    {
        get
        {
            try
            {
                var file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VERSION");
                var value = File.Exists(file) ? File.ReadAllText(file).Trim() : "1.9.3";
                Version parsed;
                return Version.TryParse(value, out parsed) ? parsed.ToString() : "1.9.3";
            }
            catch { return "1.9.3"; }
        }
    }
    const string Api = "https://api.github.com/repos/MuriloToshi/Hexa4/releases?per_page=30";
    const string Page = "https://github.com/MuriloToshi/Hexa4/releases/tag/v";
    static bool busy;
    static bool checkingAvailability;

    static Version Latest()
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
        using (var web = new WebClient())
        {
            web.Headers[HttpRequestHeader.UserAgent] = "Hexa4";
            return Regex.Matches(web.DownloadString(Api), "\"tag_name\"\\s*:\\s*\"v(\\d+\\.\\d+\\.\\d+)\"")
                .Cast<Match>().Select(m => new Version(m.Groups[1].Value)).OrderByDescending(v => v).FirstOrDefault();
        }
    }

    // Verificação silenciosa ao abrir: o botão só aparece se houver uma versão posterior.
    public static void CheckAvailable(Form owner, Action<bool> completed)
    {
        if (checkingAvailability) return;
        checkingAvailability = true;
        var worker = new BackgroundWorker();
        worker.DoWork += (s, e) => e.Result = Latest();
        worker.RunWorkerCompleted += (s, e) =>
        {
            checkingAvailability = false;
            if (owner.IsDisposed) return;
            var latest = e.Error == null ? e.Result as Version : null;
            completed(latest != null && latest > new Version(Current));
        };
        worker.RunWorkerAsync();
    }

    public static void Check(Form owner)
    {
        if (busy) return;
        busy = true;
        var worker = new BackgroundWorker();   // a janela não congela enquanto espera a internet
        worker.DoWork += (s, e) =>
        {
            // as versões saem como pré-lançamento, então olha a lista inteira e pega a maior
            e.Result = Latest();
        };
        worker.RunWorkerCompleted += (s, e) =>
        {
            busy = false;
            if (owner.IsDisposed) return;
            if (e.Error != null) { MessageBox.Show(owner, L.T("Não foi possível procurar atualizações:\n") + e.Error.Message, "Hexa4"); return; }
            var latest = (Version)e.Result;
            if (latest == null || latest <= new Version(Current))
            {
                MessageBox.Show(owner, L.T("Você já está na versão mais nova: ") + Current, "Hexa4");
                return;
            }
            Steps(owner, latest);
        };
        worker.RunWorkerAsync();
    }

    const string Guide = "Antes de atualizar, salve os seus dados:\n\n1. Clique em Salvar meus dados e escolha onde guardar o arquivo (fora da pasta do Hexa4).\n2. Clique em Baixar versão nova.\n3. Feche o Hexa4.\n4. Extraia o zip baixado e copie o que está dentro da pasta Hexa4 para a sua pasta atual, substituindo os arquivos.\n5. Não apague a pasta dados.\n\nSe algo sumir, extraia o arquivo dos seus dados dentro da pasta dados.";

    static void Steps(Form owner, Version latest)
    {
        using (var f = new Form { Text = L.T("Saiu a versão ") + latest, ClientSize = new Size(500, 330), ShowIcon = false,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 9.5f) })
        {
            Dark.Apply(f);
            f.Controls.Add(new Label { Left = 16, Top = 14, Width = 468, Height = 260, Text = L.T(Guide) });
            Func<string, int, int, Button> button = (text, x, w) =>
            {
                var b = new Button { Text = text, Left = x, Top = 286, Width = w, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
                f.Controls.Add(b);
                return b;
            };
            button(L.T("Salvar meus dados…"), 16, 170).Click += (s, e) => SaveData(f);
            button(L.T("Baixar versão nova"), 194, 170).Click += (s, e) => Process.Start(Page + latest);
            var close = button(L.T("Fechar"), 396, 88);
            close.DialogResult = DialogResult.Cancel;
            f.CancelButton = close;
            f.Scale(new SizeF(App.Zoom, App.Zoom));
            f.ShowDialog(owner);
        }
    }

    // guarda a pasta dados inteira num zip, menos a cópia temporária do jogo
    static void SaveData(Form owner)
    {
        var data = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dados"));
        using (var d = new SaveFileDialog { Filter = "Zip|*.zip", FileName = "Hexa4 - meus dados " + DateTime.Now.ToString("yyyy-MM-dd") + ".zip",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) })
        {
            if (d.ShowDialog(owner) != DialogResult.OK) return;
            if (Path.GetFullPath(d.FileName).StartsWith(data + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(owner, L.T("Escolha um lugar fora da pasta dados."), "Hexa4");
                return;
            }
            // grava num temporário: se falhar, uma cópia antiga com o mesmo nome continua inteira
            var temp = d.FileName + ".tmp";
            try
            {
                var skip = Path.Combine(data, "temp") + Path.DirectorySeparatorChar;
                File.Delete(temp);
                using (var z = ZipFile.Open(temp, ZipArchiveMode.Create))
                    foreach (var file in Directory.GetFiles(data, "*", SearchOption.AllDirectories))
                        if (!file.StartsWith(skip, StringComparison.OrdinalIgnoreCase))
                            z.CreateEntryFromFile(file, file.Substring(data.Length + 1));
                File.Copy(temp, d.FileName, true);
                File.Delete(temp);
                MessageBox.Show(owner, L.T("Dados salvos em:\n") + d.FileName, "Hexa4");
            }
            catch (IOException ex) { MessageBox.Show(owner, L.T("Não foi possível salvar os dados:\n") + ex.Message, "Hexa4"); }
            catch (UnauthorizedAccessException ex) { MessageBox.Show(owner, L.T("Não foi possível salvar os dados:\n") + ex.Message, "Hexa4"); }
        }
    }
}

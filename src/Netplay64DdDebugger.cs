using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

class NetplayLaunch
{
    public bool Host;
    public string Address = "", Nickname = "Player", Password = "";
    public int Port = 55435;
}

class DdLaunch
{
    public string Ipl, OriginalDisk, WorkingDisk;
}

partial class App
{
    void NetplayDialog()
    {
        var game = Selected;
        if (game == null) { MessageBox.Show(this, L.T("Selecione o jogo que será usado na sessão online."), "Hexa4 Netplay"); return; }
        if (engine != null) { MessageBox.Show(this, L.T("Feche a sessão atual antes de iniciar o Netplay."), "Hexa4 Netplay"); return; }
        if (String.IsNullOrWhiteSpace(game.Crc)) { MessageBox.Show(this, L.T("O CRC desta ROM não foi identificado. O Netplay exige que todos usem exatamente a mesma ROM."), "Hexa4 Netplay"); return; }
        if (!EnsureParallelReady()) return;
        string saved = Path.Combine(dataDir, "netplay.txt");
        string[] old = File.Exists(saved) ? File.ReadAllLines(saved) : new string[0];
        using (var d = Dialog(L.T("Netplay — sessão online"), 520, 430))
        {
            var modes = new[] { L.T("Hospedar partida"), L.T("Entrar em partida") };
            var mode = Combo(d, L.T("Modo"), 18, modes, modes[0]);
            var nick = new TextBox { Left = 195, Top = 54, Width = 300, Text = old.Length > 0 ? old[0] : "Player", BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle };
            d.Controls.Add(new Label { Text = L.T("Nome do jogador"), Left = 15, Top = 58, Width = 170, ForeColor = Dark.Fg }); d.Controls.Add(nick);
            var addr = new TextBox { Left = 195, Top = 90, Width = 300, Text = old.Length > 1 ? old[1] : "", BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle };
            d.Controls.Add(new Label { Text = L.T("IP do anfitrião (para entrar)"), Left = 15, Top = 94, Width = 175, ForeColor = Dark.Fg }); d.Controls.Add(addr);
            var port = new NumericUpDown { Left = 195, Top = 126, Width = 100, Minimum = 1024, Maximum = 65535, Value = old.Length > 2 ? SafePort(old[2]) : 55435, BackColor = Dark.Field, ForeColor = Dark.Fg };
            d.Controls.Add(new Label { Text = L.T("Porta"), Left = 15, Top = 130, Width = 170, ForeColor = Dark.Fg }); d.Controls.Add(port);
            var pass = new TextBox { Left = 195, Top = 162, Width = 300, UseSystemPasswordChar = true, BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle };
            d.Controls.Add(new Label { Text = L.T("Senha da sala (opcional)"), Left = 15, Top = 166, Width = 175, ForeColor = Dark.Fg }); d.Controls.Add(pass);
            var hint = new Label { Left = 15, Top = 207, Width = 480, Height = 122, ForeColor = Dark.Fg,
                Text = L.T("ROM selecionada: ") + Path.GetFileName(game.Path) + "\nCRC32: " + game.Crc + "\n\n" +
                    L.T("Todos os participantes precisam da mesma ROM (mesmo CRC), core Parallel-N64 e versão compatível do RetroArch. O anfitrião precisa permitir a porta UDP selecionada no firewall/roteador. O Hexa4 não fornece servidores de retransmissão nem matchmaking.") };
            d.Controls.Add(hint);
            mode.SelectedIndexChanged += (s, e) => addr.Enabled = mode.SelectedIndex == 1;
            addr.Enabled = false;
            var save = new Button { Text = L.T("Iniciar Netplay"), Left = 365, Top = 350, Width = 130, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            var cancel = new Button { Text = L.T("Cancelar"), Left = 255, Top = 350, Width = 100, Height = 30, DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            save.Click += (s, e) =>
            {
                if (String.IsNullOrWhiteSpace(nick.Text)) { MessageBox.Show(d, L.T("Digite um nome para o jogador."), "Hexa4"); return; }
                if (mode.SelectedIndex == 1 && String.IsNullOrWhiteSpace(addr.Text)) { MessageBox.Show(d, L.T("Digite o endereço IP do anfitrião."), "Hexa4"); return; }
                System.Net.IPAddress parsedAddress;
                if (mode.SelectedIndex == 1 && !System.Net.IPAddress.TryParse(addr.Text.Trim(), out parsedAddress)) { MessageBox.Show(d, L.T("Use um endereço IPv4 ou IPv6 válido para entrar na sala."), "Hexa4"); return; }
                string safeNick = nick.Text.Trim().Replace("\"", "").Replace("\r", " ").Replace("\n", " ");
                if (safeNick.Length > 24) safeNick = safeNick.Substring(0, 24);
                try { Saves.Write(saved, new[] { safeNick, addr.Text.Trim(), port.Value.ToString() }); }
                catch (Exception ex) { MessageBox.Show(d, ex.Message, "Hexa4"); return; }
                pendingNetplayLaunch = new NetplayLaunch { Host = mode.SelectedIndex == 0, Address = addr.Text.Trim(), Nickname = safeNick, Password = pass.Text.Replace("\"", "").Replace("\r", "").Replace("\n", ""), Port = (int)port.Value };
                d.DialogResult = DialogResult.OK; d.Close();
            };
            d.Controls.Add(save); d.Controls.Add(cancel); d.CancelButton = cancel; d.Scale(new SizeF(Zoom, Zoom));
            if (d.ShowDialog(this) == DialogResult.OK) Start(false, game);
        }
    }

    static decimal SafePort(string value) { int n; return int.TryParse(value, out n) && n >= 1024 && n <= 65535 ? n : 55435; }

    void Start64DdDialog()
    {
        var game = Selected;
        if (game == null) { MessageBox.Show(this, L.T("Selecione o cartucho/base N64 que será usado com o disco 64DD."), "Hexa4 64DD"); return; }
        if (engine != null) { MessageBox.Show(this, L.T("Feche a sessão atual antes de iniciar o 64DD."), "Hexa4 64DD"); return; }
        if (IsParallelFor(game)) { MessageBox.Show(this, L.T("A integração 64DD desta versão usa os parâmetros 64DD do Mupen64Plus. Selecione Mupen64Plus / GLideN64 nas configurações deste jogo."), "Hexa4 64DD"); return; }
        string folder = Path.Combine(Path.Combine(dataDir, "64dd"), SafeDdName(game));
        string config = Path.Combine(folder, "config.txt");
        Directory.CreateDirectory(folder);
        string[] old = File.Exists(config) ? File.ReadAllLines(config) : new string[0];
        using (var d = Dialog(L.T("Nintendo 64DD — expansão"), 650, 340))
        {
            d.Controls.Add(new Label { Text = L.T("IPL / BIOS 64DD"), Left = 15, Top = 24, Width = 175, ForeColor = Dark.Fg });
            var ipl = new TextBox { Left = 190, Top = 20, Width = 350, Text = old.Length > 0 ? old[0] : "", BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle };
            var browseIpl = new Button { Text = L.T("Procurar…"), Left = 548, Top = 19, Width = 85, Height = 27, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            browseIpl.Click += (s, e) => { using (var f = new OpenFileDialog { Filter = "N64 IPL / BIOS|*.z64;*.n64;*.v64;*.bin|All files|*.*", Title = L.T("Selecione a IPL 64DD") }) if (f.ShowDialog(d) == DialogResult.OK) ipl.Text = f.FileName; };
            d.Controls.Add(new Label { Text = L.T("Imagem do disco 64DD"), Left = 15, Top = 68, Width = 175, ForeColor = Dark.Fg });
            var disk = new TextBox { Left = 190, Top = 64, Width = 350, Text = old.Length > 1 ? old[1] : "", BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle };
            var browseDisk = new Button { Text = L.T("Procurar…"), Left = 548, Top = 63, Width = 85, Height = 27, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            browseDisk.Click += (s, e) => { using (var f = new OpenFileDialog { Filter = "64DD disk images|*.ndd;*.d64|All files|*.*", Title = L.T("Selecione o disco 64DD") }) if (f.ShowDialog(d) == DialogResult.OK) disk.Text = f.FileName; };
            var safeCopy = new CheckBox { Left = 190, Top = 108, Width = 430, ForeColor = Dark.Fg, BackColor = Dark.Bg, Checked = old.Length > 2 ? old[2] != "False" : true, Text = L.T("Usar cópia de trabalho para preservar o disco original") };
            d.Controls.Add(new Label { Text = L.T("Cartucho/base selecionado"), Left = 15, Top = 145, Width = 175, ForeColor = Dark.Fg });
            d.Controls.Add(new Label { Text = Path.GetFileName(game.Path), Left = 190, Top = 145, Width = 430, ForeColor = Dark.Fg, AutoEllipsis = true });
            d.Controls.Add(new Label { Text = L.T("O Mupen64Plus recebe --dd-ipl-rom e --dd-disk. Esta tela inicia um disco de expansão junto ao cartucho selecionado; compatibilidade depende do título, IPL e formato do dump."), Left = 15, Top = 184, Width = 610, Height = 78, ForeColor = Dark.Fg });
            var reset = new Button { Text = L.T("Recriar cópia de trabalho"), Left = 15, Top = 278, Width = 180, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            reset.Click += (s, e) =>
            {
                string work = Path.Combine(folder, "working" + Path.GetExtension(disk.Text));
                try
                {
                    if (File.Exists(work)) { Saves.BackupFile(work); File.Delete(work); }
                    MessageBox.Show(d, L.T("A cópia será recriada a partir do disco original na próxima execução. A cópia anterior foi preservada em backup."), "Hexa4 64DD");
                }
                catch (Exception ex) { MessageBox.Show(d, ex.Message, "Hexa4 64DD"); }
            };
            var cancel = new Button { Text = L.T("Cancelar"), Left = 405, Top = 278, Width = 100, Height = 28, DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            var start = new Button { Text = L.T("Iniciar 64DD"), Left = 515, Top = 278, Width = 120, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            start.Click += (s, e) =>
            {
                if (!File.Exists(ipl.Text) || !File.Exists(disk.Text) || new FileInfo(ipl.Text).Length == 0 || new FileInfo(disk.Text).Length == 0)
                { MessageBox.Show(d, L.T("Selecione arquivos IPL e disco válidos."), "Hexa4 64DD"); return; }
                if (String.Equals(Path.GetFullPath(ipl.Text), Path.GetFullPath(disk.Text), StringComparison.OrdinalIgnoreCase))
                { MessageBox.Show(d, L.T("O arquivo IPL e a imagem do disco precisam ser arquivos diferentes."), "Hexa4 64DD"); return; }
                if (!safeCopy.Checked && MessageBox.Show(d, L.T("A sessão poderá gravar diretamente na imagem original do disco. Recomenda-se manter a cópia de trabalho. Continuar?"), "Hexa4 64DD", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                try
                {
                    string work = Path.Combine(folder, "working" + Path.GetExtension(disk.Text));
                    if (safeCopy.Checked)
                    {
                        bool sameSource = old.Length > 1 && String.Equals(Path.GetFullPath(old[1]), Path.GetFullPath(disk.Text), StringComparison.OrdinalIgnoreCase);
                        if (!File.Exists(work) || !sameSource)
                        {
                            if (File.Exists(work)) Saves.BackupFile(work);
                            File.Copy(disk.Text, work, true);
                        }
                        else Saves.BackupFile(work);
                    }
                    else work = disk.Text;
                    Saves.Write(config, new[] { Path.GetFullPath(ipl.Text), Path.GetFullPath(disk.Text), safeCopy.Checked.ToString() });
                    pendingDdLaunch = new DdLaunch { Ipl = Path.GetFullPath(ipl.Text), OriginalDisk = Path.GetFullPath(disk.Text), WorkingDisk = Path.GetFullPath(work) };
                    d.DialogResult = DialogResult.OK; d.Close();
                }
                catch (Exception ex) { MessageBox.Show(d, L.T("Não foi possível preparar a sessão 64DD:\n") + ex.Message, "Hexa4"); }
            };
            d.Controls.AddRange(new Control[] { ipl, browseIpl, disk, browseDisk, safeCopy, reset, cancel, start });
            d.CancelButton = cancel; d.Scale(new SizeF(Zoom, Zoom));
            if (d.ShowDialog(this) == DialogResult.OK) Start(false, game);
        }
    }

    static string SafeDdName(Game game)
    {
        string value = (String.IsNullOrEmpty(game.Crc) ? Path.GetFileNameWithoutExtension(game.Path) : game.Crc);
        foreach (char c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_');
        return value.Replace(':', '_');
    }

    void RuntimeDebuggerDialog()
    {
        using (var d = Dialog(L.T("Debugger / monitor de execução"), 690, 500))
        {
            var info = new Label { Left = 15, Top = 16, Width = 650, Height = 140, ForeColor = Dark.Fg, AutoEllipsis = true };
            var log = Path.Combine(dataDir, "registro.txt");
            var tail = new TextBox { Left = 15, Top = 250, Width = 650, Height = 155, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 8.5f) };
            var note = new Label { Left = 15, Top = 412, Width = 650, Height = 42, ForeColor = Dark.Fg,
                Text = L.T("Monitor de processo: CPU, memória, sessão e log. O debugger de CPU (breakpoints, step, registradores e RAM) exige um core Mupen compilado com suporte de depuração; o core incluído nesta distribuição exporta as funções, mas seus corpos retornam 'Debugger not supported'.") };
            int lastPid = -1;
            TimeSpan lastCpu = TimeSpan.Zero;
            DateTime lastSample = DateTime.MinValue;
            double cpuPercent = 0;
            Action refresh = () =>
            {
                if (engine == null || engine.HasExited)
                {
                    info.Text = L.T("Nenhuma sessão ativa. Inicie um jogo para monitorar o processo e o log.");
                    cpuPercent = 0; lastPid = -1;
                }
                else
                {
                    try
                    {
                        engine.Refresh();
                        TimeSpan cpuNow = engine.TotalProcessorTime;
                        DateTime now = DateTime.Now;
                        if (lastPid != engine.Id || lastSample == DateTime.MinValue) cpuPercent = 0;
                        else
                        {
                            double elapsed = Math.Max(1, (now - lastSample).TotalMilliseconds);
                            cpuPercent = Math.Max(0, Math.Min(100, (cpuNow - lastCpu).TotalMilliseconds / elapsed / Math.Max(1, Environment.ProcessorCount) * 100.0));
                        }
                        lastPid = engine.Id; lastCpu = cpuNow; lastSample = now;
                        info.Text = L.T("Processo") + ": " + engine.ProcessName + " (PID " + engine.Id + ")\n" +
                            L.T("Motor") + ": " + (libretroSession ? "RetroArch / Parallel-N64" : "Mupen64Plus") + "\n" +
                            L.T("CPU do processo") + ": " + cpuPercent.ToString("0.0") + "%\n" +
                            L.T("Memória de trabalho") + ": " + (engine.WorkingSet64 / (1024 * 1024)) + " MB\n" +
                            L.T("Tempo de sessão") + ": " + (DateTime.Now - playStart).ToString(@"hh\:mm\:ss") + "\n" +
                            L.T("Jogo") + ": " + (playing == null ? "—" : Path.GetFileName(playing.Path));
                    }
                    catch { info.Text = L.T("Não foi possível consultar o processo atual."); }
                }
                try
                {
                    if (File.Exists(log))
                    {
                        var lines = new System.Collections.Generic.Queue<string>();
                        foreach (string line in File.ReadLines(log)) { lines.Enqueue(line); while (lines.Count > 24) lines.Dequeue(); }
                        tail.Text = String.Join(Environment.NewLine, lines.ToArray());
                        tail.SelectionStart = tail.TextLength; tail.ScrollToCaret();
                    }
                    else tail.Text = L.T("O log ainda não existe.");
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            };
            var timer = new Timer { Interval = 1000 }; timer.Tick += (s, e) => refresh();
            Action<byte> send = key =>
            {
                if (engine == null || engine.HasExited || !Keyboard.TapBackground(key, engine.Id))
                    MessageBox.Show(d, L.T("Não foi possível enviar o comando à janela do emulador. Verifique se o jogo continua aberto."), "Hexa4");
            };
            var pause = new Button { Text = L.T("Pausar / continuar (P)"), Left = 15, Top = 174, Width = 175, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            pause.Click += (s, e) => send(0x50);
            var save = new Button { Text = L.T("Salvar estado (F5)"), Left = 200, Top = 174, Width = 140, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            save.Click += (s, e) => send(0x74);
            var load = new Button { Text = L.T("Carregar estado (F7)"), Left = 350, Top = 174, Width = 145, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            load.Click += (s, e) => send(0x76);
            var openLog = new Button { Text = L.T("Abrir log completo"), Left = 15, Top = 212, Width = 170, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            openLog.Click += (s, e) => { if (File.Exists(log)) Process.Start(new ProcessStartInfo(log) { UseShellExecute = true }); else MessageBox.Show(d, L.T("O log ainda não existe."), "Hexa4"); };
            var copy = new Button { Text = L.T("Copiar diagnóstico"), Left = 195, Top = 212, Width = 170, Height = 28, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            copy.Click += (s, e) => { try { Clipboard.SetText(info.Text + "\n\n" + tail.Text); } catch { } };
            var close = new Button { Text = L.T("Fechar"), Left = 555, Top = 212, Width = 110, Height = 28, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            d.Controls.AddRange(new Control[] { info, pause, save, load, openLog, copy, close, tail, note }); d.AcceptButton = close;
            d.Shown += (s, e) => { refresh(); timer.Start(); };
            d.FormClosed += (s, e) => timer.Dispose();
            d.Scale(new SizeF(Zoom, Zoom)); d.ShowDialog(this);
        }
    }
}

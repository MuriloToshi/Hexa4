// Atalhos de save configuráveis e menu rápido acionado durante a partida.
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class App
{
    string SaveHotkeysFile { get { return Path.Combine(dataDir, "atalhos_saves.txt"); } }

    void LoadSaveHotkeys()
    {
        saveHotkey = 0x74; // F5
        loadHotkey = 0x76; // F7
        try
        {
            if (!File.Exists(SaveHotkeysFile)) return;
            var lines = File.ReadAllLines(SaveHotkeysFile);
            int value;
            if (lines.Length > 0 && int.TryParse(lines[0], out value) && IsAllowedSaveHotkey(value, true)) saveHotkey = value;
            if (lines.Length > 1 && int.TryParse(lines[1], out value) && IsAllowedSaveHotkey(value, false)) loadHotkey = value;
            if (saveHotkey == loadHotkey) { saveHotkey = 0x74; loadHotkey = 0x76; }
        }
        catch (IOException) { saveHotkey = 0x74; loadHotkey = 0x76; }
        catch (UnauthorizedAccessException) { saveHotkey = 0x74; loadHotkey = 0x76; }
    }

    static bool IsAllowedSaveHotkey(int key, bool saving)
    {
        // F5 e F7 são as teclas nativas do Mupen. Shift+Tab abre o overlay; F12 captura a tela.
        if (key < (int)Keys.F1 || key > (int)Keys.F12) return false;
        if (key == (int)Keys.F12) return false;
        if (saving && key == (int)Keys.F7) return false;
        if (!saving && key == (int)Keys.F5) return false;
        return true;
    }

    static string HotkeyName(int key)
    {
        return ((Keys)key).ToString();
    }

    void SaveHotkeysDialog()
    {
        int save = saveHotkey, load = loadHotkey, capture = 0;
        using (var d = Dialog(L.T("Atalhos para saves"), 420, 255))
        {
            d.KeyPreview = true;
            d.Controls.Add(new Label { Text = L.T("Atalho para salvar estado"), Left = 22, Top = 28, Width = 190, Height = 26, ForeColor = Dark.Fg });
            d.Controls.Add(new Label { Text = L.T("Atalho para carregar estado"), Left = 22, Top = 82, Width = 190, Height = 26, ForeColor = Dark.Fg });
            var saveButton = new Button { Text = HotkeyName(save), Left = 230, Top = 23, Width = 155, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            var loadButton = new Button { Text = HotkeyName(load), Left = 230, Top = 77, Width = 155, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            var hint = new Label { Text = L.T("Clique em um botão e pressione uma tecla F1–F12. Shift+Tab abre o menu durante o jogo e F12 captura a tela."), Left = 22, Top = 127, Width = 370, Height = 42, ForeColor = Dark.Fg };
            var saveOk = new Button { Text = L.T("Salvar"), Left = 280, Top = 197, Width = 105, Height = 32, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            var cancel = new Button { Text = L.T("Cancelar"), Left = 165, Top = 197, Width = 105, Height = 32, DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            saveButton.Click += (s, e) => { capture = 1; hint.Text = L.T("Pressione a tecla de salvar (F1–F12)…"); d.ActiveControl = null; };
            loadButton.Click += (s, e) => { capture = 2; hint.Text = L.T("Pressione a tecla de carregar (F1–F12)…"); d.ActiveControl = null; };
            d.KeyDown += (s, e) =>
            {
                if (capture == 0) return;
                int key = (int)e.KeyCode;
                bool saving = capture == 1;
                if (!IsAllowedSaveHotkey(key, saving))
                {
                    hint.Text = L.T("Essa tecla está reservada ou já é usada pela outra ação. Escolha outra tecla F1–F12.");
                    e.Handled = true; e.SuppressKeyPress = true; return;
                }
                if (saving) { save = key; saveButton.Text = HotkeyName(save); }
                else { load = key; loadButton.Text = HotkeyName(load); }
                capture = 0;
                hint.Text = L.T("Atalhos definidos. Clique em Salvar para aplicar.");
                e.Handled = true; e.SuppressKeyPress = true;
            };
            saveOk.Click += (s, e) =>
            {
                if (capture != 0) { hint.Text = L.T("Pressione a tecla escolhida antes de salvar."); return; }
                if (save == load) { hint.Text = L.T("Os atalhos de salvar e carregar precisam ser diferentes."); return; }
                saveHotkey = save; loadHotkey = load;
                try
                {
                    Directory.CreateDirectory(dataDir);
                    Saves.Write(SaveHotkeysFile, new[] { saveHotkey.ToString(), loadHotkey.ToString() });
                    wasSaveHotkey = wasLoadHotkey = false;
                    d.DialogResult = DialogResult.OK;
                    d.Close();
                }
                catch (Exception ex) { MessageBox.Show(d, L.T("Não foi possível salvar os atalhos:\n") + ex.Message, "Hexa4"); }
            };
            d.Controls.Add(saveButton); d.Controls.Add(loadButton); d.Controls.Add(hint); d.Controls.Add(saveOk); d.Controls.Add(cancel);
            d.CancelButton = cancel;
            d.Scale(new SizeF(Zoom, Zoom));
            d.ShowDialog(this);
        }
    }

    void CheckCustomSaveHotkeys()
    {
        if (engine == null || engine.HasExited || loadPending || !Keyboard.Focused(engine.Id))
        {
            wasSaveHotkey = false; wasLoadHotkey = false;
            return;
        }
        bool saveDown = Keyboard.Down(saveHotkey);
        bool loadDown = Keyboard.Down(loadHotkey);
        if (saveDown && !wasSaveHotkey && saveHotkey != 0x74) Keyboard.Tap(0x74, engine.Id);
        if (loadDown && !wasLoadHotkey && loadHotkey != 0x76) Keyboard.Tap(0x76, engine.Id);
        wasSaveHotkey = saveDown;
        wasLoadHotkey = loadDown;
    }

    void CheckQuickMenuHotkey()
    {
        // Atalho inspirado no Steam Overlay: Shift+Tab abre e fecha o painel sobre o jogo.
        bool down = Keyboard.Down((int)Keys.ShiftKey) && Keyboard.Down((int)Keys.Tab);
        bool pressed = down && !wasQuickMenuHotkey;
        wasQuickMenuHotkey = down;
        if (!pressed) return;
        if (quickOverlay != null)
        {
            DismissQuickOverlay(true);
            return;
        }
        if (!quickMenuOpen && engine != null && !engine.HasExited && !loadPending && Keyboard.Focused(engine.Id)) ShowQuickMenu();
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct OverlayRect { public int Left, Top, Right, Bottom; }
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool GetWindowRect(IntPtr window, out OverlayRect rect);

    Form quickOverlay;
    bool ignoreEscAfterOverlay;

    bool FocusGameWindow()
    {
        if (engine == null || engine.HasExited) return false;
        try
        {
            engine.Refresh();
            var window = engine.MainWindowHandle;
            if (window == IntPtr.Zero) return false;
            if (IsIconic(window)) ShowWindow(window, 9);
            Keyboard.SetForegroundWindow(window);
            System.Threading.Thread.Sleep(180);
            return Keyboard.Focused(engine.Id);
        }
        catch { return false; }
    }

    void ShowQuickMenu()
    {
        if (engine == null || engine.HasExited || playing == null || quickMenuOpen) return;
        engine.Refresh();
        var gameWindow = engine.MainWindowHandle;
        OverlayRect bounds;
        if (gameWindow == IntPtr.Zero || !GetWindowRect(gameWindow, out bounds)) return;

        quickMenuOpen = true;
        bool paused = FocusGameWindow() && Keyboard.Tap(0x50, engine.Id); // pausa o jogo antes de exibir o overlay
        if (!paused)
        {
            quickMenuOpen = false;
            return;
        }

        var width = Math.Min(Px(620), Math.Max(Px(380), bounds.Right - bounds.Left - Px(32)));
        var height = Math.Min(Px(390), Math.Max(Px(340), bounds.Bottom - bounds.Top - Px(32)));
        var d = new Form
        {
            Text = "Hexa4 Overlay",
            FormBorderStyle = FormBorderStyle.None,
            StartPosition = FormStartPosition.Manual,
            ShowInTaskbar = false,
            TopMost = true,
            KeyPreview = true,
            BackColor = Color.FromArgb(29, 31, 38),
            ForeColor = Color.FromArgb(239, 240, 244),
            ClientSize = new Size(width, height),
            Font = new Font("Segoe UI", 9.5f),
            Opacity = 0.98
        };
        var x = bounds.Left + ((bounds.Right - bounds.Left) - width) / 2;
        var y = bounds.Top + ((bounds.Bottom - bounds.Top) - height) / 2;
        d.Location = new Point(x, y);

        // Cartão elevado e compacto; a imagem do jogo permanece visível ao redor.
        var accent = new Panel { Dock = DockStyle.Top, Height = Px(5), BackColor = Dark.Hi };
        var heading = new Label
        {
            Text = "HEXA4  /  OVERLAY",
            Left = Px(26), Top = Px(20), Width = width - Px(52), Height = Px(24),
            ForeColor = Color.FromArgb(155, 180, 235),
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold)
        };
        var gameTitle = new Label
        {
            Text = Path.GetFileNameWithoutExtension(playing.Path),
            Left = Px(26), Top = Px(49), Width = width - Px(52), Height = Px(34),
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 17f, FontStyle.Bold),
            AutoEllipsis = true
        };
        var hint = new Label
        {
            Text = L.T("O jogo está pausado. Escolha uma ação ou pressione Shift+Tab para voltar."),
            Left = Px(26), Top = Px(88), Width = width - Px(52), Height = Px(24),
            ForeColor = Color.FromArgb(165, 169, 180),
            Font = new Font("Segoe UI", 8.5f)
        };
        d.Controls.Add(accent);
        d.Controls.Add(heading);
        d.Controls.Add(gameTitle);
        d.Controls.Add(hint);

        int gap = Px(12);
        int left = Px(26);
        int top = Px(126);
        int buttonWidth = (width - left * 2 - gap) / 2;
        int buttonHeight = Px(54);
        Action<string, string, int, int> add = (text, command, col, row) =>
        {
            var b = new Button
            {
                Text = text,
                Left = left + col * (buttonWidth + gap),
                Top = top + row * (buttonHeight + Px(10)),
                Width = buttonWidth,
                Height = buttonHeight,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(48, 51, 61),
                ForeColor = Color.FromArgb(240, 241, 245),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(Px(16), 0, Px(8), 0),
                Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(72, 76, 89);
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(62, 67, 82);
            b.Click += (s, e) => HandleQuickOverlayAction(command);
            d.Controls.Add(b);
        };
        add("Salvar estado   ·   F5", "save", 0, 0);
        add("Carregar estado   ·   F7", "load", 1, 0);
        add("Slots de save…", "slots", 0, 1);
        add("Capturar tela   ·   F12", "shot", 1, 1);
        add("Fechar jogo", "exit", 0, 2);
        add("Voltar ao jogo", "continue", 1, 2);

        var footer = new Label
        {
            Text = "SHIFT + TAB  ·  FECHAR OVERLAY",
            Left = Px(26), Top = height - Px(28), Width = width - Px(52), Height = Px(18),
            ForeColor = Color.FromArgb(125, 130, 144),
            Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleRight
        };
        d.Controls.Add(footer);

        d.KeyDown += (s, e) =>
        {
            if ((e.KeyCode == Keys.Tab && e.Shift) || e.KeyCode == Keys.Escape)
            {
                wasQuickMenuHotkey = e.KeyCode == Keys.Tab && e.Shift;
                if (e.KeyCode == Keys.Escape) ignoreEscAfterOverlay = true;
                e.Handled = true;
                e.SuppressKeyPress = true;
                DismissQuickOverlay(true);
            }
        };
        d.FormClosed += (s, e) =>
        {
            if (quickOverlay == d)
            {
                quickOverlay = null;
                quickMenuOpen = false;
                ResumeGameFromOverlay();
            }
        };
        quickOverlay = d;
        d.Show();
        d.Activate();
        Keyboard.SetForegroundWindow(d.Handle);
    }

    void DismissQuickOverlay(bool resume)
    {
        var d = quickOverlay;
        if (d == null) return;
        quickOverlay = null;
        quickMenuOpen = false;
        d.Close();
        d.Dispose();
        if (resume) ResumeGameFromOverlay();
    }

    void ResumeGameFromOverlay()
    {
        if (engine == null || engine.HasExited) return;
        if (FocusGameWindow()) Keyboard.Tap(0x50, engine.Id); // P retoma a partida
    }

    void HandleQuickOverlayAction(string command)
    {
        var current = playing;
        DismissQuickOverlay(false);
        if (engine == null || engine.HasExited) return;
        if (command == "continue") { ResumeGameFromOverlay(); return; }
        if (command == "exit") { ResumeGameFromOverlay(); Stop(); return; }
        if (command == "save") SendToGame(0x74);
        else if (command == "load") SendToGame(0x76);
        else if (command == "shot") SendToGame(0x7B);
        else if (command == "slots")
        {
            if (libretroSession)
                MessageBox.Show(this, L.T("ParaLLEl-RDP usa os estados do RetroArch, separados dos slots Mupen64Plus. Use F5/F7 para salvar e carregar estados."), "Hexa4 — Libretro");
            else SlotsDialog(current);
            ResumeGameFromOverlay();
            return;
        }
        ResumeGameFromOverlay();
    }

}
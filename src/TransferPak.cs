// Tela do Transfer Pak (barra lateral)
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

static class TransferPak
{
    public static void Show(IWin32Window owner, string dataDir)
    {
        var profile = Profile.Load(dataDir);
        using (var f = new Form { Text = "Transfer Pak", ClientSize = new Size(480, 320), ShowIcon = false,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 9f) })
        {
            Dark.Apply(f);
            Func<string, int, int, int, Button> button = (text, x, y, w) =>
            {
                var b = new Button { Text = text, Left = x, Top = y, Width = w, Height = 26, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
                f.Controls.Add(b);
                return b;
            };
            for (int i = 0; i < 4; i++)
            {
                int n = i, y = 12 + i * 34;
                var player = profile.Players[n];
                var label = new Label { Left = 12, Top = y + 5, Width = 260, Height = 20, AutoEllipsis = true };
                f.Controls.Add(label);
                var choose = button(L.T("Escolher jogo…"), 278, y, 108);
                var remove = button(L.T("Remover"), 392, y, 76);
                Action refresh = () =>
                {
                    bool auto = player.Device == -2, on = !auto && player.Pak == 3 && player.GbRom != "";
                    label.Text = L.T("Jogador ") + (n + 1) + ": " + (auto ? L.T("controle em Automático") : on ? Path.GetFileName(player.GbRom) : L.T("sem Transfer Pak"));
                    choose.Enabled = !auto;
                    remove.Enabled = on;
                };
                choose.Click += (s, e) =>
                {
                    if (!Pick(f, player, n + 1)) return;
                    if (player.GbRom != "") player.Pak = 3; else if (player.Pak == 3) player.Pak = 0;
                    profile.Save(dataDir); refresh();
                };
                remove.Click += (s, e) => { player.Pak = 0; profile.Save(dataDir); refresh(); };
                refresh();
            }
            f.Controls.Add(new Label { Text = L.T("Em Automático? Escolha Teclado ou joystick em Controles. Vale ao abrir o jogo."), Left = 12, Top = 150, Width = 456, Height = 20 });
            f.Controls.Add(new Label { Left = 12, Top = 178, Width = 456, Height = 96, Text =
                L.T("Passo a passo:\n1. Clique em Escolher jogo… no jogador.\n2. Selecione o jogo de Game Boy (.gb ou .gbc) e o save, e clique em OK.\n3. Feche esta tela e abra um jogo de N64 compatível.\n4. No Pokémon Stadium, entre no GB Tower para jogar.\nGuarde uma cópia do seu save antes.") });
            f.CancelButton = button(L.T("Fechar"), 380, 282, 88);
            ((Button)f.CancelButton).DialogResult = DialogResult.Cancel;
            f.Scale(new SizeF(App.Zoom, App.Zoom));
            f.ShowDialog(owner);
        }
    }

    // escolha do cartucho de um jogador
    public static bool Pick(IWin32Window owner, Player player, int number)
    {
        using (var f = new Form { Text = L.T("Transfer Pak - Jogador ") + number, ClientSize = new Size(480, 190), ShowIcon = false,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 9f) })
        {
            Dark.Apply(f);
            Func<string, int, int, int, Button> button = (text, x, y, w) =>
            {
                var b = new Button { Text = text, Left = x, Top = y, Width = w, Height = 26, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
                f.Controls.Add(b);
                return b;
            };
            Func<string, string, int, string, TextBox> row = (label, value, y, filter) =>
            {
                f.Controls.Add(new Label { Text = label, Left = 12, Top = y, Width = 450, Height = 20 });
                var box = new TextBox { Left = 12, Top = y + 22, Width = 360, Text = value, ReadOnly = true, BackColor = Dark.Field, ForeColor = Dark.Fg };
                f.Controls.Add(box);
                button(L.T("Procurar…"), 380, y + 20, 88).Click += (s, e) =>
                {
                    using (var open = new OpenFileDialog { Filter = filter })
                        if (open.ShowDialog(f) == DialogResult.OK) box.Text = open.FileName;
                };
                return box;
            };
            var rom = row(L.T("Jogo de Game Boy / Game Boy Color"), player.GbRom, 10, L.T("Game Boy|*.gb;*.gbc|Todos os arquivos|*.*"));
            var save = row(L.T("Save (vazio: .sav com o mesmo nome, na pasta do jogo)"), player.GbSave, 66, L.T("Save|*.sav;*.srm|Todos os arquivos|*.*"));
            rom.TextChanged += (s, e) => save.Text = "";   // outro jogo não pode herdar o save do anterior
            button(L.T("Remover"), 12, 150, 88).Click += (s, e) => { rom.Text = ""; save.Text = ""; };
            var ok = button("OK", 282, 150, 88);
            ok.DialogResult = DialogResult.OK;
            var cancel = button(L.T("Cancelar"), 380, 150, 88);
            cancel.DialogResult = DialogResult.Cancel;
            f.AcceptButton = ok; f.CancelButton = cancel;
            f.Scale(new SizeF(App.Zoom, App.Zoom));
            if (f.ShowDialog(owner) != DialogResult.OK) return false;
            player.GbRom = rom.Text; player.GbSave = save.Text;
            return true;
        }
    }
}

// Safe per-game graphics presets. No ROM patching, frame skipping, speed hacks or emulation-core changes.
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class App
{
    bool AskOptimizationProfile(Game game, out int selectedProfile)
    {
        selectedProfile = 1; // Balanced is the recommended starting point.
        using (var d = Dialog(L.T("Otimização para este jogo"), 520, 410))
        {
            d.Controls.Add(new Label
            {
                Text = String.Format(L.T("Escolha um perfil para {0}. Sua escolha será salva para este jogo."), CleanTitle(game.Path)),
                Left = 18, Top = 16, Width = 484, Height = 44, AutoSize = false,
                ForeColor = Dark.Fg
            });

            var compatibility = new RadioButton
            {
                Text = L.T("Compatibilidade"), Left = 22, Top = 72, Width = 470, Height = 24,
                Checked = false, ForeColor = Dark.Fg
            };
            var compatibilityDescription = new Label
            {
                Text = L.T("Mantém as configurações gráficas atuais e prioriza a fidelidade. Recomendado para jogos com problemas visuais."),
                Left = 46, Top = 96, Width = 450, Height = 42, AutoSize = false, ForeColor = Dark.Fg
            };
            var balanced = new RadioButton
            {
                Text = L.T("Equilibrado"), Left = 22, Top = 151, Width = 470, Height = 24,
                Checked = true, ForeColor = Dark.Fg
            };
            var balancedDescription = new Label
            {
                Text = L.T("Limita os ajustes gráficos mais pesados e mantém suavização moderada."),
                Left = 46, Top = 175, Width = 450, Height = 34, AutoSize = false, ForeColor = Dark.Fg
            };
            var performance = new RadioButton
            {
                Text = L.T("Desempenho"), Left = 22, Top = 222, Width = 470, Height = 24,
                Checked = false, ForeColor = Dark.Fg
            };
            var performanceDescription = new Label
            {
                Text = L.T("Usa escala nativa e desativa filtros gráficos extras. Não usa salto de quadros nem acelera a emulação."),
                Left = 46, Top = 246, Width = 450, Height = 42, AutoSize = false, ForeColor = Dark.Fg
            };
            d.Controls.AddRange(new Control[] { compatibility, compatibilityDescription, balanced, balancedDescription, performance, performanceDescription });

            d.Controls.Add(new Label
            {
                Text = L.T("Os perfis não modificam a ROM nem ativam salto de quadros; o antigo Modo desempenho continua sendo uma opção separada."),
                Left = 18, Top = 303, Width = 484, Height = 30, AutoSize = false,
                ForeColor = Dark.Fg
            });

            var cancel = new Button
            {
                Text = L.T("Cancelar"), Left = 370, Top = 360, Width = 132, Height = 30,
                DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat,
                BackColor = Dark.Field, ForeColor = Dark.Fg
            };
            var ok = new Button
            {
                Text = L.T("Usar este perfil"), Left = 222, Top = 360, Width = 132, Height = 30,
                DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat,
                BackColor = Dark.Field, ForeColor = Dark.Fg
            };
            d.Controls.Add(cancel);
            d.Controls.Add(ok);
            d.CancelButton = cancel;
            d.AcceptButton = ok;
            d.Scale(new SizeF(Zoom, Zoom));

            if (d.ShowDialog(this) != DialogResult.OK) return false;
            selectedProfile = compatibility.Checked ? 0 : performance.Checked ? 2 : 1;
            return true;
        }
    }

    static void ApplyOptimizationProfile(int profile, string video,
        ref int internalScale, ref int msaa, ref int anisotropy,
        ref bool smoothing, ref bool fxaa, ref bool hdTextures)
    {
        // 0: Keep all current per-game/global choices untouched.
        if (profile == 0) return;

        if (profile == 1) // Balanced: cap expensive settings, keep modest AA/AF.
        {
            internalScale = Math.Max(1, Math.Min(internalScale, 2));
            msaa = msaa <= 0 ? 2 : Math.Min(msaa, 4);
            anisotropy = anisotropy <= 0 ? 4 : Math.Min(anisotropy, 4);
            if (!String.Equals(video, "GLideN64", StringComparison.OrdinalIgnoreCase)) smoothing = true;
            return;
        }

        if (profile == 2) // Performance: reduce GPU load without changing emulation timing.
        {
            internalScale = 1;
            msaa = 0;
            anisotropy = 0;
            fxaa = false;
            hdTextures = false;
            smoothing = false;
        }
    }
}

// Configuracoes avancadas do plugin GLideN64 incluído no motor do Hexa4.
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class App
{
    void AdvancedGlideDialog(Game game, PerGame perGame, Form owner)
    {
        bool perTitle = game != null && perGame != null;
        const string standard = "Padrão";
        int[] scales = { 1, 2, 4, 8 };
        int[] aaLevels = { 0, 2, 4, 8, 16 };
        int[] bilinearModes = { 0, 1 };
        string[] scaleNames = { "1x — nativa", "2x", "4x", "8x — experimental" };
        string[] aaNames = { "Desativado", "2x", "4x", "8x", "16x" };
        string[] bilinearNames = { "N64 3-point (original)", "Bilinear padrão" };
        string[] states = perTitle
            ? new[] { standard, L.T("Ativado"), L.T("Desativado") }
            : new[] { L.T("Desativado"), L.T("Ativado") };

        using (var d = Dialog(L.T("GLideN64 — gráficos avançados"), 620, 620))
        {
            int y = 18;
            var scaleItems = perTitle ? new[] { standard, scaleNames[0], scaleNames[1], scaleNames[2], scaleNames[3] } : scaleNames;
            int scaleIndex = perTitle ? (perGame.GlideScale < 1 ? 0 : Array.IndexOf(scales, perGame.GlideScale) + 1) : Array.IndexOf(scales, glideScale);
            var scale = AddAdvancedCombo(d, L.T("Resolução interna (supersampling)"), y, scaleItems, Math.Max(0, scaleIndex)); y += 39;

            var aaItems = perTitle ? new[] { standard, aaNames[0], aaNames[1], aaNames[2], aaNames[3], aaNames[4] }
                : new[] { L.T("Automático (segue suavização geral)"), aaNames[0], aaNames[1], aaNames[2], aaNames[3], aaNames[4] };
            int msaaIndex = perTitle ? (perGame.GlideMsaa < 0 ? 0 : Array.IndexOf(aaLevels, perGame.GlideMsaa) + 1)
                : (glideMsaa < 0 ? 0 : Array.IndexOf(aaLevels, glideMsaa) + 1);
            var msaa = AddAdvancedCombo(d, "MSAA", y, aaItems, Math.Max(0, msaaIndex)); y += 39;

            int fxaaValue = perTitle ? perGame.GlideFxaa : (glideFxaa ? 1 : 0);
            var fxaaControl = AddAdvancedCombo(d, "FXAA", y, states, perTitle ? StateIndex(fxaaValue) : fxaaValue); y += 39;

            int anisoIndex = perTitle ? (perGame.GlideAnisotropy < 0 ? 0 : Array.IndexOf(aaLevels, perGame.GlideAnisotropy) + 1) : Array.IndexOf(aaLevels, glideAnisotropy);
            var anisoItems = perTitle ? new[] { standard, aaNames[0], aaNames[1], aaNames[2], aaNames[3], aaNames[4] } : aaNames;
            var aniso = AddAdvancedCombo(d, L.T("Filtro anisotrópico (AF)"), y, anisoItems, Math.Max(0, anisoIndex)); y += 39;

            int bilinearIndex = perTitle ? (perGame.GlideBilinear < 0 ? 0 : Array.IndexOf(bilinearModes, perGame.GlideBilinear) + 1) : Array.IndexOf(bilinearModes, glideBilinear);
            var bilinearItems = perTitle ? new[] { standard, bilinearNames[0], bilinearNames[1] } : bilinearNames;
            var bilinear = AddAdvancedCombo(d, L.T("Filtro de textura"), y, bilinearItems, Math.Max(0, bilinearIndex)); y += 39;

            int nativeValue = perTitle ? perGame.GlideNative2D : (glideNative2D ? 1 : 0);
            var native2D = AddAdvancedCombo(d, L.T("Elementos 2D na resolução nativa"), y, states, perTitle ? StateIndex(nativeValue) : nativeValue); y += 39;

            int fixValue = perTitle ? perGame.GlideFix2D : (glideFix2D ? 1 : 0);
            var fix2D = AddAdvancedCombo(d, L.T("Corrigir linhas e emendas em sprites"), y, states, perTitle ? StateIndex(fixValue) : fixValue); y += 39;

            int hdValue = perTitle ? perGame.GlideHd : (glideHdTextures ? 1 : 0);
            var hd = AddAdvancedCombo(d, L.T("Carregar pacotes de texturas HD"), y, states, perTitle ? StateIndex(hdValue) : hdValue); y += 42;

            d.Controls.Add(new Label { Text = L.T("Pasta de texturas HD"), Left = 15, Top = y + 4, AutoSize = true, ForeColor = Dark.Fg });
            var texturePath = new TextBox { Left = 245, Top = y, Width = 285, Height = 25, BackColor = Dark.Field, ForeColor = Dark.Fg, BorderStyle = BorderStyle.FixedSingle };
            texturePath.Text = perTitle ? perGame.GlideTexturePath : (String.IsNullOrEmpty(glideTexturePath) ? Path.Combine(dataDir, "texturas-hd") : glideTexturePath);
            d.Controls.Add(texturePath);
            var browse = new Button { Text = "…", Left = 538, Top = y - 1, Width = 62, Height = 27, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            browse.Click += (s, e) =>
            {
                using (var folder = new FolderBrowserDialog())
                {
                    folder.Description = L.T("Escolha a pasta que contém as texturas HD do GLideN64.");
                    if (Directory.Exists(texturePath.Text)) folder.SelectedPath = texturePath.Text;
                    if (folder.ShowDialog(d) == DialogResult.OK) texturePath.Text = folder.SelectedPath;
                }
            };
            d.Controls.Add(browse);

            y += 42;
            var notes = new Label
            {
                Left = 15, Top = y, Width = 585, Height = 145, AutoSize = false,
                ForeColor = Dark.Fg,
                Text = L.T("A escala 2x/4x/8x aumenta o framebuffer interno; com a resolução da janela mantida, o resultado é reduzido na saída (supersampling). Valores altos exigem mais GPU e VRAM.\n\nParaLLEl-RDP/RSP Vulkan não está incluído: o motor atual é Mupen64Plus com GLideN64/OpenGL e não carrega núcleos Libretro. O filtro VI/interlacing também não é exposto por esta compilação. O efeito CRT existente do Hexa4 continua disponível nas opções gerais.\n\nPasta vazia nos ajustes por jogo herda a pasta global. Os pacotes HD devem ser compatíveis com o GLideN64 e respeitar a estrutura de nomes/CRC do plugin. Patches anti-AA específicos de ROM não são aplicados pelo Hexa4, para não modificar seus arquivos de jogo automaticamente.")
            };
            d.Controls.Add(notes);

            var ok = new Button { Text = L.T("Salvar"), Left = 485, Top = 575, Width = 115, Height = 28, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
            d.Controls.Add(ok); d.AcceptButton = ok;
            d.Scale(new SizeF(Zoom, Zoom));
            if (d.ShowDialog(owner ?? this) != DialogResult.OK) return;

            int scaleValue = ComboValue(scale.SelectedIndex, perTitle, scales, glideScale);
            int msaaValue = perTitle ? ComboValue(msaa.SelectedIndex, true, aaLevels, glideMsaa)
                : (msaa.SelectedIndex == 0 ? -1 : aaLevels[Math.Max(0, Math.Min(aaLevels.Length - 1, msaa.SelectedIndex - 1))]);
            int anisoValue = ComboValue(aniso.SelectedIndex, perTitle, aaLevels, glideAnisotropy);
            int bilinearValue = ComboValue(bilinear.SelectedIndex, perTitle, bilinearModes, glideBilinear);
            int fxaaSelected = StateValue(fxaaControl.SelectedIndex, perTitle, glideFxaa ? 1 : 0);
            int native = StateValue(native2D.SelectedIndex, perTitle, glideNative2D ? 1 : 0);
            int fix = StateValue(fix2D.SelectedIndex, perTitle, glideFix2D ? 1 : 0);
            int hdEnabled = StateValue(hd.SelectedIndex, perTitle, glideHdTextures ? 1 : 0);
            if (perTitle)
            {
                perGame.GlideScale = scaleValue;
                perGame.GlideMsaa = msaaValue;
                perGame.GlideAnisotropy = anisoValue;
                perGame.GlideBilinear = bilinearValue;
                perGame.GlideFxaa = fxaaSelected;
                perGame.GlideNative2D = native;
                perGame.GlideFix2D = fix;
                perGame.GlideHd = hdEnabled;
                perGame.GlideTexturePath = texturePath.Text.Trim();
            }
            else
            {
                glideScale = scaleValue < 1 ? 1 : scaleValue;
                glideMsaa = msaaValue;
                glideAnisotropy = anisoValue < 0 ? 0 : anisoValue;
                glideBilinear = bilinearValue < 0 ? 0 : bilinearValue;
                glideFxaa = fxaaSelected == 1;
                glideNative2D = native == 1;
                glideFix2D = fix == 1;
                glideHdTextures = hdEnabled == 1;
                glideTexturePath = texturePath.Text.Trim();
                SaveSettings();
            }
        }
    }

    static int StateIndex(int value)
    {
        return value < 0 ? 0 : value == 1 ? 1 : 2;
    }

    static int StateValue(int selected, bool perGame, int current)
    {
        if (perGame) return selected == 0 ? -1 : selected == 1 ? 1 : 0;
        return selected == 1 ? 1 : 0;
    }

    static int ComboValue(int selected, bool perGame, int[] values, int global)
    {
        if (perGame)
        {
            if (selected == 0) return -1;
            int index = selected - 1;
            return index >= 0 && index < values.Length ? values[index] : -1;
        }
        return selected >= 0 && selected < values.Length ? values[selected] : global;
    }

    static ComboBox AddAdvancedCombo(Form form, string label, int top, string[] items, int selected)
    {
        form.Controls.Add(new Label { Text = label, Left = 15, Top = top + 4, Width = 220, AutoSize = false, ForeColor = Dark.Fg });
        var combo = new ComboBox { Left = 245, Top = top, Width = 355, Height = 26, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
        combo.Items.AddRange(items);
        combo.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, selected));
        form.Controls.Add(combo);
        return combo;
    }
}

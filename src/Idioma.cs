// Idiomas: o texto em português é a chave; o que não estiver na tabela aparece em português
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

static class L
{
    public static readonly string[] Codes = { "pt", "en", "es" }, Names = { "Português", "English", "Español" };
    public static int Id;

    static string File_ { get { return Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dados"), "idioma.txt"); } }

    public static string T(string pt)
    {
        string[] other;
        return Id > 0 && table.TryGetValue(pt, out other) ? other[Id - 1] : pt;
    }

    public static void Save(int id)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(File_));
        File.WriteAllText(File_, Codes[id]);
    }

    // lê a escolha; na primeira abertura pergunta. Fechar a janela deixa português e pergunta de novo depois
    public static void Load()
    {
        if (File.Exists(File_)) { Id = Math.Max(0, Array.IndexOf(Codes, File.ReadAllText(File_).Trim())); return; }
        using (var f = new Form { Text = "Hexa4", ClientSize = new Size(App.Px(300), App.Px(200)), FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen, Font = new Font("Segoe UI", 10f) })
        {
            Dark.Apply(f);
            f.Controls.Add(new Label { Text = "Idioma · Language · Idioma", TextAlign = ContentAlignment.MiddleCenter, Left = 0, Top = App.Px(12), Width = App.Px(300), Height = App.Px(28) });
            for (int i = 0; i < Names.Length; i++)
            {
                int id = i;
                var b = new Button { Text = Names[i], Left = App.Px(50), Top = App.Px(52 + i * 46), Width = App.Px(200), Height = App.Px(36),
                    FlatStyle = FlatStyle.Flat, BackColor = Dark.Field, ForeColor = Dark.Fg };
                b.Click += (s, e) => { Id = id; Save(id); f.Close(); };
                f.Controls.Add(b);
            }
            f.ShowDialog();
        }
    }

    static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>
    {
        { "Paleta de cores", new[] { "Color palette", "Paleta de colores" } },
        { "Azul e amarelo", new[] { "Blue and yellow", "Azul y amarillo" } },
        { "Grafite", new[] { "Graphite", "Grafito" } },
        { "Vermelho", new[] { "Red", "Rojo" } },
        { "Verde", new[] { "Green", "Verde" } },
        { "Feche o jogo antes de trocar o idioma.", new[] { "Close the game before changing the language.", "Cierra el juego antes de cambiar el idioma." } },
        { "Título", new[] { "Title", "Título" } },
        { "Código", new[] { "Code", "Código" } },
        { "Região", new[] { "Region", "Región" } },
        { "Tamanho", new[] { "Size", "Tamaño" } },
        { "Jogado", new[] { "Played", "Jugado" } },
        { "Último", new[] { "Last", "Último" } },
        { "Jogar", new[] { "Play", "Jugar" } },
        { "Parar", new[] { "Stop", "Detener" } },
        { "Abrir", new[] { "Open", "Abrir" } },
        { "Continuar", new[] { "Resume", "Continuar" } },
        { "Capas", new[] { "Covers", "Carátulas" } },
        { "PC fraco", new[] { "Low-end PC", "PC modesto" } },
        { "Gráficos", new[] { "Graphics", "Gráficos" } },
        { "Controles", new[] { "Controls", "Controles" } },
        { "Continuar save", new[] { "Resume save", "Continuar partida" } },
        { "Continuar de onde parou", new[] { "Resume where you left off", "Continuar donde quedaste" } },
        { "Cheats…", new[] { "Cheats…", "Trucos…" } },
        { "Trocar capa…", new[] { "Change cover…", "Cambiar carátula…" } },
        { "Baixar capas que faltam", new[] { "Download missing covers", "Descargar carátulas faltantes" } },
        { "Este jogo: sempre em modo PC fraco", new[] { "This game: always low-end mode", "Este juego: siempre modo PC modesto" } },
        { "Este jogo: sempre em modo normal", new[] { "This game: always normal mode", "Este juego: siempre modo normal" } },
        { "Este jogo: seguir o botão PC fraco", new[] { "This game: follow the Low-end button", "Este juego: seguir el botón PC modesto" } },
        { "Favoritar / desfavoritar", new[] { "Add / remove favorite", "Marcar / quitar favorito" } },
        { "Criar atalho na área de trabalho", new[] { "Create desktop shortcut", "Crear acceso directo" } },
        { "Abrir pasta da ROM", new[] { "Open ROM folder", "Abrir carpeta de la ROM" } },
        { "Remover da lista", new[] { "Remove from list", "Quitar de la lista" } },
        { "Propriedades…", new[] { "Properties…", "Propiedades…" } },
        { "Propriedades", new[] { "Properties", "Propiedades" } },
        { "&Arquivo", new[] { "&File", "&Archivo" } },
        { "&Emulação", new[] { "&Emulation", "&Emulación" } },
        { "&Opções", new[] { "&Options", "&Opciones" } },
        { "Aj&uda", new[] { "&Help", "Ay&uda" } },
        { "Abrir jogo…", new[] { "Open game…", "Abrir juego…" } },
        { "Adicionar pasta…", new[] { "Add folder…", "Añadir carpeta…" } },
        { "Abrir pasta de saves", new[] { "Open saves folder", "Abrir carpeta de partidas" } },
        { "Sair", new[] { "Exit", "Salir" } },
        { "Gráficos…", new[] { "Graphics…", "Gráficos…" } },
        { "Controles…", new[] { "Controls…", "Controles…" } },
        { "Modo escuro", new[] { "Dark mode", "Modo oscuro" } },
        { "Sobre", new[] { "About", "Acerca de" } },
        { "☰ Lista", new[] { "☰ List", "☰ Lista" } },
        { "▦ Grade", new[] { "▦ Grid", "▦ Cuadrícula" } },
        { "Alternar entre capas e lista", new[] { "Switch between covers and list", "Alternar entre carátulas y lista" } },
        { "Buscar jogo", new[] { "Search games", "Buscar juego" } },
        { "Buscar jogo…", new[] { "Search games…", "Buscar juego…" } },
        { "Clique em Abrir ou arraste seus jogos para cá.", new[] { "Click Open or drag your games here.", "Haz clic en Abrir o arrastra tus juegos aquí." } },
        { " jogo", new[] { " game", " juego" } },
        { " jogos", new[] { " games", " juegos" } },
        { "Procurando jogos…", new[] { "Looking for games…", "Buscando juegos…" } },
        { "Baixando capas…", new[] { "Downloading covers…", "Descargando carátulas…" } },
        { "Selecione um jogo primeiro.", new[] { "Select a game first.", "Primero selecciona un juego." } },
        { "Remover da lista? O arquivo do jogo não será apagado.", new[] { "Remove from list? The game file will not be deleted.", "¿Quitar de la lista? El archivo no se borrará." } },
        { "Feche o jogo antes de trocar o tema.", new[] { "Close the game before changing the theme.", "Cierra el juego antes de cambiar el tema." } },
        { "Modo PC fraco ligado. Vale a partir da próxima partida.", new[] { "Low-end mode on. Applies from the next session.", "Modo PC modesto activado. Se aplica en la próxima partida." } },
        { "Modo PC fraco desligado.", new[] { "Low-end mode off.", "Modo PC modesto desactivado." } },
        { "Arquivo: ", new[] { "File: ", "Archivo: " } },
        { "\nCódigo: ", new[] { "\nCode: ", "\nCódigo: " } },
        { "\nRegião: ", new[] { "\nRegion: ", "\nRegión: " } },
        { "\nTamanho: ", new[] { "\nSize: ", "\nTamaño: " } },
        { "\nTempo jogado: ", new[] { "\nPlay time: ", "\nTiempo jugado: " } },
        { "\nÚltima vez: ", new[] { "\nLast played: ", "\nÚltima vez: " } },
        { "nunca", new[] { "never", "nunca" } },
        { "Capas baixadas: ", new[] { "Covers downloaded: ", "Carátulas descargadas: " } },
        { ". Não encontradas: ", new[] { ". Not found: ", ". No encontradas: " } },
        { "Não foi possível baixar as capas: ", new[] { "Could not download covers: ", "No se pudieron descargar las carátulas: " } }
    };
}

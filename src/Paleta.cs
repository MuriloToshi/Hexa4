// Paletas de cores. A escolhida fica em dados\paleta.txt
using System;
using System.Drawing;
using System.IO;

static class Pal
{
    public static readonly string[] Names = { "Azul e amarelo", "Grafite", "Vermelho", "Verde" };
    public static int Id;
    static readonly Color Red = Color.FromArgb(230, 45, 45), Gold = Color.FromArgb(245, 185, 0);

    // barra lateral colorida (a Grafite usa o fundo do tema)
    public static bool Colored { get { return Id != 1; } }
    public static Color Side { get { return Id == 0 ? Color.FromArgb(18, 52, 128) : Id == 2 ? Color.FromArgb(118, 24, 34) : Id == 3 ? Color.FromArgb(18, 72, 52) : Dark.Bg; } }
    public static Color SideText { get { return Colored ? Color.White : Dark.Fg; } }
    public static Color SideHover { get { return Colored ? ControlPaint(Side, 30) : Dark.Soft; } }
    public static Color Tile { get { return Id == 0 ? Color.FromArgb(255, 200, 20) : Id == 2 ? Color.FromArgb(246, 240, 236) : Id == 3 ? Color.FromArgb(175, 228, 125) : Color.FromArgb(82, 90, 112); } }
    public static Color Symbol { get { return Colored ? Side : Color.White; } }
    public static Color Accent { get { return Id == 2 ? Color.FromArgb(190, 45, 50) : Id == 3 ? Color.FromArgb(30, 135, 90) : Color.FromArgb(20, 95, 215); } }
    public static Color Detail { get { return Id == 0 ? Red : Id == 1 ? Dark.Line : Gold; } }
    public static Color Select { get { return Id == 0 ? Red : Accent; } }

    static Color ControlPaint(Color c, int add) { return Color.FromArgb(Math.Min(255, c.R + add), Math.Min(255, c.G + add), Math.Min(255, c.B + add)); }
    static string Store { get { return Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dados"), "paleta.txt"); } }

    public static void Load()
    {
        int id;
        if (File.Exists(Store) && int.TryParse(File.ReadAllText(Store).Trim(), out id) && id >= 0 && id < Names.Length) Id = id;
        Dark.Hi = Accent;
    }
    public static void Save(int id)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Store));
        File.WriteAllText(Store, id.ToString());
    }
}

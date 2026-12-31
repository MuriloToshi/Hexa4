// Filtro "TV de tubo": camada transparente por cima da janela do jogo
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Tube : Form
{
    [StructLayout(LayoutKind.Sequential)] struct XY { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct WH { public int W, H; }
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Blend { public byte Op, Flags, Alpha, Format; }

    [DllImport("user32")] static extern bool GetClientRect(IntPtr window, out Rect rect);
    [DllImport("user32")] static extern bool ClientToScreen(IntPtr window, ref XY point);
    [DllImport("user32")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32")] static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("user32")] static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32")] static extern int ReleaseDC(IntPtr window, IntPtr dc);
    [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc, IntPtr item);
    [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32")] static extern bool DeleteObject(IntPtr item);
    [DllImport("user32")] static extern bool UpdateLayeredWindow(IntPtr window, IntPtr screen, ref XY position, ref WH size, IntPtr source, ref XY origin, int key, ref Blend blend, int flags);

    Rectangle area;
    bool shown;

    public Tube()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
    }
    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            // em camadas, ignora o mouse, sempre por cima, sem roubar o foco
            p.ExStyle |= 0x80000 | 0x20 | 0x8 | 0x80 | 0x08000000;
            return p;
        }
    }

    // usa pixels reais da tela, mesmo com a escala do Windows em 125% ou 150%
    static IntPtr RealPixels(IntPtr context)
    {
        try { return SetThreadDpiAwarenessContext(context); }
        catch (EntryPointNotFoundException) { return IntPtr.Zero; }   // Windows antigo
    }

    public void Follow(IntPtr game, bool visible)
    {
        var old = RealPixels(new IntPtr(-4));
        try
        {
            Rect r;
            if (!visible || game == IntPtr.Zero || IsIconic(game) || !GetClientRect(game, out r) || r.Right < 100 || r.Bottom < 100) { Conceal(); return; }
            var corner = new XY();
            ClientToScreen(game, ref corner);
            var now = new Rectangle(corner.X, corner.Y, r.Right, r.Bottom);
            if (now != area) { Redraw(now); area = now; }
            if (!shown) { ShowWindow(Handle, 4); shown = true; }
        }
        finally { if (old != IntPtr.Zero) RealPixels(old); }
    }
    void Conceal()
    {
        if (!shown) return;
        ShowWindow(Handle, 0);
        shown = false;
    }

    // linhas de varredura (240, como no console), máscara RGB e bordas escurecidas
    static Bitmap Pattern(int w, int h)
    {
        var pixels = new int[w * h];
        for (int y = 0; y < h; y++)
        {
            double line = 0.5 + 0.5 * Math.Cos(2 * Math.PI * (y * 240.0 / h));
            double scan = 0.45 * line * line, dy = 2.0 * y / h - 1;
            for (int x = 0; x < w; x++)
            {
                double dx = 2.0 * x / w - 1;
                double edge = Math.Min(1, 0.3 * (dx * dx * dx * dx + dy * dy * dy * dy));
                double black = 1 - (1 - scan) * (1 - edge);
                const double mask = 0.07;
                double tint = 255 * mask * (1 - black);
                int alpha = (int)(255 * (black + mask * (1 - black))), c = (int)tint, stripe = x % 3;
                pixels[y * w + x] = alpha << 24 | (stripe == 0 ? c << 16 : stripe == 1 ? c << 8 : c);
            }
        }
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
        bmp.UnlockBits(data);
        return bmp;
    }

    void Redraw(Rectangle r)
    {
        using (var bmp = Pattern(r.Width, r.Height))
        {
            var screen = GetDC(IntPtr.Zero);
            var memory = CreateCompatibleDC(screen);
            var image = bmp.GetHbitmap(Color.FromArgb(0));
            var before = SelectObject(memory, image);
            var position = new XY { X = r.X, Y = r.Y };
            var size = new WH { W = r.Width, H = r.Height };
            var origin = new XY();
            var blend = new Blend { Alpha = 255, Format = 1 };
            UpdateLayeredWindow(Handle, screen, ref position, ref size, memory, ref origin, 0, ref blend, 2);
            SelectObject(memory, before);
            DeleteObject(image);
            DeleteDC(memory);
            ReleaseDC(IntPtr.Zero, screen);
        }
    }
}

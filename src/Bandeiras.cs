// Bandeirinhas de região, desenhadas na hora (o Windows não mostra emoji de bandeira)
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

static class Flags
{
    public static bool Has(string region)
    {
        return new[] { "EUA", "Japão", "Europa", "Brasil", "Austrália", "Alemanha", "França", "Itália", "Espanha", "Holanda", "Canadá", "China", "Coreia" }.Contains(region);
    }

    // desenhada numa grade de 30 x 20 e ampliada para o retângulo pedido
    public static void Draw(Graphics g, string region, Rectangle r)
    {
        var state = g.Save();
        g.SetClip(r);
        g.TranslateTransform(r.X, r.Y);
        g.ScaleTransform(r.Width / 30f, r.Height / 20f);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var blue = Color.FromArgb(0, 40, 104);
        var red = Color.FromArgb(200, 16, 46);
        if (region == "EUA")
        {
            Box(g, Color.White, 0, 0, 30, 20);
            for (int i = 0; i < 7; i++) Box(g, red, 0, i * 40 / 13f, 30, 20 / 13f);
            Box(g, blue, 0, 0, 14, 140 / 13f);
            for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++) Dot(g, Color.White, 2.2f + x * 3.2f, 2f + y * 3.3f, 0.8f);
        }
        else if (region == "Japão")
        {
            Box(g, Color.White, 0, 0, 30, 20);
            Dot(g, Color.FromArgb(188, 0, 45), 15, 10, 6);
        }
        else if (region == "Europa")
        {
            Box(g, Color.FromArgb(0, 51, 153), 0, 0, 30, 20);
            for (int i = 0; i < 12; i++)
                Dot(g, Color.FromArgb(255, 204, 0), 15 + 6.5f * (float)Math.Cos(i * Math.PI / 6), 10 + 6.5f * (float)Math.Sin(i * Math.PI / 6), 1.2f);
        }
        else if (region == "Brasil")
        {
            Box(g, Color.FromArgb(0, 151, 57), 0, 0, 30, 20);
            using (var yellow = new SolidBrush(Color.FromArgb(254, 221, 0)))
                g.FillPolygon(yellow, new[] { new PointF(15, 2), new PointF(27.5f, 10), new PointF(15, 18), new PointF(2.5f, 10) });
            Dot(g, Color.FromArgb(1, 33, 105), 15, 10, 4.6f);
        }
        else if (region == "Austrália")
        {
            Box(g, blue, 0, 0, 30, 20);
            using (var white = new Pen(Color.White, 2.5f)) { g.DrawLine(white, 0, 0, 14, 10); g.DrawLine(white, 14, 0, 0, 10); }
            Box(g, Color.White, 5, 0, 4, 10); Box(g, Color.White, 0, 3, 14, 4);
            Box(g, red, 6, 0, 2, 10); Box(g, red, 0, 4, 14, 2);
            Dot(g, Color.White, 7, 15, 2.2f);
            foreach (var p in new[] { new PointF(22, 4), new PointF(18.5f, 9), new PointF(25.5f, 8), new PointF(22, 16) }) Dot(g, Color.White, p.X, p.Y, 1.3f);
        }
        else if (region == "Alemanha")
        {
            Box(g, Color.Black, 0, 0, 30, 6.67f); Box(g, red, 0, 6.67f, 30, 6.66f); Box(g, Color.FromArgb(255, 206, 0), 0, 13.33f, 30, 6.67f);
        }
        else if (region == "França" || region == "Itália" || region == "Holanda")
        {
            if (region == "França") { Box(g, Color.FromArgb(0, 35, 149), 0, 0, 10, 20); Box(g, Color.White, 10, 0, 10, 20); Box(g, red, 20, 0, 10, 20); }
            else if (region == "Itália") { Box(g, Color.FromArgb(0, 146, 70), 0, 0, 10, 20); Box(g, Color.White, 10, 0, 10, 20); Box(g, red, 20, 0, 10, 20); }
            else { Box(g, red, 0, 0, 30, 6.67f); Box(g, Color.White, 0, 6.67f, 30, 6.66f); Box(g, Color.FromArgb(33, 70, 139), 0, 13.33f, 30, 6.67f); }
        }
        else if (region == "Espanha")
        {
            Box(g, red, 0, 0, 30, 5); Box(g, Color.FromArgb(255, 196, 0), 0, 5, 30, 10); Box(g, red, 0, 15, 30, 5);
        }
        else if (region == "Canadá")
        {
            Box(g, Color.White, 0, 0, 30, 20); Box(g, red, 0, 0, 7, 20); Box(g, red, 23, 0, 7, 20);
            using (var leaf = new SolidBrush(red)) g.FillPolygon(leaf, new[] { new PointF(15, 3), new PointF(17, 8), new PointF(21, 6), new PointF(19, 11), new PointF(21, 13), new PointF(17, 13), new PointF(16, 18), new PointF(14, 18), new PointF(13, 13), new PointF(9, 13), new PointF(11, 10), new PointF(9, 7), new PointF(13, 8) });
        }
        else if (region == "China")
        {
            Box(g, red, 0, 0, 30, 20); Star(g, Color.FromArgb(255, 222, 0), 7, 6, 3.3f);
            Star(g, Color.FromArgb(255, 222, 0), 13, 3.5f, 1.2f); Star(g, Color.FromArgb(255, 222, 0), 16, 7, 1.2f);
            Star(g, Color.FromArgb(255, 222, 0), 16, 11, 1.2f); Star(g, Color.FromArgb(255, 222, 0), 13, 14.5f, 1.2f);
        }
        else if (region == "Coreia")
        {
            Box(g, Color.White, 0, 0, 30, 20);
            using (var b = new SolidBrush(Color.FromArgb(205, 46, 58))) g.FillPie(b, 10, 4, 10, 10, 0, 180);
            using (var b = new SolidBrush(Color.FromArgb(0, 71, 160))) g.FillPie(b, 10, 4, 10, 10, 180, 180);
            using (var p = new Pen(Color.Black, 1.5f)) { g.DrawLine(p, 3, 4, 7, 6); g.DrawLine(p, 3, 7, 7, 9); g.DrawLine(p, 23, 11, 27, 13); g.DrawLine(p, 23, 14, 27, 16); }
        }
        g.Restore(state);
        // contorno fino, para o branco não sumir no fundo claro
        using (var edge = new Pen(Color.FromArgb(90, 128, 128, 128))) g.DrawRectangle(edge, r.X, r.Y, r.Width - 1, r.Height - 1);
    }

    static void Star(Graphics g, Color c, float x, float y, float radius)
    {
        var points = new PointF[10];
        for (int i = 0; i < points.Length; i++)
        {
            double a = -Math.PI / 2 + i * Math.PI / 5;
            float r = i % 2 == 0 ? radius : radius * 0.42f;
            points[i] = new PointF(x + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r);
        }
        using (var b = new SolidBrush(c)) g.FillPolygon(b, points);
    }
    static void Box(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }
    static void Dot(Graphics g, Color c, float x, float y, float r) { using (var b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, r * 2, r * 2); }
}

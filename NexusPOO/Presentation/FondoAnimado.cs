using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using NexusPOO.Services;

namespace NexusPOO.Presentation;

/// <summary>Fondo de menús: paisaje cósmico con parallax, estrellas, líneas de escaneo y viñeta.</summary>
public static class FondoAnimado
{
    private static Bitmap imagen;
    private static Bitmap lineas;
    private static Bitmap vineta;
    private static float[] ex, ey, ev, ef;
    private static bool listo;
    private static FontFamily familiaLogo;
    private static FontFamily FamiliaLogo { get { if (familiaLogo == null) familiaLogo = new FontFamily(Tema.Familia); return familiaLogo; } }
    public static float Tiempo;

    private static void Preparar()
    {
        if (listo) return;
        listo = true;
        try
        {
            string ruta = Path.Combine(Servicios.RaizAssets, "Images", "fondo_nexus.png");
            if (File.Exists(ruta))
            {
                using (Image origen = Image.FromFile(ruta))
                {
                    imagen = new Bitmap(1400, 790, PixelFormat.Format32bppPArgb);
                    using (Graphics g = Graphics.FromImage(imagen))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(origen, 0, 0, imagen.Width, imagen.Height);
                    }
                }
            }
        }
        catch (Exception) { imagen = null; }

        lineas = new Bitmap(Tema.Ancho, Tema.Alto, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(lineas))
        using (SolidBrush b = new SolidBrush(Color.FromArgb(26, 0, 0, 0)))
            for (int y = 0; y < Tema.Alto; y += 3) g.FillRectangle(b, 0, y, Tema.Ancho, 1);

        vineta = new Bitmap(Tema.Ancho, Tema.Alto, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(vineta))
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(-Tema.Ancho * 0.25f, -Tema.Alto * 0.35f, Tema.Ancho * 1.5f, Tema.Alto * 1.7f);
            using (PathGradientBrush b = new PathGradientBrush(p))
            {
                b.CenterColor = Color.FromArgb(0, 0, 0, 0);
                b.SurroundColors = new Color[] { Color.FromArgb(215, 2, 4, 12) };
                b.SetBlendTriangularShape(0.55f, 1f);
                g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
            }
        }

        Random r = new Random(11);
        int n = 120;
        ex = new float[n]; ey = new float[n]; ev = new float[n]; ef = new float[n];
        for (int i = 0; i < n; i++)
        {
            ex[i] = (float)r.NextDouble() * Tema.Ancho;
            ey[i] = (float)r.NextDouble() * Tema.Alto;
            ev[i] = 4f + (float)r.NextDouble() * 18f;
            ef[i] = (float)r.NextDouble() * 6.28f;
        }
    }

    public static void Actualizar(float dt)
    {
        Tiempo += dt;
    }

    public static void Dibujar(Graphics g, float oscurecer = 0f)
    {
        Preparar();
        float t = Tiempo;
        if (imagen != null)
        {
            float dx = (float)Math.Sin(t * 0.07f) * 55f + 60f;
            float dy = (float)Math.Cos(t * 0.05f) * 25f + 25f;
            g.DrawImage(imagen, new RectangleF(-dx, -dy, imagen.Width, imagen.Height));
        }
        else
        {
            using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, Tema.Ancho, Tema.Alto), Color.FromArgb(10, 16, 44), Color.FromArgb(2, 4, 12), 90f))
                g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
        }

        // estrellas que derivan
        for (int i = 0; i < ex.Length; i++)
        {
            float x = (ex[i] + t * ev[i]) % Tema.Ancho;
            float parpadeo = 0.45f + 0.55f * (float)Math.Sin(t * 1.7f + ef[i]);
            int a = (int)(150 * parpadeo);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(Math.Max(0, a), 200, 225, 255)))
                g.FillRectangle(b, x, ey[i], ev[i] > 12f ? 2f : 1.5f, ev[i] > 12f ? 2f : 1.5f);
        }

        g.DrawImageUnscaled(lineas, 0, 0);
        // barrido holográfico
        float yb = (t * 90f) % (Tema.Alto + 200f) - 100f;
        using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, yb, Tema.Ancho, 80f), Color.FromArgb(0, 53, 224, 255), Color.FromArgb(26, 53, 224, 255), 90f))
        {
            ColorBlend cb = new ColorBlend(3);
            cb.Colors = new Color[] { Color.FromArgb(0, 53, 224, 255), Color.FromArgb(30, 53, 224, 255), Color.FromArgb(0, 53, 224, 255) };
            cb.Positions = new float[] { 0f, 0.5f, 1f };
            b.InterpolationColors = cb;
            g.FillRectangle(b, 0, yb, Tema.Ancho, 80f);
        }
        g.DrawImageUnscaled(vineta, 0, 0);
        if (oscurecer > 0f)
            using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(255 * oscurecer), 2, 5, 14)))
                g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
    }

    /// <summary>Logotipo NEXUS con aura y anillos orbitales.</summary>
    public static void Logo(Graphics g, float cx, float cy, float escala, float t)
    {
        if (escala < 0.25f) return;
        // anillos orbitales
        for (int i = 0; i < 3; i++)
        {
            float rx = (170f + i * 46f) * escala, ry = (44f + i * 14f) * escala;
            float ang = t * (0.35f + i * 0.12f) * (i % 2 == 0 ? 1 : -1);
            GraphicsState st = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(-8f + (float)Math.Sin(ang) * 3f);
            using (Pen p = new Pen(Tema.Alfa(i == 1 ? Tema.Violeta : Tema.Cian, 70 - i * 15), 1.6f))
                g.DrawEllipse(p, -rx, -ry, rx * 2, ry * 2);
            float ox = (float)Math.Cos(ang * 2.2f) * rx, oy = (float)Math.Sin(ang * 2.2f) * ry;
            Dibujo.Brillo(g, ox, oy, 14f * escala, Tema.Cian, 0.9f);
            Dibujo.Elipse(g, ox, oy, 3f * escala, 3f * escala, Color.White);
            g.Restore(st);
        }

        RectangleF r = new RectangleF(cx - 330f * escala, cy - 70f * escala, 660f * escala, 140f * escala);
        Dibujo.Brillo(g, cx, cy, 250f * escala, Tema.Azul, 0.22f);
        using (GraphicsPath path = new GraphicsPath())
        {
            path.AddString("NEXUS", FamiliaLogo, (int)FontStyle.Bold, 104f * escala, r, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            for (int i = 6; i >= 1; i -= 2)
                using (Pen p = new Pen(Color.FromArgb(18, 53, 224, 255), i * 2.4f) { LineJoin = LineJoin.Round }) g.DrawPath(p, path);
            using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(255, 235, 250, 255), Color.FromArgb(255, 60, 150, 255), 90f))
                g.FillPath(b, path);
            using (Pen p = new Pen(Color.FromArgb(220, 53, 224, 255), 2f) { LineJoin = LineJoin.Round }) g.DrawPath(p, path);
        }
        float sub = 26f * escala;
        string texto = "T R A I N I N G   S Y S T E M";
        Dibujo.TextoCentradoX(g, texto, Tema.Fuente(sub, true), Tema.Alfa(Tema.Cian, 230), cx, cy + 74f * escala);
        float ancho = 300f * escala;
        Dibujo.Linea(g, cx - ancho, cy + 66f * escala, cx - 20f * escala, cy + 66f * escala, Tema.Alfa(Tema.Cian, 160), 1.5f);
        Dibujo.Linea(g, cx + 20f * escala, cy + 66f * escala, cx + ancho, cy + 66f * escala, Tema.Alfa(Tema.Cian, 160), 1.5f);
    }
}

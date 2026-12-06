using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using NexusPOO.GameEngine;

namespace NexusPOO.Presentation.Rendering;

public struct PaletaZona
{
    public Color Suelo, Camino, Montana, MontanaClara, Agua, AguaClara, Acento, Arbol, Cristal;
}

/// <summary>Dibuja la capa estática del terreno de una realidad (suelo, caminos, montañas, agua, bosque y rocas).</summary>
public static class FabricaTerreno
{
    public static PaletaZona Paleta(int indice)
    {
        PaletaZona p = new PaletaZona();
        if (indice == 1)
        {
            p.Suelo = Color.FromArgb(14, 46, 60); p.Camino = Color.FromArgb(32, 88, 102);
            p.Montana = Color.FromArgb(38, 82, 100); p.MontanaClara = Color.FromArgb(110, 190, 200);
            p.Agua = Color.FromArgb(12, 96, 170); p.AguaClara = Color.FromArgb(70, 200, 240);
            p.Acento = Color.FromArgb(70, 240, 225); p.Arbol = Color.FromArgb(22, 150, 124); p.Cristal = Color.FromArgb(90, 250, 230);
        }
        else if (indice == 2)
        {
            p.Suelo = Color.FromArgb(46, 24, 44); p.Camino = Color.FromArgb(88, 46, 72);
            p.Montana = Color.FromArgb(92, 44, 58); p.MontanaClara = Color.FromArgb(220, 120, 130);
            p.Agua = Color.FromArgb(70, 24, 104); p.AguaClara = Color.FromArgb(170, 90, 230);
            p.Acento = Color.FromArgb(255, 100, 140); p.Arbol = Color.FromArgb(150, 50, 112); p.Cristal = Color.FromArgb(255, 112, 150);
        }
        else
        {
            p.Suelo = Color.FromArgb(24, 36, 60); p.Camino = Color.FromArgb(56, 74, 106);
            p.Montana = Color.FromArgb(70, 84, 116); p.MontanaClara = Color.FromArgb(190, 210, 245);
            p.Agua = Color.FromArgb(22, 72, 152); p.AguaClara = Color.FromArgb(90, 170, 255);
            p.Acento = Color.FromArgb(110, 170, 255); p.Arbol = Color.FromArgb(32, 122, 142); p.Cristal = Color.FromArgb(130, 200, 255);
        }
        return p;
    }

    private static bool EsDinamica(char t)
    {
        return t == '⌂' || t == '◆' || t == '⚠' || t == '●' || t == '◉' || t == '◇' || t == '✦' || t == '?' || t == '☢' || t == '▓';
    }

    public static Bitmap Generar(Zona zona, int indice)
    {
        PaletaZona pal = Paleta(indice);
        int T = Zona.Casilla;
        Bitmap bmp = new Bitmap(Zona.AnchoPx, Zona.AltoPx, PixelFormat.Format32bppPArgb);
        char[,] mapa = zona.CrearMapa();
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // 1) suelo en todas las casillas
            for (int f = 0; f < Zona.Alto; f++)
                for (int c = 0; c < Zona.Ancho; c++)
                {
                    char t = mapa[f, c];
                    Random r = new Random(f * 131 + c * 17 + indice * 1009);
                    DibujarSuelo(g, pal, f, c, T, r, t == '-');
                }

            // 2) agua y corrientes (antes que el relieve para que las montañas puedan solaparse)
            for (int f = 0; f < Zona.Alto; f++)
                for (int c = 0; c < Zona.Ancho; c++)
                {
                    char t = mapa[f, c];
                    if (t == '~' || t == '≈') DibujarAgua(g, pal, f, c, T, t == '≈');
                }

            // 3) relieve y vegetación de arriba a abajo
            for (int f = 0; f < Zona.Alto; f++)
                for (int c = 0; c < Zona.Ancho; c++)
                {
                    char t = mapa[f, c];
                    Random r = new Random(f * 733 + c * 41 + indice * 7919);
                    if (t == '^') DibujarMontana(g, pal, f, c, T, r);
                    else if (t == '#') DibujarBosque(g, pal, f, c, T, r);
                    else if (t == 'X') DibujarCristales(g, pal, f, c, T, r);
                }

            // 4) decoración suelta sobre suelo normal
            for (int f = 0; f < Zona.Alto; f++)
                for (int c = 0; c < Zona.Ancho; c++)
                {
                    char t = mapa[f, c];
                    if (t != '.' && !EsDinamica(t)) continue;
                    if (EsDinamica(t)) continue;
                    Random r = new Random(f * 311 + c * 97 + indice * 4001);
                    if (r.Next(100) < 14) DibujarDecoracion(g, pal, f, c, T, r);
                }
        }
        return bmp;
    }

    private static void DibujarSuelo(Graphics g, PaletaZona pal, int f, int c, int T, Random r, bool camino)
    {
        int x = c * T, y = f * T;
        int v = r.Next(-7, 8);
        Color baseC = camino ? pal.Camino : pal.Suelo;
        Color col = Color.FromArgb(255, Math.Max(0, Math.Min(255, baseC.R + v)), Math.Max(0, Math.Min(255, baseC.G + v)), Math.Max(0, Math.Min(255, baseC.B + v)));
        using (SolidBrush b = new SolidBrush(col)) g.FillRectangle(b, x, y, T, T);
        // reja tenue
        using (Pen p = new Pen(Tema.Alfa(pal.Acento, camino ? 38 : 16), 1f))
        {
            g.DrawLine(p, x, y, x + T, y);
            g.DrawLine(p, x, y, x, y + T);
        }
        if (camino)
        {
            using (Pen p = new Pen(Tema.Alfa(pal.Acento, 55), 1.5f)) g.DrawRectangle(p, x + 5, y + 5, T - 10, T - 10);
            using (SolidBrush b = new SolidBrush(Tema.Alfa(pal.Acento, 90)))
            {
                g.FillRectangle(b, x + 5, y + 5, 3, 3);
                g.FillRectangle(b, x + T - 8, y + T - 8, 3, 3);
            }
        }
        else
        {
            for (int i = 0; i < 6; i++)
            {
                int px = x + r.Next(2, T - 2), py = y + r.Next(2, T - 2);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(r.Next(18, 55), 255, 255, 255))) g.FillRectangle(b, px, py, 2, 2);
            }
            if (r.Next(100) < 20)
            {
                using (Pen p = new Pen(Color.FromArgb(40, 0, 0, 0), 1.2f))
                {
                    float x1 = x + r.Next(6, T - 6), y1 = y + r.Next(6, T - 6);
                    g.DrawLine(p, x1, y1, x1 + r.Next(-14, 14), y1 + r.Next(-14, 14));
                }
            }
        }
    }

    private static void DibujarAgua(Graphics g, PaletaZona pal, int f, int c, int T, bool corriente)
    {
        int x = c * T, y = f * T;
        Rectangle r = new Rectangle(x, y, T, T);
        using (LinearGradientBrush b = new LinearGradientBrush(r, Tema.Aclarar(pal.Agua, 12), Tema.Oscurecer(pal.Agua, 28), 90f))
            g.FillRectangle(b, r);
        using (Pen p = new Pen(Tema.Alfa(pal.AguaClara, 40), 1f)) g.DrawRectangle(p, x, y, T, T);
        if (corriente)
        {
            using (Pen p = new Pen(Tema.Alfa(pal.AguaClara, 90), 2f))
            {
                for (int i = 0; i < 2; i++)
                {
                    int cx = x + 14 + i * 20;
                    g.DrawLine(p, cx - 5, y + 14, cx, y + 24);
                    g.DrawLine(p, cx, y + 24, cx - 5, y + 34);
                }
            }
        }
    }

    private static void DibujarMontana(Graphics g, PaletaZona pal, int f, int c, int T, Random r)
    {
        int x = c * T, y = f * T;
        // base rocosa
        using (SolidBrush b = new SolidBrush(Tema.Alfa(pal.Montana, 235))) g.FillRectangle(b, x, y, T, T);
        int picos = r.Next(1, 3);
        for (int i = 0; i < picos; i++)
        {
            float cx = x + 12 + i * 22 + r.Next(-4, 5);
            float baseY = y + T - 4;
            float alto = 36 + r.Next(0, 14);
            float ancho = 16 + r.Next(0, 6);
            PointF cima = new PointF(cx, baseY - alto);
            PointF izq = new PointF(cx - ancho, baseY);
            PointF der = new PointF(cx + ancho, baseY);
            using (SolidBrush b = new SolidBrush(Tema.Oscurecer(pal.Montana, 22))) g.FillPolygon(b, new PointF[] { cima, izq, der });
            using (SolidBrush b = new SolidBrush(Tema.Aclarar(pal.Montana, 28))) g.FillPolygon(b, new PointF[] { cima, new PointF(cx + 1, baseY), der });
            using (SolidBrush b = new SolidBrush(Tema.Alfa(pal.MontanaClara, 210)))
                g.FillPolygon(b, new PointF[] { cima, new PointF(cx - ancho * 0.33f, baseY - alto * 0.68f), new PointF(cx + ancho * 0.1f, baseY - alto * 0.6f), new PointF(cx + ancho * 0.33f, baseY - alto * 0.68f) });
            using (Pen p = new Pen(Tema.Alfa(Color.Black, 70), 1f)) g.DrawPolygon(p, new PointF[] { cima, izq, der });
        }
    }

    private static void DibujarBosque(Graphics g, PaletaZona pal, int f, int c, int T, Random r)
    {
        int x = c * T, y = f * T;
        using (SolidBrush b = new SolidBrush(Tema.Alfa(Tema.Oscurecer(pal.Arbol, 70), 120))) g.FillRectangle(b, x, y, T, T);
        int n = r.Next(2, 4);
        for (int i = 0; i < n; i++)
        {
            float tx = x + 10 + i * (T - 20) / Math.Max(1, n - 1) + r.Next(-3, 4);
            float ty = y + 24 + r.Next(0, 18);
            using (Pen p = new Pen(Color.FromArgb(255, 58, 42, 52), 4f)) g.DrawLine(p, tx, ty, tx, ty - 14);
            float rad = 12 + r.Next(0, 5);
            Dibujo.Brillo(g, tx, ty - 24, rad * 1.6f, pal.Arbol, 0.35f);
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(tx - rad, ty - 24 - rad, rad * 2, rad * 2), Tema.Aclarar(pal.Arbol, 40), Tema.Oscurecer(pal.Arbol, 40), 90f))
                g.FillEllipse(b, tx - rad, ty - 24 - rad, rad * 2, rad * 2);
            using (SolidBrush b = new SolidBrush(Tema.Alfa(pal.Acento, 150))) g.FillEllipse(b, tx - 2 + r.Next(-5, 5), ty - 28 + r.Next(-5, 5), 3, 3);
        }
    }

    private static void DibujarCristales(Graphics g, PaletaZona pal, int f, int c, int T, Random r)
    {
        int x = c * T, y = f * T;
        // sombra
        using (SolidBrush b = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillEllipse(b, x + 3, y + T - 14, T - 6, 14);
        int n = r.Next(2, 4);
        for (int i = 0; i < n; i++)
        {
            float cx = x + 10 + i * 14 + r.Next(-2, 3);
            float baseY = y + T - 6 - r.Next(0, 6);
            float alto = 34 + r.Next(0, 16);
            float ancho = 7 + r.Next(0, 4);
            PointF[] cr =
            {
                new PointF(cx, baseY - alto), new PointF(cx + ancho, baseY - alto * 0.72f), new PointF(cx + ancho * 0.8f, baseY),
                new PointF(cx - ancho * 0.8f, baseY), new PointF(cx - ancho, baseY - alto * 0.72f)
            };
            Dibujo.Brillo(g, cx, baseY - alto * 0.5f, alto * 0.9f, pal.Cristal, 0.22f);
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(cx - ancho, baseY - alto, ancho * 2, alto), Tema.Aclarar(pal.Cristal, 60), Tema.Oscurecer(pal.Cristal, 110), 90f))
                g.FillPolygon(b, cr);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(110, 255, 255, 255)))
                g.FillPolygon(b, new PointF[] { cr[0], cr[4], new PointF(cx - ancho * 0.25f, baseY - 2), new PointF(cx, baseY - alto * 0.55f) });
            using (Pen p = new Pen(Tema.Alfa(Tema.Aclarar(pal.Cristal, 90), 200), 1.2f)) g.DrawPolygon(p, cr);
        }
    }

    private static void DibujarDecoracion(Graphics g, PaletaZona pal, int f, int c, int T, Random r)
    {
        int x = c * T + r.Next(8, T - 8), y = f * T + r.Next(10, T - 8);
        int tipo = r.Next(3);
        if (tipo == 0)
        {
            // flora luminosa
            using (Pen p = new Pen(Tema.Alfa(pal.Arbol, 220), 2f))
            {
                g.DrawLine(p, x, y, x - 3, y - 9);
                g.DrawLine(p, x, y, x + 3, y - 10);
                g.DrawLine(p, x, y, x, y - 12);
            }
            Dibujo.Brillo(g, x, y - 12, 8, pal.Acento, 0.8f);
            Dibujo.Elipse(g, x, y - 12, 2f, 2f, Color.White);
        }
        else if (tipo == 1)
        {
            // guijarros
            using (SolidBrush b = new SolidBrush(Tema.Aclarar(pal.Suelo, 22))) g.FillEllipse(b, x, y, 7, 5);
            using (SolidBrush b = new SolidBrush(Tema.Aclarar(pal.Suelo, 36))) g.FillEllipse(b, x + 6, y + 2, 5, 4);
        }
        else
        {
            // fragmento cristalino pequeño
            PointF[] cr = { new PointF(x, y - 12), new PointF(x + 4, y - 4), new PointF(x + 2, y), new PointF(x - 3, y), new PointF(x - 4, y - 5) };
            using (SolidBrush b = new SolidBrush(Tema.Alfa(pal.Cristal, 180))) g.FillPolygon(b, cr);
            Dibujo.Brillo(g, x, y - 6, 10, pal.Cristal, 0.35f);
        }
    }
}

using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using NexusPOO.GameEngine;
using NexusPOO.Models;

namespace NexusPOO.Presentation.Rendering;

/// <summary>Sprites y capas de terreno generados por código (arte propio, sin problemas de licencia).</summary>
public static class Recursos
{
    public const int AnchoCadete = 64;
    public const int AltoCadete = 72;

    private static readonly Dictionary<string, Bitmap> sprites = new Dictionary<string, Bitmap>();
    public static readonly Bitmap[] Terreno = new Bitmap[3];
    public static readonly Bitmap[] Luz = new Bitmap[3];
    public static readonly int[] OscuridadZona = { 105, 128, 150 };
    public static Zona[] ZonasRef;
    public static bool Listo { get; private set; }

    public static Bitmap Sprite(string clave)
    {
        Bitmap b;
        return sprites.TryGetValue(clave, out b) ? b : null;
    }

    public static int IndiceZona(string nombre)
    {
        if (nombre == "IRIS-02") return 1;
        if (nombre == "IRIS-03") return 2;
        return 0;
    }

    private static Bitmap Nuevo(int w, int h)
    {
        return new Bitmap(w, h, PixelFormat.Format32bppPArgb);
    }

    private static Graphics Lienzo(Bitmap b)
    {
        Graphics g = Graphics.FromImage(b);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        return g;
    }

    /// <summary>Genera todos los recursos paso a paso (la pantalla de carga avanza una vez por cada "yield").</summary>
    public static IEnumerable<string> Cargar()
    {
        for (int clase = 1; clase <= 3; clase++)
        {
            for (int dir = 0; dir < 4; dir++)
                for (int f = 0; f < 6; f++)
                    sprites["cad" + clase + "_" + dir + "_" + f] = CrearCadete(clase, dir, f);
            yield return "Equipando exploradores...";
        }

        TipoHostil[] tipos = { TipoHostil.Sombra, TipoHostil.Devorador, TipoHostil.Espectro, TipoHostil.Dron, TipoHostil.Automata, TipoHostil.Centinela, TipoHostil.Guardian };
        foreach (TipoHostil t in tipos)
        {
            for (int f = 0; f < 4; f++) sprites["h_" + t + "_" + f] = CrearHostil(t, f);
            yield return "Despertando entidades: " + t + "...";
        }

        ZonasRef = Zona.CrearTodas();
        for (int i = 0; i < 3; i++)
        {
            Terreno[i] = FabricaTerreno.Generar(ZonasRef[i], i);
            Luz[i] = CrearLuz(OscuridadZona[i]);
            yield return "Generando realidad " + ZonasRef[i].Nombre + "...";
        }
        Listo = true;
    }

    // ===================================================================== luz / oscuridad
    private static Bitmap CrearLuz(int alfaMax)
    {
        const int T = 1100;
        Bitmap bmp = Nuevo(T, T);
        using (Graphics g = Lienzo(bmp))
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(0, 0, T - 1, T - 1);
            using (PathGradientBrush b = new PathGradientBrush(p))
            {
                b.CenterColor = Color.FromArgb(0, 3, 6, 16);
                b.SurroundColors = new Color[] { Color.FromArgb(alfaMax, 3, 6, 16) };
                ColorBlend cb = new ColorBlend(4);
                cb.Positions = new float[] { 0f, 0.35f, 0.7f, 1f };
                cb.Colors = new Color[]
                {
                    Color.FromArgb(alfaMax, 3, 6, 16),
                    Color.FromArgb((int)(alfaMax * 0.55f), 3, 6, 16),
                    Color.FromArgb((int)(alfaMax * 0.08f), 3, 6, 16),
                    Color.FromArgb(0, 3, 6, 16)
                };
                b.InterpolationColors = cb;
                g.FillEllipse(b, 0, 0, T - 1, T - 1);
            }
        }
        return bmp;
    }

    // ===================================================================== cadete
    private static void ColoresClase(int clase, out Color traje, out Color acento)
    {
        if (clase == 2) { traje = Color.FromArgb(52, 120, 215); acento = Color.FromArgb(110, 255, 235); }
        else if (clase == 3) { traje = Color.FromArgb(208, 150, 40); acento = Color.FromArgb(255, 250, 150); }
        else { traje = Color.FromArgb(214, 82, 58); acento = Color.FromArgb(255, 205, 130); }
    }

    private static Bitmap CrearCadete(int clase, int dir, int frame)
    {
        if (dir == 3)
        {
            Bitmap izq = CrearCadete(clase, 2, frame);
            izq.RotateFlip(RotateFlipType.RotateNoneFlipX);
            return izq;
        }
        Color traje, acento;
        ColoresClase(clase, out traje, out acento);
        Bitmap bmp = Nuevo(AnchoCadete, AltoCadete);
        using (Graphics g = Lienzo(bmp))
        {
            float fase = frame >= 1 && frame <= 4 ? (frame - 1) / 4f * (float)Math.PI * 2f : 0f;
            float paso = frame >= 1 && frame <= 4 ? (float)Math.Sin(fase) * 5f : 0f;
            float rebote = frame >= 1 && frame <= 4 ? Math.Abs((float)Math.Sin(fase)) * 2f : 0f;
            bool ataque = frame == 5;
            Color trajeOsc = Tema.Oscurecer(traje, 45);
            Color blanco = Color.FromArgb(232, 238, 250);
            Color gris = Color.FromArgb(150, 162, 188);

            if (dir == 0 || dir == 1)
            {
                // piernas
                FillRR(g, trajeOsc, 22f, 46f + paso - rebote * 0.3f, 8f, 14f, 3f);
                FillRR(g, trajeOsc, 34f, 46f - paso - rebote * 0.3f, 8f, 14f, 3f);
                FillRR(g, gris, 21f, 57f + paso - rebote * 0.3f, 10f, 5f, 2f);
                FillRR(g, gris, 33f, 57f - paso - rebote * 0.3f, 10f, 5f, 2f);
                float ty = 26f - rebote;
                if (dir == 1)
                {
                    // mochila
                    FillRR(g, Color.FromArgb(96, 108, 135), 20f, ty - 1f, 24f, 24f, 5f);
                    FillRR(g, Color.FromArgb(60, 70, 94), 24f, ty + 4f, 16f, 14f, 3f);
                    Dibujo.Rect(g, new RectangleF(30f, ty + 6f, 4f, 10f), acento);
                }
                else
                {
                    GradRR(g, traje, trajeOsc, 20f, ty, 24f, 22f, 6f);
                    Dibujo.Rect(g, new RectangleF(26f, ty + 7f, 12f, 3f), acento);
                    Dibujo.Rect(g, new RectangleF(28f, ty + 13f, 8f, 2f), Tema.Alfa(acento, 140));
                }
                // brazos
                float bl = ataque ? -6f : 0f;
                FillRR(g, trajeOsc, 13f, ty + 2f + paso * 0.4f + bl, 7f, 17f, 3f);
                FillRR(g, trajeOsc, 44f, ty + 2f - paso * 0.4f + bl, 7f, 17f, 3f);
                Dibujo.Elipse(g, 16.5f, ty + 20f + paso * 0.4f + bl, 4f, 4f, blanco);
                Dibujo.Elipse(g, 47.5f, ty + 20f - paso * 0.4f + bl, 4f, 4f, blanco);
                // casco
                float hy = 20f - rebote;
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(17f, hy - 14f, 30f, 30f), Color.White, blanco, 90f))
                    g.FillEllipse(b, 17f, hy - 14f, 30f, 30f);
                using (Pen p = new Pen(Color.FromArgb(90, 110, 150), 1.5f)) g.DrawEllipse(p, 17f, hy - 14f, 30f, 30f);
                if (dir == 0)
                {
                    RectangleF v = new RectangleF(21f, hy - 6f, 22f, 15f);
                    using (LinearGradientBrush b = new LinearGradientBrush(v, Color.FromArgb(20, 30, 60), Color.FromArgb(10, 90, 130), 45f))
                        g.FillEllipse(b, v);
                    using (Pen p = new Pen(Tema.Alfa(acento, 200), 1.4f)) g.DrawEllipse(p, v);
                    Dibujo.Elipse(g, 27f, hy - 2f, 3.2f, 2f, Color.FromArgb(170, 255, 255, 255));
                }
                else
                {
                    Dibujo.Elipse(g, 32f, hy - 2f, 7f, 5f, Color.FromArgb(70, 120, 140, 180));
                    Dibujo.Linea(g, 32f, hy - 14f, 32f, hy - 21f, gris, 1.8f);
                    Dibujo.Elipse(g, 32f, hy - 22f, 2.2f, 2.2f, acento);
                }
            }
            else
            {
                // de lado (mirando a la izquierda)
                FillRR(g, trajeOsc, 26f + paso, 46f, 8f, 14f, 3f);
                FillRR(g, gris, 24f + paso, 57f, 11f, 5f, 2f);
                float ty = 26f - rebote;
                FillRR(g, Color.FromArgb(70, 80, 106), 36f, ty + 1f, 10f, 18f, 4f);   // mochila
                Dibujo.Rect(g, new RectangleF(41f, ty + 6f, 3f, 7f), acento);
                GradRR(g, traje, trajeOsc, 23f, ty, 19f, 22f, 6f);
                Dibujo.Rect(g, new RectangleF(24f, ty + 8f, 7f, 3f), acento);
                FillRR(g, trajeOsc, 27f - paso, 46f, 8f, 14f, 3f);
                FillRR(g, gris, 25f - paso, 57f, 11f, 5f, 2f);
                // brazo
                float ax = ataque ? -9f : -paso * 0.6f;
                FillRR(g, trajeOsc, 26f + ax, ty + 4f, 8f, 15f, 3f);
                Dibujo.Elipse(g, 30f + ax, ty + 19f, 4f, 4f, blanco);
                // casco
                float hy = 20f - rebote;
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(19f, hy - 14f, 30f, 30f), Color.White, blanco, 90f))
                    g.FillEllipse(b, 19f, hy - 14f, 30f, 30f);
                using (Pen p = new Pen(Color.FromArgb(90, 110, 150), 1.5f)) g.DrawEllipse(p, 19f, hy - 14f, 30f, 30f);
                RectangleF v = new RectangleF(15f, hy - 6f, 17f, 15f);
                using (LinearGradientBrush b = new LinearGradientBrush(v, Color.FromArgb(20, 30, 60), Color.FromArgb(10, 90, 130), 45f))
                    g.FillEllipse(b, v);
                using (Pen p = new Pen(Tema.Alfa(acento, 200), 1.4f)) g.DrawEllipse(p, v);
                Dibujo.Elipse(g, 20f, hy - 2f, 2.8f, 2f, Color.FromArgb(170, 255, 255, 255));
            }
        }
        return bmp;
    }

    private static void FillRR(Graphics g, Color c, float x, float y, float w, float h, float r)
    {
        using (GraphicsPath p = Redondeado(x, y, w, h, r))
        using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
    }

    private static void GradRR(Graphics g, Color c1, Color c2, float x, float y, float w, float h, float r)
    {
        using (GraphicsPath p = Redondeado(x, y, w, h, r))
        using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(x, y, w, h), Tema.Aclarar(c1, 18), c2, 90f))
            g.FillPath(b, p);
    }

    public static GraphicsPath Redondeado(float x, float y, float w, float h, float r)
    {
        GraphicsPath p = new GraphicsPath();
        float d = r * 2f;
        if (d > w) d = w;
        if (d > h) d = h;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // ===================================================================== hostiles
    private static Bitmap CrearHostil(TipoHostil tipo, int frame)
    {
        int tam = tipo == TipoHostil.Guardian ? 256 : 128;
        Bitmap bmp = Nuevo(tam, tam);
        using (Graphics g = Lienzo(bmp))
        {
            g.ScaleTransform(tam / 128f, tam / 128f);
            float ph = frame * (float)Math.PI / 2f;
            switch (tipo)
            {
                case TipoHostil.Sombra: DibujarSombra(g, ph); break;
                case TipoHostil.Devorador: DibujarDevorador(g, ph); break;
                case TipoHostil.Espectro: DibujarEspectro(g, ph); break;
                case TipoHostil.Dron: DibujarDron(g, ph); break;
                case TipoHostil.Automata: DibujarAutomata(g, ph); break;
                case TipoHostil.Centinela: DibujarCentinela(g, ph); break;
                default: DibujarGuardian(g, ph); break;
            }
        }
        return bmp;
    }

    private static void DibujarSombra(Graphics g, float ph)
    {
        float bob = (float)Math.Sin(ph) * 3f;
        Dibujo.Brillo(g, 64f, 62f + bob, 54f, Tema.Violeta, 0.5f);
        // zarcillos
        for (int i = 0; i < 4; i++)
        {
            float x0 = 46f + i * 12f;
            float on = (float)Math.Sin(ph + i * 1.3f) * 9f;
            using (GraphicsPath p = new GraphicsPath())
            using (Pen pen = new Pen(Color.FromArgb(200, 70, 24, 120), 5f - i * 0.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                p.AddBezier(x0, 82f + bob, x0 + on, 94f, x0 - on, 104f, x0 + on * 0.6f, 116f - Math.Abs(on) * 0.3f);
                g.DrawPath(pen, p);
            }
        }
        RectangleF cuerpo = new RectangleF(38f, 30f + bob, 52f, 60f);
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(cuerpo);
            using (PathGradientBrush b = new PathGradientBrush(p))
            {
                b.CenterColor = Color.FromArgb(255, 70, 30, 110);
                b.SurroundColors = new Color[] { Color.FromArgb(255, 14, 6, 28) };
                b.CenterPoint = new PointF(64f, 54f + bob);
                g.FillEllipse(b, cuerpo);
            }
        }
        using (Pen p = new Pen(Tema.Alfa(Tema.Violeta, 170), 2f)) g.DrawEllipse(p, cuerpo);
        float ojo = 0.75f + 0.25f * (float)Math.Sin(ph * 2f);
        for (int i = 0; i < 2; i++)
        {
            float ex = 54f + i * 20f;
            Dibujo.Brillo(g, ex, 56f + bob, 14f, Tema.Violeta, ojo);
            Dibujo.Elipse(g, ex, 56f + bob, 5f, 7f, Color.FromArgb(255, 255, 90, 220));
            Dibujo.Elipse(g, ex, 56f + bob, 1.8f, 4f, Color.White);
        }
    }

    private static void DibujarDevorador(Graphics g, float ph)
    {
        float bob = (float)Math.Abs(Math.Sin(ph)) * -3f;
        Dibujo.Brillo(g, 64f, 70f, 56f, Tema.Rojo, 0.35f);
        // púas
        for (int i = 0; i < 9; i++)
        {
            float a = (float)(Math.PI * 2 * i / 9 + 0.2);
            float cx = 64f, cy = 66f + bob;
            PointF[] tri =
            {
                new PointF(cx + (float)Math.Cos(a - 0.2) * 26f, cy + (float)Math.Sin(a - 0.2) * 26f),
                new PointF(cx + (float)Math.Cos(a) * 44f, cy + (float)Math.Sin(a) * 44f),
                new PointF(cx + (float)Math.Cos(a + 0.2) * 26f, cy + (float)Math.Sin(a + 0.2) * 26f)
            };
            using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 120, 26, 34))) g.FillPolygon(b, tri);
        }
        RectangleF cuerpo = new RectangleF(34f, 38f + bob, 60f, 56f);
        using (LinearGradientBrush b = new LinearGradientBrush(cuerpo, Color.FromArgb(255, 235, 96, 54), Color.FromArgb(255, 108, 20, 36), 90f))
            g.FillEllipse(b, cuerpo);
        using (Pen p = new Pen(Color.FromArgb(220, 255, 150, 90), 2f)) g.DrawEllipse(p, cuerpo);
        float abre = 5f + (float)(Math.Sin(ph) + 1f) * 4f;
        RectangleF boca = new RectangleF(44f, 62f + bob - abre * 0.4f, 40f, 16f + abre);
        using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 30, 6, 14))) g.FillEllipse(b, boca);
        for (int i = 0; i < 5; i++)
        {
            float tx = 48f + i * 8f;
            PointF[] t1 = { new PointF(tx, boca.Top + 3f), new PointF(tx + 4f, boca.Top + 3f), new PointF(tx + 2f, boca.Top + 10f) };
            PointF[] t2 = { new PointF(tx, boca.Bottom - 3f), new PointF(tx + 4f, boca.Bottom - 3f), new PointF(tx + 2f, boca.Bottom - 10f) };
            using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 245, 240, 225))) { g.FillPolygon(b, t1); g.FillPolygon(b, t2); }
        }
        Dibujo.Elipse(g, 52f, 52f + bob, 4f, 4f, Color.FromArgb(255, 255, 230, 80));
        Dibujo.Elipse(g, 76f, 52f + bob, 4f, 4f, Color.FromArgb(255, 255, 230, 80));
    }

    private static void DibujarEspectro(Graphics g, float ph)
    {
        float bob = (float)Math.Sin(ph) * 4f;
        Dibujo.Brillo(g, 64f, 58f + bob, 56f, Tema.Cian, 0.45f);
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddArc(38f, 26f + bob, 52f, 52f, 180, 180);
            int ondas = 5;
            float ancho = 52f / ondas;
            for (int i = 0; i < ondas; i++)
            {
                float x1 = 90f - i * ancho, x2 = x1 - ancho;
                float dy = (i % 2 == 0 ? 1f : -1f) * (8f + (float)Math.Sin(ph + i) * 3f);
                p.AddBezier(x1, 78f + bob, x1 - ancho * 0.25f, 78f + bob + dy + 10f, x2 + ancho * 0.25f, 78f + bob + dy + 10f, x2, 78f + bob);
            }
            p.CloseFigure();
            RectangleF caja = new RectangleF(38f, 26f + bob, 52f, 74f);
            using (LinearGradientBrush b = new LinearGradientBrush(caja, Color.FromArgb(235, 190, 250, 255), Color.FromArgb(70, 60, 150, 255), 90f))
                g.FillPath(b, p);
            using (Pen pen = new Pen(Color.FromArgb(200, 140, 240, 255), 2f)) g.DrawPath(pen, p);
        }
        Dibujo.Elipse(g, 55f, 52f + bob, 6f, 8f, Color.FromArgb(240, 10, 30, 70));
        Dibujo.Elipse(g, 73f, 52f + bob, 6f, 8f, Color.FromArgb(240, 10, 30, 70));
        Dibujo.Elipse(g, 56f, 50f + bob, 2.2f, 3f, Color.White);
        Dibujo.Elipse(g, 74f, 50f + bob, 2.2f, 3f, Color.White);
    }

    private static void DibujarDron(Graphics g, float ph)
    {
        float bob = (float)Math.Sin(ph) * 3f;
        Dibujo.Brillo(g, 64f, 70f, 50f, Tema.Rojo, 0.25f);
        // hélices (borrosas)
        for (int s = -1; s <= 1; s += 2)
        {
            float cx = 64f + s * 38f, cy = 56f + bob;
            Dibujo.Elipse(g, cx, cy, 18f, 5f, Color.FromArgb(70, 200, 220, 255));
            float a = ph * 1.5f + (s > 0 ? 0.6f : 0f);
            using (Pen p = new Pen(Color.FromArgb(200, 210, 220, 240), 2.5f))
            {
                g.DrawLine(p, cx - (float)Math.Cos(a) * 18f, cy - (float)Math.Sin(a) * 4f, cx + (float)Math.Cos(a) * 18f, cy + (float)Math.Sin(a) * 4f);
            }
            Dibujo.Linea(g, cx, cy, 64f + s * 18f, 66f + bob, Color.FromArgb(255, 70, 80, 105), 4f);
        }
        RectangleF cuerpo = new RectangleF(34f, 50f + bob, 60f, 40f);
        using (LinearGradientBrush b = new LinearGradientBrush(cuerpo, Color.FromArgb(255, 170, 185, 210), Color.FromArgb(255, 50, 60, 88), 90f))
            g.FillEllipse(b, cuerpo);
        using (Pen p = new Pen(Color.FromArgb(255, 30, 36, 56), 2f)) g.DrawEllipse(p, cuerpo);
        RectangleF domo = new RectangleF(46f, 42f + bob, 36f, 26f);
        using (LinearGradientBrush b = new LinearGradientBrush(domo, Color.FromArgb(255, 220, 230, 245), Color.FromArgb(255, 110, 125, 155), 90f))
            g.FillEllipse(b, domo);
        float luz = 0.7f + 0.3f * (float)Math.Sin(ph * 2f);
        Dibujo.Brillo(g, 64f, 60f + bob, 16f, Tema.Rojo, luz);
        Dibujo.Elipse(g, 64f, 60f + bob, 6f, 6f, Color.FromArgb(255, 255, 70, 70));
        Dibujo.Elipse(g, 62f, 58f + bob, 2f, 2f, Color.White);
        using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 255, 200, 70))) g.FillRectangle(b, 60f, 86f + bob, 8f, 12f);
    }

    private static void DibujarAutomata(Graphics g, float ph)
    {
        float paso = (float)Math.Sin(ph) * 4f;
        Dibujo.Brillo(g, 64f, 70f, 54f, Tema.Ambar, 0.18f);
        FillRR(g, Color.FromArgb(255, 52, 60, 80), 42f, 90f + paso, 16f, 26f, 4f);
        FillRR(g, Color.FromArgb(255, 52, 60, 80), 70f, 90f - paso, 16f, 26f, 4f);
        FillRR(g, Color.FromArgb(255, 36, 42, 58), 38f, 110f + paso, 24f, 8f, 3f);
        FillRR(g, Color.FromArgb(255, 36, 42, 58), 66f, 110f - paso, 24f, 8f, 3f);
        FillRR(g, Color.FromArgb(255, 70, 80, 105), 24f, 58f, 14f, 36f + paso * 0.5f, 5f);
        FillRR(g, Color.FromArgb(255, 70, 80, 105), 90f, 58f, 14f, 36f - paso * 0.5f, 5f);
        GradRR(g, Color.FromArgb(255, 125, 140, 168), Color.FromArgb(255, 52, 62, 84), 36f, 46f, 56f, 50f, 8f);
        Dibujo.Elipse(g, 34f, 54f, 10f, 10f, Color.FromArgb(255, 100, 114, 142));
        Dibujo.Elipse(g, 94f, 54f, 10f, 10f, Color.FromArgb(255, 100, 114, 142));
        float pulso = 0.6f + 0.4f * (float)Math.Sin(ph * 2f);
        Dibujo.Brillo(g, 64f, 72f, 22f, Tema.Ambar, pulso);
        Dibujo.Elipse(g, 64f, 72f, 7f, 7f, Color.FromArgb(255, 255, 200, 90));
        GradRR(g, Color.FromArgb(255, 140, 155, 182), Color.FromArgb(255, 70, 82, 108), 46f, 22f, 36f, 26f, 6f);
        FillRR(g, Color.FromArgb(255, 20, 14, 10), 50f, 31f, 28f, 8f, 3f);
        Dibujo.Rect(g, new RectangleF(53f, 33f, 22f, 4f), Color.FromArgb((int)(120 + 135 * pulso), 255, 150, 40));
    }

    private static void DibujarCentinela(Graphics g, float ph)
    {
        float bob = (float)Math.Sin(ph) * 2f;
        Dibujo.Brillo(g, 64f, 70f, 52f, Tema.Rojo, 0.2f);
        using (Pen p = new Pen(Color.FromArgb(255, 44, 50, 70), 6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawLine(p, 64f, 86f, 34f, 116f);
            g.DrawLine(p, 64f, 86f, 94f, 116f);
            g.DrawLine(p, 64f, 86f, 64f, 122f);
        }
        GradRR(g, Color.FromArgb(255, 110, 124, 150), Color.FromArgb(255, 38, 44, 62), 46f, 40f + bob, 36f, 54f, 10f);
        for (int i = 0; i < 3; i++) Dibujo.Rect(g, new RectangleF(46f, 52f + i * 12f + bob, 36f, 4f), Color.FromArgb(255, 235, 140, 40));
        // cañón
        float ang = (float)Math.Sin(ph * 0.5f) * 0.15f;
        GraphicsState st = g.Save();
        g.TranslateTransform(64f, 64f + bob);
        g.RotateTransform(ang * 57.3f);
        FillRR(g, Color.FromArgb(255, 26, 30, 44), 10f, -5f, 44f, 10f, 3f);
        Dibujo.Rect(g, new RectangleF(48f, -3f, 8f, 6f), Color.FromArgb(255, 255, 200, 70));
        g.Restore(st);
        RectangleF cabeza = new RectangleF(44f, 20f + bob, 40f, 30f);
        using (LinearGradientBrush b = new LinearGradientBrush(cabeza, Color.FromArgb(255, 150, 164, 190), Color.FromArgb(255, 60, 70, 96), 90f))
            g.FillEllipse(b, cabeza);
        float luz = 0.65f + 0.35f * (float)Math.Sin(ph * 2f);
        Dibujo.Brillo(g, 64f, 34f + bob, 18f, Tema.Rojo, luz);
        Dibujo.Elipse(g, 64f, 34f + bob, 7f, 7f, Color.FromArgb(255, 255, 60, 60));
    }

    private static void DibujarGuardian(Graphics g, float ph)
    {
        float pulso = 0.5f + 0.5f * (float)Math.Sin(ph);
        float bob = (float)Math.Sin(ph) * 2f;
        Dibujo.Brillo(g, 64f, 64f, 64f, Tema.Rojo, 0.35f + 0.2f * pulso);
        Dibujo.Brillo(g, 64f, 64f, 40f, Tema.Violeta, 0.5f);
        // anillos flotantes
        for (int i = 0; i < 2; i++)
        {
            float rx = 54f - i * 10f, ry = 18f - i * 4f;
            GraphicsState st = g.Save();
            g.TranslateTransform(64f, 66f + bob);
            g.RotateTransform(-25f + i * 50f + ph * 6f);
            using (Pen p = new Pen(Tema.Alfa(i == 0 ? Tema.Rojo : Tema.Violeta, 170), 2f)) g.DrawEllipse(p, -rx, -ry, rx * 2f, ry * 2f);
            g.Restore(st);
        }
        // esquirlas de cristal
        for (int i = 0; i < 7; i++)
        {
            float a = (float)(Math.PI * 2 * i / 7 + ph * 0.12f);
            float largo = 56f + (i % 2 == 0 ? 6f : -4f) + pulso * 3f;
            float cx = 64f, cy = 64f + bob;
            PointF[] cristal =
            {
                new PointF(cx + (float)Math.Cos(a - 0.22f) * 24f, cy + (float)Math.Sin(a - 0.22f) * 24f),
                new PointF(cx + (float)Math.Cos(a) * largo, cy + (float)Math.Sin(a) * largo),
                new PointF(cx + (float)Math.Cos(a + 0.22f) * 24f, cy + (float)Math.Sin(a + 0.22f) * 24f)
            };
            using (LinearGradientBrush b = new LinearGradientBrush(new PointF(cx, cy), new PointF(cx + (float)Math.Cos(a) * largo, cy + (float)Math.Sin(a) * largo), Color.FromArgb(255, 150, 30, 90), Color.FromArgb(255, 255, 110, 130)))
                g.FillPolygon(b, cristal);
            using (Pen p = new Pen(Color.FromArgb(200, 255, 190, 200), 1.4f)) g.DrawPolygon(p, cristal);
        }
        // núcleo
        RectangleF nucleo = new RectangleF(42f, 42f + bob, 44f, 44f);
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(nucleo);
            using (PathGradientBrush b = new PathGradientBrush(p))
            {
                b.CenterColor = Color.FromArgb(255, 255, 240, 250);
                b.SurroundColors = new Color[] { Color.FromArgb(255, 150, 20, 90) };
                g.FillEllipse(b, nucleo);
            }
        }
        using (Pen p = new Pen(Color.FromArgb(230, 255, 120, 160), 2f)) g.DrawEllipse(p, nucleo);
        Dibujo.Elipse(g, 64f, 64f + bob, 5f, 12f, Color.FromArgb(255, 40, 4, 18));
        Dibujo.Elipse(g, 64f, 62f + bob, 2f, 5f, Color.FromArgb(255, 255, 90, 90));
    }
}

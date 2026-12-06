using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using NexusPOO.Entities;
using NexusPOO.GameEngine;
using NexusPOO.Models;

namespace NexusPOO.Presentation.Rendering;

/// <summary>Dibuja el mundo 2D: terreno, objetos animados, entidades, efectos, luz y ambiente.</summary>
public static class RenderMundo
{
    private sealed class Dibujable
    {
        public float Y;
        public Action<Graphics> Pintar;
    }

    private static readonly PaletaZona[] paletas = { FabricaTerreno.Paleta(0), FabricaTerreno.Paleta(1), FabricaTerreno.Paleta(2) };
    private static ImageAttributes atributosFlash;
    private static readonly List<Dibujable> cola = new List<Dibujable>();

    private static ImageAttributes Flash
    {
        get
        {
            if (atributosFlash == null)
            {
                atributosFlash = new ImageAttributes();
                ColorMatrix m = new ColorMatrix();
                m.Matrix40 = 0.65f; m.Matrix41 = 0.65f; m.Matrix42 = 0.65f;
                atributosFlash.SetColorMatrix(m, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
            }
            return atributosFlash;
        }
    }

    public static void Dibujar(Graphics g, MundoJuego w)
    {
        int zi = Recursos.IndiceZona(w.ZonaActual.Nombre);
        PaletaZona pal = paletas[zi];
        float t = w.Tiempo;
        float sx = 0f, sy = 0f;
        if (w.Sacudida > 0f)
        {
            float k = Math.Min(1f, w.Sacudida) * 7f;
            sx = (float)Math.Sin(t * 95f) * k;
            sy = (float)Math.Cos(t * 83f) * k;
        }
        int camX = (int)Math.Round(w.Camara.X + sx), camY = (int)Math.Round(w.Camara.Y + sy);

        g.Clear(Tema.Fondo);
        GraphicsState estado = g.Save();
        g.TranslateTransform(-camX, -camY);

        Bitmap terreno = Recursos.Terreno[zi];
        if (terreno != null) g.DrawImageUnscaled(terreno, 0, 0);

        int c0 = Math.Max(0, camX / Zona.Casilla - 1), c1 = Math.Min(Zona.Ancho - 1, (camX + Tema.Ancho) / Zona.Casilla + 1);
        int f0 = Math.Max(0, camY / Zona.Casilla - 1), f1 = Math.Min(Zona.Alto - 1, (camY + Tema.Alto) / Zona.Casilla + 1);

        // agua animada + objetos de casilla
        for (int f = f0; f <= f1; f++)
            for (int c = c0; c <= c1; c++)
            {
                char ch = w.Mapa[f, c];
                float cx = (c + 0.5f) * Zona.Casilla, cy = (f + 0.5f) * Zona.Casilla;
                if (ch == '~' || ch == '≈') BrilloAgua(g, pal, f, c, t, ch == '≈');
                else if (ch != '.' && ch != '-' && ch != '^' && ch != '#' && ch != 'X') DibujarProp(g, ch, cx, cy, t, pal);
            }

        // entidades ordenadas por profundidad
        cola.Clear();
        foreach (ObjetoSuelo s in w.Suelo)
        {
            ObjetoSuelo o = s;
            cola.Add(new Dibujable { Y = o.Y, Pintar = delegate (Graphics gg) { DibujarObjetoSuelo(gg, o, t); } });
        }
        foreach (Hostil h in w.Hostiles)
        {
            Hostil hh = h;
            cola.Add(new Dibujable { Y = hh.Y, Pintar = delegate (Graphics gg) { DibujarHostil(gg, w, hh, t); } });
        }
        cola.Add(new Dibujable { Y = w.Jugador.Y, Pintar = delegate (Graphics gg) { DibujarJugador(gg, w, t); } });
        cola.Sort(delegate (Dibujable a, Dibujable b) { return a.Y.CompareTo(b.Y); });
        foreach (Dibujable d in cola) d.Pintar(g);

        DibujarEfectos(g, w, t);

        g.Restore(estado);
        g.TranslateTransform(0, 0);

        // ---- iluminación ambiental: oscuridad con un círculo de luz alrededor del jugador
        Bitmap luz = Recursos.Luz[zi];
        float px = w.Jugador.X - camX, py = w.Jugador.Y - camY;
        if (luz != null)
        {
            int L = luz.Width;
            Rectangle zonaLuz = new Rectangle((int)px - L / 2, (int)py - L / 2, L, L);
            g.DrawImage(luz, zonaLuz);
            GraphicsState st2 = g.Save();
            g.SetClip(zonaLuz, CombineMode.Exclude);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(Recursos.OscuridadZona[zi], 3, 6, 16)))
                g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
            g.Restore(st2);
        }

        // luces propias de los objetos (se ven aun en la oscuridad)
        g.TranslateTransform(-camX, -camY);
        for (int f = f0; f <= f1; f++)
            for (int c = c0; c <= c1; c++)
            {
                char ch = w.Mapa[f, c];
                Color lc;
                float radio;
                if (!ColorLuz(ch, out lc, out radio)) continue;
                float cx = (c + 0.5f) * Zona.Casilla, cy = (f + 0.5f) * Zona.Casilla;
                float parpadeo = 0.55f + 0.2f * (float)Math.Sin(t * 2.3f + c + f);
                Dibujo.Brillo(g, cx, cy - 6f, radio, lc, parpadeo);
            }
        foreach (Hostil h in w.Hostiles)
        {
            if (h.Estado == EstadoIA.Muriendo) continue;
            Color hc = h.Subtipo == TipoHostil.Guardian ? Tema.Rojo : (h is Robot ? Tema.Ambar : Tema.Violeta);
            Dibujo.Brillo(g, h.X, h.Y - 10f, h.Radio * 3f * h.TamanoSprite, hc, 0.30f);
        }
        foreach (Particula p in w.Particulas.Lista)
        {
            if (!p.Brillo) continue;
            float k = p.Vida / p.VidaMax;
            if (p.Tam > 3.2f) Dibujo.Brillo(g, p.X, p.Y, p.Tam * 3f, p.Color, 0.5f * k);
        }
        g.ResetTransform();

        if (w.Jugador.Energia < w.Jugador.EnergiaMaxima * 0.25 && !w.JugadorMuerto)
        {
            float pulso = 0.5f + 0.5f * (float)Math.Sin(t * 5f);
            VinetaRoja(g, (int)(70 + 70 * pulso));
        }
        if (w.DestelloPantalla > 0f)
        {
            int a = (int)(Math.Min(1f, w.DestelloPantalla * 1.6f) * 110f);
            using (SolidBrush b = new SolidBrush(Tema.Alfa(w.ColorDestello, a))) g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
        }
    }

    private static void VinetaRoja(Graphics g, int alfa)
    {
        int E = 130;
        Color c0 = Color.FromArgb(alfa, 220, 20, 40), c1 = Color.FromArgb(0, 220, 20, 40);
        using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, Tema.Ancho, E + 1), c0, c1, 90f)) g.FillRectangle(b, 0, 0, Tema.Ancho, E);
        using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, Tema.Alto - E, Tema.Ancho, E + 1), c1, c0, 90f)) g.FillRectangle(b, 0, Tema.Alto - E, Tema.Ancho, E);
        using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, E + 1, Tema.Alto), c0, c1, 0f)) g.FillRectangle(b, 0, 0, E, Tema.Alto);
        using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(Tema.Ancho - E, 0, E + 1, Tema.Alto), c1, c0, 0f)) g.FillRectangle(b, Tema.Ancho - E, 0, E, Tema.Alto);
    }

    private static bool ColorLuz(char ch, out Color c, out float radio)
    {
        radio = 70f;
        switch (ch)
        {
            case '⌂': c = Tema.Verde; radio = 95f; return true;
            case '◆': c = Tema.Cian; return true;
            case '⚠': c = Color.FromArgb(220, 90, 255); radio = 90f; return true;
            case '●': c = Tema.Violeta; return true;
            case '◉': c = Tema.Cian; return true;
            case '◇': c = Tema.Ambar; return true;
            case '✦': c = Color.FromArgb(255, 220, 80); return true;
            case '?': c = Color.White; radio = 50f; return true;
            case '☢': c = Color.FromArgb(170, 255, 60); radio = 60f; return true;
            default: c = Color.White; return false;
        }
    }

    // ===================================================================== agua
    private static void BrilloAgua(Graphics g, PaletaZona pal, int f, int c, float t, bool corriente)
    {
        float x = c * Zona.Casilla, y = f * Zona.Casilla;
        float ph = t * (corriente ? 1.6f : 0.8f) + f * 0.7f + c * 0.45f;
        float k = 0.5f + 0.5f * (float)Math.Sin(ph);
        using (Pen p = new Pen(Tema.Alfa(pal.AguaClara, (int)(40 + 70 * k)), 2f))
        {
            float ox = (float)Math.Sin(ph * 0.7f) * 8f;
            g.DrawLine(p, x + 8f + ox, y + 14f, x + 26f + ox, y + 14f);
            g.DrawLine(p, x + 20f - ox, y + 34f, x + 40f - ox, y + 34f);
        }
        if (corriente)
        {
            float off = (t * 30f + c * 7f) % Zona.Casilla;
            using (Pen p = new Pen(Tema.Alfa(pal.AguaClara, 110), 2f))
            {
                float yy = y + off;
                g.DrawLine(p, x + 18f, yy, x + 24f, yy + 7f);
                g.DrawLine(p, x + 24f, yy + 7f, x + 30f, yy);
            }
        }
    }

    // ===================================================================== objetos de casilla
    private static void DibujarProp(Graphics g, char ch, float cx, float cy, float t, PaletaZona pal)
    {
        float pulso = 0.5f + 0.5f * (float)Math.Sin(t * 3f + cx * 0.01f);
        switch (ch)
        {
            case '⌂':
                {
                    Color c = Tema.Verde;
                    PointF[] hex = new PointF[6];
                    for (int i = 0; i < 6; i++) hex[i] = new PointF(cx + (float)Math.Cos(i * Math.PI / 3) * 28f, cy + (float)Math.Sin(i * Math.PI / 3) * 18f);
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(235, 18, 34, 52))) g.FillPolygon(b, hex);
                    using (Pen p = new Pen(Tema.Alfa(c, 230), 2.5f)) g.DrawPolygon(p, hex);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = (float)(i * Math.PI / 3 + t * 0.8f);
                        float lx = cx + (float)Math.Cos(a) * 19f, ly = cy + (float)Math.Sin(a) * 12f;
                        Dibujo.Elipse(g, lx, ly, 2.5f, 2f, Tema.Alfa(c, (int)(120 + 130 * pulso)));
                    }
                    // haz de luz
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(cx - 9f, cy - 100f, 18f, 100f), Color.FromArgb(0, c), Color.FromArgb((int)(60 + 40 * pulso), c), 90f))
                        g.FillRectangle(b, cx - 9f, cy - 100f, 18f, 100f);
                    float hy = cy - 50f + (float)Math.Sin(t * 1.6f) * 5f;
                    using (Pen p = new Pen(Tema.Alfa(c, 190), 2f)) g.DrawEllipse(p, cx - 16f, hy - 5f, 32f, 10f);
                    break;
                }
            case '◆':
                {
                    float bob = (float)Math.Sin(t * 2f) * 4f;
                    Color c = Tema.Cian;
                    Dibujo.Elipse(g, cx, cy + 14f, 16f - bob * 0.5f, 5f, Color.FromArgb(70, 0, 0, 0));
                    using (Pen p = new Pen(Tema.Alfa(c, (int)(60 + 80 * pulso)), 2f)) g.DrawEllipse(p, cx - 18f, cy + 6f, 36f, 14f);
                    float ancho = 10f + (float)Math.Sin(t * 2.4f) * 2.5f;
                    PointF[] d = { new PointF(cx, cy - 32f + bob), new PointF(cx + ancho, cy - 12f + bob), new PointF(cx, cy + 6f + bob), new PointF(cx - ancho, cy - 12f + bob) };
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(cx - 12f, cy - 34f + bob, 24f, 42f), Color.White, Tema.Azul, 90f)) g.FillPolygon(b, d);
                    using (Pen p = new Pen(Tema.Alfa(Color.White, 230), 1.5f)) g.DrawPolygon(p, d);
                    break;
                }
            case '⚠':
                {
                    Color c1 = Color.FromArgb(220, 90, 255), c2 = Tema.Rojo;
                    Dibujo.Elipse(g, cx, cy, 30f, 20f, Color.FromArgb(120, 20, 0, 40));
                    for (int i = 0; i < 3; i++)
                    {
                        float rx = 28f - i * 8f, ry = 18f - i * 5f;
                        GraphicsState st = g.Save();
                        g.TranslateTransform(cx, cy);
                        g.RotateTransform(t * (60f + i * 40f) * (i % 2 == 0 ? 1 : -1));
                        using (Pen p = new Pen(Tema.Alfa(i % 2 == 0 ? c1 : c2, 210), 2.4f)) g.DrawEllipse(p, -rx, -ry, rx * 2, ry * 2);
                        g.Restore(st);
                    }
                    int semilla = (int)(t * 8f);
                    Random r = new Random(semilla * 7 + (int)cx);
                    using (Pen p = new Pen(Tema.Alfa(Color.White, 220), 1.6f))
                        for (int i = 0; i < 3; i++)
                        {
                            float a = (float)(r.NextDouble() * Math.PI * 2);
                            float px = cx, py = cy;
                            for (int s = 0; s < 3; s++)
                            {
                                float nx = px + (float)Math.Cos(a) * 9f + r.Next(-4, 5), ny = py + (float)Math.Sin(a) * 6f + r.Next(-4, 5) - 3f;
                                g.DrawLine(p, px, py, nx, ny);
                                px = nx; py = ny;
                            }
                        }
                    Dibujo.Elipse(g, cx, cy, 5f + pulso * 2f, 4f + pulso * 1.5f, Color.White);
                    Dibujo.TextoCentrado(g, "⚠", Tema.Fuente(18f, true), Tema.Alfa(c2, 220), new RectangleF(cx - 14f, cy - 46f + (float)Math.Sin(t * 3f) * 3f, 28f, 22f));
                    break;
                }
            case '●':
                {
                    Color c = Tema.Violeta;
                    Dibujo.Elipse(g, cx, cy + 12f, 10f, 4f, Color.FromArgb(80, 0, 0, 0));
                    using (Pen p = new Pen(Color.FromArgb(255, 70, 80, 110), 4f)) g.DrawLine(p, cx, cy + 12f, cx, cy - 8f);
                    float bob = (float)Math.Sin(t * 2f) * 3f;
                    RectangleF panel = new RectangleF(cx - 14f, cy - 34f + bob, 28f, 20f);
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(150, 30, 10, 60))) g.FillRectangle(b, panel);
                    using (Pen p = new Pen(Tema.Alfa(c, 230), 1.6f)) g.DrawRectangle(p, panel.X, panel.Y, panel.Width, panel.Height);
                    for (int i = 0; i < 3; i++) Dibujo.Rect(g, new RectangleF(panel.X + 4f, panel.Y + 4f + i * 5f, 10f + (i == 1 ? 8f : 2f) + pulso * 2f, 2f), Tema.Alfa(Color.White, 190));
                    break;
                }
            case '◉':
                {
                    Color c = Tema.Cian;
                    for (int i = 0; i < 3; i++)
                    {
                        float k = ((t * 0.7f + i / 3f) % 1f);
                        Dibujo.Aro(g, cx, cy, 6f + k * 24f, Tema.Alfa(c, (int)(200 * (1f - k))), 2f);
                    }
                    Dibujo.Elipse(g, cx, cy, 6f, 6f, Tema.Alfa(c, 230));
                    Dibujo.Elipse(g, cx, cy, 2.5f, 2.5f, Color.White);
                    break;
                }
            case '◇':
                {
                    Color c = Tema.Ambar;
                    Dibujo.Elipse(g, cx, cy + 12f, 9f, 3.5f, Color.FromArgb(80, 0, 0, 0));
                    using (Pen p = new Pen(Color.FromArgb(255, 90, 96, 120), 3f)) g.DrawLine(p, cx, cy + 12f, cx, cy - 24f);
                    using (Pen p = new Pen(Color.FromArgb(255, 90, 96, 120), 2f)) { g.DrawLine(p, cx - 8f, cy - 12f, cx + 8f, cy - 12f); g.DrawLine(p, cx - 5f, cy - 4f, cx + 5f, cy - 4f); }
                    Dibujo.Elipse(g, cx, cy - 26f, 4f, 4f, Tema.Alfa(c, (int)(150 + 105 * pulso)));
                    for (int i = 0; i < 2; i++)
                    {
                        float k = ((t * 0.9f + i * 0.5f) % 1f);
                        float r = 6f + k * 22f;
                        using (Pen p = new Pen(Tema.Alfa(c, (int)(200 * (1f - k))), 1.8f)) g.DrawArc(p, cx - r, cy - 26f - r, r * 2, r * 2, 215, 110);
                    }
                    break;
                }
            case '✦':
                {
                    Color c = Color.FromArgb(255, 220, 80);
                    float bob = (float)Math.Sin(t * 2f) * 3f;
                    GraphicsState st = g.Save();
                    g.TranslateTransform(cx, cy - 12f + bob);
                    g.RotateTransform(t * 45f);
                    PointF[] e = new PointF[8];
                    for (int i = 0; i < 8; i++)
                    {
                        float rad = i % 2 == 0 ? 17f : 5f;
                        e[i] = new PointF((float)Math.Cos(i * Math.PI / 4) * rad, (float)Math.Sin(i * Math.PI / 4) * rad);
                    }
                    using (SolidBrush b = new SolidBrush(Tema.Alfa(c, 235))) g.FillPolygon(b, e);
                    using (Pen p = new Pen(Color.White, 1.4f)) g.DrawPolygon(p, e);
                    g.Restore(st);
                    break;
                }
            case '?':
                {
                    float bob = (float)Math.Sin(t * 2.5f) * 4f;
                    Dibujo.Elipse(g, cx, cy + 12f, 10f, 4f, Color.FromArgb(70, 0, 0, 0));
                    Dibujo.TextoLuz(g, "?", Tema.Fuente(36f, true), Color.White, new RectangleF(cx - 20f, cy - 28f + bob, 40f, 44f));
                    break;
                }
            case '☢':
                {
                    Color c = Color.FromArgb(170, 255, 60);
                    using (SolidBrush b = new SolidBrush(Tema.Alfa(c, (int)(22 + 26 * pulso)))) g.FillRectangle(b, cx - 24f, cy - 24f, 48f, 48f);
                    using (Pen p = new Pen(Tema.Alfa(c, (int)(90 + 100 * pulso)), 1.6f)) g.DrawRectangle(p, cx - 22f, cy - 22f, 44f, 44f);
                    GraphicsState st = g.Save();
                    g.TranslateTransform(cx, cy);
                    g.RotateTransform(t * 40f);
                    using (SolidBrush b = new SolidBrush(Tema.Alfa(c, 210)))
                        for (int i = 0; i < 3; i++) g.FillPie(b, -13, -13, 26, 26, i * 120 + 15, 60);
                    g.Restore(st);
                    Dibujo.Elipse(g, cx, cy, 3.5f, 3.5f, Color.FromArgb(255, 20, 40, 10));
                    break;
                }
            case '▓':
                {
                    Random r = new Random((int)(cx * 7 + cy * 13));
                    Dibujo.Elipse(g, cx, cy + 16f, 22f, 7f, Color.FromArgb(70, 0, 0, 0));
                    for (int i = 0; i < 4; i++)
                    {
                        float bx = cx - 22f + i * 12f;
                        float alto = 14f + r.Next(0, 18);
                        RectangleF blq = new RectangleF(bx, cy + 14f - alto, 11f, alto);
                        using (LinearGradientBrush b = new LinearGradientBrush(blq, Tema.Aclarar(pal.Montana, 36), Tema.Oscurecer(pal.Montana, 22), 90f)) g.FillRectangle(b, blq);
                        using (Pen p = new Pen(Tema.Alfa(Color.Black, 120), 1f)) g.DrawRectangle(p, blq.X, blq.Y, blq.Width, blq.Height);
                        Dibujo.Linea(g, bx + 2f, blq.Y + 5f, bx + 8f, blq.Y + 9f, Tema.Alfa(Color.Black, 110), 1f);
                    }
                    Dibujo.Elipse(g, cx + 8f, cy + 2f, 2f, 2f, Tema.Alfa(pal.Acento, (int)(90 + 100 * pulso)));
                    break;
                }
        }
    }

    // ===================================================================== entidades
    private static void DibujarObjetoSuelo(Graphics g, ObjetoSuelo s, float t)
    {
        float bob = (float)Math.Sin(t * 3f + s.X) * 3f;
        Color c = Dibujo.ColorObjeto(s.Objeto.Tipo);
        Dibujo.Elipse(g, s.X, s.Y + 8f, 11f, 4f, Color.FromArgb(80, 0, 0, 0));
        Dibujo.Brillo(g, s.X, s.Y - 6f + bob, 30f, c, 0.55f);
        using (SolidBrush b = new SolidBrush(Color.FromArgb(215, 8, 16, 34))) g.FillEllipse(b, s.X - 13f, s.Y - 19f + bob, 26f, 26f);
        using (Pen p = new Pen(Tema.Alfa(c, 230), 1.8f)) g.DrawEllipse(p, s.X - 13f, s.Y - 19f + bob, 26f, 26f);
        Dibujo.Icono(g, s.Objeto.Tipo, s.X, s.Y - 6f + bob, 18f);
    }

    private static void DibujarSombraEntidad(Graphics g, float x, float y, float rx)
    {
        Dibujo.Elipse(g, x, y, rx, rx * 0.38f, Color.FromArgb(95, 0, 0, 0));
    }

    private static void DibujarJugador(Graphics g, MundoJuego w, float t)
    {
        Cadete j = w.Jugador;
        int clase = (int)j.Clase;
        if (clase < 1 || clase > 3) clase = 1;
        int dir;
        if (Math.Abs(j.DirX) > Math.Abs(j.DirY)) dir = j.DirX < 0 ? 2 : 3;
        else dir = j.DirY < 0 ? 1 : 0;
        int frame = 0;
        if (j.TiempoAtaque > 0f) frame = 5;
        else if (j.Moviendose || j.TiempoDash > 0f) frame = 1 + ((int)(j.Anim * 9f) % 4);
        Bitmap sprite = Recursos.Sprite("cad" + clase + "_" + dir + "_" + frame);
        if (sprite == null) return;

        float alfa = 1f;
        float escala = 1f;
        if (w.JugadorMuerto) { alfa = 1f - j.Muerte; escala = 1f - j.Muerte * 0.25f; }
        else if (j.Invulnerable > 0f && j.TiempoDash <= 0f) alfa = 0.45f + 0.55f * (float)Math.Abs(Math.Sin(t * 22f));
        else if (j.TiempoDash > 0f) alfa = 0.6f;

        DibujarSombraEntidad(g, j.X, j.Y + 12f, 15f * escala);
        if (j.Escudo > 0 && !w.JugadorMuerto)
        {
            float k = (float)Math.Min(1.0, j.Escudo / 50.0);
            Dibujo.Brillo(g, j.X, j.Y - 8f, 36f, Tema.Azul, 0.25f + 0.25f * k);
            using (Pen p = new Pen(Tema.Alfa(Tema.Azul, (int)(70 + 120 * k)), 2f)) g.DrawEllipse(p, j.X - 24f, j.Y - 36f, 48f, 54f);
        }
        float bob = (j.Moviendose ? 0f : (float)Math.Sin(t * 2.5f) * 0.8f);
        int w2 = (int)(Recursos.AnchoCadete * escala), h2 = (int)(Recursos.AltoCadete * escala);
        Rectangle dest = new Rectangle((int)(j.X - w2 / 2f), (int)(j.Y - h2 + 12f + bob), w2, h2);
        if (j.TiempoHerido > 0f && !w.JugadorMuerto) g.DrawImage(sprite, dest, 0, 0, sprite.Width, sprite.Height, GraphicsUnit.Pixel, Flash);
        else if (alfa < 0.99f) Dibujo.ImagenAlfa(g, sprite, dest, alfa);
        else g.DrawImage(sprite, dest);
    }

    private static void DibujarHostil(Graphics g, MundoJuego w, Hostil h, float t)
    {
        Bitmap sprite = Recursos.Sprite("h_" + h.Subtipo + "_" + ((int)(h.Anim * 5f) % 4));
        if (sprite == null) return;
        bool guardian = h.Subtipo == TipoHostil.Guardian;
        float baseTam = guardian ? 128f : 108f;
        float tam = baseTam * (guardian ? 1f : h.TamanoSprite);
        float alfa = 1f, escala = 1f;
        if (h.Estado == EstadoIA.Muriendo) { alfa = 1f - h.Muerte; escala = 1f + h.Muerte * 0.25f; }
        tam *= escala;

        DibujarSombraEntidad(g, h.X, h.Y + h.Radio * 0.7f, h.Radio * 1.25f);

        // aviso de ataque
        if (h.Estado == EstadoIA.Preparando)
        {
            float k = w.ProgresoPreparacion(h);
            Color ca = Tema.Alfa(Tema.Rojo, (int)(60 + 140 * k));
            if (h.AtacaADistancia)
            {
                using (Pen p = new Pen(Tema.Alfa(Tema.Ambar, (int)(40 + 120 * k)), 2f) { DashStyle = DashStyle.Dash })
                    g.DrawLine(p, h.X, h.Y, w.Jugador.X, w.Jugador.Y);
            }
            else
            {
                float rad = (h.AlcanceAtaque + 12f) * (guardian ? 1.2f : 1f);
                using (SolidBrush b = new SolidBrush(Tema.Alfa(Tema.Rojo, (int)(18 + 40 * k)))) g.FillEllipse(b, h.X - rad, h.Y - rad * 0.8f, rad * 2f, rad * 1.6f);
                using (Pen p = new Pen(ca, 2.5f)) g.DrawEllipse(p, h.X - rad * k, h.Y - rad * 0.8f * k, rad * 2f * k, rad * 1.6f * k);
                using (Pen p = new Pen(ca, 2f)) g.DrawEllipse(p, h.X - rad, h.Y - rad * 0.8f, rad * 2f, rad * 1.6f);
            }
        }
        // escudo del robot
        Robot rb = h as Robot;
        if (rb != null && rb.DefensaActiva && h.Estado != EstadoIA.Muriendo)
        {
            using (Pen p = new Pen(Tema.Alfa(Tema.Azul, 150), 2.5f)) g.DrawEllipse(p, h.X - h.Radio * 1.5f, h.Y - h.Radio * 2.1f, h.Radio * 3f, h.Radio * 3f);
            Dibujo.Brillo(g, h.X, h.Y - h.Radio * 0.6f, h.Radio * 2.2f, Tema.Azul, 0.18f);
        }

        float yOffset = guardian ? tam * 0.5f : tam * 0.5f + 4f;
        Rectangle dest = new Rectangle((int)(h.X - tam / 2f), (int)(h.Y - yOffset + h.Radio * 0.4f), (int)tam, (int)tam);
        bool espejo = h.DirX < -0.15f;
        if (espejo)
        {
            // dibujo reflejado horizontalmente
            Point[] pts = { new Point(dest.Right, dest.Top), new Point(dest.Left, dest.Top), new Point(dest.Right, dest.Bottom) };
            if (h.TiempoHerido > 0f) g.DrawImage(sprite, pts, new Rectangle(0, 0, sprite.Width, sprite.Height), GraphicsUnit.Pixel, Flash);
            else g.DrawImage(sprite, pts, new Rectangle(0, 0, sprite.Width, sprite.Height), GraphicsUnit.Pixel);
        }
        else
        {
            if (h.TiempoHerido > 0f) g.DrawImage(sprite, dest, 0, 0, sprite.Width, sprite.Height, GraphicsUnit.Pixel, Flash);
            else if (alfa < 0.99f) Dibujo.ImagenAlfa(g, sprite, dest, alfa);
            else g.DrawImage(sprite, dest);
        }

        if (h.Estado == EstadoIA.Muriendo) return;

        // marca de escaneo
        if (w.Escaneado == h)
        {
            float rr = h.Radio * 1.9f + (float)Math.Sin(t * 5f) * 2f;
            using (Pen p = new Pen(Tema.Alfa(Tema.Cian, 220), 2f) { DashStyle = DashStyle.Dot }) g.DrawEllipse(p, h.X - rr, h.Y - rr * 0.8f, rr * 2f, rr * 1.6f);
            if (h.PuntoDebilExpuesto)
            {
                Dibujo.Brillo(g, h.X, h.Y - 8f, 30f, Color.FromArgb(255, 220, 80), 0.8f);
                Dibujo.TextoCentrado(g, "PUNTO DÉBIL", Tema.Fuente(13f, true), Color.FromArgb(255, 220, 80), new RectangleF(h.X - 60f, h.Y - tam * 0.5f - 34f, 120f, 16f));
            }
        }

        // barra de energía
        if (h.Energia < h.EnergiaMaxima || w.Escaneado == h || guardian)
        {
            float anchoBarra = guardian ? 90f : 46f;
            RectangleF br = new RectangleF(h.X - anchoBarra / 2f, h.Y - tam * 0.5f - 6f + (guardian ? 14f : 8f), anchoBarra, 6f);
            Dibujo.Barra(g, br, (float)(h.Energia / h.EnergiaMaxima), Color.FromArgb(255, 80, 90), Color.FromArgb(255, 180, 70));
        }
    }

    // ===================================================================== efectos
    private static void DibujarEfectos(Graphics g, MundoJuego w, float t)
    {
        foreach (Tajo tj in w.Tajos)
        {
            float k = tj.Vida / tj.VidaMax;
            float ang = (float)(Math.Atan2(tj.DirY, tj.DirX) * 180.0 / Math.PI);
            float rad = 58f + (1f - k) * 14f;
            Color c = tj.Critico ? Color.FromArgb(255, 220, 80) : Color.White;
            using (Pen p = new Pen(Tema.Alfa(c, (int)(230 * k)), 9f * k + 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(p, tj.X - rad, tj.Y - rad - 6f, rad * 2f, rad * 2f, ang - 62f + (1f - k) * 50f, 70f);
            using (Pen p = new Pen(Tema.Alfa(Tema.Cian, (int)(160 * k)), 4f * k + 1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(p, tj.X - rad + 4f, tj.Y - rad - 2f, rad * 2f - 8f, rad * 2f - 8f, ang - 58f + (1f - k) * 50f, 62f);
        }

        foreach (Onda o in w.Ondas)
        {
            float k = 1f - Math.Min(1f, o.Radio / o.RadioMax);
            if (o.Danina)
            {
                using (SolidBrush b = new SolidBrush(Tema.Alfa(o.Color, (int)(30 * k)))) g.FillEllipse(b, o.X - o.Radio, o.Y - o.Radio * 0.75f, o.Radio * 2f, o.Radio * 1.5f);
                using (Pen p = new Pen(Tema.Alfa(o.Color, (int)(235 * k + 20)), 5f)) g.DrawEllipse(p, o.X - o.Radio, o.Y - o.Radio * 0.75f, o.Radio * 2f, o.Radio * 1.5f);
            }
            else
            {
                using (Pen p = new Pen(Tema.Alfa(o.Color, (int)(220 * k)), 3f)) g.DrawEllipse(p, o.X - o.Radio, o.Y - o.Radio * 0.8f, o.Radio * 2f, o.Radio * 1.6f);
            }
        }

        foreach (Proyectil p in w.Proyectiles)
        {
            Dibujo.Brillo(g, p.X, p.Y, p.Radio * 3.2f, p.Color, 0.9f);
            Dibujo.Elipse(g, p.X, p.Y, p.Radio * 0.7f, p.Radio * 0.7f, Color.White);
            using (Pen pen = new Pen(Tema.Alfa(p.Color, 150), p.Radio * 0.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(pen, p.X, p.Y, p.X - p.VX * 0.035f, p.Y - p.VY * 0.035f);
        }

        foreach (Particula p in w.Particulas.Lista)
        {
            float k = p.Vida / p.VidaMax;
            using (SolidBrush b = new SolidBrush(Tema.Alfa(p.Color, (int)(p.Color.A * k))))
                g.FillEllipse(b, p.X - p.Tam * 0.5f * (0.4f + k * 0.6f), p.Y - p.Tam * 0.5f * (0.4f + k * 0.6f), p.Tam * (0.4f + k * 0.6f), p.Tam * (0.4f + k * 0.6f));
        }

        foreach (TextoFlotante tf in w.Textos)
        {
            float k = tf.Vida / tf.VidaMax;
            float tam = 17f * tf.Escala * (k > 0.8f ? 1f + (k - 0.8f) * 2f : 1f);
            Font f = Tema.Fuente((float)Math.Round(tam), true);
            RectangleF r = new RectangleF(tf.X - 70f, tf.Y - 12f, 140f, 24f);
            Dibujo.TextoCentrado(g, tf.Texto, f, Color.FromArgb((int)(190 * Math.Min(1f, k * 2f)), 0, 0, 0), new RectangleF(r.X + 1.5f, r.Y + 1.5f, r.Width, r.Height));
            Dibujo.TextoCentrado(g, tf.Texto, f, Tema.Alfa(tf.Color, (int)(255 * Math.Min(1f, k * 2.2f))), r);
        }
    }
}

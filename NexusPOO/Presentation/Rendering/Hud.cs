using System.Drawing.Drawing2D;
using NexusPOO.Configuration;
using NexusPOO.Entities;
using NexusPOO.GameEngine;
using NexusPOO.Models;
using NexusPOO.Services;
using NexusPOO.Systems;

namespace NexusPOO.Presentation.Rendering;

public class Notificacion
{
    public string Texto;
    public Color Color;
    public float Vida = 5.2f;
    public float VidaMax = 5.2f;
    public float Entrada;   // animación de aparición 0..1
}

/// <summary>Interfaz durante la partida: barras, misión, atajos, minimapa, avisos y ficha de escaneo.</summary>
public static class Hud
{
    private static readonly Dictionary<char, SolidBrush> brochas = new Dictionary<char, SolidBrush>();

    private static string Tecla(AccionJuego a) { return ConfiguracionJuego.NombreTecla(Servicios.Config.Tecla(a)); }

    public static void Dibujar(Graphics g, MundoJuego w, List<Notificacion> notis, string consejo, float t)
    {
        Nexus n = w.Sesion;
        Cadete j = n.Cadete;
        DibujarEstado(g, n, j, t);
        DibujarMision(g, w, n);
        DibujarHabilidades(g, j);
        DibujarBarraRapida(g, n);
        DibujarMinimapa(g, w);
        DibujarObjetivoEscaneado(g, w);
        DibujarNotificaciones(g, notis);

        if (w.EnBase && !w.JugadorMuerto)
        {
            RectangleF r = new RectangleF(Tema.Ancho / 2f - 150f, 540f, 300f, 38f);
            Dibujo.Panel(g, r, Tema.Verde, 205, 8f, false);
            Dibujo.TextoCentrado(g, "[" + Tecla(AccionJuego.Interactuar) + "]  TERMINAL NEXUS", Tema.Fuente(19f, true), Tema.Verde, r);
        }
        if (!string.IsNullOrEmpty(consejo))
        {
            RectangleF r = new RectangleF(Tema.Ancho / 2f - 330f, 590f, 660f, 30f);
            Dibujo.Panel(g, r, Tema.Cian, 150, 8f, false);
            Dibujo.TextoCentrado(g, "TIP · " + consejo, Tema.Fuente(15f), Tema.Texto, r);
        }
    }

    // ----------------------------------------------------------------- estado del cadete
    private static void DibujarEstado(Graphics g, Nexus n, Cadete j, float t)
    {
        RectangleF panel = new RectangleF(16f, 14f, 396f, 128f);
        Dibujo.Panel(g, panel, Tema.Cian, 205, 12f);

        // retrato
        float cx = 62f, cy = 66f;
        Color clase = j.Clase == ClaseExplorador.Analista ? Tema.Azul : (j.Clase == ClaseExplorador.Ingeniero ? Tema.Ambar : Tema.Rojo);
        Dibujo.Brillo(g, cx, cy, 52f, clase, 0.45f);
        Dibujo.Elipse(g, cx, cy, 36f, 36f, Color.FromArgb(235, 6, 12, 28));
        Dibujo.Aro(g, cx, cy, 36f, Tema.Alfa(clase, 230), 2.5f);
        Bitmap sp = Recursos.Sprite("cad" + (int)j.Clase + "_0_0");
        if (sp != null)
        {
            GraphicsState st = g.Save();
            using (GraphicsPath clip = new GraphicsPath())
            {
                clip.AddEllipse(cx - 34f, cy - 34f, 68f, 68f);
                g.SetClip(clip, CombineMode.Replace);
            }
            g.DrawImage(sp, new RectangleF(cx - 42f, cy - 44f, 84f, 94f), new RectangleF(0, 0, sp.Width, sp.Height), GraphicsUnit.Pixel);
            g.Restore(st);
        }

        string clasePalabra = j.Clase == ClaseExplorador.Analista ? "ANALISTA" : (j.Clase == ClaseExplorador.Ingeniero ? "INGENIERO" : "VANGUARDIA");
        Dibujo.Texto(g, j.Nombre.ToUpperInvariant(), Tema.Fuente(18f, true), Tema.Texto, 112f, 20f);
        Dibujo.TextoDerecha(g, clasePalabra + " · RANGO " + j.Rango + " · NIVEL " + n.Nivel, Tema.Fuente(12f, true), Tema.TextoTenue, 402f, 24f);

        // energía (con escudo superpuesto)
        float e = (float)(j.Energia / j.EnergiaMaxima);
        Color c1 = e > 0.5f ? Tema.Verde : (e > 0.25f ? Tema.Ambar : Tema.Rojo);
        Dibujo.Barra(g, new RectangleF(112f, 44f, 290f, 20f), e, c1, Tema.Cian, "ENERGÍA  " + (int)j.Energia + " / " + (int)j.EnergiaMaxima, Tema.Fuente(13f, true));
        if (j.Escudo > 0)
        {
            Dibujo.Barra(g, new RectangleF(112f, 66f, 290f, 6f), (float)(j.Escudo / 50.0), Tema.Azul, Color.FromArgb(160, 230, 255));
            Dibujo.Texto(g, "ESCUDO " + (int)j.Escudo, Tema.Fuente(11f, true), Tema.Azul, 112f, 72f);
        }
        float s = (float)(j.Estabilidad / 100.0);
        Dibujo.Barra(g, new RectangleF(112f, 88f, 290f, 14f), s, Tema.Violeta, Color.FromArgb(240, 140, 255), "ESTABILIDAD  " + (int)j.Estabilidad, Tema.Fuente(11f, true));
        // experiencia hacia el siguiente rango
        int xpRango = j.Xp % 100;
        Dibujo.Barra(g, new RectangleF(112f, 108f, 290f, 10f), xpRango / 100f, Tema.Ambar, Color.FromArgb(255, 230, 120));
        Dibujo.Texto(g, "XP " + j.Xp + "   ·   " + xpRango + "/100 para rango " + (j.Rango + 1), Tema.Fuente(11f, true), Tema.Ambar, 112f, 120f - 1f);
        // cargas del módulo
        for (int i = 0; i < 6; i++)
        {
            float px = 20f + i * 16f, py = 120f;
            PointF[] d = { new PointF(px + 6f, py - 5f), new PointF(px + 11f, py), new PointF(px + 6f, py + 5f), new PointF(px + 1f, py) };
            using (SolidBrush b = new SolidBrush(i < j.CargasModulo ? Tema.Ambar : Color.FromArgb(70, 80, 100))) g.FillPolygon(b, d);
        }
    }

    // ----------------------------------------------------------------- misión
    private static void DibujarMision(Graphics g, MundoJuego w, Nexus n)
    {
        Mision m = n.MisionPrincipal;
        float x = Tema.Ancho - 376f, y = 14f, ancho = 360f;
        List<string> lineas = new List<string>();
        Objetivo p = m.Pendiente;
        string obj = p != null ? p.Descripcion : "¡Misión completada!";
        lineas.AddRange(Dibujo.Ajustar(g, obj, Tema.Fuente(15f), ancho - 54f));
        float alto = 62f + lineas.Count * 18f + 22f;
        RectangleF panel = new RectangleF(x, y, ancho, alto);
        Dibujo.Panel(g, panel, Tema.Violeta, 205, 12f);
        Dibujo.Texto(g, w.ZonaActual.Nombre + " · " + w.ZonaActual.Titulo, Tema.Fuente(14f, true), Tema.Cian, x + 18f, y + 10f);
        Dibujo.Texto(g, "MISIÓN · " + m.Titulo, Tema.Fuente(13f, true), Tema.Violeta, x + 18f, y + 32f);
        Dibujo.Texto(g, m.Completada ? "✔" : "▶", Tema.Fuente(15f, true), m.Completada ? Tema.Verde : Tema.Ambar, x + 18f, y + 56f);
        float yy = y + 56f;
        foreach (string l in lineas) { Dibujo.Texto(g, l, Tema.Fuente(15f), Tema.Texto, x + 40f, yy); yy += 18f; }
        Dibujo.Texto(g, "Anomalías: " + n.Anomalias + "    Entidades: " + n.Estadisticas.EntidadesDerrotadas, Tema.Fuente(12f), Tema.TextoTenue, x + 18f, y + alto - 24f);
    }

    // ----------------------------------------------------------------- habilidades
    private static void DibujarHabilidades(Graphics g, Cadete j)
    {
        float x = 26f, y = 628f;
        DibujarHabilidad(g, x, y, "ATK", Tecla(AccionJuego.Atacar), j.CooldownAtaque, 0.42f, Tema.Rojo);
        DibujarHabilidad(g, x + 68f, y, "ARC", Tecla(AccionJuego.Habilidad), j.CooldownHabilidad, 1.1f, Tema.Cian);
        DibujarHabilidad(g, x + 136f, y, "DASH", Tecla(AccionJuego.Dash), j.CooldownDash, 1.0f, Tema.Verde);
        DibujarHabilidad(g, x + 204f, y, "SCAN", Tecla(AccionJuego.Escanear), 0f, 1f, Tema.Violeta);
    }

    private static void DibujarHabilidad(Graphics g, float x, float y, string icono, string tecla, float enfriamiento, float total, Color c)
    {
        float cx = x + 28f, cy = y + 28f;
        bool listo = enfriamiento <= 0f;
        Dibujo.Elipse(g, cx, cy, 28f, 28f, Color.FromArgb(215, 6, 12, 28));
        Dibujo.Aro(g, cx, cy, 28f, Tema.Alfa(c, listo ? 230 : 90), 2.5f);
        if (!listo)
        {
            float k = Math.Min(1f, enfriamiento / total);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.FillPie(b, cx - 27f, cy - 27f, 54f, 54f, -90f, 360f * k);
        }
        Dibujo.TextoCentrado(g, icono, Tema.Fuente(13f, true), listo ? c : Tema.TextoTenue, new RectangleF(cx - 28f, cy - 12f, 56f, 20f));
        RectangleF tk = new RectangleF(cx - 18f, y + 44f, 36f, 16f);
        Dibujo.Panel(g, tk, c, 230, 4f, false);
        Dibujo.TextoCentrado(g, tecla, Tema.Fuente(11f, true), Color.White, tk);
    }

    // ----------------------------------------------------------------- barra rápida de objetos
    private static void DibujarBarraRapida(Graphics g, Nexus n)
    {
        float tam = 54f, sep = 8f;
        float total = Inventario.Capacidad * tam + (Inventario.Capacidad - 1) * sep;
        float x0 = (Tema.Ancho - total) / 2f, y = 650f;
        for (int i = 0; i < Inventario.Capacidad; i++)
        {
            RectangleF r = new RectangleF(x0 + i * (tam + sep), y, tam, tam);
            Objeto o = n.Inventario.En(i);
            Color c = o != null ? Dibujo.ColorObjeto(o.Tipo) : Tema.TextoTenue;
            Dibujo.Panel(g, r, c, 205, 7f, false);
            if (o != null)
            {
                Dibujo.Brillo(g, r.X + tam / 2f, r.Y + tam / 2f, 30f, c, 0.35f);
                Dibujo.Icono(g, o.Tipo, r.X + tam / 2f, r.Y + tam / 2f, 30f);
            }
            Dibujo.Texto(g, (i + 1).ToString(), Tema.Fuente(12f, true), o != null ? Color.White : Tema.TextoTenue, r.X + 5f, r.Y + 3f);
        }
    }

    // ----------------------------------------------------------------- minimapa
    private static SolidBrush Brocha(char ch)
    {
        SolidBrush b;
        if (brochas.TryGetValue(ch, out b)) return b;
        Color c;
        switch (ch)
        {
            case '-': c = Color.FromArgb(80, 100, 135); break;
            case '^': c = Color.FromArgb(100, 110, 140); break;
            case '~': c = Color.FromArgb(34, 84, 180); break;
            case '≈': c = Color.FromArgb(50, 120, 205); break;
            case '#': c = Color.FromArgb(34, 120, 96); break;
            case 'X': c = Color.FromArgb(150, 200, 255); break;
            case '▓': c = Color.FromArgb(120, 108, 96); break;
            case '⌂': c = Tema.Verde; break;
            case '◆': c = Tema.Cian; break;
            case '⚠': c = Tema.Violeta; break;
            case '●': c = Color.FromArgb(255, 120, 220); break;
            case '◉': c = Tema.Cian; break;
            case '◇': c = Tema.Ambar; break;
            case '✦': c = Color.FromArgb(255, 220, 80); break;
            case '?': c = Color.White; break;
            case '☢': c = Color.FromArgb(170, 255, 60); break;
            default: c = Color.FromArgb(34, 46, 70); break;
        }
        b = new SolidBrush(c);
        brochas[ch] = b;
        return b;
    }

    private static void DibujarMinimapa(Graphics g, MundoJuego w)
    {
        float cel = 5.6f;
        float ancho = Zona.Ancho * cel, alto = Zona.Alto * cel;
        RectangleF panel = new RectangleF(Tema.Ancho - ancho - 34f, Tema.Alto - alto - 30f, ancho + 20f, alto + 20f);
        Dibujo.Panel(g, panel, Tema.Cian, 215, 10f, false);
        float ox = panel.X + 10f, oy = panel.Y + 10f;
        for (int f = 0; f < Zona.Alto; f++)
            for (int c = 0; c < Zona.Ancho; c++)
            {
                char ch = w.Mapa[f, c];
                g.FillRectangle(Brocha(ch), ox + c * cel, oy + f * cel, cel + 0.4f, cel + 0.4f);
            }
        foreach (Hostil h in w.Hostiles)
        {
            if (h.Estado == EstadoIA.Muriendo) continue;
            float hx = ox + h.X / Zona.Casilla * cel, hy = oy + h.Y / Zona.Casilla * cel;
            Dibujo.Elipse(g, hx, hy, h.Subtipo == TipoHostil.Guardian ? 4f : 2.4f, h.Subtipo == TipoHostil.Guardian ? 4f : 2.4f, Tema.Rojo);
        }
        float jx = ox + w.Jugador.X / Zona.Casilla * cel, jy = oy + w.Jugador.Y / Zona.Casilla * cel;
        Dibujo.Elipse(g, jx, jy, 4f, 4f, Color.White);
        Dibujo.Aro(g, jx, jy, 6f + (float)Math.Sin(w.Tiempo * 5f), Tema.Alfa(Color.White, 150), 1.2f);
        // marco de la cámara
        using (Pen p = new Pen(Tema.Alfa(Color.White, 90), 1f))
            g.DrawRectangle(p, ox + w.Camara.X / Zona.Casilla * cel, oy + w.Camara.Y / Zona.Casilla * cel, Camara.AnchoVista / Zona.Casilla * cel, Camara.AltoVista / Zona.Casilla * cel);
    }

    // ----------------------------------------------------------------- ficha del objetivo / jefe
    private static void DibujarObjetivoEscaneado(Graphics g, MundoJuego w)
    {
        Hostil h = w.Escaneado;
        Hostil jefe = w.Guardian;
        if (h != null)
        {
            List<string> ficha = h.Ficha();
            float alto = 40f + ficha.Count * 20f;
            RectangleF r = new RectangleF(Tema.Ancho / 2f - 230f, 14f, 460f, alto);
            Dibujo.Panel(g, r, Tema.Violeta, 220, 12f);
            Dibujo.Texto(g, "ANÁLISIS NEXUS", Tema.Fuente(13f, true), Tema.Violeta, r.X + 18f, r.Y + 8f);
            float y = r.Y + 30f;
            foreach (string l in ficha) { Dibujo.Texto(g, l, Tema.Fuente(14f), Tema.Texto, r.X + 18f, y); y += 20f; }
        }
        else if (jefe != null)
        {
            RectangleF r = new RectangleF(Tema.Ancho / 2f - 260f, 14f, 520f, 54f);
            Dibujo.Panel(g, r, Tema.Rojo, 215, 10f);
            Dibujo.TextoCentrado(g, jefe.Nombre, Tema.Fuente(15f, true), Tema.Rojo, new RectangleF(r.X, r.Y + 4f, r.Width, 20f));
            Dibujo.Barra(g, new RectangleF(r.X + 20f, r.Y + 28f, r.Width - 40f, 16f), (float)(jefe.Energia / jefe.EnergiaMaxima), Color.FromArgb(255, 60, 90), Color.FromArgb(255, 170, 70));
        }
    }

    // ----------------------------------------------------------------- notificaciones
    private static void DibujarNotificaciones(Graphics g, List<Notificacion> notis)
    {
        float y = 200f;
        for (int i = 0; i < notis.Count; i++)
        {
            Notificacion n = notis[i];
            float entrada = Math.Min(1f, n.Entrada);
            float salida = Math.Min(1f, n.Vida / 0.5f);
            float k = entrada * salida;
            if (k <= 0.01f) continue;
            Font f = Tema.Fuente(14f);
            List<string> lineas = Dibujo.Ajustar(g, n.Texto, f, 318f);
            if (lineas.Count > 3) lineas = lineas.GetRange(0, 3);
            float alto = 16f + lineas.Count * 17f;
            float x = Tema.Ancho - 376f + (1f - entrada) * 120f;
            RectangleF r = new RectangleF(x, y, 360f, alto);
            Dibujo.Panel(g, r, n.Color, (int)(205 * k), 8f, false);
            Dibujo.Rect(g, new RectangleF(r.X + 2f, r.Y + 6f, 4f, alto - 12f), Tema.Alfa(n.Color, (int)(255 * k)));
            float ty = y + 8f;
            foreach (string l in lineas) { Dibujo.Texto(g, l, f, Tema.Alfa(Tema.Texto, (int)(255 * k)), r.X + 16f, ty); ty += 17f; }
            y += alto + 6f;
        }
    }
}

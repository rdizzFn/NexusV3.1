using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using NexusPOO.Models;

namespace NexusPOO.Presentation;

/// <summary>Paleta de colores, tipografías y resolución interna del juego.</summary>
public static class Tema
{
    public const int Ancho = 1280;
    public const int Alto = 720;

    public static readonly Color Fondo = Color.FromArgb(5, 9, 20);
    public static readonly Color Panel = Color.FromArgb(10, 20, 44);
    public static readonly Color Cian = Color.FromArgb(53, 224, 255);
    public static readonly Color Violeta = Color.FromArgb(182, 92, 255);
    public static readonly Color Ambar = Color.FromArgb(255, 179, 71);
    public static readonly Color Rojo = Color.FromArgb(255, 77, 94);
    public static readonly Color Verde = Color.FromArgb(77, 255, 176);
    public static readonly Color Azul = Color.FromArgb(53, 160, 255);
    public static readonly Color Texto = Color.FromArgb(222, 236, 255);
    public static readonly Color TextoTenue = Color.FromArgb(135, 156, 190);

    private static string familia;
    private static readonly Dictionary<string, Font> fuentes = new Dictionary<string, Font>();

    public static string Familia
    {
        get
        {
            if (familia != null) return familia;
            string[] candidatas = { "Bahnschrift", "Segoe UI", "Tahoma", "Arial" };
            foreach (string c in candidatas)
            {
                foreach (FontFamily f in FontFamily.Families)
                    if (f.Name == c) { familia = c; return familia; }
            }
            familia = FontFamily.GenericSansSerif.Name;
            return familia;
        }
    }

    public static Font Fuente(float tam, bool negrita = false)
    {
        string clave = tam.ToString("0.0") + (negrita ? "b" : "r");
        Font f;
        if (!fuentes.TryGetValue(clave, out f))
        {
            f = new Font(Familia, tam, negrita ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            fuentes[clave] = f;
        }
        return f;
    }

    public static Color ColorMensaje(TipoMensaje t)
    {
        switch (t)
        {
            case TipoMensaje.Exito: return Verde;
            case TipoMensaje.Aviso: return Ambar;
            case TipoMensaje.Peligro: return Rojo;
            case TipoMensaje.Mision: return Violeta;
            case TipoMensaje.Logro: return Color.FromArgb(255, 220, 80);
            default: return Cian;
        }
    }

    public static Color Mezcla(Color a, Color b, float t)
    {
        t = Math.Max(0f, Math.Min(1f, t));
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    public static Color Alfa(Color c, int a)
    {
        return Color.FromArgb(Math.Max(0, Math.Min(255, a)), c.R, c.G, c.B);
    }

    public static Color Aclarar(Color c, int cantidad)
    {
        return Color.FromArgb(c.A, Math.Min(255, c.R + cantidad), Math.Min(255, c.G + cantidad), Math.Min(255, c.B + cantidad));
    }

    public static Color Oscurecer(Color c, int cantidad)
    {
        return Color.FromArgb(c.A, Math.Max(0, c.R - cantidad), Math.Max(0, c.G - cantidad), Math.Max(0, c.B - cantidad));
    }
}

/// <summary>Funciones de dibujo reutilizables con estilo futurista.</summary>
public static class Dibujo
{
    private static readonly StringFormat formatoIzq = Crear(StringAlignment.Near, StringAlignment.Near);
    private static readonly StringFormat formatoCentro = Crear(StringAlignment.Center, StringAlignment.Center);
    private static readonly StringFormat formatoDer = Crear(StringAlignment.Far, StringAlignment.Near);
    private static readonly StringFormat formatoCentroArriba = Crear(StringAlignment.Center, StringAlignment.Near);
    private static readonly Dictionary<int, ImageAttributes> atributosAlfa = new Dictionary<int, ImageAttributes>();
    private static readonly Dictionary<int, Bitmap> brillos = new Dictionary<int, Bitmap>();

    private static StringFormat Crear(StringAlignment h, StringAlignment v)
    {
        StringFormat f = new StringFormat(StringFormat.GenericTypographic);
        f.Alignment = h;
        f.LineAlignment = v;
        f.FormatFlags |= StringFormatFlags.NoWrap;
        return f;
    }

    public static void Calidad(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.PixelOffsetMode = PixelOffsetMode.HighSpeed;
        g.CompositingQuality = CompositingQuality.HighSpeed;
        g.InterpolationMode = InterpolationMode.Bilinear;
    }

    // ----------------------------------------------------------------- texto
    public static void Texto(Graphics g, string texto, Font f, Color c, float x, float y)
    {
        using (SolidBrush b = new SolidBrush(c)) g.DrawString(texto, f, b, x, y, formatoIzq);
    }

    public static void TextoDerecha(Graphics g, string texto, Font f, Color c, float x, float y)
    {
        using (SolidBrush b = new SolidBrush(c)) g.DrawString(texto, f, b, x, y, formatoDer);
    }

    public static void TextoCentrado(Graphics g, string texto, Font f, Color c, RectangleF r)
    {
        using (SolidBrush b = new SolidBrush(c)) g.DrawString(texto, f, b, r, formatoCentro);
    }

    public static void TextoCentradoX(Graphics g, string texto, Font f, Color c, float cx, float y)
    {
        using (SolidBrush b = new SolidBrush(c)) g.DrawString(texto, f, b, cx, y, formatoCentroArriba);
    }

    public static void TextoSombra(Graphics g, string texto, Font f, Color c, float x, float y)
    {
        Texto(g, texto, f, Color.FromArgb(150, 0, 0, 0), x + 1.5f, y + 1.5f);
        Texto(g, texto, f, c, x, y);
    }

    /// <summary>Texto con aura luminosa.</summary>
    public static void TextoLuz(Graphics g, string texto, Font f, Color c, RectangleF r)
    {
        for (int i = 3; i >= 1; i--)
        {
            Color aura = Tema.Alfa(c, 26);
            TextoCentrado(g, texto, f, aura, new RectangleF(r.X - i, r.Y, r.Width, r.Height));
            TextoCentrado(g, texto, f, aura, new RectangleF(r.X + i, r.Y, r.Width, r.Height));
            TextoCentrado(g, texto, f, aura, new RectangleF(r.X, r.Y - i, r.Width, r.Height));
            TextoCentrado(g, texto, f, aura, new RectangleF(r.X, r.Y + i, r.Width, r.Height));
        }
        TextoCentrado(g, texto, f, c, r);
    }

    /// <summary>Texto que se ajusta en varias líneas dentro de un ancho. Devuelve la altura usada.</summary>
    public static float Parrafo(Graphics g, string texto, Font f, Color c, float x, float y, float ancho, float interlineado = 1.25f)
    {
        float alto = f.Size * interlineado;
        float cy = y;
        foreach (string linea in Ajustar(g, texto, f, ancho))
        {
            Texto(g, linea, f, c, x, cy);
            cy += alto;
        }
        return cy - y;
    }

    public static List<string> Ajustar(Graphics g, string texto, Font f, float ancho)
    {
        List<string> lineas = new List<string>();
        foreach (string parrafo in (texto ?? "").Split('\n'))
        {
            if (parrafo.Length == 0) { lineas.Add(""); continue; }
            string actual = "";
            foreach (string palabra in parrafo.Split(' '))
            {
                string prueba = actual.Length == 0 ? palabra : actual + " " + palabra;
                if (actual.Length > 0 && g.MeasureString(prueba, f, 9999, formatoIzq).Width > ancho)
                {
                    lineas.Add(actual);
                    actual = palabra;
                }
                else actual = prueba;
            }
            lineas.Add(actual);
        }
        return lineas;
    }

    public static float Medir(Graphics g, string texto, Font f)
    {
        return g.MeasureString(texto, f, 9999, formatoIzq).Width;
    }

    // ----------------------------------------------------------------- formas
    public static GraphicsPath Chaflan(RectangleF r, float corte)
    {
        GraphicsPath p = new GraphicsPath();
        p.AddPolygon(new PointF[]
        {
            new PointF(r.Left + corte, r.Top), new PointF(r.Right - corte, r.Top), new PointF(r.Right, r.Top + corte),
            new PointF(r.Right, r.Bottom - corte), new PointF(r.Right - corte, r.Bottom), new PointF(r.Left + corte, r.Bottom),
            new PointF(r.Left, r.Bottom - corte), new PointF(r.Left, r.Top + corte)
        });
        return p;
    }

    /// <summary>Panel holográfico con esquinas cortadas, degradado y marcas en las esquinas.</summary>
    public static void Panel(Graphics g, RectangleF r, Color acento, int opacidad = 215, float corte = 12f, bool marcas = true)
    {
        using (GraphicsPath path = Chaflan(r, corte))
        {
            using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(opacidad, 14, 28, 58), Color.FromArgb(opacidad, 6, 12, 28), 90f))
                g.FillPath(b, path);
            using (Pen p = new Pen(Tema.Alfa(acento, 150), 1.5f)) g.DrawPath(p, path);
        }
        if (marcas)
        {
            using (Pen p = new Pen(acento, 2.5f))
            {
                float l = 18f;
                g.DrawLine(p, r.Left + corte, r.Top, r.Left + corte + l, r.Top);
                g.DrawLine(p, r.Right - corte, r.Bottom, r.Right - corte - l, r.Bottom);
                g.DrawLine(p, r.Left, r.Bottom - corte, r.Left, r.Bottom - corte - l);
                g.DrawLine(p, r.Right, r.Top + corte, r.Right, r.Top + corte + l);
            }
        }
    }

    public static void Barra(Graphics g, RectangleF r, float valor, Color c1, Color c2, string texto = null, Font f = null)
    {
        valor = Math.Max(0f, Math.Min(1f, valor));
        using (GraphicsPath fondo = Chaflan(r, Math.Min(5f, r.Height / 2.5f)))
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(170, 4, 8, 18))) g.FillPath(b, fondo);
            if (valor > 0.004f)
            {
                RectangleF rel = new RectangleF(r.X + 1.5f, r.Y + 1.5f, (r.Width - 3f) * valor, r.Height - 3f);
                if (rel.Width > 1f)
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(rel.X, rel.Y, Math.Max(2f, rel.Width), rel.Height), c1, c2, 0f))
                        g.FillRectangle(b, rel);
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
                        g.FillRectangle(b, rel.X, rel.Y, rel.Width, rel.Height * 0.42f);
                }
            }
            using (Pen p = new Pen(Color.FromArgb(120, 160, 200, 255), 1f)) g.DrawPath(p, fondo);
        }
        if (texto != null && f != null) TextoCentrado(g, texto, f, Color.White, r);
    }

    public static void Linea(Graphics g, float x1, float y1, float x2, float y2, Color c, float grosor = 1f)
    {
        using (Pen p = new Pen(c, grosor)) g.DrawLine(p, x1, y1, x2, y2);
    }

    public static void Rect(Graphics g, RectangleF r, Color c)
    {
        using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, r);
    }

    public static void Elipse(Graphics g, float cx, float cy, float rx, float ry, Color c)
    {
        using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, cx - rx, cy - ry, rx * 2, ry * 2);
    }

    public static void Aro(Graphics g, float cx, float cy, float r, Color c, float grosor = 2f)
    {
        using (Pen p = new Pen(c, grosor)) g.DrawEllipse(p, cx - r, cy - r, r * 2, r * 2);
    }

    // ----------------------------------------------------------------- brillos
    private static ImageAttributes AtributosAlfa(float alfa)
    {
        int clave = (int)Math.Round(Math.Max(0f, Math.Min(1f, alfa)) * 12f);
        ImageAttributes a;
        if (!atributosAlfa.TryGetValue(clave, out a))
        {
            a = new ImageAttributes();
            ColorMatrix m = new ColorMatrix();
            m.Matrix33 = clave / 12f;
            a.SetColorMatrix(m, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
            atributosAlfa[clave] = a;
        }
        return a;
    }

    private static Bitmap BrilloBase(Color c)
    {
        int clave = (c.R << 16) | (c.G << 8) | c.B;
        Bitmap bmp;
        if (brillos.TryGetValue(clave, out bmp)) return bmp;
        const int T = 96;
        bmp = new Bitmap(T, T, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        using (GraphicsPath p = new GraphicsPath())
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            p.AddEllipse(0, 0, T - 1, T - 1);
            using (PathGradientBrush b = new PathGradientBrush(p))
            {
                b.CenterColor = Color.FromArgb(255, c.R, c.G, c.B);
                b.SurroundColors = new Color[] { Color.FromArgb(0, c.R, c.G, c.B) };
                b.SetBlendTriangularShape(0.02f, 1f);
                g.FillPath(b, p);
            }
        }
        brillos[clave] = bmp;
        return bmp;
    }

    /// <summary>Resplandor suave (radial) con transparencia.</summary>
    public static void Brillo(Graphics g, float cx, float cy, float radio, Color c, float alfa = 1f)
    {
        if (radio < 1f || alfa <= 0.02f) return;
        Bitmap b = BrilloBase(c);
        g.DrawImage(b, new Rectangle((int)(cx - radio), (int)(cy - radio), (int)(radio * 2), (int)(radio * 2)),
            0, 0, b.Width, b.Height, GraphicsUnit.Pixel, AtributosAlfa(alfa));
    }

    public static void ImagenAlfa(Graphics g, Image img, Rectangle destino, float alfa)
    {
        g.DrawImage(img, destino, 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, AtributosAlfa(alfa));
    }

    // ----------------------------------------------------------------- iconos de objetos
    public static Color ColorObjeto(TipoObjeto t)
    {
        switch (t)
        {
            case TipoObjeto.CelulaEnergia: return Tema.Verde;
            case TipoObjeto.Escudo: return Tema.Azul;
            case TipoObjeto.ModuloAtaque: return Tema.Ambar;
            case TipoObjeto.Analizador: return Tema.Cian;
            case TipoObjeto.NucleoResonancia: return Color.FromArgb(255, 120, 220);
            default: return Tema.Violeta;
        }
    }

    public static void Icono(Graphics g, TipoObjeto tipo, float cx, float cy, float tam)
    {
        Color c = ColorObjeto(tipo);
        float s = tam / 2f;
        using (Pen p = new Pen(c, Math.Max(2f, tam / 12f)))
        using (SolidBrush b = new SolidBrush(Tema.Alfa(c, 90)))
        using (SolidBrush bs = new SolidBrush(c))
        {
            switch (tipo)
            {
                case TipoObjeto.CelulaEnergia:
                    {
                        RectangleF r = new RectangleF(cx - s * 0.55f, cy - s * 0.8f, s * 1.1f, s * 1.6f);
                        g.FillRectangle(b, r); g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
                        g.FillRectangle(bs, cx - s * 0.25f, cy - s * 1.0f, s * 0.5f, s * 0.2f);
                        PointF[] rayo = { new PointF(cx + s * 0.1f, cy - s * 0.55f), new PointF(cx - s * 0.3f, cy + s * 0.05f), new PointF(cx, cy + s * 0.05f), new PointF(cx - s * 0.1f, cy + s * 0.55f), new PointF(cx + s * 0.3f, cy - s * 0.1f), new PointF(cx, cy - s * 0.1f) };
                        g.FillPolygon(bs, rayo);
                        break;
                    }
                case TipoObjeto.Escudo:
                    {
                        PointF[] e = { new PointF(cx - s * 0.8f, cy - s * 0.75f), new PointF(cx + s * 0.8f, cy - s * 0.75f), new PointF(cx + s * 0.8f, cy + s * 0.1f), new PointF(cx, cy + s * 0.95f), new PointF(cx - s * 0.8f, cy + s * 0.1f) };
                        g.FillPolygon(b, e); g.DrawPolygon(p, e);
                        g.DrawLine(p, cx, cy - s * 0.55f, cx, cy + s * 0.6f);
                        break;
                    }
                case TipoObjeto.ModuloAtaque:
                    {
                        RectangleF r = new RectangleF(cx - s * 0.8f, cy - s * 0.5f, s * 1.6f, s * 1.0f);
                        g.FillRectangle(b, r); g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
                        PointF[] f = { new PointF(cx - s * 0.2f, cy - s * 0.3f), new PointF(cx + s * 0.4f, cy), new PointF(cx - s * 0.2f, cy + s * 0.3f) };
                        g.FillPolygon(bs, f);
                        g.DrawLine(p, cx - s * 1.0f, cy, cx - s * 0.8f, cy);
                        g.DrawLine(p, cx + s * 0.8f, cy, cx + s * 1.0f, cy);
                        break;
                    }
                case TipoObjeto.Analizador:
                    {
                        g.DrawEllipse(p, cx - s * 0.75f, cy - s * 0.75f, s * 1.5f, s * 1.5f);
                        g.FillEllipse(b, cx - s * 0.75f, cy - s * 0.75f, s * 1.5f, s * 1.5f);
                        g.FillEllipse(bs, cx - s * 0.22f, cy - s * 0.22f, s * 0.44f, s * 0.44f);
                        g.DrawLine(p, cx - s * 1.0f, cy, cx - s * 0.5f, cy);
                        g.DrawLine(p, cx + s * 0.5f, cy, cx + s * 1.0f, cy);
                        g.DrawLine(p, cx, cy - s * 1.0f, cx, cy - s * 0.5f);
                        g.DrawLine(p, cx, cy + s * 0.5f, cx, cy + s * 1.0f);
                        break;
                    }
                case TipoObjeto.NucleoResonancia:
                    {
                        PointF[] d = { new PointF(cx, cy - s * 0.95f), new PointF(cx + s * 0.7f, cy), new PointF(cx, cy + s * 0.95f), new PointF(cx - s * 0.7f, cy) };
                        g.FillPolygon(b, d); g.DrawPolygon(p, d);
                        g.FillEllipse(bs, cx - s * 0.2f, cy - s * 0.2f, s * 0.4f, s * 0.4f);
                        break;
                    }
                default:
                    {
                        RectangleF r = new RectangleF(cx - s * 0.7f, cy - s * 0.7f, s * 1.4f, s * 1.4f);
                        g.FillRectangle(b, r); g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
                        Rectangle q = new Rectangle((int)(cx - s * 0.2f), (int)(cy - s * 0.2f), (int)(s * 0.4f), (int)(s * 0.4f));
                        g.FillRectangle(bs, q);
                        g.DrawLine(p, cx - s * 0.7f, cy - s * 0.7f, cx + s * 0.7f, cy + s * 0.7f);
                        break;
                    }
            }
        }
    }
}

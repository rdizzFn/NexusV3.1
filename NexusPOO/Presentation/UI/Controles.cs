using System.Drawing.Drawing2D;
using NexusPOO.Configuration;
using NexusPOO.Services;

namespace NexusPOO.Presentation.UI;

/// <summary>Base de los controles dibujados a mano (nada de formularios grises).</summary>
public abstract class ElementoUI
{
    public RectangleF Rect;
    public bool Habilitado = true;
    public bool Visible = true;
    public bool Hover;
    public bool Enfocado;
    protected float brillo;     // 0..1 animado
    protected float pulsado;

    public virtual bool Enfocable { get { return Visible && Habilitado; } }

    public virtual void Actualizar(float dt)
    {
        float objetivo = (Hover || Enfocado) && Habilitado ? 1f : 0f;
        brillo += (objetivo - brillo) * Math.Min(1f, dt * 14f);
        pulsado = Math.Max(0f, pulsado - dt * 5f);
    }

    public bool Contiene(float x, float y) { return Visible && Rect.Contains(x, y); }

    public abstract void Dibujar(Graphics g, float t);
    public virtual void Activar() { }
    public virtual void Izquierda() { }
    public virtual void Derecha() { }
    public virtual bool MouseAbajo(float x, float y) { return false; }
    public virtual void MouseMover(float x, float y) { }
    public virtual void MouseArriba(float x, float y) { }
    public virtual bool Caracter(char c) { return false; }
    public virtual bool TeclaAbajo(Keys k) { return false; }
}

public enum EstiloBoton { Normal, Principal, Peligro }

public class Boton : ElementoUI
{
    public string Texto;
    public string Subtexto;
    public EstiloBoton Estilo = EstiloBoton.Normal;
    public Action AlClick;
    public string Sonido = "click";
    private bool presionado;

    public Boton(string texto, Action alClick, EstiloBoton estilo = EstiloBoton.Normal)
    {
        Texto = texto; AlClick = alClick; Estilo = estilo;
    }

    public override void Activar()
    {
        if (!Habilitado) return;
        pulsado = 1f;
        Servicios.Sfx(Sonido);
        if (AlClick != null) AlClick();
    }

    public override bool MouseAbajo(float x, float y)
    {
        if (!Habilitado || !Contiene(x, y)) return false;
        presionado = true;
        return true;
    }

    public override void MouseArriba(float x, float y)
    {
        bool dentro = Contiene(x, y);
        if (presionado && dentro) Activar();
        presionado = false;
    }

    public override void Dibujar(Graphics g, float t)
    {
        Color acento = Estilo == EstiloBoton.Peligro ? Tema.Rojo : (Estilo == EstiloBoton.Principal ? Tema.Verde : Tema.Cian);
        if (!Habilitado) acento = Tema.TextoTenue;
        RectangleF r = Rect;
        float desplaza = brillo * 6f;
        r.X += desplaza * 0.5f;
        r.Width += desplaza * 0.5f;
        if (pulsado > 0f) { r.Inflate(-2f * pulsado, -2f * pulsado); }

        using (GraphicsPath path = Dibujo.Chaflan(r, 10f))
        {
            Color c1 = Tema.Mezcla(Color.FromArgb(215, 12, 24, 50), Tema.Alfa(acento, 120), brillo * 0.55f);
            Color c2 = Tema.Mezcla(Color.FromArgb(215, 6, 12, 28), Tema.Alfa(acento, 60), brillo * 0.45f);
            using (LinearGradientBrush b = new LinearGradientBrush(r, c1, c2, 0f)) g.FillPath(b, path);
            using (Pen p = new Pen(Tema.Alfa(acento, (int)(110 + 145 * brillo)), 1.6f + brillo)) g.DrawPath(p, path);
        }
        if (brillo > 0.05f)
        {
            Dibujo.Brillo(g, r.Left + 10f, r.Top + r.Height / 2f, r.Height * 1.1f, acento, 0.35f * brillo);
            // marcador lateral
            using (SolidBrush b = new SolidBrush(Tema.Alfa(acento, (int)(255 * brillo))))
                g.FillRectangle(b, r.Left - 8f * brillo, r.Top + 8f, 4f, r.Height - 16f);
        }
        Color texto = Habilitado ? Color.FromArgb(255, Tema.Mezcla(Tema.Texto, Color.White, brillo)) : Tema.TextoTenue;
        if (string.IsNullOrEmpty(Subtexto))
            Dibujo.TextoCentrado(g, Texto, Tema.Fuente(22f, true), texto, r);
        else
        {
            Dibujo.TextoCentrado(g, Texto, Tema.Fuente(21f, true), texto, new RectangleF(r.X, r.Y + 2f, r.Width, r.Height * 0.62f));
            Dibujo.TextoCentrado(g, Subtexto, Tema.Fuente(14f), Tema.TextoTenue, new RectangleF(r.X, r.Y + r.Height * 0.52f, r.Width, r.Height * 0.4f));
        }
    }
}

public class Deslizador : ElementoUI
{
    public string Etiqueta;
    public int Minimo, Maximo, Valor;
    public Action<int> AlCambiar;
    private bool arrastrando;
    private RectangleF pista;

    public Deslizador(string etiqueta, int min, int max, int valor, Action<int> alCambiar)
    {
        Etiqueta = etiqueta; Minimo = min; Maximo = max; Valor = valor; AlCambiar = alCambiar;
    }

    private void Fijar(int v)
    {
        v = Math.Max(Minimo, Math.Min(Maximo, v));
        if (v == Valor) return;
        Valor = v;
        if (AlCambiar != null) AlCambiar(Valor);
    }

    public override void Izquierda() { Fijar(Valor - 5); Servicios.Sfx("hover"); }
    public override void Derecha() { Fijar(Valor + 5); Servicios.Sfx("hover"); }

    private void DesdeMouse(float x)
    {
        float k = (x - pista.Left) / Math.Max(1f, pista.Width);
        Fijar(Minimo + (int)Math.Round(k * (Maximo - Minimo) / 5f) * 5);
    }

    public override bool MouseAbajo(float x, float y)
    {
        if (!Habilitado || !Contiene(x, y)) return false;
        arrastrando = true;
        DesdeMouse(x);
        return true;
    }

    public override void MouseMover(float x, float y) { if (arrastrando) DesdeMouse(x); }
    public override void MouseArriba(float x, float y) { if (arrastrando) { arrastrando = false; Servicios.Sfx("click"); } }

    public override void Dibujar(Graphics g, float t)
    {
        RectangleF r = Rect;
        Color acento = Tema.Cian;
        using (GraphicsPath path = Dibujo.Chaflan(r, 8f))
        {
            using (SolidBrush b = new SolidBrush(Tema.Mezcla(Color.FromArgb(190, 10, 20, 44), Tema.Alfa(acento, 70), brillo * 0.5f))) g.FillPath(b, path);
            using (Pen p = new Pen(Tema.Alfa(acento, (int)(90 + 160 * brillo)), 1.4f)) g.DrawPath(p, path);
        }
        Dibujo.Texto(g, Etiqueta, Tema.Fuente(19f, true), Tema.Texto, r.Left + 18f, r.Top + r.Height / 2f - 11f);
        pista = new RectangleF(r.Left + r.Width * 0.44f, r.Top + r.Height / 2f - 5f, r.Width * 0.42f, 10f);
        float k = (Valor - Minimo) / (float)Math.Max(1, Maximo - Minimo);
        Dibujo.Barra(g, pista, k, Tema.Alfa(acento, 200), Tema.Violeta);
        float px = pista.Left + pista.Width * k;
        Dibujo.Brillo(g, px, pista.Top + 5f, 15f, acento, 0.7f);
        Dibujo.Elipse(g, px, pista.Top + 5f, 7f, 7f, Color.White);
        Dibujo.TextoDerecha(g, Valor + "%", Tema.Fuente(19f, true), acento, r.Right - 16f, r.Top + r.Height / 2f - 11f);
    }
}

public class Interruptor : ElementoUI
{
    public string Etiqueta;
    public bool Valor;
    public Action<bool> AlCambiar;
    private float anim;

    public Interruptor(string etiqueta, bool valor, Action<bool> alCambiar)
    {
        Etiqueta = etiqueta; Valor = valor; AlCambiar = alCambiar; anim = valor ? 1f : 0f;
    }

    public override void Activar()
    {
        if (!Habilitado) return;
        Valor = !Valor;
        Servicios.Sfx("click");
        if (AlCambiar != null) AlCambiar(Valor);
    }

    public override void Izquierda() { if (Valor) Activar(); }
    public override void Derecha() { if (!Valor) Activar(); }

    public override bool MouseAbajo(float x, float y)
    {
        if (!Habilitado || !Contiene(x, y)) return false;
        Activar();
        return true;
    }

    public override void Actualizar(float dt)
    {
        base.Actualizar(dt);
        float objetivo = Valor ? 1f : 0f;
        anim += (objetivo - anim) * Math.Min(1f, dt * 14f);
    }

    public override void Dibujar(Graphics g, float t)
    {
        RectangleF r = Rect;
        Color acento = Tema.Cian;
        using (GraphicsPath path = Dibujo.Chaflan(r, 8f))
        {
            using (SolidBrush b = new SolidBrush(Tema.Mezcla(Color.FromArgb(190, 10, 20, 44), Tema.Alfa(acento, 70), brillo * 0.5f))) g.FillPath(b, path);
            using (Pen p = new Pen(Tema.Alfa(acento, (int)(90 + 160 * brillo)), 1.4f)) g.DrawPath(p, path);
        }
        Dibujo.Texto(g, Etiqueta, Tema.Fuente(19f, true), Tema.Texto, r.Left + 18f, r.Top + r.Height / 2f - 11f);
        RectangleF sw = new RectangleF(r.Right - 86f, r.Top + r.Height / 2f - 13f, 62f, 26f);
        using (GraphicsPath p = Dibujo.Chaflan(sw, 8f))
        {
            using (SolidBrush b = new SolidBrush(Tema.Mezcla(Color.FromArgb(200, 20, 30, 50), Tema.Alfa(Tema.Verde, 180), anim))) g.FillPath(b, p);
            using (Pen pn = new Pen(Tema.Mezcla(Tema.TextoTenue, Tema.Verde, anim), 1.6f)) g.DrawPath(pn, p);
        }
        Dibujo.Elipse(g, sw.Left + 14f + anim * 34f, sw.Top + 13f, 8f, 8f, Color.White);
        Dibujo.Texto(g, Valor ? "SÍ" : "NO", Tema.Fuente(14f, true), Valor ? Tema.Verde : Tema.TextoTenue, sw.Left - 36f, sw.Top + 5f);
    }
}

public class Selector : ElementoUI
{
    public string Etiqueta;
    public string[] Opciones;
    public int Indice;
    public Action<int> AlCambiar;

    public Selector(string etiqueta, string[] opciones, int indice, Action<int> alCambiar)
    {
        Etiqueta = etiqueta; Opciones = opciones; Indice = indice; AlCambiar = alCambiar;
    }

    private void Mover(int d)
    {
        if (Opciones.Length == 0) return;
        Indice = (Indice + d + Opciones.Length) % Opciones.Length;
        Servicios.Sfx("hover");
        if (AlCambiar != null) AlCambiar(Indice);
    }

    public override void Izquierda() { Mover(-1); }
    public override void Derecha() { Mover(1); }
    public override void Activar() { Mover(1); }

    public override bool MouseAbajo(float x, float y)
    {
        if (!Habilitado || !Contiene(x, y)) return false;
        if (x < Rect.Left + Rect.Width * 0.62f) Mover(-1); else Mover(1);
        return true;
    }

    public override void Dibujar(Graphics g, float t)
    {
        RectangleF r = Rect;
        Color acento = Tema.Cian;
        using (GraphicsPath path = Dibujo.Chaflan(r, 8f))
        {
            using (SolidBrush b = new SolidBrush(Tema.Mezcla(Color.FromArgb(190, 10, 20, 44), Tema.Alfa(acento, 70), brillo * 0.5f))) g.FillPath(b, path);
            using (Pen p = new Pen(Tema.Alfa(acento, (int)(90 + 160 * brillo)), 1.4f)) g.DrawPath(p, path);
        }
        Dibujo.Texto(g, Etiqueta, Tema.Fuente(19f, true), Tema.Texto, r.Left + 18f, r.Top + r.Height / 2f - 11f);
        string txt = Opciones.Length > 0 ? Opciones[Math.Max(0, Math.Min(Opciones.Length - 1, Indice))] : "";
        RectangleF zona = new RectangleF(r.Left + r.Width * 0.5f, r.Top, r.Width * 0.5f - 12f, r.Height);
        Dibujo.TextoCentrado(g, txt, Tema.Fuente(19f, true), acento, zona);
        Dibujo.TextoCentrado(g, "◀", Tema.Fuente(17f, true), Tema.Alfa(acento, 200), new RectangleF(zona.Left, zona.Top, 28f, zona.Height));
        Dibujo.TextoCentrado(g, "▶", Tema.Fuente(17f, true), Tema.Alfa(acento, 200), new RectangleF(zona.Right - 28f, zona.Top, 28f, zona.Height));
    }
}

public class CampoTexto : ElementoUI
{
    public string Etiqueta;
    public string Valor = "";
    public int MaximoCaracteres = 20;
    public Func<char, bool> Filtro;
    public string Sugerencia = "";
    public bool Activo;
    public Action AlEnter;

    public CampoTexto(string etiqueta, int max, Func<char, bool> filtro = null)
    {
        Etiqueta = etiqueta; MaximoCaracteres = max; Filtro = filtro;
    }

    public override bool MouseAbajo(float x, float y)
    {
        if (!Habilitado) return false;
        Activo = Contiene(x, y);
        return Activo;
    }

    public override bool Caracter(char c)
    {
        if (!Enfocado || !Habilitado) return false;
        if (char.IsControl(c)) return false;
        if (Valor.Length >= MaximoCaracteres) return true;
        if (Filtro != null && !Filtro(c)) return true;
        Valor += c;
        return true;
    }

    public override bool TeclaAbajo(Keys k)
    {
        if (!Enfocado) return false;
        if (k == Keys.Back) { if (Valor.Length > 0) Valor = Valor.Substring(0, Valor.Length - 1); return true; }
        if (k == Keys.Return) { if (AlEnter != null) AlEnter(); return true; }
        return false;
    }

    public override void Dibujar(Graphics g, float t)
    {
        RectangleF r = Rect;
        Color acento = Enfocado ? Tema.Cian : Tema.Azul;
        Dibujo.Texto(g, Etiqueta, Tema.Fuente(15f, true), Tema.TextoTenue, r.Left + 4f, r.Top - 20f);
        using (GraphicsPath path = Dibujo.Chaflan(r, 8f))
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(200, 4, 10, 24))) g.FillPath(b, path);
            using (Pen p = new Pen(Tema.Alfa(acento, Enfocado ? 255 : 130), Enfocado ? 2f : 1.4f)) g.DrawPath(p, path);
        }
        string txt = Valor;
        bool cursor = Enfocado && ((int)(t * 2f) % 2 == 0);
        if (txt.Length == 0 && !Enfocado) Dibujo.Texto(g, Sugerencia, Tema.Fuente(19f), Tema.TextoTenue, r.Left + 16f, r.Top + r.Height / 2f - 11f);
        else Dibujo.Texto(g, txt + (cursor ? "│" : ""), Tema.Fuente(20f, true), Tema.Texto, r.Left + 16f, r.Top + r.Height / 2f - 12f);
    }
}

/// <summary>Botón que muestra una acción y su tecla; al pulsarlo captura la siguiente tecla.</summary>
public class BotonTecla : ElementoUI
{
    public AccionJuego Accion;
    public bool Capturando;
    public Action AlCambiar;

    public BotonTecla(AccionJuego accion, Action alCambiar)
    {
        Accion = accion; AlCambiar = alCambiar;
    }

    public override void Activar() { Capturando = true; Servicios.Sfx("click"); }

    public override bool MouseAbajo(float x, float y)
    {
        if (!Habilitado || !Contiene(x, y)) return false;
        Activar();
        return true;
    }

    public override bool TeclaAbajo(Keys k)
    {
        if (!Capturando) return false;
        Capturando = false;
        if (k == Keys.Escape) return true;
        // evita duplicados: si la tecla ya está en otra acción, la intercambia
        ConfiguracionJuego c = Servicios.Config.Clonar();
        AccionJuego? otra = null;
        foreach (AccionJuego a in Enum.GetValues(typeof(AccionJuego)))
            if (a != Accion && c.Tecla(a) == k) otra = a;
        if (otra.HasValue) c.Asignar(otra.Value, c.Tecla(Accion));
        c.Asignar(Accion, k);
        Servicios.GuardarConfiguracion(c);
        Servicios.Sfx("guardar");
        if (AlCambiar != null) AlCambiar();
        return true;
    }

    public override void Dibujar(Graphics g, float t)
    {
        RectangleF r = Rect;
        Color acento = Capturando ? Tema.Ambar : Tema.Cian;
        using (GraphicsPath path = Dibujo.Chaflan(r, 7f))
        {
            using (SolidBrush b = new SolidBrush(Tema.Mezcla(Color.FromArgb(190, 10, 20, 44), Tema.Alfa(acento, 70), brillo * 0.5f))) g.FillPath(b, path);
            using (Pen p = new Pen(Tema.Alfa(acento, (int)(100 + 150 * brillo)), 1.4f)) g.DrawPath(p, path);
        }
        Dibujo.Texto(g, ConfiguracionJuego.NombreAccion(Accion), Tema.Fuente(17f, true), Tema.Texto, r.Left + 14f, r.Top + r.Height / 2f - 10f);
        string tecla = Capturando ? "PULSA UNA TECLA..." : ConfiguracionJuego.NombreTecla(Servicios.Config.Tecla(Accion));
        Dibujo.TextoDerecha(g, tecla, Tema.Fuente(17f, true), acento, r.Right - 14f, r.Top + r.Height / 2f - 10f);
    }
}

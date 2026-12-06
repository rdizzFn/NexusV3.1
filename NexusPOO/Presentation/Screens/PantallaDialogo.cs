using System.Drawing.Drawing2D;
using NexusPOO.GameEngine;
using NexusPOO.Presentation.UI;
using NexusPOO.Services;

namespace NexusPOO.Presentation.Screens;

/// <summary>Ventana modal del juego: mensajes, confirmaciones y elecciones. Pausa lo que haya debajo.</summary>
public class PantallaDialogo : PantallaMenu
{
    private readonly string titulo;
    private readonly List<string> lineas;
    private readonly string[] opciones;
    private readonly Action<int> alResponder;
    private readonly Color acento;
    private readonly string tipo;
    private readonly bool cancelable;
    private float aparicion;
    private bool preparado;
    private RectangleF panel;
    private List<string> lineasAjustadas;
    private bool cerrando;

    public override bool EsOverlay { get { return true; } }

    public PantallaDialogo(string titulo, List<string> lineas, string[] opciones, Action<int> alResponder, Color acento, string tipo = "info", bool cancelable = false)
    {
        this.titulo = titulo;
        this.lineas = lineas ?? new List<string>();
        this.opciones = (opciones != null && opciones.Length > 0) ? opciones : new string[] { "CONTINUAR" };
        this.alResponder = alResponder;
        this.acento = acento;
        this.tipo = tipo;
        this.cancelable = cancelable;
        ConFondo = false;
        Titulo = "";
    }

    public static void Mostrar(SolicitudDialogo s)
    {
        Servicios.Sfx("abrir");
        Servicios.Pantallas.Apilar(new PantallaDialogo(s.Titulo, s.Lineas, s.Opciones, s.AlResponder, s.Acento, s.Tipo, false));
    }

    public static void Aviso(string titulo, string texto, Action alCerrar = null, bool error = false)
    {
        Servicios.Sfx(error ? "error" : "abrir");
        List<string> l = new List<string>(texto.Split('\n'));
        Servicios.Pantallas.Apilar(new PantallaDialogo(titulo, l, new string[] { "ACEPTAR" },
            delegate (int i) { if (alCerrar != null) alCerrar(); }, error ? Tema.Rojo : Tema.Cian, error ? "peligro" : "info", true));
    }

    public static void Confirmar(string titulo, string texto, string si, string no, Action alAceptar, Action alRechazar = null)
    {
        Servicios.Sfx("abrir");
        List<string> l = new List<string>(texto.Split('\n'));
        Servicios.Pantallas.Apilar(new PantallaDialogo(titulo, l, new string[] { si, no },
            delegate (int i) { if (i == 0) { if (alAceptar != null) alAceptar(); } else { if (alRechazar != null) alRechazar(); } },
            Tema.Ambar, "aviso", true));
    }

    public static void Elegir(string titulo, string texto, string[] opciones, Action<int> alElegir)
    {
        Servicios.Sfx("abrir");
        List<string> l = new List<string>(texto.Split('\n'));
        Servicios.Pantallas.Apilar(new PantallaDialogo(titulo, l, opciones, alElegir, Tema.Ambar, "aviso", true));
    }

    public override void AlEntrar()
    {
        for (int i = 0; i < opciones.Length; i++)
        {
            int indice = i;
            Boton b = new Boton(opciones[i], delegate { Responder(indice); },
                i == 0 && opciones.Length > 1 && tipo != "aviso" ? EstiloBoton.Normal : EstiloBoton.Normal);
            b.Sonido = "click";
            Agregar(b);
        }
        base.AlEntrar();
    }

    private void Responder(int indice)
    {
        if (cerrando) return;
        cerrando = true;
        Gestor.Cerrar(this);
        if (alResponder != null) alResponder(indice);
    }

    protected override void AlCancelar()
    {
        if (cancelable) Responder(opciones.Length - 1);
    }

    public override void TeclaAbajo(Keys k)
    {
        if (k == Keys.Left) { MoverFoco(-1); return; }
        if (k == Keys.Right) { MoverFoco(1); return; }
        base.TeclaAbajo(k);
    }

    public override void Actualizar(float dt)
    {
        base.Actualizar(dt);
        aparicion = Math.Min(1f, aparicion + dt * 6f);
    }

    private void Preparar(Graphics g)
    {
        lineasAjustadas = new List<string>();
        foreach (string l in lineas) lineasAjustadas.AddRange(Dibujo.Ajustar(g, l, Tema.Fuente(18f), 560f));
        float alto = 110f + lineasAjustadas.Count * 25f + 90f;
        alto = Math.Max(220f, Math.Min(560f, alto));
        float ancho = 660f;
        panel = new RectangleF((Tema.Ancho - ancho) / 2f, (Tema.Alto - alto) / 2f, ancho, alto);
        float bw = Math.Min(230f, (ancho - 60f - (opciones.Length - 1) * 16f) / opciones.Length);
        float total = bw * opciones.Length + 16f * (opciones.Length - 1);
        float x = panel.X + (ancho - total) / 2f;
        for (int i = 0; i < Elementos.Count; i++)
            Elementos[i].Rect = new RectangleF(x + i * (bw + 16f), panel.Bottom - 74f, bw, 50f);
        preparado = true;
    }

    public override void Dibujar(Graphics g)
    {
        if (!preparado) Preparar(g);
        using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(170 * aparicion), 2, 5, 14))) g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);

        GraphicsState st = g.Save();
        float k = 0.92f + 0.08f * aparicion;
        g.TranslateTransform(Tema.Ancho / 2f, Tema.Alto / 2f);
        g.ScaleTransform(k, k);
        g.TranslateTransform(-Tema.Ancho / 2f, -Tema.Alto / 2f);

        Dibujo.Brillo(g, Tema.Ancho / 2f, Tema.Alto / 2f, panel.Width * 0.7f, acento, 0.12f * aparicion);
        Dibujo.Panel(g, panel, acento, 240, 16f);

        // icono
        float ix = panel.X + 56f, iy = panel.Y + 56f;
        Dibujo.Elipse(g, ix, iy, 28f, 28f, Color.FromArgb(220, 6, 12, 28));
        Dibujo.Aro(g, ix, iy, 28f, acento, 2.5f);
        string glifo = tipo == "peligro" || tipo == "guardian" ? "!" : (tipo == "aviso" || tipo == "anomalia" ? "⚠" : (tipo == "recurso" ? "◆" : "i"));
        Dibujo.TextoCentrado(g, glifo, Tema.Fuente(30f, true), acento, new RectangleF(ix - 28f, iy - 20f, 56f, 40f));

        Dibujo.TextoSombra(g, titulo, Tema.Fuente(26f, true), Tema.Texto, panel.X + 100f, panel.Y + 28f);
        Dibujo.Linea(g, panel.X + 100f, panel.Y + 66f, panel.Right - 30f, panel.Y + 66f, Tema.Alfa(acento, 140), 1.5f);

        float y = panel.Y + 86f;
        foreach (string l in lineasAjustadas)
        {
            Dibujo.Texto(g, l, Tema.Fuente(18f), l.StartsWith("»") ? Tema.Cian : Tema.Texto, panel.X + 50f, y);
            y += 25f;
        }
        foreach (ElementoUI e in Elementos) e.Dibujar(g, Reloj);
        g.Restore(st);
    }
}

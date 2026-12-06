using NexusPOO.Presentation.UI;
using NexusPOO.Services;

namespace NexusPOO.Presentation;

/// <summary>Base para pantallas formadas por controles navegables con teclado y ratón.</summary>
public abstract class PantallaMenu : Pantalla
{
    protected readonly List<ElementoUI> Elementos = new List<ElementoUI>();
    protected int Foco = -1;
    protected float Reloj;
    protected string Titulo = "";
    protected string Subtitulo = "";
    protected bool ConFondo = true;
    protected float MouseX, MouseY;

    protected virtual void AlCancelar() { }

    protected T Agregar<T>(T e) where T : ElementoUI
    {
        Elementos.Add(e);
        if (Foco < 0 && e.Enfocable) EstablecerFoco(Elementos.Count - 1, false);
        return e;
    }

    protected void LimpiarElementos()
    {
        Elementos.Clear();
        Foco = -1;
    }

    protected void EstablecerFoco(int indice, bool sonido = true)
    {
        if (indice == Foco || indice < 0 || indice >= Elementos.Count) return;
        if (Foco >= 0 && Foco < Elementos.Count) Elementos[Foco].Enfocado = false;
        Foco = indice;
        Elementos[Foco].Enfocado = true;
        if (sonido) Servicios.Sfx("hover");
    }

    protected void MoverFoco(int dir)
    {
        if (Elementos.Count == 0) return;
        int i = Foco < 0 ? (dir > 0 ? -1 : 0) : Foco;
        for (int n = 0; n < Elementos.Count; n++)
        {
            i = (i + dir + Elementos.Count) % Elementos.Count;
            if (Elementos[i].Enfocable) { EstablecerFoco(i); return; }
        }
    }

    public override void AlEntrar()
    {
        if (Foco >= 0 && Foco < Elementos.Count) Elementos[Foco].Enfocado = true;
    }

    public override void Actualizar(float dt)
    {
        Reloj += dt;
        FondoAnimado.Actualizar(dt);
        for (int i = 0; i < Elementos.Count; i++) Elementos[i].Actualizar(dt);
    }

    public override void Dibujar(Graphics g)
    {
        if (ConFondo) FondoAnimado.Dibujar(g);
        DibujarFondoPantalla(g);
        if (!string.IsNullOrEmpty(Titulo)) DibujarCabecera(g);
        foreach (ElementoUI e in Elementos) if (e.Visible) e.Dibujar(g, Reloj);
        DibujarEncima(g);
    }

    protected virtual void DibujarFondoPantalla(Graphics g) { }
    protected virtual void DibujarEncima(Graphics g) { }

    protected virtual void DibujarCabecera(Graphics g)
    {
        Dibujo.TextoSombra(g, Titulo, Tema.Fuente(46f, true), Tema.Texto, 70f, 38f);
        if (!string.IsNullOrEmpty(Subtitulo)) Dibujo.Texto(g, Subtitulo, Tema.Fuente(18f), Tema.Cian, 74f, 96f);
        Dibujo.Linea(g, 70f, 124f, 70f + 520f, 124f, Tema.Alfa(Tema.Cian, 170), 2f);
        Dibujo.Linea(g, 70f + 520f, 124f, 70f + 560f, 124f, Tema.Alfa(Tema.Cian, 50), 2f);
    }

    public override void TeclaAbajo(Keys k)
    {
        if (Foco >= 0 && Foco < Elementos.Count && Elementos[Foco].TeclaAbajo(k)) return;
        switch (k)
        {
            case Keys.Up: MoverFoco(-1); break;
            case Keys.Down:
            case Keys.Tab: MoverFoco(1); break;
            case Keys.Left: if (Foco >= 0) Elementos[Foco].Izquierda(); break;
            case Keys.Right: if (Foco >= 0) Elementos[Foco].Derecha(); break;
            case Keys.Return:
            case Keys.Space:
                if (Foco >= 0 && Foco < Elementos.Count && !(Elementos[Foco] is CampoTexto)) Elementos[Foco].Activar();
                break;
            case Keys.Escape: AlCancelar(); break;
        }
    }

    public override void Caracter(char c)
    {
        if (Foco >= 0 && Foco < Elementos.Count) Elementos[Foco].Caracter(c);
    }

    public override void MouseMover(float x, float y)
    {
        MouseX = x; MouseY = y;
        for (int i = 0; i < Elementos.Count; i++)
        {
            ElementoUI e = Elementos[i];
            bool dentro = e.Contiene(x, y) && e.Habilitado;
            if (dentro && !e.Hover && e.Enfocable) EstablecerFoco(i);
            e.Hover = dentro;
            e.MouseMover(x, y);
        }
    }

    public override void MouseAbajo(float x, float y, MouseButtons b)
    {
        if (b != MouseButtons.Left) return;
        for (int i = 0; i < Elementos.Count; i++)
        {
            ElementoUI e = Elementos[i];
            if (e.MouseAbajo(x, y))
            {
                if (e.Enfocable) EstablecerFoco(i, false);
                return;
            }
        }
    }

    public override void MouseArriba(float x, float y, MouseButtons b)
    {
        foreach (ElementoUI e in Elementos.ToArray()) e.MouseArriba(x, y);
    }
}

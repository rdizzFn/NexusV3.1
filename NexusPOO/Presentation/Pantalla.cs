using NexusPOO.Services;

namespace NexusPOO.Presentation;

/// <summary>Una pantalla del juego (menú, partida, diálogo...). Todas se dibujan en el lienzo 1280x720.</summary>
public abstract class Pantalla
{
    /// <summary>Si es true, la pantalla de debajo se sigue dibujando (pero no se actualiza).</summary>
    public virtual bool EsOverlay { get { return false; } }

    public virtual void AlEntrar() { }
    public virtual void AlSalir() { }
    /// <summary>Se llama cuando un overlay que estaba encima se cierra.</summary>
    public virtual void AlReanudar() { }

    public virtual void Actualizar(float dt) { }
    public abstract void Dibujar(Graphics g);

    public virtual void TeclaAbajo(Keys tecla) { }
    public virtual void TeclaArriba(Keys tecla) { }
    public virtual void Caracter(char c) { }
    public virtual void MouseMover(float x, float y) { }
    public virtual void MouseAbajo(float x, float y, MouseButtons boton) { }
    public virtual void MouseArriba(float x, float y, MouseButtons boton) { }
    public virtual void Rueda(int delta) { }

    protected GestorPantallas Gestor { get { return Servicios.Pantallas; } }
}

/// <summary>Pila de pantallas con transiciones animadas (fundido con barrido de escaneo).</summary>
public class GestorPantallas
{
    private enum Fase { Ninguna, Saliendo, Entrando }

    private readonly List<Pantalla> pila = new List<Pantalla>();
    private Pantalla destino;
    private Fase fase = Fase.Ninguna;
    private float tFase;
    private const float DuracionSalida = 0.22f;
    private const float DuracionEntrada = 0.30f;

    public Pantalla Tope { get { return pila.Count > 0 ? pila[pila.Count - 1] : null; } }
    public bool EnTransicion { get { return fase != Fase.Ninguna; } }
    public int Cantidad { get { return pila.Count; } }

    /// <summary>Sustituye todas las pantallas por una nueva con transición.</summary>
    public void Cambiar(Pantalla nueva)
    {
        if (pila.Count == 0) { Instalar(nueva); return; }
        destino = nueva;
        fase = Fase.Saliendo;
        tFase = 0f;
    }

    /// <summary>Sustituye todas las pantallas sin transición (para arranque).</summary>
    public void Instalar(Pantalla nueva)
    {
        foreach (Pantalla p in pila) p.AlSalir();
        pila.Clear();
        pila.Add(nueva);
        nueva.AlEntrar();
        fase = nueva == null ? Fase.Ninguna : Fase.Entrando;
        tFase = 0f;
        destino = null;
    }

    public void Apilar(Pantalla overlay)
    {
        pila.Add(overlay);
        overlay.AlEntrar();
    }

    public void Cerrar()
    {
        if (pila.Count <= 1) return;
        Pantalla p = pila[pila.Count - 1];
        pila.RemoveAt(pila.Count - 1);
        p.AlSalir();
        Tope.AlReanudar();
    }

    /// <summary>Cierra una pantalla concreta aunque no sea la superior.</summary>
    public void Cerrar(Pantalla p)
    {
        if (pila.Count <= 1 || !pila.Contains(p)) return;
        bool eraTope = Tope == p;
        pila.Remove(p);
        p.AlSalir();
        if (eraTope) Tope.AlReanudar();
    }

    public void Actualizar(float dt)
    {
        if (fase == Fase.Saliendo)
        {
            tFase += dt;
            if (tFase >= DuracionSalida)
            {
                foreach (Pantalla p in pila) p.AlSalir();
                pila.Clear();
                Pantalla n = destino;
                destino = null;
                pila.Add(n);
                n.AlEntrar();
                fase = Fase.Entrando;
                tFase = 0f;
            }
        }
        else if (fase == Fase.Entrando)
        {
            tFase += dt;
            if (tFase >= DuracionEntrada) fase = Fase.Ninguna;
        }
        Pantalla t = Tope;
        if (t != null && fase != Fase.Saliendo) t.Actualizar(dt);
    }

    public void Dibujar(Graphics g)
    {
        if (pila.Count == 0) return;
        int inicio = pila.Count - 1;
        while (inicio > 0 && pila[inicio].EsOverlay) inicio--;
        for (int i = inicio; i < pila.Count; i++) pila[i].Dibujar(g);

        if (fase == Fase.Saliendo)
        {
            float k = Math.Min(1f, tFase / DuracionSalida);
            Fundido(g, k, k);
        }
        else if (fase == Fase.Entrando)
        {
            float k = 1f - Math.Min(1f, tFase / DuracionEntrada);
            Fundido(g, k, 1f - k);
        }
    }

    private static void Fundido(Graphics g, float opacidad, float barrido)
    {
        using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(255 * opacidad), 2, 5, 14)))
            g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
        float y = barrido * Tema.Alto;
        using (Pen p = new Pen(Color.FromArgb((int)(200 * opacidad), Tema.Cian), 3f))
            g.DrawLine(p, 0, y, Tema.Ancho, y);
    }

    // ------------------------------------------------------------ entrada (bloqueada durante la transición)
    public void TeclaAbajo(Keys k) { if (!EnTransicion && Tope != null) Tope.TeclaAbajo(k); }
    public void TeclaArriba(Keys k) { if (Tope != null) Tope.TeclaArriba(k); }
    public void Caracter(char c) { if (!EnTransicion && Tope != null) Tope.Caracter(c); }
    public void MouseMover(float x, float y) { if (!EnTransicion && Tope != null) Tope.MouseMover(x, y); }
    public void MouseAbajo(float x, float y, MouseButtons b) { if (!EnTransicion && Tope != null) Tope.MouseAbajo(x, y, b); }
    public void MouseArriba(float x, float y, MouseButtons b) { if (!EnTransicion && Tope != null) Tope.MouseArriba(x, y, b); }
    public void Rueda(int d) { if (!EnTransicion && Tope != null) Tope.Rueda(d); }
}

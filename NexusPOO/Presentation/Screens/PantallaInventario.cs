using NexusPOO.Configuration;
using NexusPOO.Models;
using NexusPOO.Presentation.UI;
using NexusPOO.Services;
using NexusPOO.Systems;

namespace NexusPOO.Presentation.Screens;

/// <summary>Inventario de 8 ranuras: usar o tirar objetos.</summary>
public class PantallaInventario : PantallaMenu
{
    private readonly PantallaJuego juego;
    private int seleccion;
    private Boton btnUsar, btnTirar;
    private readonly RectangleF[] ranuras = new RectangleF[Inventario.Capacidad];

    public override bool EsOverlay { get { return true; } }

    public PantallaInventario(PantallaJuego juego)
    {
        this.juego = juego;
        ConFondo = false;
        for (int i = 0; i < ranuras.Length; i++)
            ranuras[i] = new RectangleF(110f + (i % 4) * 116f, 190f + (i / 4) * 116f, 100f, 100f);
    }

    public override void AlEntrar()
    {
        btnUsar = new Boton("USAR", Usar, EstiloBoton.Principal);
        btnUsar.Rect = new RectangleF(740f, 520f, 200f, 48f);
        btnTirar = new Boton("TIRAR", Tirar, EstiloBoton.Peligro);
        btnTirar.Rect = new RectangleF(960f, 520f, 200f, 48f);
        Boton cerrar = new Boton("CERRAR", AlCancelar);
        cerrar.Rect = new RectangleF(110f, 520f, 200f, 48f);
        Agregar(cerrar); Agregar(btnUsar); Agregar(btnTirar);
        base.AlEntrar();
        EstablecerFoco(1, false);
    }

    private Objeto Actual { get { return juego.Sesion.Inventario.En(seleccion); } }

    private void Usar()
    {
        Objeto o = Actual;
        if (o == null) return;
        juego.Mundo.UsarRanura(seleccion);
        seleccion = Math.Max(0, Math.Min(seleccion, Math.Max(0, juego.Sesion.Inventario.Cantidad - 1)));
    }

    private void Tirar()
    {
        Objeto o = Actual;
        if (o == null) return;
        if (!juego.Sesion.PuedeTirar(o))
        {
            Servicios.Sfx("error");
            juego.Notificar("El núcleo de resonancia es el objetivo de tu misión: no puedes tirarlo.", TipoMensaje.Aviso);
            return;
        }
        juego.Sesion.Inventario.Eliminar(o);
        juego.Sesion.Marcar();
        float dx = juego.Mundo.Jugador.DirX, dy = juego.Mundo.Jugador.DirY;
        juego.Mundo.SoltarObjeto(o, juego.Mundo.Jugador.X + dx * 70f, juego.Mundo.Jugador.Y + dy * 70f);
        Servicios.Sfx("cerrar");
        juego.Notificar("Has tirado " + o.Nombre + ".", TipoMensaje.Info);
        seleccion = Math.Max(0, Math.Min(seleccion, Math.Max(0, juego.Sesion.Inventario.Cantidad - 1)));
    }

    protected override void AlCancelar()
    {
        Servicios.Sfx("cerrar");
        Gestor.Cerrar(this);
    }

    public override void TeclaAbajo(Keys k)
    {
        if (k == Servicios.Config.Tecla(AccionJuego.Inventario)) { AlCancelar(); return; }
        int n = ranuras.Length;
        if (k == Keys.Left && Foco < 0) { }
        if (k == Keys.A) { seleccion = (seleccion + n - 1) % n; Servicios.Sfx("hover"); return; }
        if (k == Keys.D) { seleccion = (seleccion + 1) % n; Servicios.Sfx("hover"); return; }
        if (k == Keys.W) { seleccion = (seleccion + n - 4) % n; Servicios.Sfx("hover"); return; }
        if (k == Keys.S) { seleccion = (seleccion + 4) % n; Servicios.Sfx("hover"); return; }
        if (k == Keys.Delete) { Tirar(); return; }
        if (k == Keys.Return && Foco >= 0 && Elementos[Foco] is Boton) { base.TeclaAbajo(k); return; }
        base.TeclaAbajo(k);
    }

    public override void MouseAbajo(float x, float y, MouseButtons b)
    {
        for (int i = 0; i < ranuras.Length; i++)
            if (ranuras[i].Contains(x, y))
            {
                if (b == MouseButtons.Right && seleccion == i) { Usar(); return; }
                if (seleccion != i) Servicios.Sfx("hover");
                seleccion = i;
                return;
            }
        base.MouseAbajo(x, y, b);
    }

    public override void Dibujar(Graphics g)
    {
        using (SolidBrush b = new SolidBrush(Color.FromArgb(190, 2, 5, 14))) g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
        Dibujo.Panel(g, new RectangleF(70f, 90f, 1140f, 520f), Tema.Cian, 235, 18f);
        Dibujo.TextoSombra(g, "INVENTARIO", Tema.Fuente(34f, true), Tema.Texto, 110f, 108f);
        Dibujo.Texto(g, juego.Sesion.Inventario.Cantidad + " / " + Inventario.Capacidad + " ranuras", Tema.Fuente(16f), Tema.TextoTenue, 110f, 154f);

        Nexus_Dibujar(g);

        Objeto sel = Actual;
        RectangleF det = new RectangleF(700f, 130f, 470f, 370f);
        Dibujo.Panel(g, det, sel != null ? Dibujo.ColorObjeto(sel.Tipo) : Tema.TextoTenue, 190, 12f, false);
        if (sel != null)
        {
            Color c = Dibujo.ColorObjeto(sel.Tipo);
            Dibujo.Brillo(g, det.X + 80f, det.Y + 90f, 100f, c, 0.4f);
            Dibujo.Icono(g, sel.Tipo, det.X + 80f, det.Y + 90f, 90f);
            Dibujo.Texto(g, sel.Nombre, Tema.Fuente(24f, true), c, det.X + 160f, det.Y + 40f);
            Dibujo.Texto(g, sel.Descripcion, Tema.Fuente(17f), Tema.Texto, det.X + 160f, det.Y + 76f);
            Dibujo.Parrafo(g, EfectoLargo(sel.Tipo), Tema.Fuente(15f), Tema.TextoTenue, det.X + 24f, det.Y + 170f, det.Width - 48f);
            Dibujo.Texto(g, "Atajo en partida: tecla " + (seleccion + 1), Tema.Fuente(14f, true), Tema.Cian, det.X + 24f, det.Bottom - 34f);
        }
        else Dibujo.TextoCentrado(g, "Ranura vacía", Tema.Fuente(22f), Tema.TextoTenue, det);

        btnUsar.Habilitado = sel != null;
        btnTirar.Habilitado = sel != null;
        foreach (ElementoUI e in Elementos) e.Dibujar(g, Reloj);
        Dibujo.Texto(g, "A D W S / clic: seleccionar · Enter: usar · Supr: tirar · Esc: cerrar", Tema.Fuente(13f), Tema.TextoTenue, 110f, 580f);
    }

    private void Nexus_Dibujar(Graphics g)
    {
        for (int i = 0; i < ranuras.Length; i++)
        {
            Objeto o = juego.Sesion.Inventario.En(i);
            bool sel = i == seleccion;
            Color c = o != null ? Dibujo.ColorObjeto(o.Tipo) : Tema.TextoTenue;
            if (sel) Dibujo.Brillo(g, ranuras[i].X + 50f, ranuras[i].Y + 50f, 80f, c, 0.35f);
            Dibujo.Panel(g, ranuras[i], sel ? Color.White : c, sel ? 240 : 190, 10f, sel);
            if (o != null) Dibujo.Icono(g, o.Tipo, ranuras[i].X + 50f, ranuras[i].Y + 46f, 52f);
            Dibujo.Texto(g, (i + 1).ToString(), Tema.Fuente(13f, true), Tema.TextoTenue, ranuras[i].X + 8f, ranuras[i].Y + 5f);
            if (o != null) Dibujo.TextoCentradoX(g, o.Nombre.Length > 13 ? o.Nombre.Substring(0, 12) + "…" : o.Nombre, Tema.Fuente(10f, true), Tema.Texto, ranuras[i].X + 50f, ranuras[i].Bottom - 18f);
        }
    }

    private static string EfectoLargo(TipoObjeto t)
    {
        switch (t)
        {
            case TipoObjeto.CelulaEnergia: return "Recarga 25 puntos de energía. No se consume si tu energía ya está al máximo.";
            case TipoObjeto.Escudo: return "Activa 25 puntos de escudo (máximo 50). El escudo absorbe el daño antes que tu energía.";
            case TipoObjeto.ModuloAtaque: return "Carga 3 usos: cada golpe con carga causa +10 de daño. Máximo 6 cargas.";
            case TipoObjeto.Analizador: return "Expone el punto débil de la entidad más cercana: tu próximo ataque causa +50% de daño y anula la defensa de un robot.";
            case TipoObjeto.NucleoResonancia: return "Fuente de energía inestable y objetivo de tu misión principal. Entrégalo en el punto de extracción.";
            default: return "Tecnología desconocida: restaura 30 de energía y 15 de estabilidad.";
        }
    }
}

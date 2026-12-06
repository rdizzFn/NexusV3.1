using NexusPOO.Data;
using NexusPOO.Models;
using NexusPOO.Presentation.UI;
using NexusPOO.Services;

namespace NexusPOO.Presentation.Screens;

/// <summary>Lista de partidas guardadas en SQL Server: cargar o eliminar (con confirmación).</summary>
public class PantallaCargarPartida : PantallaMenu
{
    private const int PorPagina = 4;
    private readonly bool desdePausa;
    private List<ResumenPartida> partidas = new List<ResumenPartida>();
    private int seleccion;
    private int inicio;
    private string error = "";
    private Boton btnCargar, btnEliminar;

    public override bool EsOverlay { get { return desdePausa; } }

    public PantallaCargarPartida(bool desdePausa)
    {
        this.desdePausa = desdePausa;
        ConFondo = !desdePausa;
        Titulo = "CARGAR PARTIDA";
        Subtitulo = Servicios.Perfil != null ? "Partidas de " + Servicios.Perfil.Nombre : "";
    }

    public override void AlEntrar()
    {
        Recargar();
        btnCargar = new Boton("CARGAR", Cargar, EstiloBoton.Principal);
        btnCargar.Rect = new RectangleF(80f, 600f, 230f, 50f);
        btnEliminar = new Boton("ELIMINAR", Eliminar, EstiloBoton.Peligro);
        btnEliminar.Rect = new RectangleF(326f, 600f, 230f, 50f);
        Boton volver = new Boton("VOLVER", AlCancelar);
        volver.Rect = new RectangleF(572f, 600f, 230f, 50f);
        Agregar(btnCargar); Agregar(btnEliminar); Agregar(volver);
        ActualizarBotones();
        base.AlEntrar();
    }

    private void Recargar()
    {
        error = "";
        partidas.Clear();
        if (Servicios.Perfil == null || !Servicios.BDDisponible) { error = "No hay conexión con SQL Server o no has elegido un perfil.\n" + Servicios.EstadoBD; return; }
        try { partidas = RepositorioPartidas.Listar(Servicios.Perfil.Id); }
        catch (ErrorBaseDatos ex) { error = ex.Message; }
        seleccion = Math.Max(0, Math.Min(seleccion, partidas.Count - 1));
        Ajustar();
    }

    private void ActualizarBotones()
    {
        bool hay = partidas.Count > 0;
        if (btnCargar != null) btnCargar.Habilitado = hay;
        if (btnEliminar != null) btnEliminar.Habilitado = hay;
    }

    private void Ajustar()
    {
        if (seleccion < inicio) inicio = seleccion;
        if (seleccion >= inicio + PorPagina) inicio = seleccion - PorPagina + 1;
        inicio = Math.Max(0, inicio);
    }

    protected override void AlCancelar()
    {
        if (desdePausa) Gestor.Cerrar(this);
        else Gestor.Cambiar(new PantallaMenuPrincipal());
    }

    private void Cargar()
    {
        if (partidas.Count == 0) return;
        ResumenPartida r = partidas[seleccion];
        Action cargar = delegate { Flujo.Cargar(r.PartidaId); };
        if (desdePausa && Flujo.HayCambiosSinGuardar)
            PantallaDialogo.Confirmar("CAMBIOS SIN GUARDAR", "Si cargas otra partida perderás el progreso no guardado de la partida actual.", "CARGAR IGUALMENTE", "CANCELAR", cargar);
        else cargar();
    }

    private void Eliminar()
    {
        if (partidas.Count == 0) return;
        ResumenPartida r = partidas[seleccion];
        if (Flujo.JuegoActual != null && Flujo.JuegoActual.Sesion.PartidaId == r.PartidaId)
        {
            PantallaDialogo.Aviso("PARTIDA EN CURSO", "No puedes eliminar la partida que estás jugando.", null, true);
            return;
        }
        PantallaDialogo.Confirmar("ELIMINAR PARTIDA",
            "¿Eliminar definitivamente \"" + r.NombrePartida + "\"?\nSe borrarán su inventario, misiones y estadísticas. Esta acción no se puede deshacer.",
            "ELIMINAR", "CANCELAR", delegate
            {
                try
                {
                    RepositorioPartidas.Eliminar(r.PartidaId);
                    Servicios.Sfx("cerrar");
                    Recargar();
                    ActualizarBotones();
                }
                catch (ErrorBaseDatos ex) { PantallaDialogo.Aviso("NO SE PUDO ELIMINAR", ex.Message, null, true); }
            });
    }

    public override void TeclaAbajo(Keys k)
    {
        if (k == Keys.Up && partidas.Count > 0) { seleccion = Math.Max(0, seleccion - 1); Ajustar(); Servicios.Sfx("hover"); return; }
        if (k == Keys.Down && partidas.Count > 0) { seleccion = Math.Min(partidas.Count - 1, seleccion + 1); Ajustar(); Servicios.Sfx("hover"); return; }
        if (k == Keys.Left) { MoverFoco(-1); return; }
        if (k == Keys.Right || k == Keys.Tab) { MoverFoco(1); return; }
        base.TeclaAbajo(k);
    }

    public override void Rueda(int delta)
    {
        if (partidas.Count == 0) return;
        seleccion = Math.Max(0, Math.Min(partidas.Count - 1, seleccion + (delta < 0 ? 1 : -1)));
        Ajustar();
    }

    public override void MouseAbajo(float x, float y, MouseButtons b)
    {
        if (b == MouseButtons.Left)
            for (int i = 0; i < PorPagina && inicio + i < partidas.Count; i++)
                if (new RectangleF(80f, 150f + i * 108f, 760f, 96f).Contains(x, y)) { if (seleccion != inicio + i) Servicios.Sfx("hover"); seleccion = inicio + i; }
        base.MouseAbajo(x, y, b);
    }

    protected override void DibujarFondoPantalla(Graphics g)
    {
        if (desdePausa)
            using (SolidBrush b = new SolidBrush(Color.FromArgb(215, 2, 5, 14))) g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
    }

    protected override void DibujarEncima(Graphics g)
    {
        if (partidas.Count == 0)
        {
            RectangleF r = new RectangleF(80f, 160f, 760f, 140f);
            Dibujo.Panel(g, r, string.IsNullOrEmpty(error) ? Tema.Cian : Tema.Rojo, 200, 12f, false);
            Dibujo.Parrafo(g, string.IsNullOrEmpty(error) ? "Todavía no tienes partidas guardadas.\nEmpieza una nueva partida y guárdala desde el menú de pausa." : error, Tema.Fuente(17f), Tema.Texto, r.X + 22f, r.Y + 22f, r.Width - 44f);
            return;
        }
        for (int i = 0; i < PorPagina && inicio + i < partidas.Count; i++)
        {
            ResumenPartida p = partidas[inicio + i];
            bool sel = inicio + i == seleccion;
            RectangleF r = new RectangleF(80f, 150f + i * 108f, 760f, 96f);
            Color c = p.Estado == "Completada" ? Tema.Verde : Tema.Cian;
            if (sel) Dibujo.Brillo(g, r.X + r.Width / 2f, r.Y + r.Height / 2f, 330f, c, 0.14f);
            Dibujo.Panel(g, r, sel ? c : Tema.TextoTenue, sel ? 230 : 165, 12f, sel);
            Dibujo.Texto(g, p.NombrePartida, Tema.Fuente(22f, true), sel ? Tema.Texto : Tema.TextoTenue, r.X + 22f, r.Y + 12f);
            Dibujo.Texto(g, p.NombreCadete + " · " + p.Explorador + " · " + p.Dificultad, Tema.Fuente(15f), c, r.X + 22f, r.Y + 44f);
            Dibujo.Texto(g, "Rango " + p.Rango + " · Nivel " + p.Nivel + " · " + p.Zona, Tema.Fuente(14f), Tema.Texto, r.X + 22f, r.Y + 68f);
            int min = p.TiempoJugadoSeg / 60;
            Dibujo.TextoDerecha(g, p.FechaModificacion.ToString("dd/MM/yyyy HH:mm"), Tema.Fuente(14f, true), Tema.Texto, r.Right - 22f, r.Y + 14f);
            Dibujo.TextoDerecha(g, min / 60 + " h " + min % 60 + " min jugados", Tema.Fuente(14f), Tema.TextoTenue, r.Right - 22f, r.Y + 40f);
            if (p.Estado == "Completada") Dibujo.TextoDerecha(g, "MISIÓN COMPLETADA", Tema.Fuente(13f, true), Tema.Verde, r.Right - 22f, r.Y + 68f);
        }
        if (partidas.Count > PorPagina)
            Dibujo.Texto(g, "↑ ↓ / rueda · " + (seleccion + 1) + " de " + partidas.Count, Tema.Fuente(14f), Tema.TextoTenue, 860f, 170f);

        // detalle de la partida seleccionada
        ResumenPartida s = partidas[seleccion];
        RectangleF d = new RectangleF(870f, 220f, 340f, 250f);
        Dibujo.Panel(g, d, Tema.Violeta, 190, 12f);
        Dibujo.Texto(g, "DETALLE", Tema.Fuente(14f, true), Tema.Violeta, d.X + 18f, d.Y + 14f);
        Dibujo.Texto(g, "Experiencia: " + s.Experiencia + " XP", Tema.Fuente(16f), Tema.Texto, d.X + 18f, d.Y + 48f);
        Dibujo.Texto(g, "Estado: " + (s.Estado == "Completada" ? "Misión completada" : "En curso"), Tema.Fuente(16f), Tema.Texto, d.X + 18f, d.Y + 76f);
        Dibujo.Texto(g, "Ubicación: " + s.Zona, Tema.Fuente(16f), Tema.Texto, d.X + 18f, d.Y + 104f);
        Dibujo.Parrafo(g, "Se recuperarán tu inventario, misiones, estadísticas y tu posición exacta.", Tema.Fuente(14f), Tema.TextoTenue, d.X + 18f, d.Y + 148f, d.Width - 36f);
    }
}

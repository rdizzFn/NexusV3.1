using NexusPOO.Data;
using NexusPOO.Models;
using NexusPOO.Presentation.UI;
using NexusPOO.Services;

namespace NexusPOO.Presentation.Screens;

/// <summary>Menú principal del juego.</summary>
public class PantallaMenuPrincipal : PantallaMenu
{
    private Boton btnContinuar;
    private Boton btnCargar;
    private ResumenPartida ultima;
    private int partidas;
    private string errorBD = "";

    public PantallaMenuPrincipal()
    {
        Titulo = "";
    }

    public override void AlEntrar()
    {
        Servicios.Musica("MusicaMenu");
        CargarResumen();

        float x = 70f, y = 262f, w = 360f, h = 46f, sep = 6f;
        Boton nueva = new Boton("NUEVA PARTIDA", delegate { Gestor.Cambiar(new PantallaNuevaPartida()); }, EstiloBoton.Principal);
        nueva.Subtexto = "Elige explorador y dificultad";
        btnContinuar = new Boton("CONTINUAR", delegate { Flujo.Continuar(); });
        btnCargar = new Boton("CARGAR PARTIDA", delegate { Gestor.Cambiar(new PantallaCargarPartida(false)); });
        Boton config = new Boton("CONFIGURACIÓN", delegate { Gestor.Cambiar(new PantallaConfiguracion(false)); });
        Boton estad = new Boton("ESTADÍSTICAS", delegate { Gestor.Cambiar(new PantallaEstadisticas()); });
        Boton logros = new Boton("LOGROS", delegate { Gestor.Cambiar(new PantallaLogros()); });
        Boton creditos = new Boton("CRÉDITOS", delegate { Gestor.Cambiar(new PantallaCreditos()); });
        Boton salir = new Boton("SALIR DEL JUEGO", delegate { Flujo.CerrarAplicacion(); }, EstiloBoton.Peligro);

        Boton[] lista = { nueva, btnContinuar, btnCargar, config, estad, logros, creditos, salir };
        foreach (Boton b in lista)
        {
            b.Rect = new RectangleF(x, y, w, h);
            y += h + sep;
            Agregar(b);
        }
        nueva.Rect = new RectangleF(nueva.Rect.X, nueva.Rect.Y, w, h + 6f);
        bool bd = Servicios.BDDisponible && Servicios.Perfil != null;
        btnContinuar.Habilitado = bd && ultima != null;
        btnCargar.Habilitado = bd && partidas > 0;
        if (ultima != null && bd) btnContinuar.Subtexto = ultima.NombrePartida;

        Boton cambiar = new Boton("CAMBIAR JUGADOR", delegate { Gestor.Cambiar(new PantallaPerfiles(false)); });
        cambiar.Rect = new RectangleF(840f, 446f, 380f, 42f);
        Agregar(cambiar);
        Boton bdBoton = new Boton("PROBAR CONEXIÓN SQL", delegate
        {
            Servicios.ComprobarBD();
            if (Servicios.BDDisponible && Servicios.Perfil == null) Gestor.Cambiar(new PantallaPerfiles(true));
            else Gestor.Cambiar(new PantallaMenuPrincipal());
        });
        bdBoton.Rect = new RectangleF(840f, 494f, 380f, 42f);
        Agregar(bdBoton);

        // el foco inicial es "Nueva partida"
        EstablecerFoco(0, false);
        base.AlEntrar();
    }

    private void CargarResumen()
    {
        ultima = null; partidas = 0; errorBD = "";
        if (!Servicios.BDDisponible || Servicios.Perfil == null) return;
        try
        {
            List<ResumenPartida> l = RepositorioPartidas.Listar(Servicios.Perfil.Id);
            partidas = l.Count;
            if (l.Count > 0) ultima = l[0];
        }
        catch (ErrorBaseDatos ex) { errorBD = ex.Message; }
    }

    protected override void AlCancelar() { Flujo.CerrarAplicacion(); }

    protected override void DibujarFondoPantalla(Graphics g)
    {
        FondoAnimado.Logo(g, 330f, 150f, 0.78f, Reloj);

        // panel del jugador
        RectangleF p = new RectangleF(820f, 150f, 420f, 400f);
        Dibujo.Panel(g, p, Tema.Cian, 200, 14f);
        Dibujo.Texto(g, "JUGADOR", Tema.Fuente(13f, true), Tema.TextoTenue, p.X + 20f, p.Y + 14f);
        string nombre = Servicios.Perfil != null ? Servicios.Perfil.Nombre.ToUpperInvariant() : "INVITADO";
        Dibujo.Texto(g, nombre, Tema.Fuente(28f, true), Tema.Texto, p.X + 20f, p.Y + 32f);

        bool ok = Servicios.BDDisponible;
        Color estado = ok ? Tema.Verde : Tema.Rojo;
        Dibujo.Brillo(g, p.X + 28f, p.Y + 86f, 14f, estado, 0.8f);
        Dibujo.Elipse(g, p.X + 28f, p.Y + 86f, 5f, 5f, estado);
        Dibujo.Texto(g, ok ? "SQL Server conectado" : "SQL Server sin conexión", Tema.Fuente(15f, true), estado, p.X + 44f, p.Y + 77f);

        float y = p.Y + 112f;
        if (!ok)
        {
            float h = Dibujo.Parrafo(g, "No podrás guardar ni cargar partidas hasta conectar. " + Servicios.EstadoBD, Tema.Fuente(13f), Tema.TextoTenue, p.X + 20f, y, 380f);
            y += h + 6f;
        }
        else if (ultima != null)
        {
            Dibujo.Texto(g, "ÚLTIMA PARTIDA", Tema.Fuente(13f, true), Tema.TextoTenue, p.X + 20f, y);
            Dibujo.Texto(g, ultima.NombrePartida, Tema.Fuente(20f, true), Tema.Cian, p.X + 20f, y + 18f);
            Dibujo.Texto(g, ultima.Explorador + " · Rango " + ultima.Rango + " · " + ultima.Zona, Tema.Fuente(14f), Tema.Texto, p.X + 20f, y + 46f);
            int min = ultima.TiempoJugadoSeg / 60;
            Dibujo.Texto(g, "Tiempo: " + min / 60 + " h " + min % 60 + " min · " + ultima.FechaModificacion.ToString("dd/MM/yyyy HH:mm"), Tema.Fuente(13f), Tema.TextoTenue, p.X + 20f, y + 68f);
            Dibujo.Texto(g, partidas + " partida(s) en total", Tema.Fuente(13f), Tema.TextoTenue, p.X + 20f, y + 88f);
        }
        else if (Servicios.Perfil != null)
            Dibujo.Texto(g, "Aún no tienes partidas guardadas.", Tema.Fuente(15f), Tema.TextoTenue, p.X + 20f, y);
        if (!string.IsNullOrEmpty(errorBD)) Dibujo.Parrafo(g, errorBD, Tema.Fuente(13f), Tema.Rojo, p.X + 20f, y + 110f, 380f);

        Dibujo.TextoDerecha(g, "NEXUS Training · v2.0", Tema.Fuente(13f), Tema.TextoTenue, Tema.Ancho - 24f, Tema.Alto - 28f);
    }
}

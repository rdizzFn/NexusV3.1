using NexusPOO.Data;
using NexusPOO.Models;
using NexusPOO.Presentation.UI;
using NexusPOO.Services;

namespace NexusPOO.Presentation.Screens;

/// <summary>Selección o creación del perfil de jugador (tabla Jugadores de SQL Server).</summary>
public class PantallaPerfiles : PantallaMenu
{
    private const int PorPagina = 5;
    private List<PerfilJugador> perfiles = new List<PerfilJugador>();
    private int inicio;
    private string error = "";
    private CampoTexto campoNombre;
    private readonly bool primeraVez;

    public PantallaPerfiles(bool primeraVez)
    {
        this.primeraVez = primeraVez;
        Titulo = "IDENTIFICACIÓN DEL JUGADOR";
        Subtitulo = "Elige tu perfil o crea uno nuevo para guardar tu progreso en SQL Server";
    }

    public override void AlEntrar()
    {
        Recargar();
        base.AlEntrar();
    }

    private void Recargar()
    {
        error = "";
        if (!Servicios.BDDisponible) Servicios.ComprobarBD();
        if (Servicios.BDDisponible)
        {
            try { perfiles = RepositorioJugadores.Listar(); }
            catch (ErrorBaseDatos ex) { error = ex.Message; perfiles = new List<PerfilJugador>(); Servicios.BDDisponible = false; Servicios.EstadoBD = ex.Message; }
        }
        else { error = Servicios.EstadoBD; perfiles = new List<PerfilJugador>(); }
        Construir();
    }

    private void Construir()
    {
        string textoCampo = campoNombre != null ? campoNombre.Valor : "";
        LimpiarElementos();
        float x = 70f, y = 160f;
        if (Servicios.BDDisponible)
        {
            int fin = Math.Min(perfiles.Count, inicio + PorPagina);
            for (int i = inicio; i < fin; i++)
            {
                PerfilJugador p = perfiles[i];
                Boton b = new Boton(p.Nombre.ToUpperInvariant(), delegate { Elegir(p); });
                b.Subtexto = p.CantidadPartidas + " partida(s) · último acceso " + (p.UltimoAcceso.HasValue ? p.UltimoAcceso.Value.ToString("dd/MM/yyyy HH:mm") : "—");
                b.Rect = new RectangleF(x, y, 520f, 58f);
                Agregar(b);
                y += 66f;
            }
            y = Math.Max(y, 160f) + 30f;
            campoNombre = new CampoTexto("NUEVO JUGADOR", 24, delegate (char c) { return char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-'; });
            campoNombre.Sugerencia = "Escribe tu nombre de jugador";
            campoNombre.Valor = textoCampo;
            campoNombre.Rect = new RectangleF(x, y + 12f, 520f, 48f);
            campoNombre.AlEnter = Crear;
            Agregar(campoNombre);
            Boton crear = new Boton("CREAR PERFIL", Crear, EstiloBoton.Principal);
            crear.Rect = new RectangleF(x, y + 72f, 250f, 48f);
            Agregar(crear);
        }
        else
        {
            Boton reintentar = new Boton("REINTENTAR CONEXIÓN", delegate { Recargar(); }, EstiloBoton.Principal);
            reintentar.Rect = new RectangleF(x, 250f, 520f, 54f);
            Agregar(reintentar);
        }
        Boton invitado = new Boton(primeraVez ? "JUGAR SIN PERFIL (SIN GUARDADO)" : "VOLVER", delegate
        {
            if (primeraVez) { Servicios.Perfil = null; Gestor.Cambiar(new PantallaMenuPrincipal()); }
            else Gestor.Cambiar(new PantallaMenuPrincipal());
        });
        invitado.Rect = new RectangleF(x, 620f, 520f, 48f);
        Agregar(invitado);
    }

    private void Elegir(PerfilJugador p)
    {
        Servicios.Sfx("guardar");
        Servicios.ActivarPerfil(p);
        Gestor.Cambiar(new PantallaMenuPrincipal());
    }

    private void Crear()
    {
        string nombre = (campoNombre != null ? campoNombre.Valor : "").Trim();
        if (nombre.Length < 3) { PantallaDialogo.Aviso("NOMBRE NO VÁLIDO", "El nombre del jugador debe tener al menos 3 caracteres.", null, true); return; }
        try
        {
            PerfilJugador p = RepositorioJugadores.Crear(nombre);
            Elegir(p);
        }
        catch (ErrorBaseDatos ex) { PantallaDialogo.Aviso("NO SE PUDO CREAR EL PERFIL", ex.Message, null, true); }
    }

    protected override void AlCancelar()
    {
        if (!primeraVez) Gestor.Cambiar(new PantallaMenuPrincipal());
    }

    public override void Rueda(int delta)
    {
        int nuevo = inicio + (delta < 0 ? 1 : -1);
        nuevo = Math.Max(0, Math.Min(Math.Max(0, perfiles.Count - PorPagina), nuevo));
        if (nuevo != inicio) { inicio = nuevo; Construir(); }
    }

    protected override void DibujarFondoPantalla(Graphics g)
    {
        Dibujo.Panel(g, new RectangleF(640f, 160f, 560f, 400f), Tema.Cian, 190, 14f);
        Dibujo.Texto(g, "¿POR QUÉ UN PERFIL?", Tema.Fuente(22f, true), Tema.Cian, 672f, 184f);
        float h = Dibujo.Parrafo(g,
            "Cada jugador tiene sus propias partidas, logros, estadísticas y configuración guardadas en la base de datos SQL Server.\n\nPodrás cerrar el juego, volver mañana y continuar justo donde lo dejaste.",
            Tema.Fuente(17f), Tema.Texto, 672f, 226f, 500f);
        if (perfiles.Count > PorPagina)
            Dibujo.Texto(g, "Usa la rueda del ratón para ver más perfiles (" + (inicio + 1) + "-" + Math.Min(perfiles.Count, inicio + PorPagina) + " de " + perfiles.Count + ")", Tema.Fuente(14f), Tema.TextoTenue, 672f, 226f + h + 16f);
        if (!string.IsNullOrEmpty(error))
        {
            Dibujo.Panel(g, new RectangleF(640f, 440f, 560f, 120f), Tema.Rojo, 215, 10f, false);
            Dibujo.Texto(g, "SIN CONEXIÓN CON SQL SERVER", Tema.Fuente(16f, true), Tema.Rojo, 660f, 452f);
            Dibujo.Parrafo(g, error, Tema.Fuente(14f), Tema.Texto, 660f, 478f, 520f);
        }
    }
}

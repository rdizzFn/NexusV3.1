using NexusPOO.Configuration;
using NexusPOO.Presentation.UI;
using NexusPOO.Services;

namespace NexusPOO.Presentation.Screens;

/// <summary>Volumen, resolución, pantalla completa, dificultad y controles. Todo se guarda al instante.</summary>
public class PantallaConfiguracion : PantallaMenu
{
    private readonly bool desdePausa;
    private readonly List<BotonTecla> teclas = new List<BotonTecla>();
    private string resultadoBD = "";

    public override bool EsOverlay { get { return desdePausa; } }

    public PantallaConfiguracion(bool desdePausa)
    {
        this.desdePausa = desdePausa;
        ConFondo = !desdePausa;
        Titulo = "CONFIGURACIÓN";
        Subtitulo = "Los cambios se guardan automáticamente";
    }

    private void Cambiar(Action<ConfiguracionJuego> editar, bool video = false)
    {
        ConfiguracionJuego c = Servicios.Config.Clonar();
        editar(c);
        Servicios.GuardarConfiguracion(c);
        if (video && Servicios.AplicarVideo != null) Servicios.AplicarVideo();
    }

    public override void AlEntrar()
    {
        ConfiguracionJuego cfg = Servicios.Config;
        float x = 70f, w = 560f, h = 48f;

        Deslizador general = new Deslizador("VOLUMEN GENERAL", 0, 100, cfg.VolumenGeneral, delegate (int v) { Cambiar(delegate (ConfiguracionJuego c) { c.VolumenGeneral = v; }); });
        general.Rect = new RectangleF(x, 150f, w, h);
        Deslizador musica = new Deslizador("MÚSICA", 0, 100, cfg.VolumenMusica, delegate (int v) { Cambiar(delegate (ConfiguracionJuego c) { c.VolumenMusica = v; }); });
        musica.Rect = new RectangleF(x, 204f, w, h);
        Deslizador efectos = new Deslizador("EFECTOS DE SONIDO", 0, 100, cfg.VolumenEfectos, delegate (int v) { Cambiar(delegate (ConfiguracionJuego c) { c.VolumenEfectos = v; }); });
        efectos.Rect = new RectangleF(x, 258f, w, h);

        string[] resoluciones = new string[ServicioConfiguracion.Resoluciones.Length];
        int indice = 0;
        for (int i = 0; i < resoluciones.Length; i++)
        {
            Size s = ServicioConfiguracion.Resoluciones[i];
            resoluciones[i] = s.Width + " x " + s.Height;
            if (s.Width == cfg.ResolucionAncho && s.Height == cfg.ResolucionAlto) indice = i;
        }
        Selector res = new Selector("RESOLUCIÓN (VENTANA)", resoluciones, indice, delegate (int i)
        {
            Size s = ServicioConfiguracion.Resoluciones[i];
            Cambiar(delegate (ConfiguracionJuego c) { c.ResolucionAncho = s.Width; c.ResolucionAlto = s.Height; }, true);
        });
        res.Rect = new RectangleF(x, 326f, w, h);
        Interruptor pc = new Interruptor("PANTALLA COMPLETA", cfg.PantallaCompleta, delegate (bool v) { Cambiar(delegate (ConfiguracionJuego c) { c.PantallaCompleta = v; }, true); });
        pc.Rect = new RectangleF(x, 380f, w, h);
        Selector dif = new Selector("DIFICULTAD PREDETERMINADA", new string[] { "Fácil", "Normal", "Difícil" }, Math.Max(0, Math.Min(2, cfg.Dificultad - 1)),
            delegate (int i) { Cambiar(delegate (ConfiguracionJuego c) { c.Dificultad = i + 1; }); });
        dif.Rect = new RectangleF(x, 434f, w, h);

        Boton bd = new Boton("PROBAR CONEXIÓN CON SQL SERVER", delegate
        {
            bool ok = Servicios.ComprobarBD();
            resultadoBD = Servicios.EstadoBD;
            Servicios.Sfx(ok ? "guardar" : "error");
        });
        bd.Rect = new RectangleF(x, 508f, w, 46f);
        Boton volver = new Boton("VOLVER", AlCancelar);
        volver.Rect = new RectangleF(x, 650f, 250f, 50f);

        Agregar(general); Agregar(musica); Agregar(efectos); Agregar(res); Agregar(pc); Agregar(dif); Agregar(bd);

        AccionJuego[] acciones = (AccionJuego[])Enum.GetValues(typeof(AccionJuego));
        float ty = 170f;
        foreach (AccionJuego a in acciones)
        {
            BotonTecla bt = new BotonTecla(a, null);
            bt.Rect = new RectangleF(690f, ty, 520f, 34f);
            teclas.Add(bt);
            Agregar(bt);
            ty += 37f;
        }
        Boton reset = new Boton("RESTABLECER CONTROLES", delegate
        {
            Cambiar(delegate (ConfiguracionJuego c) { c.RestablecerControles(); });
            Servicios.Sfx("guardar");
        });
        reset.Rect = new RectangleF(690f, ty + 4f, 520f, 40f);
        Agregar(reset);
        Agregar(volver);
        EstablecerFoco(0, false);
        base.AlEntrar();
    }

    public override void TeclaAbajo(Keys k)
    {
        // mientras se captura una tecla, cualquier tecla (incluida Esc) va al control
        foreach (BotonTecla bt in teclas)
            if (bt.Capturando) { bt.TeclaAbajo(k); return; }
        base.TeclaAbajo(k);
    }

    protected override void AlCancelar()
    {
        if (desdePausa) Gestor.Cerrar(this);
        else Gestor.Cambiar(new PantallaMenuPrincipal());
    }

    protected override void DibujarFondoPantalla(Graphics g)
    {
        if (desdePausa)
            using (SolidBrush b = new SolidBrush(Color.FromArgb(220, 2, 5, 14))) g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
        Dibujo.Panel(g, new RectangleF(50f, 140f, 600f, 420f), Tema.Cian, 120, 14f, false);
        Dibujo.Panel(g, new RectangleF(670f, 140f, 560f, 570f), Tema.Violeta, 120, 14f, false);
        Dibujo.Texto(g, "CONTROLES · clic en una tecla y pulsa la nueva", Tema.Fuente(14f, true), Tema.Violeta, 690f, 146f);
    }

    protected override void DibujarEncima(Graphics g)
    {
        string estado = !string.IsNullOrEmpty(resultadoBD) ? resultadoBD : (Servicios.BDDisponible ? "SQL Server conectado." : "SQL Server sin conexión: " + Servicios.EstadoBD);
        Color c = Servicios.BDDisponible ? Tema.Verde : Tema.Ambar;
        Dibujo.Parrafo(g, estado, Tema.Fuente(14f), c, 76f, 562f, 550f);
        string perfil = Servicios.Perfil != null ? "Perfil: " + Servicios.Perfil.Nombre + " (se guarda también en SQL Server)" : "Sin perfil: la configuración solo se guarda en este equipo.";
        Dibujo.Texto(g, perfil, Tema.Fuente(13f), Tema.TextoTenue, 76f, 612f);
    }
}

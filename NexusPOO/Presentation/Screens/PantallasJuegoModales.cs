using NexusPOO.Configuration;
using NexusPOO.GameEngine;
using NexusPOO.Models;
using NexusPOO.Presentation.UI;
using NexusPOO.Services;
using NexusPOO.Systems;

namespace NexusPOO.Presentation.Screens;

/// <summary>Diario de misiones: la principal y las secundarias con su progreso y recompensas.</summary>
public class PantallaMisiones : PantallaMenu
{
    private readonly Nexus sesion;

    public override bool EsOverlay { get { return true; } }

    public PantallaMisiones(Nexus sesion)
    {
        this.sesion = sesion;
        ConFondo = false;
    }

    public override void AlEntrar()
    {
        Boton cerrar = new Boton("CERRAR", AlCancelar);
        cerrar.Rect = new RectangleF(Tema.Ancho / 2f - 110f, 636f, 220f, 46f);
        Agregar(cerrar);
        base.AlEntrar();
    }

    protected override void AlCancelar()
    {
        Servicios.Sfx("cerrar");
        Gestor.Cerrar(this);
    }

    public override void TeclaAbajo(Keys k)
    {
        if (k == Servicios.Config.Tecla(AccionJuego.Misiones)) { AlCancelar(); return; }
        base.TeclaAbajo(k);
    }

    public override void Dibujar(Graphics g)
    {
        using (SolidBrush b = new SolidBrush(Color.FromArgb(190, 2, 5, 14))) g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
        Dibujo.TextoSombra(g, "DIARIO DE MISIONES", Tema.Fuente(34f, true), Tema.Texto, 70f, 30f);

        // misión principal
        Mision m = sesion.MisionPrincipal;
        RectangleF r = new RectangleF(60f, 90f, 560f, 530f);
        Dibujo.Panel(g, r, Tema.Violeta, 232, 16f);
        Dibujo.Texto(g, "MISIÓN PRINCIPAL", Tema.Fuente(13f, true), Tema.Violeta, r.X + 24f, r.Y + 16f);
        Dibujo.Texto(g, m.Titulo, Tema.Fuente(26f, true), Tema.Texto, r.X + 24f, r.Y + 36f);
        float y = r.Y + 82f;
        y += Dibujo.Parrafo(g, m.Descripcion, Tema.Fuente(15f), Tema.TextoTenue, r.X + 24f, y, r.Width - 48f) + 14f;
        Objetivo pendiente = m.Pendiente;
        foreach (Objetivo o in m.Objetivos)
        {
            bool actual = o == pendiente;
            Color c = o.Completado ? Tema.Verde : (actual ? Tema.Ambar : Tema.TextoTenue);
            Dibujo.Elipse(g, r.X + 38f, y + 12f, 11f, 11f, Color.FromArgb(200, 6, 12, 28));
            Dibujo.Aro(g, r.X + 38f, y + 12f, 11f, c, 2f);
            Dibujo.TextoCentrado(g, o.Completado ? "✔" : (actual ? "▶" : ""), Tema.Fuente(13f, true), c, new RectangleF(r.X + 26f, y, 24f, 24f));
            float h = Dibujo.Parrafo(g, o.Texto, Tema.Fuente(17f, actual), o.Completado ? Tema.TextoTenue : Tema.Texto, r.X + 62f, y + 1f, r.Width - 90f);
            y += Math.Max(34f, h + 10f);
        }
        y += 8f;
        Dibujo.Linea(g, r.X + 24f, y, r.Right - 24f, y, Tema.Alfa(Tema.Violeta, 120), 1.5f);
        Dibujo.Texto(g, "RECOMPENSA", Tema.Fuente(13f, true), Tema.TextoTenue, r.X + 24f, y + 12f);
        Dibujo.Texto(g, m.TextoRecompensa, Tema.Fuente(18f, true), Tema.Ambar, r.X + 24f, y + 32f);
        if (m.Completada) Dibujo.Texto(g, "¡MISIÓN COMPLETADA!", Tema.Fuente(18f, true), Tema.Verde, r.X + 24f, y + 66f);

        // misiones secundarias
        float sy = 90f;
        for (int i = 1; i < sesion.Misiones.Count; i++)
        {
            Mision s = sesion.Misiones[i];
            RectangleF p = new RectangleF(640f, sy, 580f, 164f);
            bool hecha = s.Completada;
            Color c = hecha ? Tema.Verde : Tema.Cian;
            Dibujo.Panel(g, p, c, 215, 12f, false);
            Dibujo.Texto(g, "SECUNDARIA", Tema.Fuente(12f, true), Tema.TextoTenue, p.X + 20f, p.Y + 12f);
            Dibujo.Texto(g, s.Titulo, Tema.Fuente(20f, true), hecha ? Tema.Verde : Tema.Texto, p.X + 20f, p.Y + 28f);
            Dibujo.Parrafo(g, s.Descripcion, Tema.Fuente(13f), Tema.TextoTenue, p.X + 20f, p.Y + 58f, p.Width - 40f);
            float yy = p.Y + 98f;
            foreach (Objetivo o in s.Objetivos)
            {
                Dibujo.Texto(g, (o.Completado ? "✔ " : "• ") + o.Descripcion, Tema.Fuente(14f), Tema.Texto, p.X + 20f, yy);
                Dibujo.Barra(g, new RectangleF(p.X + 330f, yy + 2f, 230f, 14f), o.Meta > 0 ? (float)Math.Min(o.Progreso, o.Meta) / o.Meta : 0f, Tema.Azul, Tema.Cian,
                    Math.Min(o.Progreso, o.Meta) + " / " + o.Meta, Tema.Fuente(11f, true));
                yy += 26f;
            }
            Dibujo.Texto(g, "Recompensa: " + s.TextoRecompensa + (s.RecompensaEntregada ? "  (entregada)" : ""), Tema.Fuente(13f, true), Tema.Ambar, p.X + 20f, p.Bottom - 26f);
            sy += 176f;
        }
        foreach (ElementoUI e in Elementos) e.Dibujar(g, Reloj);
    }
}

/// <summary>Terminal de NEXUS: acciones de la versión original, viaje entre realidades y guardado.</summary>
public class PantallaTerminal : PantallaMenu
{
    private readonly PantallaJuego juego;
    private string resultado = "Terminal NEXUS en línea. Selecciona una operación.";
    private Color colorResultado = Tema.Cian;
    private Boton[] viajes = new Boton[3];

    public override bool EsOverlay { get { return true; } }

    public PantallaTerminal(PantallaJuego juego)
    {
        this.juego = juego;
        ConFondo = false;
    }

    private Nexus N { get { return juego.Sesion; } }

    public override void AlEntrar()
    {
        float x = 90f, y = 150f, w = 400f, h = 42f, sep = 6f;
        Boton analizar = new Boton("ANALIZAR ANOMALÍA", delegate
        {
            string m; bool ok = N.AnalizarAnomaliaTerminal(out m);
            Mostrar(m, ok);
        });
        Boton diagnostico = new Boton("DIAGNÓSTICO DEL ENLACE", delegate { Mostrar(N.DiagnosticoEnlace(), true); });
        Boton energia = new Boton("RECUPERAR ENERGÍA", delegate
        {
            string m; bool ok = N.RecuperarEnergiaTerminal(out m);
            Mostrar(m, ok);
        });
        Boton estabilizar = new Boton("ESTABILIZAR ENLACE", delegate
        {
            string m; bool ok = N.EstabilizarEnlaceTerminal(out m);
            Mostrar(m, ok);
        });
        Boton[] acciones = { analizar, diagnostico, energia, estabilizar };
        foreach (Boton b in acciones) { b.Rect = new RectangleF(x, y, w, h); y += h + sep; Agregar(b); }
        y += 10f;
        for (int i = 0; i < 3; i++)
        {
            string nombre = "IRIS-0" + (i + 1);
            Zona z = juego.Mundo.BuscarZona(nombre);
            Boton b = new Boton("VIAJAR A " + nombre, delegate { Viajar(nombre); });
            b.Subtexto = z.Titulo;
            b.Rect = new RectangleF(x, y, w, 50f);
            viajes[i] = b;
            Agregar(b);
            y += 56f;
        }
        y += 4f;
        Boton guardar = new Boton("GUARDAR PARTIDA", delegate
        {
            if (juego.GuardarPartida(true)) Mostrar("Partida guardada en SQL Server a las " + DateTime.Now.ToString("HH:mm:ss") + ".", true);
        }, EstiloBoton.Principal);
        guardar.Habilitado = ServicioGuardado.PuedeGuardar;
        guardar.Rect = new RectangleF(x, y, 196f, h);
        Boton cerrar = new Boton("CERRAR", AlCancelar);
        cerrar.Rect = new RectangleF(x + 204f, y, 196f, h);
        Agregar(guardar); Agregar(cerrar);
        ActualizarViajes();
        base.AlEntrar();
    }

    private void ActualizarViajes()
    {
        for (int i = 0; i < 3; i++)
        {
            bool actual = juego.Mundo.ZonaActual.Nombre == "IRIS-0" + (i + 1);
            viajes[i].Habilitado = juego.Mundo.EnBase && !actual;
            if (actual) viajes[i].Subtexto = "Estás aquí";
        }
    }

    private void Mostrar(string texto, bool ok)
    {
        resultado = texto;
        colorResultado = ok ? Tema.Verde : Tema.Ambar;
        Servicios.Sfx(ok ? "usar_objeto" : "error");
    }

    private void Viajar(string nombre)
    {
        Gestor.Cerrar(this);
        juego.Mundo.Viajar(nombre);
    }

    protected override void AlCancelar()
    {
        Servicios.Sfx("cerrar");
        Gestor.Cerrar(this);
    }

    public override void TeclaAbajo(Keys k)
    {
        if (k == Servicios.Config.Tecla(AccionJuego.Terminal)) { AlCancelar(); return; }
        base.TeclaAbajo(k);
    }

    public override void Actualizar(float dt)
    {
        base.Actualizar(dt);
        ActualizarViajes();
    }

    public override void Dibujar(Graphics g)
    {
        using (SolidBrush b = new SolidBrush(Color.FromArgb(190, 2, 5, 14))) g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
        Dibujo.Panel(g, new RectangleF(60f, 70f, 1160f, 600f), Tema.Verde, 238, 18f);
        Dibujo.TextoSombra(g, "TERMINAL NEXUS", Tema.Fuente(34f, true), Tema.Verde, 90f, 84f);
        Dibujo.Texto(g, juego.Mundo.EnBase ? "Conexión con la base establecida: viaje entre realidades disponible." : "Conexión remota: el viaje entre realidades solo está disponible junto a la base (⌂).",
            Tema.Fuente(14f), juego.Mundo.EnBase ? Tema.Verde : Tema.Ambar, 90f, 126f);

        // panel de estado
        var c = N.Cadete;
        RectangleF est = new RectangleF(540f, 110f, 640f, 190f);
        Dibujo.Panel(g, est, Tema.Cian, 195, 12f, false);
        Dibujo.Texto(g, "ESTADO DEL CADETE", Tema.Fuente(13f, true), Tema.TextoTenue, est.X + 20f, est.Y + 12f);
        Dibujo.Barra(g, new RectangleF(est.X + 20f, est.Y + 40f, est.Width - 40f, 22f), (float)(c.Energia / c.EnergiaMaxima), Tema.Verde, Tema.Cian, "ENERGÍA  " + (int)c.Energia + " / " + (int)c.EnergiaMaxima, Tema.Fuente(13f, true));
        Dibujo.Barra(g, new RectangleF(est.X + 20f, est.Y + 72f, est.Width - 40f, 22f), (float)(c.Estabilidad / 100.0), Tema.Violeta, Color.FromArgb(240, 140, 255), "ESTABILIDAD  " + (int)c.Estabilidad + " / 100", Tema.Fuente(13f, true));
        Dibujo.Texto(g, "Anomalías registradas: " + N.Anomalias + "     Nivel de realidad: " + N.Nivel + "     Rango: " + c.Rango, Tema.Fuente(16f), Tema.Texto, est.X + 20f, est.Y + 116f);
        Dibujo.Texto(g, "Ubicación: " + juego.Mundo.ZonaActual.Nombre + " — " + juego.Mundo.ZonaActual.Titulo + " (" + juego.Mundo.ZonaActual.Estado + ")", Tema.Fuente(16f), Tema.Texto, est.X + 20f, est.Y + 144f);

        // consola de resultados
        RectangleF cons = new RectangleF(540f, 320f, 640f, 300f);
        Dibujo.Panel(g, cons, colorResultado, 205, 12f, false);
        Dibujo.Texto(g, "> REGISTRO DE LA TERMINAL", Tema.Fuente(13f, true), Tema.TextoTenue, cons.X + 20f, cons.Y + 12f);
        Dibujo.Parrafo(g, resultado, Tema.Fuente(20f), colorResultado, cons.X + 20f, cons.Y + 48f, cons.Width - 40f, 1.35f);
        Dibujo.Texto(g, "Costes: analizar anomalía -10 energía · recuperar energía -5 estab. · estabilizar -15 energía.", Tema.Fuente(12f), Tema.TextoTenue, cons.X + 20f, cons.Bottom - 30f);
        foreach (ElementoUI e in Elementos) e.Dibujar(g, Reloj);
    }
}

/// <summary>Pantalla de derrota: la energía llegó a cero.</summary>
public class PantallaDerrota : PantallaMenu
{
    private readonly PantallaJuego juego;
    private float t;

    public override bool EsOverlay { get { return true; } }

    public PantallaDerrota(PantallaJuego juego)
    {
        this.juego = juego;
        ConFondo = false;
    }

    public override void AlEntrar()
    {
        Servicios.Sfx("derrota");
        Boton reaparecer = new Boton("REAPARECER EN EL PUNTO DE CONTROL", delegate
        {
            Gestor.Cerrar(this);
            juego.Mundo.Reaparecer();
        }, EstiloBoton.Principal);
        reaparecer.Rect = new RectangleF(Tema.Ancho / 2f - 230f, 440f, 460f, 50f);
        Boton cargar = new Boton("CARGAR ÚLTIMA PARTIDA GUARDADA", delegate { Flujo.Continuar(); });
        cargar.Rect = new RectangleF(Tema.Ancho / 2f - 230f, 498f, 460f, 50f);
        cargar.Habilitado = ServicioGuardado.PuedeGuardar;
        Boton menu = new Boton("MENÚ PRINCIPAL", delegate { Flujo.SalirAlMenu(); }, EstiloBoton.Peligro);
        menu.Rect = new RectangleF(Tema.Ancho / 2f - 230f, 556f, 460f, 50f);
        Agregar(reaparecer); Agregar(cargar); Agregar(menu);
        base.AlEntrar();
    }

    protected override void AlCancelar() { }

    public override void Actualizar(float dt)
    {
        base.Actualizar(dt);
        t += dt;
    }

    public override void Dibujar(Graphics g)
    {
        float k = Math.Min(1f, t * 1.4f);
        using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(205 * k), 30, 2, 8))) g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
        Dibujo.Brillo(g, Tema.Ancho / 2f, 250f, 420f, Tema.Rojo, 0.2f * k);
        Dibujo.TextoLuz(g, "HAS CAÍDO", Tema.Fuente(78f, true), Tema.Alfa(Tema.Rojo, (int)(255 * k)), new RectangleF(0, 150f, Tema.Ancho, 100f));
        Dibujo.TextoCentradoX(g, "Tu energía llegó a cero. La señal de tu traje se perdió...", Tema.Fuente(20f), Tema.Alfa(Tema.Texto, (int)(255 * k)), Tema.Ancho / 2f, 270f);
        Estadisticas e = juego.Sesion.Estadisticas;
        Dibujo.TextoCentradoX(g, "Entidades derrotadas: " + e.EntidadesDerrotadas + "   ·   Veces derrotado: " + e.Muertes + "   ·   Rango " + juego.Sesion.Cadete.Rango, Tema.Fuente(16f), Tema.TextoTenue, Tema.Ancho / 2f, 316f);
        Dibujo.TextoCentradoX(g, "Al reaparecer recuperas el 60% de tu energía y conservas objetos y experiencia.", Tema.Fuente(15f), Tema.Ambar, Tema.Ancho / 2f, 372f);
        if (k >= 1f) foreach (ElementoUI el in Elementos) el.Dibujar(g, Reloj);
    }
}

/// <summary>Pantalla de victoria al completar la misión principal.</summary>
public class PantallaVictoria : PantallaMenu
{
    private readonly PantallaJuego juego;
    private float t;
    private readonly Random azar = new Random(5);

    public override bool EsOverlay { get { return true; } }

    public PantallaVictoria(PantallaJuego juego)
    {
        this.juego = juego;
        ConFondo = false;
    }

    public override void AlEntrar()
    {
        Servicios.Sfx("victoria");
        Boton seguir = new Boton("SEGUIR EXPLORANDO", delegate { Gestor.Cerrar(this); }, EstiloBoton.Principal);
        seguir.Rect = new RectangleF(Tema.Ancho / 2f - 230f, 560f, 460f, 48f);
        Boton guardar = new Boton("GUARDAR PARTIDA", delegate
        {
            juego.GuardarPartida(true);
        });
        guardar.Rect = new RectangleF(Tema.Ancho / 2f - 230f, 614f, 224f, 46f);
        guardar.Habilitado = ServicioGuardado.PuedeGuardar;
        Boton menu = new Boton("MENÚ PRINCIPAL", delegate { Flujo.SalirAlMenu(); });
        menu.Rect = new RectangleF(Tema.Ancho / 2f + 6f, 614f, 224f, 46f);
        Agregar(seguir); Agregar(guardar); Agregar(menu);
        base.AlEntrar();
    }

    protected override void AlCancelar() { Gestor.Cerrar(this); }

    public override void Actualizar(float dt)
    {
        base.Actualizar(dt);
        t += dt;
    }

    public override void Dibujar(Graphics g)
    {
        float k = Math.Min(1f, t * 1.2f);
        using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(205 * k), 2, 8, 20))) g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
        Dibujo.Brillo(g, Tema.Ancho / 2f, 200f, 520f, Color.FromArgb(255, 220, 80), 0.22f * k);
        // destellos
        for (int i = 0; i < 40; i++)
        {
            float px = (float)((Math.Sin(i * 12.9898 + t * 0.7) * 0.5 + 0.5) * Tema.Ancho);
            float py = (float)((Math.Cos(i * 78.233 + t * 0.5 + i) * 0.5 + 0.5) * 480f);
            int a = (int)(160 * (0.5 + 0.5 * Math.Sin(t * 3f + i)));
            Dibujo.Elipse(g, px, py, 2.5f, 2.5f, Color.FromArgb(Math.Max(0, a), 255, 220, 120));
        }
        Dibujo.TextoLuz(g, "¡MISIÓN COMPLETADA!", Tema.Fuente(66f, true), Tema.Alfa(Color.FromArgb(255, 220, 80), (int)(255 * k)), new RectangleF(0, 100f, Tema.Ancho, 90f));
        Dibujo.TextoCentradoX(g, "LA ANOMALÍA PERDIDA", Tema.Fuente(26f, true), Tema.Alfa(Tema.Texto, (int)(255 * k)), Tema.Ancho / 2f, 200f);
        var n = juego.Sesion;
        Estadisticas e = n.Estadisticas;
        int min = (int)(n.TiempoJugado / 60);
        string[,] datos =
        {
            { "TIEMPO", min / 60 + " h " + min % 60 + " min" }, { "RANGO", n.Cadete.Rango.ToString() },
            { "ENTIDADES", e.EntidadesDerrotadas.ToString() }, { "OBJETOS", e.ObjetosRecogidos.ToString() },
            { "DAÑO CAUSADO", ((int)e.DanoCausado).ToString() }, { "VECES CAÍDO", e.Muertes.ToString() }
        };
        for (int i = 0; i < 6; i++)
        {
            RectangleF r = new RectangleF(250f + (i % 3) * 270f, 260f + (i / 3) * 110f, 250f, 92f);
            Dibujo.Panel(g, r, Tema.Cian, (int)(205 * k), 10f, false);
            Dibujo.TextoCentradoX(g, datos[i, 0], Tema.Fuente(13f, true), Tema.TextoTenue, r.X + r.Width / 2f, r.Y + 12f);
            Dibujo.TextoCentradoX(g, datos[i, 1], Tema.Fuente(30f, true), Tema.Cian, r.X + r.Width / 2f, r.Y + 36f);
        }
        Dibujo.TextoCentradoX(g, "Puedes seguir explorando, completar las misiones secundarias y descubrir todos los logros.", Tema.Fuente(16f), Tema.Texto, Tema.Ancho / 2f, 500f);
        if (k >= 1f) foreach (ElementoUI el in Elementos) el.Dibujar(g, Reloj);
    }
}

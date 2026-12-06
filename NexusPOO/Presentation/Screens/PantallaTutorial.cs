using NexusPOO.Configuration;
using NexusPOO.GameEngine;
using NexusPOO.Presentation.Rendering;
using NexusPOO.Presentation.UI;
using NexusPOO.Services;

namespace NexusPOO.Presentation.Screens;

/// <summary>Tutorial inicial y ayuda: evaluación de ingreso, misión, movimiento, combate y objetos.</summary>
public class PantallaTutorial : PantallaMenu
{
    private class Pagina
    {
        public string Titulo;
        public List<string> Lineas = new List<string>();
        public Color Color = Tema.Cian;
    }

    private readonly List<Pagina> paginas = new List<Pagina>();
    private int actual;
    private Boton btnAnterior, btnSiguiente;
    private readonly Action alCerrar;

    public override bool EsOverlay { get { return true; } }

    public PantallaTutorial(Nexus n, bool conEvaluacion, Action alCerrar)
    {
        this.alCerrar = alCerrar;
        ConFondo = false;
        string mover = ConfiguracionJuego.NombreTecla(Servicios.Config.Tecla(AccionJuego.MoverArriba)) + " " +
                       ConfiguracionJuego.NombreTecla(Servicios.Config.Tecla(AccionJuego.MoverIzquierda)) + " " +
                       ConfiguracionJuego.NombreTecla(Servicios.Config.Tecla(AccionJuego.MoverAbajo)) + " " +
                       ConfiguracionJuego.NombreTecla(Servicios.Config.Tecla(AccionJuego.MoverDerecha));
        Func<AccionJuego, string> t = delegate (AccionJuego a) { return ConfiguracionJuego.NombreTecla(Servicios.Config.Tecla(a)); };

        if (conEvaluacion && n != null)
        {
            Pagina ev = new Pagina { Titulo = "EVALUACIÓN DE INGRESO", Color = Tema.Verde };
            ev.Lineas.Add("Cadete " + n.Cadete.Nombre + ", " + n.Cadete.Edad + " años, procedente de " + n.Cadete.Realidad + ".");
            ev.Lineas.Add("Explorador asignado: " + n.Explorador.Nombre + ".");
            ev.Lineas.Add("");
            ev.Lineas.AddRange(Evaluar(n));
            paginas.Add(ev);
        }
        Pagina m = new Pagina { Titulo = "TU MISIÓN: LA ANOMALÍA PERDIDA", Color = Tema.Violeta };
        m.Lineas.Add("Una grieta en la realidad ha aparecido en las zonas IRIS. NEXUS te ha enviado a investigarla.");
        m.Lineas.Add("");
        m.Lineas.Add("1. Llega a la zona de anomalía (⚠).");
        m.Lineas.Add("2. Recupera el núcleo energético (◆).");
        m.Lineas.Add("3. Derrota a la entidad guardiana que despertará.");
        m.Lineas.Add("4. Regresa al punto de extracción (⌂).");
        m.Lineas.Add("");
        m.Lineas.Add("Además hay misiones secundarias: pulsa [" + t(AccionJuego.Misiones) + "] para consultarlas.");
        paginas.Add(m);

        Pagina mv = new Pagina { Titulo = "MOVIMIENTO Y EXPLORACIÓN", Color = Tema.Cian };
        mv.Lineas.Add("Muévete con " + mover + " (o las flechas).");
        mv.Lineas.Add("Las montañas, el agua y el bosque ralentizan y cuestan energía al cruzarlas.");
        mv.Lineas.Add("Las rocas cristalinas son sólidas: rodéalas.");
        mv.Lineas.Add("Camina sobre los símbolos del mapa para investigarlos: ● ◉ información, ✦ recarga, ◇ señal (¡atrae robots!), ☢ radiación, ▓ ruinas con objetos.");
        mv.Lineas.Add("La base (⌂) guarda tu punto de control y te da acceso a la terminal [" + t(AccionJuego.Interactuar) + "].");
        paginas.Add(mv);

        Pagina c = new Pagina { Titulo = "COMBATE", Color = Tema.Rojo };
        c.Lineas.Add("[" + t(AccionJuego.Atacar) + "] Ataque cuerpo a cuerpo.   [" + t(AccionJuego.Habilidad) + "] Descarga NEXUS a distancia (6 de energía).");
        c.Lineas.Add("[" + t(AccionJuego.Dash) + "] Impulso: te vuelve invulnerable un instante. ¡Esquiva con él!");
        c.Lineas.Add("[" + t(AccionJuego.Escanear) + "] Escanear: muestra la ficha de la entidad (cuesta 2 de energía).");
        c.Lineas.Add("Cuando una entidad prepara un ataque aparece un círculo rojo: tienes un instante para apartarte.");
        c.Lineas.Add("Los robots (con escudo azul) reciben un 60% menos de daño. Usa un ANALIZADOR para exponer su punto débil y causar +50%.");
        c.Lineas.Add("Derrotar entidades da experiencia: cada 100 XP subes de rango y tu ataque mejora.");
        paginas.Add(c);

        Pagina o = new Pagina { Titulo = "OBJETOS, TERMINAL Y GUARDADO", Color = Tema.Ambar };
        o.Lineas.Add("Las teclas 1 a 8 usan los objetos de tu barra rápida. [" + t(AccionJuego.Inventario) + "] abre el inventario.");
        o.Lineas.Add("Tu energía es tu vida: si llega a 0 reaparecerás en el último punto de control.");
        o.Lineas.Add("En la terminal de la base [" + t(AccionJuego.Terminal) + "] puedes analizar anomalías, recuperar energía, estabilizar el enlace y viajar a otras realidades.");
        o.Lineas.Add("Guarda tu partida desde la pausa [" + t(AccionJuego.Pausa) + "], desde la terminal o con F5. Se almacena en SQL Server.");
        o.Lineas.Add("");
        o.Lineas.Add("¡Buena suerte, cadete!");
        paginas.Add(o);
    }

    private static List<string> Evaluar(Nexus n)
    {
        List<string> l = new List<string>();
        if (n.Cadete.Edad < 18) l.Add("» Cadete joven: tus reflejos compensan la falta de experiencia.");
        else if (n.Cadete.Edad >= 50) l.Add("» Cadete veterano: la experiencia guiará tus decisiones.");
        else l.Add("» Perfil físico dentro de los parámetros de la expedición.");
        if (n.Cadete.Energia >= 100) l.Add("» Reservas de energía al máximo.");
        else if (n.Cadete.Energia < 90) l.Add("» Reservas de energía ajustadas: no desperdicies energía en terreno difícil.");
        else l.Add("» Reservas de energía correctas.");
        if (n.Cadete.Estabilidad >= 85) l.Add("» Enlace NEXUS excepcionalmente estable.");
        else if (n.Cadete.Estabilidad < 75) l.Add("» Enlace NEXUS inestable: cuida tu estabilidad en las anomalías.");
        else l.Add("» Enlace NEXUS estable.");
        l.Add("");
        l.Add("Autorización concedida. Bienvenido a la expedición.");
        return l;
    }

    public override void AlEntrar()
    {
        btnAnterior = new Boton("ANTERIOR", delegate { Mover(-1); });
        btnAnterior.Rect = new RectangleF(300f, 590f, 200f, 46f);
        btnSiguiente = new Boton("SIGUIENTE", delegate { Mover(1); }, EstiloBoton.Principal);
        btnSiguiente.Rect = new RectangleF(780f, 590f, 200f, 46f);
        Boton saltar = new Boton("SALTAR", Cerrar);
        saltar.Rect = new RectangleF(540f, 590f, 200f, 46f);
        Agregar(btnAnterior); Agregar(saltar); Agregar(btnSiguiente);
        EstablecerFoco(2, false);
        ActualizarBotones();
        Servicios.Musica("DespegueCohete", false);
        Servicios.Sfx("abrir");
        base.AlEntrar();
    }

    private void ActualizarBotones()
    {
        btnAnterior.Habilitado = actual > 0;
        btnSiguiente.Texto = actual == paginas.Count - 1 ? "¡EMPEZAR!" : "SIGUIENTE";
    }

    private void Mover(int d)
    {
        int nuevo = actual + d;
        if (nuevo >= paginas.Count) { Cerrar(); return; }
        if (nuevo < 0) return;
        actual = nuevo;
        ActualizarBotones();
    }

    private void Cerrar()
    {
        Servicios.Config.TutorialVisto = true;
        Servicios.GuardarConfiguracion(Servicios.Config.Clonar());
        Gestor.Cerrar(this);
        if (alCerrar != null) alCerrar();
    }

    protected override void AlCancelar() { Cerrar(); }

    public override void TeclaAbajo(Keys k)
    {
        if (k == Keys.Left) { Mover(-1); return; }
        if (k == Keys.Right) { Mover(1); return; }
        base.TeclaAbajo(k);
    }

    public override void Dibujar(Graphics g)
    {
        using (SolidBrush b = new SolidBrush(Color.FromArgb(205, 2, 5, 14))) g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
        Pagina p = paginas[actual];
        RectangleF panel = new RectangleF(190f, 90f, 900f, 520f);
        Dibujo.Brillo(g, Tema.Ancho / 2f, 350f, 560f, p.Color, 0.1f);
        Dibujo.Panel(g, panel, p.Color, 238, 18f);
        Dibujo.Texto(g, "TUTORIAL · " + (actual + 1) + "/" + paginas.Count, Tema.Fuente(14f, true), Tema.TextoTenue, panel.X + 36f, panel.Y + 22f);
        Dibujo.TextoSombra(g, p.Titulo, Tema.Fuente(32f, true), p.Color, panel.X + 36f, panel.Y + 44f);
        Dibujo.Linea(g, panel.X + 36f, panel.Y + 94f, panel.Right - 36f, panel.Y + 94f, Tema.Alfa(p.Color, 150), 1.5f);
        float y = panel.Y + 114f;
        foreach (string l in p.Lineas)
        {
            if (l.Length == 0) { y += 12f; continue; }
            Color col = l.StartsWith("»") ? Tema.Cian : Tema.Texto;
            float h = Dibujo.Parrafo(g, l, Tema.Fuente(18f), col, panel.X + 40f, y, panel.Width - 80f, 1.3f);
            y += h + 8f;
        }
        // indicadores de página
        for (int i = 0; i < paginas.Count; i++)
        {
            Color c = i == actual ? p.Color : Tema.TextoTenue;
            Dibujo.Elipse(g, Tema.Ancho / 2f - (paginas.Count - 1) * 12f + i * 24f, 564f, i == actual ? 6f : 4f, i == actual ? 6f : 4f, c);
        }
        foreach (ElementoUI e in Elementos) e.Dibujar(g, Reloj);
    }
}

using NexusPOO.Data;
using NexusPOO.Models;
using NexusPOO.Presentation.Rendering;
using NexusPOO.Services;
using System.Drawing.Drawing2D;

namespace NexusPOO.Presentation.Screens;

/// <summary>Pantalla de inicio con el logotipo de NEXUS.</summary>
public class PantallaSplash : Pantalla
{
    private float t;
    private bool saliendo;

    public override void AlEntrar()
    {
        Servicios.Musica("Inicio", false);
    }

    private void Siguiente()
    {
        if (saliendo) return;
        saliendo = true;
        Gestor.Cambiar(new PantallaCarga());
    }

    public override void Actualizar(float dt)
    {
        t += dt;
        FondoAnimado.Actualizar(dt);
        if (t > 5.2f) Siguiente();
    }

    public override void Dibujar(Graphics g)
    {
        float apagar = Math.Max(0f, 1f - t / 1.6f);
        FondoAnimado.Dibujar(g, apagar);
        float k = Math.Max(0f, Math.Min(1f, (t - 0.6f) / 1.4f));
        GraphicsState st = g.Save();
        float escala = 0.9f + 0.1f * k;
        g.TranslateTransform(Tema.Ancho / 2f, Tema.Alto / 2f - 30f);
        g.ScaleTransform(escala, escala);
        g.TranslateTransform(-Tema.Ancho / 2f, -(Tema.Alto / 2f - 30f));
        if (k > 0.01f) FondoAnimado.Logo(g, Tema.Ancho / 2f, Tema.Alto / 2f - 30f, 1.15f * k + 0.01f, t);
        g.Restore(st);
        if (t > 2.4f && (int)(t * 2f) % 2 == 0)
            Dibujo.TextoCentradoX(g, "PRESIONA CUALQUIER TECLA", Tema.Fuente(20f, true), Tema.Texto, Tema.Ancho / 2f, 560f);
        Dibujo.TextoCentradoX(g, "Sistema de entrenamiento · Versión 2.0", Tema.Fuente(14f), Tema.TextoTenue, Tema.Ancho / 2f, 680f);
    }

    public override void TeclaAbajo(Keys k) { if (t > 0.8f) Siguiente(); }
    public override void MouseAbajo(float x, float y, MouseButtons b) { if (t > 0.8f) Siguiente(); }
}

/// <summary>Genera los recursos gráficos y de audio paso a paso y comprueba SQL Server en segundo plano.</summary>
public class PantallaCarga : Pantalla
{
    private IEnumerator<string> pasos;
    private bool recursosListos;
    private bool audioListo;
    private int pasosHechos;
    private const int TotalPasos = 13;
    private float progresoVisible;
    private string mensaje = "Iniciando sistemas...";
    private Task tareaBD;
    private bool terminado;
    private float t;
    private float esperaMinima;

    private static readonly string[] consejos =
    {
        "Las montañas, el agua y el bosque cuestan energía al cruzarlas. Planifica tu ruta.",
        "Los robots activan un escudo que reduce tu daño un 60%. Un ANALIZADOR lo anula.",
        "Pulsa la tecla de escaneo cerca de una entidad para conocer sus habilidades.",
        "El impulso (dash) te vuelve invulnerable un instante: úsalo contra el pulso del guardián.",
        "Guarda tu partida desde el menú de pausa o desde la terminal de la base (⌂).",
        "Con energía y estabilidad por encima de 80 alcanzarás la resonancia NEXUS."
    };

    public override void AlEntrar()
    {
        pasos = Recursos.Cargar().GetEnumerator();
        tareaBD = Task.Run(delegate { Servicios.ComprobarBD(); });
    }

    public override void Actualizar(float dt)
    {
        t += dt;
        FondoAnimado.Actualizar(dt);
        if (!recursosListos)
        {
            bool hay = pasos.MoveNext();
            if (hay) { pasosHechos++; mensaje = pasos.Current; }
            else recursosListos = true;
        }
        else if (!audioListo)
        {
            mensaje = "Cargando efectos de sonido...";
            if (Servicios.Audio == null || !Servicios.Audio.Disponible) audioListo = true;
            else
            {
                for (int i = 0; i < 4 && !audioListo; i++)
                    if (!Servicios.Audio.CargarSiguiente()) audioListo = true;
            }
        }
        else if (!tareaBD.IsCompleted)
        {
            mensaje = "Conectando con SQL Server (" + ConexionBD.Descripcion + ")...";
        }
        else
        {
            mensaje = "Sistemas listos.";
            esperaMinima += dt;
            if (esperaMinima > 0.5f && !terminado) { terminado = true; Terminar(); }
        }

        float objetivo;
        if (!recursosListos) objetivo = 0.5f * pasosHechos / TotalPasos;
        else if (!audioListo)
        {
            int total = Servicios.Audio != null ? Math.Max(1, Servicios.Audio.TotalCarga) : 1;
            int hechos = Servicios.Audio != null ? Servicios.Audio.Cargados : total;
            objetivo = 0.5f + 0.3f * hechos / total;
        }
        else objetivo = tareaBD.IsCompleted ? 1f : 0.9f;
        progresoVisible += (objetivo - progresoVisible) * Math.Min(1f, dt * 8f);
    }

    private void Terminar()
    {
        Servicios.Musica("MusicaMenu");
        if (Servicios.BDDisponible && Servicios.Config.UltimoPerfilId > 0)
        {
            try
            {
                PerfilJugador p = RepositorioJugadores.Obtener(Servicios.Config.UltimoPerfilId);
                if (p != null)
                {
                    Servicios.ActivarPerfil(p);
                    Gestor.Cambiar(new PantallaMenuPrincipal());
                    return;
                }
            }
            catch (ErrorBaseDatos) { }
        }
        if (Servicios.BDDisponible) Gestor.Cambiar(new PantallaPerfiles(true));
        else Gestor.Cambiar(new PantallaMenuPrincipal());
    }

    public override void Dibujar(Graphics g)
    {
        FondoAnimado.Dibujar(g, 0.25f);
        FondoAnimado.Logo(g, Tema.Ancho / 2f, 230f, 0.9f, t);
        RectangleF barra = new RectangleF(Tema.Ancho / 2f - 340f, 470f, 680f, 22f);
        Dibujo.Barra(g, barra, progresoVisible, Tema.Azul, Tema.Cian);
        Dibujo.TextoCentradoX(g, mensaje, Tema.Fuente(17f), Tema.Texto, Tema.Ancho / 2f, 502f);
        Dibujo.TextoCentradoX(g, ((int)(progresoVisible * 100f)) + "%", Tema.Fuente(16f, true), Tema.Cian, Tema.Ancho / 2f, 440f);
        string consejo = consejos[((int)(t / 4f)) % consejos.Length];
        Dibujo.TextoCentradoX(g, "TIP · " + consejo, Tema.Fuente(15f), Tema.TextoTenue, Tema.Ancho / 2f, 620f);
    }
}

using NexusPOO.Configuration;
using NexusPOO.Entities;
using NexusPOO.GameEngine;
using NexusPOO.Models;
using NexusPOO.Presentation.Rendering;
using NexusPOO.Services;
using NexusPOO.Systems;

namespace NexusPOO.Presentation.Screens;

/// <summary>Pantalla principal de la partida: simulación del mundo, HUD y atajos de teclado.</summary>
public class PantallaJuego : Pantalla
{
    public Nexus Sesion { get; private set; }
    public MundoJuego Mundo { get; private set; }

    private readonly bool esNueva;
    private readonly double posX, posY;
    private readonly List<Notificacion> notis = new List<Notificacion>();
    private string musicaDeseada = "";
    private string consejo = "";
    private float tiempoConsejo;
    private float consejoRestante;
    private int indiceConsejo;
    private bool introMostrada;
    private bool victoriaMostrada;

    private static readonly string[] consejos =
    {
        "Mantén la distancia con los robots y usa el impulso para esquivar sus descargas.",
        "Escanea a las entidades antes de enfrentarlas para conocer su habilidad.",
        "Si tu energía baja de 25, usa una célula o vuelve a la base (⌂).",
        "Cruzar montañas y agua gasta energía: rodéalas cuando puedas.",
        "El guardián lanza un pulso cada 3 ataques: ¡dash justo cuando la onda te alcance!",
        "Un ANALIZADOR expone el punto débil: +50% de daño y anula la defensa de los robots.",
        "Guarda tu partida con frecuencia desde la pausa o pulsando F5."
    };

    public PantallaJuego(Nexus sesion, bool esNueva, double posX, double posY)
    {
        Sesion = sesion;
        this.esNueva = esNueva;
        this.posX = posX;
        this.posY = posY;
    }

    public override void AlEntrar()
    {
        bool usarPos = !esNueva && (posX > 0 || posY > 0);
        Mundo = new MundoJuego(Sesion, (float)posX, (float)posY, usarPos);
        Flujo.JuegoActual = this;

        Sesion.Mensaje += AlMensaje;
        Sesion.Sonido += Servicios.Sfx;
        Sesion.LogroDesbloqueado += AlLogro;
        Sesion.MisionCompletada += AlMisionCompletada;
        Mundo.Dialogo += MostrarDialogo;
        Mundo.JugadorMurio += AlMorir;
        Mundo.TerminalSolicitada += AbrirTerminal;
        Mundo.GuardianDespertado += AlDespertarGuardian;

        Sesion.CambiosSinGuardar = false;   // el estado recién creado/cargado coincide con la base de datos
        Servicios.Entrada.Limpiar();
        musicaDeseada = "";
        tiempoConsejo = 20f;
        if (esNueva) Sesion.Avisar("Misión iniciada: " + Sesion.MisionPrincipal.Titulo, TipoMensaje.Mision);
        else Sesion.Avisar("Partida cargada: " + Sesion.NombrePartida, TipoMensaje.Exito);
    }

    public override void AlSalir()
    {
        Sesion.Mensaje -= AlMensaje;
        Sesion.Sonido -= Servicios.Sfx;
        Sesion.LogroDesbloqueado -= AlLogro;
        Sesion.MisionCompletada -= AlMisionCompletada;
        if (Mundo != null)
        {
            Mundo.Dialogo -= MostrarDialogo;
            Mundo.JugadorMurio -= AlMorir;
            Mundo.TerminalSolicitada -= AbrirTerminal;
            Mundo.GuardianDespertado -= AlDespertarGuardian;
            Mundo.Desconectar();
        }
        if (Flujo.JuegoActual == this) Flujo.JuegoActual = null;
    }

    public override void AlReanudar()
    {
        // al volver de un menú se recupera la música de juego (el estado del teclado lo mantiene el lienzo)
        musicaDeseada = "";
    }

    // ===================================================================== bucle
    public override void Actualizar(float dt)
    {
        if (!introMostrada && esNueva)
        {
            introMostrada = true;
            Gestor.Apilar(new PantallaTutorial(Sesion, true, null));
            return;
        }
        float mx, my;
        Servicios.Entrada.Movimiento(out mx, out my);
        Mundo.Actualizar(dt, mx, my);

        // notificaciones
        for (int i = notis.Count - 1; i >= 0; i--)
        {
            Notificacion n = notis[i];
            n.Entrada += dt * 5f;
            n.Vida -= dt;
            if (n.Vida <= 0f) notis.RemoveAt(i);
        }

        // música según la situación
        string deseada = Mundo.EnCombate ? "MusicaCombate" : "MusicaExploracion";
        if (deseada != musicaDeseada) { musicaDeseada = deseada; Servicios.Musica(deseada); }

        // consejos de ayuda ocasionales
        if (consejoRestante > 0f) { consejoRestante -= dt; if (consejoRestante <= 0f) consejo = ""; }
        tiempoConsejo -= dt;
        if (tiempoConsejo <= 0f && !Mundo.EnCombate)
        {
            consejo = consejos[indiceConsejo++ % consejos.Length];
            consejoRestante = 8f;
            tiempoConsejo = 45f;
        }
    }

    public override void Dibujar(Graphics g)
    {
        if (Mundo == null) return;
        RenderMundo.Dibujar(g, Mundo);
        Hud.Dibujar(g, Mundo, notis, consejo, Mundo.Tiempo);
    }

    // ===================================================================== entrada
    public override void TeclaAbajo(Keys k)
    {
        ConfiguracionJuego c = Servicios.Config;
        if (k == c.Tecla(AccionJuego.Pausa)) { AbrirPausa(); return; }
        if (k == c.Tecla(AccionJuego.Atacar)) { Mundo.Atacar(); return; }
        if (k == c.Tecla(AccionJuego.Habilidad)) { Mundo.Habilidad(); return; }
        if (k == c.Tecla(AccionJuego.Escanear)) { Mundo.Escanear(); return; }
        if (k == c.Tecla(AccionJuego.Dash)) { Mundo.Impulso(); return; }
        if (k == c.Tecla(AccionJuego.Interactuar)) { Mundo.Interactuar(); return; }
        if (k == c.Tecla(AccionJuego.Inventario)) { AbrirInventario(); return; }
        if (k == c.Tecla(AccionJuego.Misiones)) { AbrirMisiones(); return; }
        if (k == c.Tecla(AccionJuego.Terminal)) { AbrirTerminal(); return; }
        if (k == Keys.F5) { GuardarPartida(true); return; }
        if (k >= Keys.D1 && k <= Keys.D8) { Mundo.UsarRanura(k - Keys.D1); return; }
        if (k >= Keys.NumPad1 && k <= Keys.NumPad8) { Mundo.UsarRanura(k - Keys.NumPad1); return; }
        if (k == Keys.Space) { Mundo.Atacar(); return; }
    }

    public override void MouseAbajo(float x, float y, MouseButtons b)
    {
        if (b == MouseButtons.Left) Mundo.Atacar();
        else if (b == MouseButtons.Right) Mundo.Habilidad();
    }

    // ===================================================================== menús
    public void AbrirPausa()
    {
        Servicios.Sfx("abrir");
        Gestor.Apilar(new PantallaPausa(this));
    }

    public void AbrirInventario()
    {
        Servicios.Sfx("abrir");
        Gestor.Apilar(new PantallaInventario(this));
    }

    public void AbrirMisiones()
    {
        Servicios.Sfx("abrir");
        Gestor.Apilar(new PantallaMisiones(Sesion));
    }

    public void AbrirTerminal()
    {
        Servicios.Sfx("abrir");
        Gestor.Apilar(new PantallaTerminal(this));
    }

    public void AbrirAyuda()
    {
        Gestor.Apilar(new PantallaTutorial(Sesion, false, null));
    }

    // ===================================================================== eventos del motor
    private void AlMensaje(string texto, TipoMensaje tipo)
    {
        Notificacion n = new Notificacion { Texto = texto, Color = Tema.ColorMensaje(tipo) };
        notis.Add(n);
        while (notis.Count > 6) notis.RemoveAt(0);
    }

    public void Notificar(string texto, TipoMensaje tipo) { AlMensaje(texto, tipo); }

    private void AlLogro(string codigo)
    {
        ServicioGuardado.RegistrarLogro(codigo);
        DefinicionLogro d = Logros.Buscar(codigo);
        if (d != null) Mundo.Texto(Mundo.Jugador.X, Mundo.Jugador.Y - 70f, "★ " + d.Nombre, Color.FromArgb(255, 220, 80), 1.2f);
    }

    private void MostrarDialogo(SolicitudDialogo s)
    {
        PantallaDialogo.Mostrar(s);
    }

    private void AlDespertarGuardian()
    {
        musicaDeseada = "";
    }

    private void AlMisionCompletada(Mision m)
    {
        Servicios.Sfx("mision");
        Notificar("MISIÓN COMPLETADA: " + m.Titulo + "  (" + m.TextoRecompensa + ")", TipoMensaje.Logro);
        if (m.Principal && !victoriaMostrada)
        {
            victoriaMostrada = true;
            string msg;
            ServicioGuardado.Guardar(Sesion, Mundo, out msg);   // guardado automático al completar la misión
            Gestor.Apilar(new PantallaVictoria(this));
        }
    }

    private void AlMorir()
    {
        Gestor.Apilar(new PantallaDerrota(this));
    }

    // ===================================================================== guardado
    /// <summary>Guarda en SQL Server. Muestra el resultado con un aviso y devuelve true si se guardó.</summary>
    public bool GuardarPartida(bool avisar)
    {
        if (Mundo.JugadorMuerto) return false;
        string msg;
        bool ok = ServicioGuardado.Guardar(Sesion, Mundo, out msg);
        if (ok)
        {
            Servicios.Sfx("guardar");
            Notificar("Partida guardada en SQL Server.", TipoMensaje.Exito);
        }
        else if (avisar)
        {
            Servicios.Sfx("error");
            PantallaDialogo.Aviso("NO SE PUDO GUARDAR", msg, null, true);
        }
        return ok;
    }
}

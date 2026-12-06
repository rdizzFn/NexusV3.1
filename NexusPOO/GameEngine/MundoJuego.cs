using NexusPOO.Entities;
using NexusPOO.Models;
using NexusPOO.Systems;

namespace NexusPOO.GameEngine;

/// <summary>
/// Simulación en tiempo real de la exploración: movimiento, colisiones, casillas especiales, eventos,
/// enemigos, combate y efectos. No depende de ningún control de Windows Forms.
/// </summary>
public partial class MundoJuego
{
    public const float VelocidadBase = 178f;

    public Nexus Sesion { get; private set; }
    public Cadete Jugador { get { return Sesion.Cadete; } }
    public Zona[] Zonas { get; private set; }
    public Zona ZonaActual { get; private set; }
    public char[,] Mapa { get; private set; }

    public readonly List<Hostil> Hostiles = new List<Hostil>();
    public readonly List<Proyectil> Proyectiles = new List<Proyectil>();
    public readonly List<ObjetoSuelo> Suelo = new List<ObjetoSuelo>();
    public readonly List<TextoFlotante> Textos = new List<TextoFlotante>();
    public readonly List<Onda> Ondas = new List<Onda>();
    public readonly List<Tajo> Tajos = new List<Tajo>();
    public readonly SistemaParticulas Particulas = new SistemaParticulas();
    public readonly Camara Camara = new Camara();

    public float Tiempo { get; private set; }
    public float Sacudida;
    public float DestelloPantalla;
    public Color ColorDestello = Color.White;
    public Hostil Escaneado;
    public float TiempoEscaneo;
    public bool EnCombate { get; private set; }
    public bool JugadorMuerto { get; private set; }

    public int FilaJugador { get; private set; }
    public int ColJugador { get; private set; }

    public event Action<SolicitudDialogo> Dialogo;
    public event Action JugadorMurio;
    public event Action TerminalSolicitada;
    public event Action<string> ZonaCargada;
    public event Action GuardianDespertado;

    private readonly Random azar;
    private float ultimoAvisoBloqueo;
    private float enfriamientoEvento;
    private float tickRadiacion;
    private float tickChequeo;
    private float tiempoMuerto;
    private bool ataquePendiente;
    private bool avisoBaseMostrado;

    public MundoJuego(Nexus sesion, float posX, float posY, bool usarPosicion)
    {
        Sesion = sesion;
        azar = sesion.Azar;
        Zonas = Zona.CrearTodas();
        Sesion.ObjetoDesbordado += AlDesbordarse;

        Zona inicial = BuscarZona(sesion.ZonaActual) ?? Zonas[0];
        CargarZona(inicial, usarPosicion, posX, posY);
        if (!usarPosicion)
        {
            sesion.CheckpointZona = inicial.Nombre;
            sesion.CheckpointX = Jugador.X;
            sesion.CheckpointY = Jugador.Y;
        }
        Camara.Centrar(Jugador.X, Jugador.Y);
    }

    public void Desconectar()
    {
        Sesion.ObjetoDesbordado -= AlDesbordarse;
    }

    public Zona BuscarZona(string nombre)
    {
        foreach (Zona z in Zonas) if (z.Nombre == nombre) return z;
        return null;
    }

    public static float CentroCasilla(int indice) { return (indice + 0.5f) * Zona.Casilla; }

    // ===================================================================== carga de zonas
    public void CargarZona(Zona zona, bool usarPosicion, float x, float y)
    {
        ZonaActual = zona;
        Sesion.ZonaActual = zona.Nombre;
        Mapa = zona.CrearMapa();
        Hostiles.Clear(); Proyectiles.Clear(); Suelo.Clear(); Textos.Clear(); Ondas.Clear(); Tajos.Clear();
        Particulas.Limpiar();
        Escaneado = null;

        // Casillas ya consumidas en esta partida
        for (int f = 0; f < Zona.Alto; f++)
            for (int c = 0; c < Zona.Ancho; c++)
                if (Sesion.EstaEnMundo(zona.Nombre, "t:" + f + ":" + c)) Mapa[f, c] = '.';

        // Enemigos que siguen vivos
        foreach (PuntoSpawn s in zona.Spawns)
        {
            if (Sesion.EstaEnMundo(zona.Nombre, "e:" + s.Id)) continue;
            Hostil h = CrearHostil(s.Tipo, s.Id);
            h.X = CentroCasilla(s.Col); h.Y = CentroCasilla(s.Fila);
            h.OrigenX = h.X; h.OrigenY = h.Y;
            Hostiles.Add(h);
        }

        // Guardián de la anomalía (si fue despertado y aún vive)
        if (Sesion.GuardianActivado && !Sesion.GuardianDerrotado && Sesion.ZonaGuardian == zona.Nombre)
            InvocarGuardian(false);

        if (usarPosicion) { Jugador.X = x; Jugador.Y = y; }
        else { Jugador.X = CentroCasilla(zona.BaseCol); Jugador.Y = CentroCasilla(zona.BaseFila) + 30f; }
        FilaJugador = (int)(Jugador.Y / Zona.Casilla);
        ColJugador = (int)(Jugador.X / Zona.Casilla);
        avisoBaseMostrado = Mapa[Math.Max(0, Math.Min(Zona.Alto - 1, FilaJugador)), Math.Max(0, Math.Min(Zona.Ancho - 1, ColJugador))] == '⌂';

        string clave = "visitada";
        if (!Sesion.EstaEnMundo(zona.Nombre, clave))
        {
            Sesion.AnotarEnMundo(zona.Nombre, clave);
            Sesion.Estadisticas.ZonasVisitadas++;
            Sesion.Notificar("zona");
        }
        Camara.Centrar(Jugador.X, Jugador.Y);
        if (ZonaCargada != null) ZonaCargada(zona.Nombre);
    }

    /// <summary>Viaja a otra realidad (solo desde la base). Aparece sobre el punto de extracción de esa zona.</summary>
    public void Viajar(string nombreZona)
    {
        Zona z = BuscarZona(nombreZona);
        if (z == null) return;
        CargarZona(z, false, 0, 0);
        Sesion.CheckpointZona = z.Nombre;
        Sesion.CheckpointX = CentroCasilla(z.BaseCol);
        Sesion.CheckpointY = CentroCasilla(z.BaseFila) + 30f;
        Sesion.Marcar();
        Sesion.Avisar("Has llegado a " + z.Nombre + " — " + z.Titulo, TipoMensaje.Info);
        Sesion.Sonar("abrir");
        Particulas.Emitir(Jugador.X, Jugador.Y, Color.FromArgb(53, 224, 255), 40, 220f, 0.9f, 4f);
        DestelloPantalla = 0.6f;
        ColorDestello = Color.FromArgb(53, 224, 255);
    }

    private Hostil CrearHostil(TipoHostil tipo, string id)
    {
        Hostil h = FabricaEntidades.Crear(tipo, Sesion.Nivel);
        h.Id = id;
        h.MultDano = Sesion.MultDano;
        h.EscalarVida(Sesion.MultVida);
        h.Anim = (float)azar.NextDouble() * 6f;
        return h;
    }

    private void InvocarGuardian(bool conEfectos)
    {
        // evita duplicados
        foreach (Hostil e in Hostiles) if (e.Subtipo == TipoHostil.Guardian) return;
        Hostil g = CrearHostil(TipoHostil.Guardian, "GUARDIAN");
        g.X = CentroCasilla(ZonaActual.GuardianCol);
        g.Y = CentroCasilla(ZonaActual.GuardianFila);
        g.OrigenX = g.X; g.OrigenY = g.Y;
        g.Agresivo = true;
        g.Estado = EstadoIA.Persecucion;
        g.Persistente = false;
        Hostiles.Add(g);
        if (conEfectos)
        {
            Particulas.Emitir(g.X, g.Y, Color.FromArgb(255, 77, 94), 60, 260f, 1.1f, 5f);
            Ondas.Add(new Onda { X = g.X, Y = g.Y, Radio = 10, RadioMax = 260, Velocidad = 420, Color = Color.FromArgb(255, 77, 94) });
            Sacudida = 0.8f;
        }
    }

    private void AlDesbordarse(Objeto o)
    {
        SoltarObjeto(o, Jugador.X, Jugador.Y + 26f);
        Sesion.Avisar(o.Nombre + " cae al suelo: libera espacio en el inventario para recogerlo.", TipoMensaje.Aviso);
    }

    public void SoltarObjeto(Objeto o, float x, float y)
    {
        ObjetoSuelo s = new ObjetoSuelo();
        s.Objeto = o;
        // pequeño desplazamiento hacia una casilla libre
        float px = x, py = y;
        for (int i = 0; i < 12 && Solido(px, py); i++)
        {
            px = x + (float)(azar.NextDouble() - 0.5) * 70f;
            py = y + (float)(azar.NextDouble() - 0.5) * 70f;
        }
        s.X = px; s.Y = py;
        Suelo.Add(s);
    }

    // ===================================================================== colisiones
    public bool Solido(float px, float py)
    {
        int c = (int)Math.Floor(px / Zona.Casilla);
        int f = (int)Math.Floor(py / Zona.Casilla);
        if (f < 0 || c < 0 || f >= Zona.Alto || c >= Zona.Ancho) return true;
        return Zona.EsSolido(Mapa[f, c]);
    }

    private bool Libre(float x, float y, float r)
    {
        return !Solido(x - r, y - r) && !Solido(x + r, y - r) && !Solido(x - r, y + r) && !Solido(x + r, y + r);
    }

    public char TerrenoEn(float x, float y)
    {
        int c = (int)Math.Floor(x / Zona.Casilla);
        int f = (int)Math.Floor(y / Zona.Casilla);
        if (f < 0 || c < 0 || f >= Zona.Alto || c >= Zona.Ancho) return 'X';
        return Mapa[f, c];
    }

    /// <summary>Mueve una entidad respetando las rocas y el borde del mapa (ejes por separado).</summary>
    public void Mover(Entidad e, float dx, float dy)
    {
        float r = e.Radio * 0.8f;
        float nx = e.X + dx;
        if (Libre(nx, e.Y, r) && !BloqueaEnergia(e, nx, e.Y)) e.X = nx;
        float ny = e.Y + dy;
        if (Libre(e.X, ny, r) && !BloqueaEnergia(e, e.X, ny)) e.Y = ny;
    }

    /// <summary>El cadete no puede entrar en terreno que cuesta más energía de la que tiene (regla original).</summary>
    private bool BloqueaEnergia(Entidad e, float nx, float ny)
    {
        if (!(e is Cadete)) return false;
        int c = (int)Math.Floor(nx / Zona.Casilla), f = (int)Math.Floor(ny / Zona.Casilla);
        if (f == FilaJugador && c == ColJugador) return false;
        if (f < 0 || c < 0 || f >= Zona.Alto || c >= Zona.Ancho) return true;
        int costo = Zona.CostoTerreno(Mapa[f, c]);
        if (costo > 0 && Jugador.Energia <= costo + 1)
        {
            if (Tiempo - ultimoAvisoBloqueo > 2.5f)
            {
                ultimoAvisoBloqueo = Tiempo;
                Sesion.Avisar("Energía insuficiente para cruzar " + Zona.NombreTerreno(Mapa[f, c]).ToLowerInvariant() + ".", TipoMensaje.Aviso);
                Sesion.Sonar("error");
            }
            return true;
        }
        return false;
    }

    // ===================================================================== actualización
    public void Actualizar(float dt, float movX, float movY)
    {
        Tiempo += dt;
        Jugador.Anim += dt;
        Sesion.TiempoJugado += dt;
        if (Sacudida > 0) Sacudida = Math.Max(0, Sacudida - dt);
        if (DestelloPantalla > 0) DestelloPantalla = Math.Max(0, DestelloPantalla - dt);
        if (enfriamientoEvento > 0) enfriamientoEvento -= dt;

        if (!JugadorMuerto)
        {
            ActualizarJugador(dt, movX, movY);
        }
        else
        {
            Jugador.Muerte = Math.Min(1f, Jugador.Muerte + dt / 1.2f);
            tiempoMuerto += dt;
            if (tiempoMuerto > 1.6f && JugadorMurio != null)
            {
                Action a = JugadorMurio;
                tiempoMuerto = -9999f;   // solo una vez
                a();
            }
        }

        ActualizarHostiles(dt);
        ActualizarProyectiles(dt);
        ActualizarOndas(dt);
        ActualizarSuelo(dt);

        for (int i = Tajos.Count - 1; i >= 0; i--) { Tajos[i].Vida -= dt; if (Tajos[i].Vida <= 0) Tajos.RemoveAt(i); }
        for (int i = Textos.Count - 1; i >= 0; i--)
        {
            TextoFlotante t = Textos[i];
            t.Vida -= dt; t.Y -= 34f * dt;
            if (t.Vida <= 0) Textos.RemoveAt(i);
        }
        Particulas.Actualizar(dt);
        AmbienteParticulas(dt);

        if (Escaneado != null)
        {
            TiempoEscaneo -= dt;
            if (!Escaneado.EstaVivo || TiempoEscaneo <= 0 || Escaneado.Distancia(Jugador) > 620f) Escaneado = null;
        }

        // Revisión periódica del estado (resonancia, estado crítico, logros)
        tickChequeo += dt;
        if (tickChequeo >= 1f)
        {
            tickChequeo = 0f;
            if (!JugadorMuerto) Sesion.RevisarEstados();
        }

        Camara.Seguir(Jugador.X, Jugador.Y, dt, Zona.AnchoPx, Zona.AltoPx);
    }

    private float acumuladorAmbiente;
    private void AmbienteParticulas(float dt)
    {
        acumuladorAmbiente += dt;
        if (acumuladorAmbiente < 0.12f) return;
        acumuladorAmbiente = 0f;
        Color c = ColorAmbiente();
        float x = Camara.X + (float)azar.NextDouble() * Camara.Ancho;
        float y = Camara.Y + (float)azar.NextDouble() * Camara.Alto;
        Particulas.Flotar(x, y, Color.FromArgb(160, c), 2.4f, 2f);
    }

    public Color ColorAmbiente()
    {
        if (ZonaActual.Nombre == "IRIS-02") return Color.FromArgb(80, 220, 255);
        if (ZonaActual.Nombre == "IRIS-03") return Color.FromArgb(255, 90, 120);
        return Color.FromArgb(150, 190, 255);
    }

    // ===================================================================== jugador
    private void ActualizarJugador(float dt, float movX, float movY)
    {
        Cadete j = Jugador;
        if (j.Invulnerable > 0) j.Invulnerable -= dt;
        if (j.CooldownAtaque > 0) j.CooldownAtaque -= dt;
        if (j.CooldownHabilidad > 0) j.CooldownHabilidad -= dt;
        if (j.CooldownDash > 0) j.CooldownDash -= dt;
        if (j.TiempoAtaque > 0) j.TiempoAtaque -= dt;
        if (j.TiempoHerido > 0) j.TiempoHerido -= dt;

        // Golpe en el instante central de la animación de ataque
        if (ataquePendiente && j.TiempoAtaque <= 0.14f)
        {
            ataquePendiente = false;
            ResolverGolpe();
        }

        float lon = (float)Math.Sqrt(movX * movX + movY * movY);
        j.Moviendose = lon > 0.01f;
        if (j.TiempoDash > 0)
        {
            j.TiempoDash -= dt;
            Mover(j, j.DashDirX * 560f * dt, j.DashDirY * 560f * dt);
            if (azar.Next(2) == 0) Particulas.Emitir(j.X, j.Y + 8, Color.FromArgb(53, 224, 255), 1, 40f, 0.35f, 5f);
        }
        else if (j.Moviendose)
        {
            movX /= lon; movY /= lon;
            j.DirX = movX; j.DirY = movY;
            float mult = MultiplicadorTerreno(TerrenoEn(j.X, j.Y));
            if (j.TiempoAtaque > 0) mult *= 0.55f;
            Mover(j, movX * VelocidadBase * mult * dt, movY * VelocidadBase * mult * dt);
        }

        // Casilla actual
        int c = (int)Math.Floor(j.X / Zona.Casilla), f = (int)Math.Floor(j.Y / Zona.Casilla);
        c = Math.Max(0, Math.Min(Zona.Ancho - 1, c));
        f = Math.Max(0, Math.Min(Zona.Alto - 1, f));
        if (c != ColJugador || f != FilaJugador)
        {
            FilaJugador = f; ColJugador = c;
            AlEntrarCasilla(f, c);
        }

        // Radiación continua
        if (Mapa[FilaJugador, ColJugador] == '☢')
        {
            tickRadiacion += dt;
            if (tickRadiacion >= 1.2f)
            {
                tickRadiacion = 0f;
                double p = j.PerderEnergiaNoLetal(2);
                j.PerderEstabilidad(1);
                if (p > 0) Texto(j.X, j.Y - 28, "-" + (int)p + " ☢", Color.FromArgb(160, 255, 80));
            }
        }
        else tickRadiacion = 0f;

        if (j.EstaVivo == false) MatarJugador();
    }

    private static float MultiplicadorTerreno(char t)
    {
        switch (t)
        {
            case '^': return 0.55f;
            case '~': return 0.62f;
            case '#': return 0.80f;
            case '≈': return 0.85f;
            case '-': return 1.10f;
            default: return 1f;
        }
    }

    private void MatarJugador()
    {
        if (JugadorMuerto) return;
        JugadorMuerto = true;
        tiempoMuerto = 0f;
        Jugador.Muerte = 0f;
        Sesion.Estadisticas.Muertes++;
        Sesion.Marcar();
        Sesion.Sonar("jugador_muere");
        Particulas.Emitir(Jugador.X, Jugador.Y, Color.FromArgb(255, 77, 94), 50, 240f, 1.0f, 4f);
        Sacudida = 0.6f;
        foreach (Hostil h in Hostiles) { h.Estado = EstadoIA.Reposo; h.Agresivo = false; }
        Escaneado = null;
        Sesion.EvaluarLogros();
    }

    /// <summary>Reaparece en el último punto de control con la energía parcialmente restaurada.</summary>
    public void Reaparecer()
    {
        Zona z = BuscarZona(Sesion.CheckpointZona) ?? Zonas[0];
        float cx = Sesion.CheckpointX, cy = Sesion.CheckpointY;
        if (cx <= 0 || cy <= 0) { cx = CentroCasilla(z.BaseCol); cy = CentroCasilla(z.BaseFila) + 30f; }
        JugadorMuerto = false;
        tiempoMuerto = 0f;
        Jugador.Reaparecer(Jugador.EnergiaMaxima * 0.6, 40);
        if (z != ZonaActual) CargarZona(z, true, cx, cy);
        else
        {
            Jugador.X = cx; Jugador.Y = cy;
            foreach (Hostil h in Hostiles) { h.Estado = EstadoIA.Reposo; h.Agresivo = false; if (h.Subtipo != TipoHostil.Guardian) { h.X = h.OrigenX; h.Y = h.OrigenY; } }
        }
        FilaJugador = (int)(Jugador.Y / Zona.Casilla);
        ColJugador = (int)(Jugador.X / Zona.Casilla);
        Camara.Centrar(Jugador.X, Jugador.Y);
        Particulas.Emitir(Jugador.X, Jugador.Y, Color.FromArgb(77, 255, 176), 40, 200f, 0.9f, 4f);
        DestelloPantalla = 0.5f; ColorDestello = Color.FromArgb(77, 255, 176);
        Sesion.Avisar("Has reaparecido en el último punto de control.", TipoMensaje.Exito);
        Sesion.Sonar("checkpoint");
        Sesion.Marcar();
    }

    /// <summary>Vuelve al punto de control sin penalización (opción "Reiniciar desde un punto válido").</summary>
    public void VolverAlCheckpoint()
    {
        Zona z = BuscarZona(Sesion.CheckpointZona) ?? Zonas[0];
        float cx = Sesion.CheckpointX, cy = Sesion.CheckpointY;
        if (cx <= 0 || cy <= 0) { cx = CentroCasilla(z.BaseCol); cy = CentroCasilla(z.BaseFila) + 30f; }
        if (z != ZonaActual) CargarZona(z, true, cx, cy);
        else { Jugador.X = cx; Jugador.Y = cy; }
        foreach (Hostil h in Hostiles) { h.Estado = EstadoIA.Reposo; h.Agresivo = false; }
        FilaJugador = (int)(Jugador.Y / Zona.Casilla);
        ColJugador = (int)(Jugador.X / Zona.Casilla);
        Camara.Centrar(Jugador.X, Jugador.Y);
        Jugador.Invulnerable = 1.5f;
        Particulas.Emitir(Jugador.X, Jugador.Y, Color.FromArgb(53, 224, 255), 30, 180f, 0.8f, 4f);
        Sesion.Avisar("Has vuelto al punto de control.", TipoMensaje.Info);
        Sesion.Marcar();
    }

    // ===================================================================== acciones del jugador
    private Hostil MasCercano(float maxDist, bool soloDelante)
    {
        Hostil mejor = null; float md = maxDist;
        foreach (Hostil h in Hostiles)
        {
            if (!h.EstaVivo || h.Estado == EstadoIA.Muriendo) continue;
            float d = h.Distancia(Jugador) - h.Radio;
            if (d >= md) continue;
            if (soloDelante)
            {
                float dx = h.X - Jugador.X, dy = h.Y - Jugador.Y;
                float l = (float)Math.Sqrt(dx * dx + dy * dy);
                if (l > 0.01f && (dx / l) * Jugador.DirX + (dy / l) * Jugador.DirY < 0.15f && d > 30f) continue;
            }
            md = d; mejor = h;
        }
        return mejor;
    }

    public Hostil EntidadCercana(float distancia) { return MasCercano(distancia, false); }

    public void Atacar()
    {
        Cadete j = Jugador;
        if (JugadorMuerto || j.CooldownAtaque > 0 || j.TiempoDash > 0) return;
        Hostil h = MasCercano(150f, true);
        if (h != null) j.MirarHacia(h.X, h.Y);
        j.CooldownAtaque = 0.42f;
        j.TiempoAtaque = 0.30f;
        ataquePendiente = true;
        Sesion.Sonar("ataque");
    }

    private void ResolverGolpe()
    {
        Cadete j = Jugador;
        Tajo t = new Tajo { X = j.X, Y = j.Y, DirX = j.DirX, DirY = j.DirY };
        Tajos.Add(t);
        Hostil objetivo = null; float md = 9999f;
        foreach (Hostil h in Hostiles)
        {
            if (!h.EstaVivo || h.Estado == EstadoIA.Muriendo) continue;
            float dx = h.X - j.X, dy = h.Y - j.Y;
            float l = (float)Math.Sqrt(dx * dx + dy * dy);
            float alcance = 74f + h.Radio;
            if (l > alcance) continue;
            float cos = l < 0.01f ? 1f : (dx / l) * j.DirX + (dy / l) * j.DirY;
            if (cos < 0.12f && l > 30f + h.Radio) continue;
            if (l < md) { md = l; objetivo = h; }
        }
        if (objetivo == null) return;
        AplicarGolpeJugador(objetivo, 1.0, true);
        t.Critico = j.UltimoAtaqueAPuntoDebil;
    }

    private void AplicarGolpeJugador(Hostil h, double mult, bool cuerpoACuerpo)
    {
        Cadete j = Jugador;
        double real = j.Atacar(h, azar, mult, cuerpoACuerpo);
        Sesion.Estadisticas.DanoCausado += real;
        Sesion.Marcar();
        h.Aturdido = 0.18f;
        h.Agresivo = true;
        if (h.Estado == EstadoIA.Reposo) h.Estado = EstadoIA.Persecucion;
        float dx = h.X - j.X, dy = h.Y - j.Y;
        float l = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
        float fuerza = h.Subtipo == TipoHostil.Guardian ? 60f : 230f;
        h.EmpujeX = dx / l * fuerza; h.EmpujeY = dy / l * fuerza;

        string txt = ((int)real).ToString();
        Color col = Color.FromArgb(255, 255, 255);
        float esc = 1f;
        if (j.UltimoAtaqueAPuntoDebil) { txt += "!"; col = Color.FromArgb(255, 220, 80); esc = 1.5f; Sesion.Avisar("¡Impacto en el punto débil!", TipoMensaje.Exito); }
        else if (j.UltimoAtaqueConModulo) { col = Color.FromArgb(255, 179, 71); esc = 1.2f; }
        Robot r = h as Robot;
        if (r != null && r.UltimoAmortiguado) { col = Color.FromArgb(150, 170, 200); Texto(h.X, h.Y - 52, "BLINDAJE", Color.FromArgb(150, 170, 200), 0.9f); }
        if (r != null && r.UltimoAnuloDefensa) Texto(h.X, h.Y - 52, "DEFENSA ANULADA", Color.FromArgb(255, 220, 80), 0.9f);
        Texto(h.X, h.Y - 30, txt, col, esc);
        Particulas.Emitir(h.X, h.Y, j.UltimoAtaqueConModulo ? Color.FromArgb(255, 179, 71) : Color.FromArgb(255, 255, 255), 10, 200f, 0.4f, 3f);
        Sesion.Sonar("golpe");
        Sacudida = Math.Max(Sacudida, 0.1f);

        if (!h.EstaVivo) MatarHostil(h);
    }

    public void Habilidad()
    {
        Cadete j = Jugador;
        if (JugadorMuerto || j.CooldownHabilidad > 0 || j.TiempoDash > 0) return;
        if (j.Energia <= 7) { Sesion.Avisar("Energía insuficiente para la Descarga NEXUS.", TipoMensaje.Aviso); Sesion.Sonar("error"); return; }
        Hostil h = MasCercano(420f, true);
        if (h != null) j.MirarHacia(h.X, h.Y);
        j.PerderEnergia(6);
        j.CooldownHabilidad = 1.1f;
        j.TiempoAtaque = 0.2f;
        Proyectil p = new Proyectil();
        p.X = j.X + j.DirX * 18f; p.Y = j.Y + j.DirY * 18f;
        p.VX = j.DirX * 560f; p.VY = j.DirY * 560f;
        p.DelJugador = true;
        p.Vida = 0.85f;
        p.Radio = 9f;
        p.Color = Color.FromArgb(53, 224, 255);
        Proyectiles.Add(p);
        Sesion.Sonar("disparo");
        Particulas.Emitir(p.X, p.Y, p.Color, 8, 150f, 0.3f, 3f);
        Sesion.Marcar();
    }

    public void Escanear()
    {
        Cadete j = Jugador;
        if (JugadorMuerto) return;
        Hostil h = MasCercano(340f, false);
        if (h == null) { Sesion.Avisar("No hay entidades al alcance del escáner.", TipoMensaje.Aviso); Sesion.Sonar("error"); return; }
        if (j.Clase != ClaseExplorador.Analista)
        {
            if (j.Energia <= 3) { Sesion.Avisar("Energía insuficiente para escanear.", TipoMensaje.Aviso); Sesion.Sonar("error"); return; }
            j.PerderEnergia(2);
        }
        Escaneado = h;
        TiempoEscaneo = 8f;
        Ondas.Add(new Onda { X = j.X, Y = j.Y, Radio = 8, RadioMax = 340, Velocidad = 700, Color = Color.FromArgb(53, 224, 255) });
        Sesion.Sonar("escaneo");
        Sesion.Avisar("Análisis de " + h.Nombre + " completado.", TipoMensaje.Info);
        Sesion.Marcar();
    }

    public void Impulso()
    {
        Cadete j = Jugador;
        if (JugadorMuerto || j.CooldownDash > 0 || j.TiempoDash > 0) return;
        if (j.Energia <= 4) { Sesion.Avisar("Energía insuficiente para el impulso.", TipoMensaje.Aviso); Sesion.Sonar("error"); return; }
        j.PerderEnergiaNoLetal(3);
        j.CooldownDash = 1.0f;
        j.TiempoDash = 0.17f;
        j.DashDirX = j.DirX; j.DashDirY = j.DirY;
        j.Invulnerable = Math.Max(j.Invulnerable, 0.30f);
        Sesion.Sonar("dash");
    }

    /// <summary>Usa el objeto de la ranura indicada (teclas 1-8).</summary>
    public void UsarRanura(int indice)
    {
        if (JugadorMuerto) return;
        Objeto o = Sesion.Inventario.En(indice);
        if (o == null) return;
        Hostil objetivo = Escaneado ?? MasCercano(360f, false);
        bool ok = Sesion.UsarObjeto(o, objetivo);
        if (ok)
        {
            Color c = Color.FromArgb(77, 255, 176);
            if (o.Tipo == TipoObjeto.Escudo) c = Color.FromArgb(53, 160, 255);
            else if (o.Tipo == TipoObjeto.ModuloAtaque) c = Color.FromArgb(255, 179, 71);
            else if (o.Tipo == TipoObjeto.Analizador) c = Color.FromArgb(53, 224, 255);
            else if (o.Tipo == TipoObjeto.ModuloDesconocido || o.Tipo == TipoObjeto.NucleoResonancia) c = Color.FromArgb(182, 92, 255);
            Particulas.Emitir(Jugador.X, Jugador.Y, c, 22, 150f, 0.7f, 3.5f);
            Ondas.Add(new Onda { X = Jugador.X, Y = Jugador.Y, Radio = 8, RadioMax = 70, Velocidad = 180, Color = c });
        }
    }

    public void Interactuar()
    {
        if (JugadorMuerto) return;
        bool cercaDeBase = false;
        for (int df = -1; df <= 1; df++)
            for (int dc = -1; dc <= 1; dc++)
            {
                int f = FilaJugador + df, c = ColJugador + dc;
                if (f >= 0 && c >= 0 && f < Zona.Alto && c < Zona.Ancho && Mapa[f, c] == '⌂') cercaDeBase = true;
            }
        if (cercaDeBase)
        {
            // si ya estás en la base con el guardián derrotado, la extracción se completa al interactuar
            Objetivo pendiente = Sesion.MisionPrincipal.Pendiente;
            if (pendiente != null && pendiente.Clave == "extraccion") TileBase();
            if (TerminalSolicitada != null) TerminalSolicitada();
            return;
        }

        foreach (ObjetoSuelo s in Suelo)
        {
            if (Jugador.Distancia(s.X, s.Y) < 56f && IntentarRecoger(s)) return;
        }
        Sesion.Avisar("No hay nada con lo que interactuar aquí. La terminal está junto a la base (⌂).", TipoMensaje.Info);
    }

    public bool EnBase
    {
        get
        {
            for (int df = -1; df <= 1; df++)
                for (int dc = -1; dc <= 1; dc++)
                {
                    int f = FilaJugador + df, c = ColJugador + dc;
                    if (f >= 0 && c >= 0 && f < Zona.Alto && c < Zona.Ancho && Mapa[f, c] == '⌂') return true;
                }
            return false;
        }
    }

    public void Texto(float x, float y, string texto, Color color, float escala = 1f)
    {
        TextoFlotante t = new TextoFlotante();
        t.X = x; t.Y = y; t.Texto = texto; t.Color = color; t.Escala = escala;
        t.Vida = t.VidaMax = 0.95f;
        Textos.Add(t);
    }

    // ===================================================================== objetos del suelo
    private void ActualizarSuelo(float dt)
    {
        for (int i = Suelo.Count - 1; i >= 0; i--)
        {
            ObjetoSuelo s = Suelo[i];
            s.Tiempo += dt;
            if (s.Inmunidad > 0) { s.Inmunidad -= dt; continue; }
            if (!JugadorMuerto && Jugador.Distancia(s.X, s.Y) < 30f && !Sesion.Inventario.EstaLleno)
            {
                if (IntentarRecoger(s)) { }
            }
        }
    }

    private bool IntentarRecoger(ObjetoSuelo s)
    {
        if (!Sesion.RecogerObjeto(s.Objeto)) { Sesion.Sonar("error"); return false; }
        Suelo.Remove(s);
        Sesion.Sonar("recoger");
        Sesion.Avisar("Recogiste " + s.Objeto.Nombre + ".", TipoMensaje.Exito);
        Particulas.Emitir(s.X, s.Y, Color.FromArgb(255, 220, 80), 14, 120f, 0.6f, 3f);
        return true;
    }
}

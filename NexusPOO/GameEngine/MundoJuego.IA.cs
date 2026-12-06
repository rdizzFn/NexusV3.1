using NexusPOO.Entities;
using NexusPOO.Models;
using NexusPOO.Systems;

namespace NexusPOO.GameEngine;

public partial class MundoJuego
{
    // ===================================================================== inteligencia de los hostiles
    private void ActualizarHostiles(float dt)
    {
        bool combate = false;
        for (int i = Hostiles.Count - 1; i >= 0; i--)
        {
            Hostil h = Hostiles[i];
            h.Anim += dt;
            if (h.TiempoHerido > 0) h.TiempoHerido -= dt;

            if (h.Estado == EstadoIA.Muriendo)
            {
                h.Muerte += dt / 0.55f;
                if (h.Muerte >= 1f) Hostiles.RemoveAt(i);
                continue;
            }

            float distancia = h.Distancia(Jugador);
            if (h.Espera > 0) h.Espera -= dt;

            // empuje por impacto
            if (Math.Abs(h.EmpujeX) > 1f || Math.Abs(h.EmpujeY) > 1f)
            {
                Mover(h, h.EmpujeX * dt, h.EmpujeY * dt);
                float k = (float)Math.Pow(0.002, dt);
                h.EmpujeX *= k; h.EmpujeY *= k;
            }
            if (h.Aturdido > 0) { h.Aturdido -= dt; continue; }

            switch (h.Estado)
            {
                case EstadoIA.Reposo: IA_Reposo(h, dt, distancia); break;
                case EstadoIA.Persecucion: IA_Persecucion(h, dt, distancia); break;
                case EstadoIA.Preparando: IA_Preparando(h, dt); break;
                case EstadoIA.Recuperando:
                    h.Temporizador += dt;
                    if (h.Temporizador >= (h.Subtipo == TipoHostil.Guardian ? 0.5f : 0.35f)) { h.Estado = EstadoIA.Persecucion; h.Temporizador = 0; }
                    break;
            }

            if (h.Estado == EstadoIA.Persecucion || h.Estado == EstadoIA.Preparando || h.Estado == EstadoIA.Recuperando)
                if (distancia < 560f) combate = true;
        }

        // separación entre hostiles para que no se apilen
        for (int a = 0; a < Hostiles.Count; a++)
            for (int b = a + 1; b < Hostiles.Count; b++)
            {
                Hostil p = Hostiles[a], q = Hostiles[b];
                float dx = q.X - p.X, dy = q.Y - p.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                float min = p.Radio + q.Radio;
                if (d < min && d > 0.01f)
                {
                    float push = (min - d) * 0.5f;
                    Mover(p, -dx / d * push, -dy / d * push);
                    Mover(q, dx / d * push, dy / d * push);
                }
            }

        // separación con el jugador
        if (!JugadorMuerto)
        {
            foreach (Hostil h in Hostiles)
            {
                if (h.Estado == EstadoIA.Muriendo) continue;
                float dx = Jugador.X - h.X, dy = Jugador.Y - h.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                float min = (h.Radio + Jugador.Radio) * 0.85f;
                if (d < min && d > 0.01f && Jugador.TiempoDash <= 0)
                    Mover(Jugador, dx / d * (min - d) * 0.6f, dy / d * (min - d) * 0.6f);
            }
        }
        EnCombate = combate && !JugadorMuerto;
    }

    private void IA_Reposo(Hostil h, float dt, float distancia)
    {
        // merodeo suave alrededor del origen
        h.Temporizador -= dt;
        if (h.Temporizador <= 0)
        {
            h.Temporizador = 1.8f + (float)azar.NextDouble() * 2.5f;
            double ang = azar.NextDouble() * Math.PI * 2;
            float r = (float)azar.NextDouble() * 70f;
            h.DestinoX = h.OrigenX + (float)Math.Cos(ang) * r;
            h.DestinoY = h.OrigenY + (float)Math.Sin(ang) * r;
        }
        float dx = h.DestinoX - h.X, dy = h.DestinoY - h.Y;
        float l = (float)Math.Sqrt(dx * dx + dy * dy);
        if (l > 6f)
        {
            h.DirX = dx / l; h.DirY = dy / l;
            Mover(h, h.DirX * h.Velocidad * 0.35f * dt, h.DirY * h.Velocidad * 0.35f * dt);
        }
        if (h.Energia < h.EnergiaMaxima) h.Curar(2.5 * dt);

        float radio = h.Agresivo ? h.RadioAgro * 1.5f : h.RadioAgro;
        if (!JugadorMuerto && distancia < radio && (h.Subtipo != TipoHostil.Guardian || true))
        {
            h.Estado = EstadoIA.Persecucion;
            h.Temporizador = 0;
            if (h.Subtipo == TipoHostil.Guardian || distancia < h.RadioAgro * 0.7f) Sesion.Sonar("alerta");
            Texto(h.X, h.Y - 44, "!", Color.FromArgb(255, 77, 94), 1.4f);
        }
    }

    private void IA_Persecucion(Hostil h, float dt, float distancia)
    {
        if (JugadorMuerto) { h.Estado = EstadoIA.Reposo; return; }
        if (h.Subtipo != TipoHostil.Guardian && distancia > h.RadioAgro * 1.9f)
        {
            h.Estado = EstadoIA.Reposo; h.Agresivo = false; h.DestinoX = h.OrigenX; h.DestinoY = h.OrigenY; h.Temporizador = 3f;
            return;
        }
        h.MirarHacia(Jugador.X, Jugador.Y);
        float vel = h.Velocidad;
        Enemigo e = h as Enemigo;
        if (e != null && e.Enfurecido) vel *= 1.3f;

        if (h.AtacaADistancia)
        {
            float ideal = 220f;
            float perp = (float)Math.Sin(Tiempo * 1.3f + h.Anim);
            if (distancia > ideal + 50f) Mover(h, h.DirX * vel * dt, h.DirY * vel * dt);
            else if (distancia < ideal - 70f) Mover(h, -h.DirX * vel * 0.8f * dt, -h.DirY * vel * 0.8f * dt);
            else Mover(h, -h.DirY * perp * vel * 0.4f * dt, h.DirX * perp * vel * 0.4f * dt);
            if (h.Espera <= 0 && distancia < 400f) { h.Estado = EstadoIA.Preparando; h.Temporizador = 0; h.AtaqueGolpeo = false; }
        }
        else
        {
            if (distancia > h.AlcanceAtaque * 0.8f) Mover(h, h.DirX * vel * dt, h.DirY * vel * dt);
            if (h.Espera <= 0 && distancia <= h.AlcanceAtaque + 10f) { h.Estado = EstadoIA.Preparando; h.Temporizador = 0; h.AtaqueGolpeo = false; }
        }
    }

    private float TiempoPreparacion(Hostil h)
    {
        if (h.Subtipo == TipoHostil.Guardian) return 0.7f;
        if (h.AtacaADistancia) return 0.55f;
        if (h.Subtipo == TipoHostil.Automata) return 0.6f;
        return 0.45f;
    }

    private void IA_Preparando(Hostil h, float dt)
    {
        h.Temporizador += dt;
        if (!JugadorMuerto) h.MirarHacia(Jugador.X, Jugador.Y);
        if (h.Temporizador < TiempoPreparacion(h)) return;

        EjecutarAtaqueHostil(h);
        h.Estado = EstadoIA.Recuperando;
        h.Temporizador = 0;
        h.Espera = h.Subtipo == TipoHostil.Guardian ? 1.5f : (h.AtacaADistancia ? 1.7f : 1.2f);
        Robot r = h as Robot;
        if (r != null && r.IntentarReactivarDefensa(azar)) Texto(h.X, h.Y - 48, "DEFENSA", Color.FromArgb(150, 170, 200), 0.85f);
    }

    /// <summary>Progreso 0..1 del aviso de ataque (para dibujar el círculo de advertencia).</summary>
    public float ProgresoPreparacion(Hostil h)
    {
        if (h.Estado != EstadoIA.Preparando) return 0f;
        return Math.Min(1f, h.Temporizador / TiempoPreparacion(h));
    }

    private void EjecutarAtaqueHostil(Hostil h)
    {
        Enemigo e = h as Enemigo;
        if (h.AtacaADistancia)
        {
            Proyectil p = new Proyectil();
            p.X = h.X; p.Y = h.Y - 6;
            float dx = Jugador.X - h.X, dy = Jugador.Y - h.Y;
            float l = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
            p.VX = dx / l * 360f; p.VY = dy / l * 360f;
            p.Vida = 1.6f;
            p.Radio = 8f;
            p.DelJugador = false;
            p.Origen = h;
            p.Color = Color.FromArgb(255, 220, 80);
            Proyectiles.Add(p);
            Sesion.Sonar("disparo");
            Particulas.Emitir(h.X, h.Y, p.Color, 6, 100f, 0.25f, 3f);
            return;
        }

        if (e != null && e.EsJefe && e.ProximoEsPulso)
        {
            e.ContarTurno();
            Ondas.Add(new Onda { X = h.X, Y = h.Y, Radio = 20, RadioMax = 300, Velocidad = 360, Color = Color.FromArgb(255, 77, 94), Danina = true, Origen = e });
            Sesion.Sonar("pulso");
            Sesion.Avisar("¡PULSO DE ANOMALÍA! Usa el impulso para esquivar la onda.", TipoMensaje.Peligro);
            Sacudida = 0.6f;
            return;
        }

        // golpe cuerpo a cuerpo
        float rango = h.AlcanceAtaque + 18f;
        if (JugadorMuerto || h.Distancia(Jugador) > rango + Jugador.Radio) { Particulas.Emitir(h.X + h.DirX * 30f, h.Y + h.DirY * 30f, Color.FromArgb(200, 200, 220), 5, 80f, 0.25f, 3f); return; }
        if (!PuedeRecibirDano())
        {
            if (!JugadorMuerto) Texto(Jugador.X, Jugador.Y - 30, "ESQUIVA", Color.FromArgb(53, 224, 255), 0.9f);
            return;
        }
        ResultadoAtaque r;
        if (e != null) r = e.Atacar(Jugador, azar);
        else { Robot rb = (Robot)h; r = rb.Atacar(Jugador, azar); }
        ProcesarGolpeAlJugador(h, r);
    }

    /// <summary>Aplica los efectos visuales y de estado de un golpe ya calculado (respeta la invulnerabilidad).</summary>
    private void ProcesarGolpeAlJugador(Hostil origen, ResultadoAtaque r)
    {
        Cadete j = Jugador;
        // La invulnerabilidad se comprueba antes de aplicar el daño (ver GolpearJugador)
        Sesion.Estadisticas.DanoRecibido += r.Real;
        Sesion.Marcar();
        j.Invulnerable = origen.Subtipo == TipoHostil.Guardian ? 0.7f : 0.5f;
        Texto(j.X, j.Y - 30, "-" + (int)r.Real, Color.FromArgb(255, 77, 94), r.Pulso ? 1.6f : 1.1f);
        if (r.Absorbido > 0) Texto(j.X + 18, j.Y - 14, "🛡" + (int)r.Absorbido, Color.FromArgb(53, 160, 255), 0.8f);
        if (r.Cura > 0) Texto(origen.X, origen.Y - 40, "+" + (int)r.Cura, Color.FromArgb(77, 255, 176), 0.9f);
        if (r.Interferencia) Texto(j.X, j.Y - 50, "-3 EST", Color.FromArgb(182, 92, 255), 0.9f);
        if (r.Furia) Texto(origen.X, origen.Y - 56, "FURIA", Color.FromArgb(255, 77, 94), 1f);
        Particulas.Emitir(j.X, j.Y, Color.FromArgb(255, 77, 94), 14, 200f, 0.45f, 3.5f);
        Sesion.Sonar("herido");
        Sacudida = Math.Max(Sacudida, r.Pulso ? 0.5f : 0.25f);
        DestelloPantalla = 0.18f; ColorDestello = Color.FromArgb(255, 60, 80);
        float dx = j.X - origen.X, dy = j.Y - origen.Y;
        float l = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
        Mover(j, dx / l * 16f, dy / l * 16f);
        if (!j.EstaVivo) MatarJugador();
    }

    /// <summary>Punto único de daño recibido: respeta invulnerabilidad e impulso.</summary>
    private bool PuedeRecibirDano() { return !JugadorMuerto && Jugador.Invulnerable <= 0 && Jugador.TiempoDash <= 0; }

    // ===================================================================== proyectiles y ondas
    private void ActualizarProyectiles(float dt)
    {
        for (int i = Proyectiles.Count - 1; i >= 0; i--)
        {
            Proyectil p = Proyectiles[i];
            p.Vida -= dt;
            p.X += p.VX * dt; p.Y += p.VY * dt;
            if (p.Vida <= 0 || Solido(p.X, p.Y))
            {
                Particulas.Emitir(p.X, p.Y, p.Color, 6, 120f, 0.3f, 2.5f);
                Proyectiles.RemoveAt(i);
                continue;
            }
            if (p.DelJugador)
            {
                Hostil golpeado = null;
                foreach (Hostil h in Hostiles)
                {
                    if (!h.EstaVivo || h.Estado == EstadoIA.Muriendo) continue;
                    float dx = h.X - p.X, dy = h.Y - p.Y;
                    if (dx * dx + dy * dy < (h.Radio + p.Radio) * (h.Radio + p.Radio)) { golpeado = h; break; }
                }
                if (golpeado != null)
                {
                    AplicarGolpeJugador(golpeado, 1.2, false);
                    Ondas.Add(new Onda { X = p.X, Y = p.Y, Radio = 4, RadioMax = 46, Velocidad = 200, Color = p.Color });
                    Proyectiles.RemoveAt(i);
                }
            }
            else if (!JugadorMuerto)
            {
                float dx = Jugador.X - p.X, dy = Jugador.Y - p.Y;
                if (dx * dx + dy * dy < (Jugador.Radio + p.Radio) * (Jugador.Radio + p.Radio))
                {
                    if (PuedeRecibirDano())
                    {
                        Robot r = p.Origen as Robot;
                        ResultadoAtaque res = new ResultadoAtaque();
                        double dano = r != null ? r.CalcularDescarga(azar) : 6;
                        res.Real = Jugador.RecibirDano(dano);
                        res.Absorbido = Jugador.UltimoAbsorbido;
                        ProcesarGolpeAlJugador(p.Origen ?? (Hostil)Hostiles[0], res);
                        Proyectiles.RemoveAt(i);
                    }
                }
            }
        }
    }

    private void ActualizarOndas(float dt)
    {
        for (int i = Ondas.Count - 1; i >= 0; i--)
        {
            Onda o = Ondas[i];
            o.Radio += o.Velocidad * dt;
            if (o.Danina && !o.Aplicada && !JugadorMuerto)
            {
                float d = Jugador.Distancia(o.X, o.Y);
                if (Math.Abs(d - o.Radio) < 26f && PuedeRecibirDano() && o.Origen != null)
                {
                    o.Aplicada = true;
                    ResultadoAtaque r = o.Origen.AtacarPulso(Jugador, azar);
                    ProcesarGolpeAlJugador(o.Origen, r);
                }
            }
            if (o.Radio >= o.RadioMax) Ondas.RemoveAt(i);
        }
    }

    // ===================================================================== muerte de hostiles y recompensas
    private void MatarHostil(Hostil h)
    {
        if (h.Estado == EstadoIA.Muriendo) return;
        h.Estado = EstadoIA.Muriendo;
        h.Muerte = 0f;
        bool jefe = h.Subtipo == TipoHostil.Guardian;

        int xp = (int)Math.Round(h.XpRecompensa * Sesion.MultXp);
        Sesion.GanarXp(xp);
        Texto(h.X, h.Y - 60, "+" + xp + " XP", Color.FromArgb(77, 255, 176), 1.1f);
        Sesion.Estadisticas.EntidadesDerrotadas++;
        if (h.Persistente && !string.IsNullOrEmpty(h.Id)) Sesion.AnotarEnMundo(ZonaActual.Nombre, "e:" + h.Id);
        Sesion.Marcar();

        Color col = jefe ? Color.FromArgb(255, 77, 94) : Color.FromArgb(182, 92, 255);
        Particulas.Emitir(h.X, h.Y, col, jefe ? 90 : 28, jefe ? 340f : 220f, 0.9f, jefe ? 5f : 3.5f);
        Ondas.Add(new Onda { X = h.X, Y = h.Y, Radio = 6, RadioMax = jefe ? 220 : 90, Velocidad = jefe ? 420 : 260, Color = col });
        Sesion.Sonar("enemigo_muere");
        Sacudida = Math.Max(Sacudida, jefe ? 0.9f : 0.2f);

        // Recompensas: 50% de soltar un objeto (jefe: siempre, dos objetos)
        if (jefe || azar.Next(100) < 50) SoltarObjeto(Objeto.Aleatorio(azar), h.X, h.Y);
        if (jefe) SoltarObjeto(Objeto.Aleatorio(azar), h.X + 20, h.Y + 12);

        Sesion.Notificar("derrotar");
        if (jefe)
        {
            Sesion.GuardianDerrotado = true;
            Sesion.Estadisticas.JefesDerrotados++;
            Sesion.Notificar("entidad");
            Sesion.Avisar("El guardián se desintegra. Regresa al punto de extracción (⌂) para completar la misión.", TipoMensaje.Mision);
            DestelloPantalla = 0.7f; ColorDestello = Color.FromArgb(255, 220, 160);
        }
        if (Escaneado == h) Escaneado = null;
        Sesion.EvaluarLogros();
    }

    /// <summary>¿Hay un guardián vivo en la zona? (para el HUD).</summary>
    public Hostil Guardian
    {
        get
        {
            foreach (Hostil h in Hostiles) if (h.Subtipo == TipoHostil.Guardian && h.EstaVivo) return h;
            return null;
        }
    }
}

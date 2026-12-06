using NexusPOO.Entities;
using NexusPOO.Models;
using NexusPOO.Systems;

namespace NexusPOO.GameEngine;

/// <summary>Efectos de las casillas especiales y eventos aleatorios (portados de la exploración original).</summary>
public partial class MundoJuego
{
    private void ConsumirCasilla(int f, int c)
    {
        Mapa[f, c] = '.';
        Sesion.AnotarEnMundo(ZonaActual.Nombre, "t:" + f + ":" + c);
    }

    private void Pedir(SolicitudDialogo s)
    {
        if (Dialogo != null) Dialogo(s);
    }

    private SolicitudDialogo Crear(string titulo, string tipo, Color acento, params string[] lineas)
    {
        SolicitudDialogo s = new SolicitudDialogo();
        s.Titulo = titulo;
        s.Tipo = tipo;
        s.Acento = acento;
        s.Lineas.AddRange(lineas);
        return s;
    }

    /// <summary>Se llama cada vez que el jugador entra en una casilla nueva.</summary>
    private void AlEntrarCasilla(int f, int c)
    {
        char t = Mapa[f, c];
        int costo = Zona.CostoTerreno(t);
        if (costo > 0)
        {
            Jugador.PerderEnergia(costo);
            Texto(Jugador.X, Jugador.Y - 26, "-" + costo, Color.FromArgb(255, 200, 90), 0.75f);
            if (!Jugador.EstaVivo) return;
        }

        switch (t)
        {
            case '⚠': TileAnomalia(f, c); break;
            case '◆': TileRecurso(f, c); break;
            case '⌂': TileBase(); break;
            case '●': TileInformacion(f, c, "PUNTO DE INTERÉS", "Has llegado a un punto de interés registrado por NEXUS."); break;
            case '◉': TileInformacion(f, c, "SEÑAL ACTIVA", "Una terminal de datos responde a tu presencia."); break;
            case '◇': TileSenal(f, c); break;
            case '✦': TileEspecial(f, c); break;
            case '?': EventoAleatorio(100); ConsumirCasilla(f, c); break;
            case '☢': TileRadiacion(); break;
            case '▓': TileRuinas(f, c); break;
            default:
                avisoBaseMostrado = false;
                int prob = ZonaActual.ProbEvento;
                if (t == '-') prob = prob / 2;
                // en tiempo real se cruzan muchas casillas: se reduce la probabilidad por casilla
                if (enfriamientoEvento <= 0) EventoAleatorio((int)Math.Round(prob * 0.25));
                break;
        }
    }

    // ------------------------------------------------------------------ casillas
    private void TileAnomalia(int f, int c)
    {
        Sesion.AgregarAnomalia();
        Jugador.PerderEstabilidad(5);
        bool despertar = false;
        if (Sesion.Notificar("anomalia"))
        {
            if (Sesion.Inventario.Tiene(TipoObjeto.NucleoResonancia) && Sesion.Notificar("nucleo")) despertar = true;
        }
        ConsumirCasilla(f, c);
        Particulas.Emitir(CentroCasilla(c), CentroCasilla(f), Color.FromArgb(182, 92, 255), 40, 220f, 0.9f, 4f);
        Sesion.Sonar("evento");

        SolicitudDialogo s = Crear("ANOMALÍA DETECTADA", "anomalia", Color.FromArgb(255, 200, 90),
            "Has llegado al epicentro de una grieta en la realidad.",
            "Tus sensores enloquecen y el aire vibra a tu alrededor.",
            "",
            "Anomalías registradas: " + Sesion.Anomalias + "   (-5 estabilidad)");
        if (despertar) s.AlResponder = delegate (int i) { DespertarGuardian(); };
        Pedir(s);
        if (!despertar) Sesion.Avisar("Zona de anomalía explorada.", TipoMensaje.Aviso);
    }

    private void TileRecurso(int f, int c)
    {
        SolicitudDialogo s = Crear("LECTURA DE MATERIA DESCONOCIDA", "recurso", Color.FromArgb(53, 224, 255),
            "Se ha detectado una lectura de materia desconocida.",
            "Puede ser un NÚCLEO DE RESONANCIA.");
        s.Opciones = new string[] { "Investigar el recurso", "Ignorar y continuar" };
        s.AlResponder = delegate (int opcion)
        {
            if (opcion != 0) { Sesion.Avisar("Has decidido ignorar el recurso.", TipoMensaje.Info); return; }
            if (!Sesion.RecogerObjeto(Objeto.Crear(TipoObjeto.NucleoResonancia)))
            {
                Sesion.Avisar("Libera un espacio en el inventario y vuelve a investigar el recurso.", TipoMensaje.Aviso);
                Mapa[f, c] = '◆';
                return;
            }
            ConsumirCasilla(f, c);
            Sesion.Sonar("recoger");
            Particulas.Emitir(CentroCasilla(c), CentroCasilla(f), Color.FromArgb(53, 224, 255), 36, 200f, 0.9f, 4f);
            Sesion.Avisar("RECURSO OBTENIDO: NÚCLEO DE RESONANCIA.", TipoMensaje.Exito);
            if (Sesion.Notificar("nucleo")) { DespertarGuardian(); return; }
            Objetivo pendiente = Sesion.MisionPrincipal.Pendiente;
            if (pendiente != null && pendiente.Clave == "anomalia")
                Sesion.Avisar("NEXUS: el núcleo está en tu poder, pero aún debes llegar a la zona de anomalía (⚠).", TipoMensaje.Mision);
        };
        Pedir(s);
    }

    private void DespertarGuardian()
    {
        if (Sesion.GuardianActivado) return;
        Sesion.GuardianActivado = true;
        Sesion.ZonaGuardian = ZonaActual.Nombre;
        Sesion.Marcar();
        InvocarGuardian(true);
        Sesion.Sonar("pulso");
        if (GuardianDespertado != null) GuardianDespertado();
        SolicitudDialogo s = Crear("¡EL NÚCLEO ESTABA PROTEGIDO!", "guardian", Color.FromArgb(255, 77, 94),
            "La anomalía vibra violentamente...",
            "Una entidad colosal emerge de la grieta para recuperar lo que es suyo.",
            "",
            "Derrota al GUARDIÁN: esquiva su pulso con el impulso.");
        Pedir(s);
    }

    private void TileBase()
    {
        Mision m = Sesion.MisionPrincipal;
        bool nuevo = Sesion.CheckpointZona != ZonaActual.Nombre
                     || Math.Abs(Sesion.CheckpointX - CentroCasilla(ZonaActual.BaseCol)) > 1f;
        Sesion.CheckpointZona = ZonaActual.Nombre;
        Sesion.CheckpointX = CentroCasilla(ZonaActual.BaseCol);
        Sesion.CheckpointY = CentroCasilla(ZonaActual.BaseFila) + 30f;
        if (nuevo)
        {
            Sesion.Avisar("Punto de control actualizado.", TipoMensaje.Exito);
            Sesion.Sonar("checkpoint");
            Particulas.Emitir(CentroCasilla(ZonaActual.BaseCol), CentroCasilla(ZonaActual.BaseFila), Color.FromArgb(77, 255, 176), 30, 160f, 0.8f, 3.5f);
            Sesion.Marcar();
        }

        if (m.Completada)
        {
            Sesion.Avisar("Punto de extracción seguro. Pulsa E para usar la terminal de NEXUS.", TipoMensaje.Info);
            return;
        }
        Objetivo p = m.Pendiente;
        if (p != null && p.Clave == "extraccion")
        {
            Sesion.Avisar("Entregas el núcleo y la señal de extracción se activa...", TipoMensaje.Mision);
            Sesion.Notificar("extraccion");
            return;
        }
        Sesion.Avisar("Punto de extracción. Objetivo pendiente: " + (p != null ? p.Descripcion : "—") + ". Pulsa E: terminal.", TipoMensaje.Info);
    }

    private void TileInformacion(int f, int c, string titulo, string introduccion)
    {
        string dato = TextosNexus.Informacion[azar.Next(TextosNexus.Informacion.Length)];
        SolicitudDialogo s = Crear(titulo, "info", Color.FromArgb(53, 224, 255), introduccion, "", "» " + dato);
        Sesion.GanarXp(10);
        List<string> extra = new List<string>();
        if (azar.Next(100) < 35)
        {
            Objeto o = Objeto.Aleatorio(azar);
            s.Lineas.Add("");
            s.Lineas.Add("Además recuperas: " + o.Nombre);
            Sesion.RecogerOSoltar(o);
        }
        s.Lineas.Add("");
        s.Lineas.Add("+10 XP");
        ConsumirCasilla(f, c);
        Sesion.Sonar("evento");
        Particulas.Emitir(CentroCasilla(c), CentroCasilla(f), Color.FromArgb(182, 92, 255), 24, 160f, 0.8f, 3.5f);
        Pedir(s);
    }

    private void TileSenal(int f, int c)
    {
        ConsumirCasilla(f, c);
        Sesion.Avisar("Interceptas una señal de seguridad de NEXUS. Un autómata acude a tu posición...", TipoMensaje.Peligro);
        Sesion.Sonar("alerta");
        InvocarEmboscada(FabricaEntidades.CrearRobotAleatorio(Sesion.Nivel, azar));
    }

    private void TileEspecial(int f, int c)
    {
        double e0 = Jugador.Energia, s0 = Jugador.Estabilidad;
        Jugador.AgregarEnergia(15);
        Jugador.AumentarEstabilidad(10);
        ConsumirCasilla(f, c);
        Texto(Jugador.X, Jugador.Y - 34, "+" + (int)(Jugador.Energia - e0) + " ENERGÍA", Color.FromArgb(77, 255, 176), 1f);
        Particulas.Emitir(CentroCasilla(c), CentroCasilla(f), Color.FromArgb(255, 220, 80), 40, 200f, 1.0f, 4f);
        Ondas.Add(new Onda { X = Jugador.X, Y = Jugador.Y, Radio = 8, RadioMax = 120, Velocidad = 220, Color = Color.FromArgb(255, 220, 80) });
        Sesion.Sonar("usar_objeto");
        Sesion.Avisar("ZONA ESPECIAL: un pulso de resonancia te recarga (energía " + (int)e0 + " → " + (int)Jugador.Energia + ", estabilidad " + (int)s0 + " → " + (int)Jugador.Estabilidad + ").", TipoMensaje.Exito);
        Sesion.Marcar();
        if (azar.Next(100) < 30)
        {
            Sesion.Avisar("El pulso ha atraído a una entidad...", TipoMensaje.Peligro);
            InvocarEmboscada(FabricaEntidades.CrearEnemigoAleatorio(Sesion.Nivel, azar));
        }
    }

    private void TileRadiacion()
    {
        double p = Jugador.PerderEnergiaNoLetal(8);
        Jugador.PerderEstabilidad(5);
        Texto(Jugador.X, Jugador.Y - 34, "-" + (int)p + " ☢", Color.FromArgb(160, 255, 80), 1f);
        Sesion.Avisar("ZONA PELIGROSA: radiación (-" + (int)p + " energía, -5 estabilidad).", TipoMensaje.Peligro);
        Sesion.Sonar("herido");
        Sesion.Marcar();
    }

    private void TileRuinas(int f, int c)
    {
        if (azar.Next(100) < 25)
        {
            ConsumirCasilla(f, c);
            Objeto o = Objeto.Aleatorio(azar);
            SoltarObjeto(o, CentroCasilla(c), CentroCasilla(f) + 12f);
            Sesion.Avisar("Entre las ruinas encuentras: " + o.Nombre + ".", TipoMensaje.Exito);
            Sesion.Sonar("evento");
        }
        else Sesion.Avisar("Ruinas de una estructura antigua. No encuentras nada útil.", TipoMensaje.Info);
    }

    // ------------------------------------------------------------------ eventos aleatorios
    private void EventoAleatorio(int probabilidad)
    {
        if (azar.Next(100) >= probabilidad) return;
        enfriamientoEvento = 5f;
        int evento = azar.Next(100);
        if (evento < 25) EventoObjeto();
        else if (evento < 45) { Sesion.Avisar("¡Una entidad se aproxima!", TipoMensaje.Peligro); Sesion.Sonar("alerta"); InvocarEmboscada(FabricaEntidades.CrearAleatoria(Sesion.Nivel, azar)); }
        else if (evento < 60) EventoPerdidaEnergia();
        else if (evento < 75) EventoSistemaDanado();
        else if (evento < 90) EventoAnomalia();
        else EventoInformacion();
    }

    private void EventoObjeto()
    {
        Objeto o = Objeto.Aleatorio(azar);
        SoltarObjeto(o, Jugador.X + Jugador.DirX * 40f, Jugador.Y + Jugador.DirY * 40f);
        Sesion.Avisar("OBJETO ENCONTRADO: entre los restos de la realidad hay " + o.Nombre + ".", TipoMensaje.Exito);
        Sesion.Sonar("evento");
    }

    private void EventoPerdidaEnergia()
    {
        double p = Jugador.PerderEnergiaNoLetal(azar.Next(5, 13));
        Texto(Jugador.X, Jugador.Y - 34, "-" + (int)p, Color.FromArgb(255, 200, 90), 1f);
        Sesion.Avisar("PÉRDIDA DE ENERGÍA: una fuga en tu núcleo drena -" + (int)p + " de energía.", TipoMensaje.Peligro);
        if (Jugador.Energia < 25) Sesion.Avisar("Energía crítica: usa una célula o recupera energía en la terminal.", TipoMensaje.Aviso);
        Sesion.Sonar("herido");
        Sesion.Marcar();
    }

    private void EventoSistemaDanado()
    {
        double antes = Jugador.Estabilidad;
        Jugador.PerderEstabilidad(azar.Next(8, 16));
        string extra = "";
        List<Objeto> candidatos = new List<Objeto>();
        foreach (Objeto o in Sesion.Inventario.Lista) if (o.Tipo != TipoObjeto.NucleoResonancia) candidatos.Add(o);
        if (candidatos.Count > 0 && azar.Next(100) < 35)
        {
            Objeto roto = candidatos[azar.Next(candidatos.Count)];
            Sesion.Inventario.Eliminar(roto);
            extra = " " + roto.Nombre + " quedó inutilizable.";
        }
        Sesion.Avisar("SISTEMA DAÑADO: estabilidad " + (int)antes + " → " + (int)Jugador.Estabilidad + "." + extra, TipoMensaje.Peligro);
        Sesion.Sonar("herido");
        DestelloPantalla = 0.25f; ColorDestello = Color.FromArgb(255, 60, 80);
        Sesion.Marcar();
    }

    private void EventoAnomalia()
    {
        Sesion.AgregarAnomalia();
        Jugador.PerderEstabilidad(3);
        Sesion.Avisar("ANOMALÍA DETECTADA: registradas " + Sesion.Anomalias + " (-3 estabilidad). Estúdiala en la terminal.", TipoMensaje.Aviso);
        Sesion.Sonar("evento");
        Particulas.Emitir(Jugador.X, Jugador.Y, Color.FromArgb(182, 92, 255), 20, 150f, 0.7f, 3f);
    }

    private void EventoInformacion()
    {
        string dato = TextosNexus.Informacion[azar.Next(TextosNexus.Informacion.Length)];
        Sesion.GanarXp(5);
        Sesion.Sonar("evento");
        Pedir(Crear("INFORMACIÓN ENCONTRADA", "info", Color.FromArgb(53, 224, 255),
            "Captas un fragmento de datos de NEXUS:", "", "» " + dato, "", "+5 XP"));
    }

    // ------------------------------------------------------------------ emboscadas
    /// <summary>Hace aparecer un hostil a cierta distancia del jugador, ya alertado.</summary>
    private void InvocarEmboscada(Hostil h)
    {
        h.Id = "";
        h.Persistente = false;
        h.MultDano = Sesion.MultDano;
        h.EscalarVida(Sesion.MultVida);
        float x = Jugador.X, y = Jugador.Y;
        bool ok = false;
        for (int i = 0; i < 40 && !ok; i++)
        {
            double ang = azar.NextDouble() * Math.PI * 2;
            float d = 230f + (float)azar.NextDouble() * 130f;
            float px = Jugador.X + (float)Math.Cos(ang) * d, py = Jugador.Y + (float)Math.Sin(ang) * d;
            if (Libre(px, py, h.Radio)) { x = px; y = py; ok = true; }
        }
        if (!ok) { x = Jugador.X + 160f; y = Jugador.Y; if (!Libre(x, y, h.Radio)) { x = Jugador.X - 160f; } }
        h.X = x; h.Y = y; h.OrigenX = x; h.OrigenY = y;
        h.Agresivo = true;
        h.Estado = EstadoIA.Persecucion;
        Hostiles.Add(h);
        Particulas.Emitir(x, y, Color.FromArgb(255, 77, 94), 24, 180f, 0.7f, 3.5f);
        Ondas.Add(new Onda { X = x, Y = y, Radio = 6, RadioMax = 80, Velocidad = 200, Color = Color.FromArgb(255, 77, 94) });
    }
}

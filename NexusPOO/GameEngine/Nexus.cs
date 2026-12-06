using NexusPOO.Entities;
using NexusPOO.Models;
using NexusPOO.Systems;

namespace NexusPOO.GameEngine;

/// <summary>
/// Núcleo de la partida (clase "Nexus" original): une al cadete con el inventario, las misiones,
/// el nivel de realidad y las anomalías. No conoce ningún formulario: informa mediante eventos.
/// </summary>
public class Nexus
{
    public Cadete Cadete { get; private set; }
    public int Nivel { get; private set; }
    public int Anomalias { get; private set; }
    public bool ResonanciaActivada { get; private set; }
    public Inventario Inventario { get; private set; }
    public List<Mision> Misiones { get; private set; }
    public Mision MisionPrincipal { get { return Misiones[0]; } }
    public Estadisticas Estadisticas { get; private set; }

    public NivelDificultad Dificultad { get; set; }
    public DatosExplorador Explorador { get; set; }
    public double MultDano { get; private set; }
    public double MultVida { get; private set; }
    public double MultXp { get; private set; }

    public bool GuardianActivado { get; set; }
    public bool GuardianDerrotado { get; set; }
    public string ZonaGuardian { get; set; }

    public string ZonaActual { get; set; }
    public string CheckpointZona { get; set; }
    public float CheckpointX { get; set; }
    public float CheckpointY { get; set; }
    public double TiempoJugado { get; set; }

    public int PartidaId { get; set; }
    public int JugadorId { get; set; }
    public string NombrePartida { get; set; }
    public bool CambiosSinGuardar { get; set; }
    public DateTime FechaCreacion { get; set; }

    /// <summary>Casillas consumidas, enemigos derrotados y zonas visitadas: "ZONA|clave".</summary>
    public HashSet<string> Mundo { get; private set; }
    /// <summary>Códigos de logros ya desbloqueados por el perfil.</summary>
    public HashSet<string> LogrosPerfil { get; private set; }
    public Random Azar { get; private set; }

    public event Action<string, TipoMensaje> Mensaje;
    public event Action<string> LogroDesbloqueado;
    public event Action<Mision> MisionCompletada;
    public event Action<int> RangoSubido;
    public event Action<Objeto> ObjetoDesbordado;
    public event Action<string> Sonido;

    private bool criticoAvisado;

    private Nexus(Cadete cadete, NivelDificultad dificultad, DatosExplorador explorador)
    {
        Cadete = cadete;
        Nivel = 1;
        Anomalias = 0;
        ResonanciaActivada = false;
        Inventario = new Inventario();
        Misiones = Mision.CrearTodas();
        Estadisticas = new Estadisticas();
        Mundo = new HashSet<string>();
        LogrosPerfil = new HashSet<string>();
        Azar = new Random();
        ZonaGuardian = "";
        FijarDificultad(dificultad);
        Explorador = explorador;
    }

    private void FijarDificultad(NivelDificultad d)
    {
        Dificultad = d;
        double dano, vida, xp;
        Catalogos.Multiplicadores(d, out dano, out vida, out xp);
        MultDano = dano; MultVida = vida; MultXp = xp;
    }

    // ------------------------------------------------------------------ creación
    public static Nexus NuevaPartida(string nombre, int edad, string realidad, DatosExplorador explorador, NivelDificultad dificultad)
    {
        Cadete cadete = new Cadete(nombre, edad, realidad, explorador.EnergiaBase, explorador.EstabilidadBase);
        cadete.Clase = explorador.Clase;
        cadete.BonoAtaque = explorador.BonoAtaque;
        if (explorador.EscudoInicial > 0) cadete.ActivarEscudo(explorador.EscudoInicial);
        if (explorador.Clase == ClaseExplorador.Ingeniero) cadete.CargarModulo(3);
        Nexus n = new Nexus(cadete, dificultad, explorador);
        n.Inventario.Agregar(Objeto.Crear(TipoObjeto.CelulaEnergia));
        n.Inventario.Agregar(Objeto.Crear(TipoObjeto.Escudo));
        n.Inventario.Agregar(Objeto.Crear(TipoObjeto.Analizador));
        if (explorador.Clase == ClaseExplorador.Analista) n.Inventario.Agregar(Objeto.Crear(TipoObjeto.Analizador));
        n.ZonaActual = "IRIS-01";
        n.CheckpointZona = "IRIS-01";
        n.FechaCreacion = DateTime.Now;
        return n;
    }

    /// <summary>Reconstruye la sesión a partir de una partida guardada en SQL Server.</summary>
    public static Nexus Desde(DatosPartida d)
    {
        DatosExplorador expl = Catalogos.Explorador(d.ExploradorId);
        Cadete cadete = new Cadete(d.NombreCadete, d.Edad, d.Realidad, d.Energia, d.Estabilidad);
        cadete.Clase = expl.Clase;
        cadete.BonoAtaque = expl.BonoAtaque;
        cadete.Restaurar(d.Energia, d.EnergiaMaxima, d.Estabilidad, d.Escudo, d.CargasModulo, d.Experiencia);
        NivelDificultad dif = NivelDificultad.Normal;
        if (d.DificultadId == 1) dif = NivelDificultad.Facil;
        else if (d.DificultadId == 3) dif = NivelDificultad.Dificil;
        Nexus n = new Nexus(cadete, dif, expl);
        n.Nivel = Math.Max(1, d.Nivel);
        n.Anomalias = Math.Max(0, d.Anomalias);
        n.ResonanciaActivada = d.ResonanciaActivada;
        n.GuardianActivado = d.GuardianActivado;
        n.GuardianDerrotado = d.GuardianDerrotado;
        n.ZonaGuardian = d.ZonaGuardian ?? "";
        n.ZonaActual = d.ZonaActual;
        n.CheckpointZona = d.CheckpointZona;
        n.CheckpointX = (float)d.CheckpointX;
        n.CheckpointY = (float)d.CheckpointY;
        n.TiempoJugado = d.TiempoJugadoSeg;
        n.PartidaId = d.PartidaId;
        n.JugadorId = d.JugadorId;
        n.NombrePartida = d.NombrePartida;
        n.FechaCreacion = d.FechaCreacion;

        foreach (string tipo in d.Inventario)
        {
            TipoObjeto t;
            if (Objeto.TryParseTipo(tipo, out t)) n.Inventario.Agregar(Objeto.Crear(t));
        }
        foreach (DatosObjetivo o in d.Objetivos)
        {
            foreach (Mision m in n.Misiones)
            {
                if (m.Codigo != o.CodigoMision) continue;
                foreach (Objetivo ob in m.Objetivos)
                    if (ob.Clave == o.CodigoObjetivo) { ob.Progreso = o.Progreso; ob.Completado = o.Completado; }
            }
        }
        foreach (DatosMision dm in d.Misiones)
            foreach (Mision m in n.Misiones)
                if (m.Codigo == dm.CodigoMision) m.RecompensaEntregada = dm.RecompensaEntregada;
        foreach (DatosEstadoZona z in d.EstadoZonas) n.Mundo.Add(z.Zona + "|" + z.Clave);
        n.Estadisticas.Importar(d.Estadisticas);
        n.CambiosSinGuardar = false;
        return n;
    }

    /// <summary>Convierte la sesión en datos persistibles (la posición la aporta el mundo).</summary>
    public DatosPartida Exportar(double posX, double posY)
    {
        DatosPartida d = new DatosPartida();
        d.PartidaId = PartidaId;
        d.JugadorId = JugadorId;
        d.NombrePartida = NombrePartida ?? "Partida";
        d.ExploradorId = Explorador.Id;
        d.DificultadId = (int)Dificultad;
        d.NombreCadete = Cadete.Nombre;
        d.Edad = Cadete.Edad;
        d.Realidad = Cadete.Realidad;
        d.Nivel = Nivel;
        d.Experiencia = Cadete.Xp;
        d.Energia = Cadete.Energia;
        d.EnergiaMaxima = Cadete.EnergiaMaxima;
        d.Estabilidad = Cadete.Estabilidad;
        d.Escudo = Cadete.Escudo;
        d.CargasModulo = Cadete.CargasModulo;
        d.Anomalias = Anomalias;
        d.ResonanciaActivada = ResonanciaActivada;
        d.GuardianActivado = GuardianActivado;
        d.GuardianDerrotado = GuardianDerrotado;
        d.ZonaGuardian = ZonaGuardian ?? "";
        d.ZonaActual = ZonaActual;
        d.PosX = posX;
        d.PosY = posY;
        d.CheckpointZona = CheckpointZona;
        d.CheckpointX = CheckpointX;
        d.CheckpointY = CheckpointY;
        d.TiempoJugadoSeg = (int)TiempoJugado;
        d.Estado = MisionPrincipal.Completada ? "Completada" : "EnCurso";
        d.FechaCreacion = FechaCreacion;
        d.FechaModificacion = DateTime.Now;
        foreach (Objeto o in Inventario.Lista) d.Inventario.Add(o.Tipo.ToString());
        foreach (Mision m in Misiones)
        {
            d.Misiones.Add(new DatosMision { CodigoMision = m.Codigo, RecompensaEntregada = m.RecompensaEntregada });
            foreach (Objetivo ob in m.Objetivos)
                d.Objetivos.Add(new DatosObjetivo { CodigoMision = m.Codigo, CodigoObjetivo = ob.Clave, Progreso = ob.Progreso, Completado = ob.Completado });
        }
        foreach (string k in Mundo)
        {
            int p = k.IndexOf('|');
            d.EstadoZonas.Add(new DatosEstadoZona { Zona = k.Substring(0, p), Clave = k.Substring(p + 1) });
        }
        d.Estadisticas = Estadisticas.Exportar();
        return d;
    }

    // ------------------------------------------------------------------ utilidades
    public void Avisar(string texto, TipoMensaje tipo = TipoMensaje.Info)
    {
        if (Mensaje != null) Mensaje(texto, tipo);
    }

    public void Sonar(string nombre)
    {
        if (Sonido != null) Sonido(nombre);
    }

    public void Marcar() { CambiosSinGuardar = true; }

    public bool EstaEnMundo(string zona, string clave) { return Mundo.Contains(zona + "|" + clave); }
    public void AnotarEnMundo(string zona, string clave) { Mundo.Add(zona + "|" + clave); CambiosSinGuardar = true; }

    public void ActivarResonancia() { ResonanciaActivada = true; }
    public void SubirNivel() { Nivel++; }
    public void AgregarAnomalia() { Anomalias++; CambiosSinGuardar = true; }
    public void EliminarAnomalia() { if (Anomalias > 0) Anomalias--; }

    // ------------------------------------------------------------------ experiencia
    public void GanarXp(int cantidad)
    {
        int rangoAntes = Cadete.Rango;
        Cadete.GanarXp(cantidad);
        CambiosSinGuardar = true;
        if (Cadete.Rango > rangoAntes)
        {
            Avisar("★ RANGO " + Cadete.Rango + " ALCANZADO: tu ataque base aumenta.", TipoMensaje.Exito);
            Sonar("nivel");
            if (RangoSubido != null) RangoSubido(Cadete.Rango);
        }
    }

    // ------------------------------------------------------------------ objetos
    /// <summary>Intenta guardar el objeto. Si no hay espacio avisa y devuelve false.</summary>
    public bool RecogerObjeto(Objeto objeto)
    {
        if (Inventario.Agregar(objeto))
        {
            Estadisticas.ObjetosRecogidos++;
            CambiosSinGuardar = true;
            return true;
        }
        Avisar("INVENTARIO LLENO (" + Inventario.Cantidad + "/" + Inventario.Capacidad + ")", TipoMensaje.Aviso);
        return false;
    }

    /// <summary>Guarda el objeto o, si no cabe, pide al mundo que lo deje en el suelo.</summary>
    public void RecogerOSoltar(Objeto objeto)
    {
        if (!RecogerObjeto(objeto) && ObjetoDesbordado != null) ObjetoDesbordado(objeto);
    }

    public bool PuedeTirar(Objeto objeto)
    {
        return !(objeto.Tipo == TipoObjeto.NucleoResonancia && !MisionPrincipal.Completada);
    }

    /// <summary>Usa un objeto con las reglas originales. 'objetivo' es la entidad más cercana (para el analizador).</summary>
    public bool UsarObjeto(Objeto objeto, Personaje objetivo)
    {
        if (objeto == null || !Inventario.Contiene(objeto)) return false;
        bool consumido;
        switch (objeto.Tipo)
        {
            case TipoObjeto.CelulaEnergia: consumido = UsarCelula(); break;
            case TipoObjeto.Escudo: consumido = UsarEscudo(); break;
            case TipoObjeto.ModuloAtaque: consumido = UsarModuloAtaque(); break;
            case TipoObjeto.Analizador: consumido = UsarAnalizador(objetivo); break;
            case TipoObjeto.NucleoResonancia: consumido = UsarNucleo(); break;
            default: consumido = UsarModuloDesconocido(); break;
        }
        if (consumido)
        {
            Inventario.Eliminar(objeto);
            Estadisticas.ObjetosUsados++;
            CambiosSinGuardar = true;
            Sonar("usar_objeto");
        }
        else Sonar("error");
        return consumido;
    }

    private bool UsarCelula()
    {
        if (Cadete.Energia >= Cadete.EnergiaMaxima) { Avisar("Tu energía ya está al máximo. La célula no se consume.", TipoMensaje.Aviso); return false; }
        double antes = Cadete.Energia;
        Cadete.AgregarEnergia(25);
        Avisar("Célula de energía: " + (int)antes + " → " + (int)Cadete.Energia, TipoMensaje.Exito);
        return true;
    }

    private bool UsarEscudo()
    {
        if (Cadete.Escudo >= 50) { Avisar("Tu escudo ya está al máximo. No se consume.", TipoMensaje.Aviso); return false; }
        double antes = Cadete.Escudo;
        Cadete.ActivarEscudo(25);
        Avisar("Escudo activado: " + (int)antes + " → " + (int)Cadete.Escudo, TipoMensaje.Info);
        return true;
    }

    private bool UsarModuloAtaque()
    {
        if (Cadete.CargasModulo >= 6) { Avisar("Tu módulo de ataque ya está al máximo de cargas.", TipoMensaje.Aviso); return false; }
        int antes = Cadete.CargasModulo;
        Cadete.CargarModulo(3);
        Avisar("Módulo de ataque: +10 de daño en tus próximos golpes (cargas " + antes + " → " + Cadete.CargasModulo + ")", TipoMensaje.Aviso);
        return true;
    }

    private bool UsarAnalizador(Personaje objetivo)
    {
        if (objetivo == null || !objetivo.EstaVivo)
        {
            Avisar("No hay ninguna entidad cerca que analizar. El analizador no se consume.", TipoMensaje.Aviso);
            return false;
        }
        objetivo.PuntoDebilExpuesto = true;
        Avisar("PUNTO DÉBIL EXPUESTO en " + objetivo.Nombre + ": tu próximo ataque hará +50% de daño.", TipoMensaje.Exito);
        return true;
    }

    private bool UsarNucleo()
    {
        if (!MisionPrincipal.Completada)
        {
            Avisar("El NÚCLEO DE RESONANCIA es el objetivo de tu misión. Entrégalo en el punto de extracción (⌂).", TipoMensaje.Aviso);
            return false;
        }
        double antes = Cadete.Energia;
        Cadete.AgregarEnergia(20);
        Cadete.AumentarEstabilidad(10);
        Avisar("Núcleo absorbido: energía " + (int)antes + " → " + (int)Cadete.Energia + " (+10 estabilidad)", TipoMensaje.Exito);
        return true;
    }

    private bool UsarModuloDesconocido()
    {
        double antes = Cadete.Energia;
        Cadete.AgregarEnergia(30);
        Cadete.AumentarEstabilidad(15);
        Avisar("Módulo desconocido integrado: energía " + (int)antes + " → " + (int)Cadete.Energia + " (+15 estabilidad)", TipoMensaje.Exito);
        return true;
    }

    // ------------------------------------------------------------------ misiones
    /// <summary>
    /// Notifica un hecho a todas las misiones. Devuelve true si se completó un objetivo de la
    /// misión principal (el encadenamiento de la historia depende de ello, como en la versión original).
    /// </summary>
    public bool Notificar(string clave, int cantidad = 1)
    {
        bool principalAvanzo = false;
        foreach (Mision m in Misiones)
        {
            if (m.RecompensaEntregada) continue;
            bool completado;
            Objetivo ob = m.Notificar(clave, cantidad, out completado);
            if (ob == null) continue;
            CambiosSinGuardar = true;
            if (completado)
            {
                if (m.Principal) principalAvanzo = true;
                Avisar("OBJETIVO COMPLETADO: " + ob.Descripcion, TipoMensaje.Mision);
                Sonar("mision");
                Objetivo siguiente = m.Pendiente;
                if (siguiente != null && m.Secuencial)
                    Avisar("Nuevo objetivo: " + siguiente.Descripcion, TipoMensaje.Mision);
                if (m.Completada && !m.RecompensaEntregada) EntregarRecompensa(m);
            }
            else if (ob.Meta > 1)
            {
                Avisar(m.Titulo + ": " + ob.Texto, TipoMensaje.Mision);
            }
        }
        EvaluarLogros();
        return principalAvanzo;
    }

    private void EntregarRecompensa(Mision m)
    {
        m.RecompensaEntregada = true;
        if (m.Principal) Inventario.EliminarTipo(TipoObjeto.NucleoResonancia);
        GanarXp(m.RecompensaXp);
        if (m.RecompensaObjeto.HasValue) RecogerOSoltar(Objeto.Crear(m.RecompensaObjeto.Value));
        Sonar("nivel");
        if (MisionCompletada != null) MisionCompletada(m);
    }

    // ------------------------------------------------------------------ terminal de NEXUS (acciones del menú original)
    public bool AnalizarAnomaliaTerminal(out string mensaje)
    {
        if (Anomalias <= 0) { mensaje = "No hay anomalías registradas. Explora para detectarlas."; return false; }
        if (Cadete.Energia <= 10) { mensaje = "Necesitas más de 10 de energía para analizar una anomalía."; return false; }
        bool estable = Cadete.Estabilidad >= 60;
        Cadete.AnalizarAnomalia();
        EliminarAnomalia();
        Estadisticas.AnomaliasAnalizadas++;
        GanarXp(10);
        CambiosSinGuardar = true;
        mensaje = estable
            ? "La anomalía fue comprendida correctamente: -10 energía, +5 estabilidad, +10 XP."
            : "La anomalía provocó interferencias: -10 energía, -5 estabilidad, +10 XP.";
        Notificar("analizar");
        return true;
    }

    public bool RecuperarEnergiaTerminal(out string mensaje)
    {
        if (Cadete.Estabilidad <= 20) { mensaje = "La estabilidad es demasiado baja para realizar una recarga."; return false; }
        if (Cadete.Energia >= Cadete.EnergiaMaxima) { mensaje = "La energía ya está al máximo."; return false; }
        Cadete.RecuperarEnergia();
        CambiosSinGuardar = true;
        mensaje = "+25 energía, -5 estabilidad por interferencia.";
        return true;
    }

    public bool EstabilizarEnlaceTerminal(out string mensaje)
    {
        if (Cadete.Energia < 15) { mensaje = "Necesitas al menos 15 de energía para estabilizar el enlace."; return false; }
        Cadete.EstabilizarEnlace();
        CambiosSinGuardar = true;
        mensaje = "-15 energía, +15 estabilidad. El enlace ha sido reforzado.";
        return true;
    }

    public string DiagnosticoEnlace()
    {
        if (Cadete.Estabilidad >= 80) return "ENLACE MUY ESTABLE. La realidad responde correctamente.";
        if (Cadete.Estabilidad >= 50) return "ENLACE INESTABLE. Conviene estabilizar antes de seguir explorando.";
        return "ENLACE CRÍTICO. Una nueva exploración podría ser peligrosa.";
    }

    // ------------------------------------------------------------------ revisión periódica de estados
    public void RevisarEstados()
    {
        if (Cadete.Energia >= 80 && Cadete.Estabilidad >= 80 && !ResonanciaActivada)
        {
            Avisar("RESONANCIA NEXUS DETECTADA: sincronización excepcional (+10 estabilidad, NUEVO NIVEL).", TipoMensaje.Logro);
            Cadete.AumentarEstabilidad(10);
            SubirNivel();
            ActivarResonancia();
            Sonar("nivel");
            CambiosSinGuardar = true;
        }
        bool critico = Cadete.Estabilidad <= 30 && Cadete.Energia <= 30;
        if (critico && !criticoAvisado)
        {
            Avisar("ESTADO CRÍTICO: la realidad comienza a colapsar. Recupera energía o estabiliza el enlace.", TipoMensaje.Peligro);
            Sonar("alerta");
        }
        criticoAvisado = critico;
        if (Anomalias >= 3 && Nivel == 1)
        {
            SubirNivel();
            Avisar("NIVEL 2 DESBLOQUEADO: las anomalías revelan nuevos patrones.", TipoMensaje.Logro);
            Sonar("nivel");
            CambiosSinGuardar = true;
        }
        EvaluarLogros();
    }

    public void EvaluarLogros()
    {
        foreach (string codigo in Logros.Cumplidos(this))
        {
            if (LogrosPerfil.Contains(codigo)) continue;
            LogrosPerfil.Add(codigo);
            DefinicionLogro d = Logros.Buscar(codigo);
            Avisar("LOGRO: " + d.Nombre, TipoMensaje.Logro);
            Sonar("logro");
            if (LogroDesbloqueado != null) LogroDesbloqueado(codigo);
        }
    }
}

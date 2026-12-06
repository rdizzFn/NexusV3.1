using NexusPOO.Models;

namespace NexusPOO.Systems;

public class Objetivo
{
    public string Descripcion { get; private set; }
    public string Clave { get; private set; }
    public int Meta { get; private set; }
    public int Progreso { get; set; }
    public bool Completado { get; set; }

    public Objetivo(string descripcion, string clave, int meta = 1)
    {
        Descripcion = descripcion;
        Clave = clave;
        Meta = meta;
    }

    public string Texto
    {
        get { return Meta > 1 ? Descripcion + " (" + Math.Min(Progreso, Meta) + "/" + Meta + ")" : Descripcion; }
    }
}

public class Mision
{
    public string Codigo { get; private set; }
    public string Titulo { get; private set; }
    public string Descripcion { get; private set; }
    public int RecompensaXp { get; private set; }
    public TipoObjeto? RecompensaObjeto { get; private set; }
    public bool Principal { get; private set; }
    /// <summary>En las misiones secuenciales los objetivos solo avanzan en orden (regla original).</summary>
    public bool Secuencial { get; private set; }
    public List<Objetivo> Objetivos { get; private set; }
    public bool RecompensaEntregada { get; set; }

    public Mision(string codigo, string titulo, string descripcion, int recompensaXp, TipoObjeto? objeto, bool principal, bool secuencial)
    {
        Codigo = codigo;
        Titulo = titulo;
        Descripcion = descripcion;
        RecompensaXp = recompensaXp;
        RecompensaObjeto = objeto;
        Principal = principal;
        Secuencial = secuencial;
        Objetivos = new List<Objetivo>();
    }

    public bool Completada
    {
        get
        {
            foreach (Objetivo o in Objetivos) if (!o.Completado) return false;
            return true;
        }
    }

    public Objetivo Pendiente
    {
        get
        {
            foreach (Objetivo o in Objetivos) if (!o.Completado) return o;
            return null;
        }
    }

    public string TextoRecompensa
    {
        get
        {
            string t = "+" + RecompensaXp + " XP";
            if (RecompensaObjeto.HasValue) t += " y +1 " + Objeto.Crear(RecompensaObjeto.Value).Nombre.ToLowerInvariant();
            return t;
        }
    }

    /// <summary>
    /// Notifica un hecho del juego. Devuelve el objetivo que avanzó (o null).
    /// Si es secuencial solo cuenta cuando es el objetivo pendiente.
    /// </summary>
    public Objetivo Notificar(string clave, int cantidad, out bool objetivoCompletado)
    {
        objetivoCompletado = false;
        Objetivo destino = null;
        if (Secuencial)
        {
            Objetivo p = Pendiente;
            if (p != null && p.Clave == clave) destino = p;
        }
        else
        {
            foreach (Objetivo o in Objetivos)
                if (!o.Completado && o.Clave == clave) { destino = o; break; }
        }
        if (destino == null) return null;
        destino.Progreso += cantidad;
        if (destino.Progreso >= destino.Meta)
        {
            destino.Progreso = destino.Meta;
            destino.Completado = true;
            objetivoCompletado = true;
        }
        return destino;
    }

    /// <summary>Misiones del juego: la principal original y tres secundarias.</summary>
    public static List<Mision> CrearTodas()
    {
        List<Mision> l = new List<Mision>();

        Mision principal = new Mision("LA_ANOMALIA_PERDIDA", "LA ANOMALÍA PERDIDA",
            "Investiga la anomalía detectada en una realidad desconocida y regresa con vida.",
            100, TipoObjeto.ModuloDesconocido, true, true);
        principal.Objetivos.Add(new Objetivo("Llegar a la zona de anomalía (⚠)", "anomalia"));
        principal.Objetivos.Add(new Objetivo("Encontrar el núcleo energético (◆)", "nucleo"));
        principal.Objetivos.Add(new Objetivo("Derrotar a la entidad guardiana", "entidad"));
        principal.Objetivos.Add(new Objetivo("Regresar al punto de extracción (⌂)", "extraccion"));
        l.Add(principal);

        Mision purga = new Mision("PURGA_ENTIDADES", "PURGA DE ENTIDADES",
            "Las entidades del vacío se multiplican. Reduce su número.", 40, TipoObjeto.Escudo, false, false);
        purga.Objetivos.Add(new Objetivo("Derrota entidades", "derrotar", 5));
        l.Add(purga);

        Mision cartografo = new Mision("CARTOGRAFO", "CARTÓGRAFO DE REALIDADES",
            "NEXUS necesita datos de las tres realidades IRIS.", 50, TipoObjeto.Analizador, false, false);
        cartografo.Objetivos.Add(new Objetivo("Visita las realidades IRIS", "zona", 3));
        l.Add(cartografo);

        Mision estudio = new Mision("ESTUDIO_ANOMALIAS", "ESTUDIO DE ANOMALÍAS",
            "Usa la terminal de NEXUS para comprender las grietas que has registrado.", 30, TipoObjeto.ModuloAtaque, false, false);
        estudio.Objetivos.Add(new Objetivo("Analiza anomalías en la terminal", "analizar", 3));
        l.Add(estudio);

        return l;
    }
}

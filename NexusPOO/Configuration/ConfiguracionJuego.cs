using System.Text.Json.Serialization;

namespace NexusPOO.Configuration;

/// <summary>Acciones del jugador que se pueden reasignar a otra tecla.</summary>
public enum AccionJuego
{
    MoverArriba,
    MoverAbajo,
    MoverIzquierda,
    MoverDerecha,
    Atacar,
    Habilidad,
    Escanear,
    Dash,
    Interactuar,
    Inventario,
    Misiones,
    Terminal,
    Pausa
}

/// <summary>Preferencias del jugador. Se guardan en un archivo local y, si hay perfil, también en SQL Server.</summary>
public class ConfiguracionJuego
{
    public int VolumenGeneral { get; set; } = 80;
    public int VolumenMusica { get; set; } = 70;
    public int VolumenEfectos { get; set; } = 80;
    public int ResolucionAncho { get; set; } = 1280;
    public int ResolucionAlto { get; set; } = 720;
    public bool PantallaCompleta { get; set; } = false;
    /// <summary>1 = Fácil, 2 = Normal, 3 = Difícil (dificultad predeterminada para nuevas partidas).</summary>
    public int Dificultad { get; set; } = 2;
    public int UltimoPerfilId { get; set; } = 0;
    public string UltimoPerfilNombre { get; set; } = "";
    public bool TutorialVisto { get; set; } = false;
    public Dictionary<string, string> Controles { get; set; } = new Dictionary<string, string>();

    public static readonly Dictionary<AccionJuego, Keys> Predeterminados = new Dictionary<AccionJuego, Keys>
    {
        { AccionJuego.MoverArriba, Keys.W },
        { AccionJuego.MoverAbajo, Keys.S },
        { AccionJuego.MoverIzquierda, Keys.A },
        { AccionJuego.MoverDerecha, Keys.D },
        { AccionJuego.Atacar, Keys.J },
        { AccionJuego.Habilidad, Keys.K },
        { AccionJuego.Escanear, Keys.Z },
        { AccionJuego.Dash, Keys.ShiftKey },
        { AccionJuego.Interactuar, Keys.E },
        { AccionJuego.Inventario, Keys.I },
        { AccionJuego.Misiones, Keys.M },
        { AccionJuego.Terminal, Keys.T },
        { AccionJuego.Pausa, Keys.Escape }
    };

    public static string NombreAccion(AccionJuego a)
    {
        switch (a)
        {
            case AccionJuego.MoverArriba: return "Mover arriba";
            case AccionJuego.MoverAbajo: return "Mover abajo";
            case AccionJuego.MoverIzquierda: return "Mover izquierda";
            case AccionJuego.MoverDerecha: return "Mover derecha";
            case AccionJuego.Atacar: return "Ataque";
            case AccionJuego.Habilidad: return "Descarga NEXUS";
            case AccionJuego.Escanear: return "Escanear";
            case AccionJuego.Dash: return "Impulso (dash)";
            case AccionJuego.Interactuar: return "Interactuar";
            case AccionJuego.Inventario: return "Inventario";
            case AccionJuego.Misiones: return "Misiones";
            case AccionJuego.Terminal: return "Terminal NEXUS";
            default: return "Pausa";
        }
    }

    public Keys Tecla(AccionJuego accion)
    {
        string texto;
        if (Controles != null && Controles.TryGetValue(accion.ToString(), out texto))
        {
            Keys k;
            if (Enum.TryParse<Keys>(texto, out k) && k != Keys.None) return k;
        }
        return Predeterminados[accion];
    }

    public void Asignar(AccionJuego accion, Keys tecla)
    {
        if (Controles == null) Controles = new Dictionary<string, string>();
        Controles[accion.ToString()] = tecla.ToString();
    }

    public void RestablecerControles()
    {
        Controles = new Dictionary<string, string>();
    }

    public static string NombreTecla(Keys k)
    {
        switch (k)
        {
            case Keys.ShiftKey: return "SHIFT";
            case Keys.ControlKey: return "CTRL";
            case Keys.Menu: return "ALT";
            case Keys.Escape: return "ESC";
            case Keys.Space: return "ESPACIO";
            case Keys.Return: return "ENTER";
            case Keys.Back: return "RETROCESO";
            case Keys.Tab: return "TAB";
            case Keys.Up: return "↑";
            case Keys.Down: return "↓";
            case Keys.Left: return "←";
            case Keys.Right: return "→";
        }
        string s = k.ToString();
        if (s.Length == 2 && s[0] == 'D' && char.IsDigit(s[1])) return s.Substring(1);
        if (s.StartsWith("NumPad")) return "NUM" + s.Substring(6);
        return s.ToUpperInvariant();
    }

    public ConfiguracionJuego Clonar()
    {
        ConfiguracionJuego c = (ConfiguracionJuego)MemberwiseClone();
        c.Controles = new Dictionary<string, string>(Controles ?? new Dictionary<string, string>());
        return c;
    }
}

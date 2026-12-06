using NexusPOO.Models;

namespace NexusPOO.Entities;

/// <summary>Resultado de un ataque enemigo (para mostrar mensajes y efectos).</summary>
public struct ResultadoAtaque
{
    public double Real;
    public double Absorbido;
    public bool Pulso;
    public bool Furia;
    public double Cura;
    public bool Interferencia;
}

/// <summary>Base de los enemigos y robots que patrullan las realidades con IA propia.</summary>
public abstract class Hostil : Personaje
{
    public string Id = "";
    public TipoHostil Subtipo;
    public EstadoIA Estado = EstadoIA.Reposo;
    public float Temporizador;        // tiempo en el estado actual
    public float Espera;              // cooldown entre ataques
    public float Velocidad = 80f;
    public float RadioAgro = 260f;
    public float AlcanceAtaque = 46f;
    public float OrigenX, OrigenY;
    public float DestinoX, DestinoY;
    public float Aturdido;
    public float EmpujeX, EmpujeY;
    public float Muerte;              // 0..1 al morir
    public bool Agresivo;             // ya fue provocado
    public bool AtacaADistancia;
    public bool AtaqueGolpeo;         // el golpe de este ataque ya se resolvió
    public int XpRecompensa = 20;
    public double MultDano = 1.0;
    public float TamanoSprite = 1f;
    public bool Persistente = true;   // si se guarda como derrotado en la partida

    protected Hostil(string nombre, double energia) : base(nombre, energia, energia) { }

    public override string Tipo { get { return "ENTIDAD"; } }
    public abstract int DanoMinimo { get; }

    /// <summary>Escala la vida según la dificultad.</summary>
    public void EscalarVida(double mult)
    {
        EnergiaMaxima = Math.Round(EnergiaMaxima * mult);
        Energia = EnergiaMaxima;
    }
}

/// <summary>Enemigo (orgánico/energético). Conserva ataque, habilidad, furia y pulso del jefe.</summary>
public class Enemigo : Hostil
{
    private int turnos;
    public int Ataque { get; private set; }
    public HabilidadEnemiga Habilidad { get; private set; }
    public bool EsJefe { get; private set; }
    public bool Enfurecido { get { return Energia > 0 && Energia <= EnergiaMaxima * 0.3; } }
    public override string Tipo { get { return EsJefe ? "ENEMIGO (JEFE)" : "ENEMIGO"; } }
    public override int DanoMinimo { get { return Ataque; } }
    /// <summary>¿El próximo golpe será el Pulso de Anomalía? (cada 3 ataques del jefe)</summary>
    public bool ProximoEsPulso { get { return EsJefe && (turnos + 1) % 3 == 0; } }

    public Enemigo(string nombre, double vida, int ataque, HabilidadEnemiga habilidad, bool esJefe, TipoHostil subtipo)
        : base(nombre, vida)
    {
        Ataque = ataque;
        Habilidad = habilidad;
        EsJefe = esJefe;
        Subtipo = subtipo;
        XpRecompensa = esJefe ? 60 : 20;
    }

    /// <summary>Cuenta un ataque (usado al lanzar el pulso del jefe, cuyo daño se aplica al contacto de la onda).</summary>
    public void ContarTurno() { turnos++; }

    /// <summary>Daño del Pulso de Anomalía: ataque x1.6 (regla original del jefe).</summary>
    public ResultadoAtaque AtacarPulso(Cadete cadete, Random azar)
    {
        ResultadoAtaque r = new ResultadoAtaque();
        double dano = Math.Round((Ataque + azar.Next(0, 6)) * 1.6 * MultDano);
        if (Enfurecido) dano = Math.Round(dano * 1.3);
        r.Pulso = true;
        r.Real = cadete.RecibirDano(dano);
        r.Absorbido = cadete.UltimoAbsorbido;
        return r;
    }

    /// <summary>Calcula y aplica un ataque sobre el cadete con las reglas originales.</summary>
    public ResultadoAtaque Atacar(Cadete cadete, Random azar)
    {
        turnos++;
        ResultadoAtaque r = new ResultadoAtaque();
        double dano = Ataque + azar.Next(0, 6);
        if (Enfurecido) { dano = Math.Round(dano * 1.3); r.Furia = true; }
        if (EsJefe && turnos % 3 == 0) { dano = Math.Round(dano * 1.6); r.Pulso = true; }
        dano = Math.Round(dano * MultDano);
        r.Real = cadete.RecibirDano(dano);
        r.Absorbido = cadete.UltimoAbsorbido;
        if (Habilidad == HabilidadEnemiga.Drenaje && r.Real > 0)
        {
            r.Cura = Math.Round(r.Real / 2);
            Curar(r.Cura);
        }
        else if (Habilidad == HabilidadEnemiga.Interferencia)
        {
            cadete.PerderEstabilidad(3);
            r.Interferencia = true;
        }
        return r;
    }

    public override List<string> Ficha()
    {
        List<string> l = new List<string>();
        l.Add(Tipo + ": " + Nombre);
        l.Add("Energía: " + (int)Energia + "/" + (int)EnergiaMaxima);
        l.Add("Ataque: " + Ataque + " a " + (Ataque + 5) + " de daño");
        string h = "ninguna";
        if (Habilidad == HabilidadEnemiga.Drenaje) h = "Drenaje (recupera energía al herirte)";
        else if (Habilidad == HabilidadEnemiga.Interferencia) h = "Interferencia (reduce tu estabilidad)";
        else if (Habilidad == HabilidadEnemiga.Pulso) h = "Pulso de anomalía (golpe devastador cada 3 ataques)";
        l.Add("Habilidad: " + h);
        l.Add("Conducta: agresivo; se enfurece con poca energía.");
        l.Add(PuntoDebilExpuesto ? "Punto débil: EXPUESTO (+50% de daño)" : "Punto débil: sin identificar (usa un ANALIZADOR)");
        return l;
    }
}

/// <summary>Robot con sistema defensivo que reduce un 60% el daño hasta que se le analiza.</summary>
public class Robot : Hostil
{
    public int Descarga { get; private set; }
    public bool DefensaActiva { get; private set; }
    /// <summary>Se activa al recibir un golpe para que la interfaz muestre el mensaje correspondiente.</summary>
    public bool UltimoAmortiguado { get; private set; }
    public bool UltimoAnuloDefensa { get; private set; }
    public override string Tipo { get { return "ROBOT"; } }
    public override int DanoMinimo { get { return Descarga; } }

    public Robot(string nombre, double energia, int descarga, TipoHostil subtipo) : base(nombre, energia)
    {
        Descarga = descarga;
        Subtipo = subtipo;
        XpRecompensa = 15;
        DefensaActiva = true;
    }

    public void ActivarSistemaDefensivo() { DefensaActiva = true; }

    public override double RecibirDano(double cantidad)
    {
        UltimoAmortiguado = false;
        UltimoAnuloDefensa = false;
        if (DefensaActiva)
        {
            if (PuntoDebilExpuesto) UltimoAnuloDefensa = true;
            else
            {
                cantidad = Math.Round(cantidad * 0.4);
                UltimoAmortiguado = true;
            }
        }
        DefensaActiva = false;
        return base.RecibirDano(cantidad);
    }

    public double CalcularDescarga(Random azar)
    {
        return Math.Round((Descarga + azar.Next(0, 4)) * MultDano);
    }

    /// <summary>Descarga cuerpo a cuerpo (autómata). Para robots a distancia se usa un proyectil.</summary>
    public ResultadoAtaque Atacar(Cadete cadete, Random azar)
    {
        ResultadoAtaque r = new ResultadoAtaque();
        r.Real = cadete.RecibirDano(CalcularDescarga(azar));
        r.Absorbido = cadete.UltimoAbsorbido;
        return r;
    }

    /// <summary>Tras atacar, el robot puede reactivar su defensa (55%).</summary>
    public bool IntentarReactivarDefensa(Random azar)
    {
        if (!DefensaActiva && azar.Next(100) < 55) { DefensaActiva = true; return true; }
        return false;
    }

    public override List<string> Ficha()
    {
        List<string> l = new List<string>();
        l.Add("ROBOT: " + Nombre);
        l.Add("Energía: " + (int)Energia + "/" + (int)EnergiaMaxima);
        l.Add("Descarga: " + Descarga + " a " + (Descarga + 3) + " de daño");
        l.Add(DefensaActiva ? "Defensa: ACTIVA (-60% al daño recibido)" : "Defensa: inactiva");
        l.Add("Conducta: activa un sistema defensivo y responde con descargas.");
        l.Add(PuntoDebilExpuesto ? "Punto débil: EXPUESTO (+50% e ignora su defensa)" : "Punto débil: sin identificar (usa un ANALIZADOR)");
        return l;
    }
}

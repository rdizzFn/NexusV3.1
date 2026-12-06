using NexusPOO.Models;

namespace NexusPOO.Entities;

/// <summary>El explorador controlado por el jugador. Mantiene todas las reglas del Cadete original.</summary>
public class Cadete : Personaje
{
    public int Edad { get; set; }
    public string Realidad { get; set; }
    public ClaseExplorador Clase { get; set; }
    public double Estabilidad { get; private set; }
    public int Xp { get; private set; }
    public double Escudo { get; private set; }
    public int CargasModulo { get; private set; }
    public int BonoAtaque { get; set; }
    public double UltimoAbsorbido { get; private set; }
    public bool UltimoAtaqueConModulo { get; private set; }
    public bool UltimoAtaqueAPuntoDebil { get; private set; }
    public int Rango { get { return Xp / 100; } }
    public override string Tipo { get { return "CADETE"; } }

    // --- Estado de acción en tiempo real ---
    public float Invulnerable;       // segundos de invulnerabilidad restantes
    public float CooldownAtaque;
    public float CooldownHabilidad;
    public float CooldownDash;
    public float TiempoAtaque;       // animación de ataque en curso
    public float TiempoDash;         // dash en curso
    public float DashDirX, DashDirY;
    public bool Moviendose;
    public float Muerte;             // progreso de la animación de muerte (0..1)

    public Cadete(string nombre, int edad, string realidad, double energia, double estabilidad)
        : base(nombre, energia, 100)
    {
        Edad = edad;
        Realidad = realidad;
        Estabilidad = estabilidad;
        Radio = 13f;
    }

    // ---------- Acciones de terminal (originales) ----------
    public void AnalizarAnomalia()
    {
        PerderEnergia(10);
        if (Estabilidad >= 60) Estabilidad += 5;
        else Estabilidad -= 5;
        if (Estabilidad > 100) Estabilidad = 100;
        if (Estabilidad < 0) Estabilidad = 0;
    }

    public void RecuperarEnergia()
    {
        Energia += 25;
        if (Energia > EnergiaMaxima) Energia = EnergiaMaxima;
        Estabilidad -= 5;
        if (Estabilidad < 0) Estabilidad = 0;
    }

    public void EstabilizarEnlace()
    {
        Energia -= 15;
        Estabilidad += 15;
        if (Energia < 0) Energia = 0;
        if (Estabilidad > 100) Estabilidad = 100;
    }

    public void AumentarEstabilidad(double cantidad)
    {
        Estabilidad += cantidad;
        if (Estabilidad > 100) Estabilidad = 100;
    }

    public void AgregarEnergia(double cantidad)
    {
        Energia += cantidad;
        if (Energia > EnergiaMaxima) Energia = EnergiaMaxima;
    }

    public void PerderEnergia(double cantidad)
    {
        Energia -= cantidad;
        if (Energia < 0) Energia = 0;
    }

    /// <summary>Pierde energía sin llegar a morir (fugas, radiación). Devuelve lo perdido.</summary>
    public double PerderEnergiaNoLetal(double cantidad)
    {
        double perdida = cantidad;
        if (perdida > Energia - 1) perdida = Energia - 1;
        if (perdida < 0) perdida = 0;
        Energia -= perdida;
        return perdida;
    }

    public void PerderEstabilidad(double cantidad)
    {
        Estabilidad -= cantidad;
        if (Estabilidad < 0) Estabilidad = 0;
    }

    public void ActivarEscudo(double puntos)
    {
        Escudo += puntos;
        if (Escudo > 50) Escudo = 50;
    }

    public void CargarModulo(int cargas)
    {
        CargasModulo += cargas;
        if (CargasModulo > 6) CargasModulo = 6;
    }

    public void GanarXp(int cantidad) { Xp += cantidad; }

    /// <summary>Recibe daño: el escudo absorbe primero (regla original).</summary>
    public override double RecibirDano(double cantidad)
    {
        if (cantidad < 0) cantidad = 0;
        UltimoAbsorbido = 0;
        if (Escudo > 0)
        {
            double absorbido = Math.Min(Escudo, cantidad);
            Escudo -= absorbido;
            cantidad -= absorbido;
            UltimoAbsorbido = absorbido;
        }
        return base.RecibirDano(cantidad);
    }

    /// <summary>Daño base de un golpe: 10 + Rango*2 + azar(0..5) + bono del explorador.</summary>
    public double DanoBase(Random azar)
    {
        return 10 + Rango * 2 + azar.Next(0, 6) + BonoAtaque;
    }

    /// <summary>
    /// Ataca a un objetivo con las reglas originales: el módulo de ataque suma +10 y gasta una carga,
    /// el punto débil expuesto multiplica por 1.5. Devuelve el daño real causado.
    /// </summary>
    public double Atacar(Personaje objetivo, Random azar, double multiplicador = 1.0, bool usaModulo = true)
    {
        double dano = DanoBase(azar);
        UltimoAtaqueConModulo = false;
        UltimoAtaqueAPuntoDebil = false;
        if (usaModulo && CargasModulo > 0)
        {
            dano += 10;
            CargasModulo--;
            UltimoAtaqueConModulo = true;
        }
        dano = Math.Round(dano * multiplicador);
        if (objetivo.PuntoDebilExpuesto)
        {
            dano = Math.Round(dano * 1.5);
            UltimoAtaqueAPuntoDebil = true;
        }
        double real = objetivo.RecibirDano(dano);
        objetivo.PuntoDebilExpuesto = false;
        return real;
    }

    /// <summary>Restaura el estado desde una partida guardada.</summary>
    public void Restaurar(double energia, double energiaMaxima, double estabilidad, double escudo, int cargas, int xp)
    {
        EstablecerEnergia(energia, energiaMaxima);
        Estabilidad = Math.Max(0, Math.Min(100, estabilidad));
        Escudo = Math.Max(0, Math.Min(50, escudo));
        CargasModulo = Math.Max(0, Math.Min(6, cargas));
        Xp = Math.Max(0, xp);
    }

    public void Reaparecer(double energia, double estabilidadMinima)
    {
        Energia = Math.Min(EnergiaMaxima, Math.Max(1, energia));
        if (Estabilidad < estabilidadMinima) Estabilidad = estabilidadMinima;
        Escudo = 0;
        Muerte = 0;
        Invulnerable = 2.0f;
        TiempoHerido = 0;
    }

    public override List<string> Ficha()
    {
        List<string> l = new List<string>();
        l.Add("Nombre: " + Nombre);
        l.Add("Energía: " + (int)Energia + "/" + (int)EnergiaMaxima);
        l.Add("Estabilidad: " + (int)Estabilidad + "/100");
        l.Add("Escudo: " + (int)Escudo + "   Módulo: " + CargasModulo + " cargas");
        l.Add("XP: " + Xp + "  (Rango " + Rango + ")");
        return l;
    }
}

namespace NexusPOO.Entities;

/// <summary>Base de todos los seres con energía (cadete, enemigos y robots). Conserva la lógica original de NEXUS.</summary>
public abstract class Personaje : Entidad
{
    public string Nombre { get; protected set; }
    public double Energia { get; protected set; }
    public double EnergiaMaxima { get; protected set; }
    public bool PuntoDebilExpuesto { get; set; }
    /// <summary>Segundos restantes del destello de daño.</summary>
    public float TiempoHerido;
    public abstract string Tipo { get; }
    public bool EstaVivo { get { return Energia > 0; } }

    protected Personaje(string nombre, double energia, double energiaMaxima)
    {
        Nombre = nombre;
        Energia = energia;
        EnergiaMaxima = energiaMaxima;
    }

    /// <summary>Resta energía y devuelve el daño realmente aplicado.</summary>
    public virtual double RecibirDano(double cantidad)
    {
        if (cantidad < 0) cantidad = 0;
        double real = Math.Min(cantidad, Energia);
        Energia -= real;
        if (Energia < 0) Energia = 0;
        TiempoHerido = 0.18f;
        return real;
    }

    public void Curar(double cantidad)
    {
        Energia = Math.Min(EnergiaMaxima, Energia + cantidad);
    }

    public void EstablecerEnergia(double energia, double maxima)
    {
        EnergiaMaxima = maxima;
        Energia = Math.Max(0, Math.Min(maxima, energia));
    }

    /// <summary>Texto descriptivo para la ficha de análisis (tecla Escanear).</summary>
    public abstract List<string> Ficha();
}

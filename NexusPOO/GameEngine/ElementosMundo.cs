using NexusPOO.Entities;
using NexusPOO.Systems;

namespace NexusPOO.GameEngine;

public class Particula
{
    public float X, Y, VX, VY;
    public float Vida, VidaMax;
    public float Tam;
    public float Gravedad;
    public float Arrastre = 0.0f;
    public Color Color;
    public bool Brillo;
}

public class SistemaParticulas
{
    public readonly List<Particula> Lista = new List<Particula>();
    private readonly Random azar = new Random();
    private const int Maximo = 700;

    public void Emitir(float x, float y, Color color, int cantidad, float velocidad, float vida, float tam = 3f, float gravedad = 0f, bool brillo = true)
    {
        for (int i = 0; i < cantidad; i++)
        {
            if (Lista.Count >= Maximo) return;
            double ang = azar.NextDouble() * Math.PI * 2;
            float v = velocidad * (0.35f + (float)azar.NextDouble() * 0.65f);
            Particula p = new Particula();
            p.X = x; p.Y = y;
            p.VX = (float)Math.Cos(ang) * v;
            p.VY = (float)Math.Sin(ang) * v;
            p.VidaMax = vida * (0.6f + (float)azar.NextDouble() * 0.4f);
            p.Vida = p.VidaMax;
            p.Tam = tam * (0.6f + (float)azar.NextDouble() * 0.8f);
            p.Gravedad = gravedad;
            p.Color = color;
            p.Brillo = brillo;
            p.Arrastre = 1.5f;
            Lista.Add(p);
        }
    }

    /// <summary>Partículas que flotan hacia arriba (ambiente, auras).</summary>
    public void Flotar(float x, float y, Color color, float vida = 1.2f, float tam = 2.5f)
    {
        if (Lista.Count >= Maximo) return;
        Particula p = new Particula();
        p.X = x; p.Y = y;
        p.VX = ((float)azar.NextDouble() - 0.5f) * 14f;
        p.VY = -14f - (float)azar.NextDouble() * 22f;
        p.VidaMax = vida * (0.7f + (float)azar.NextDouble() * 0.6f);
        p.Vida = p.VidaMax;
        p.Tam = tam;
        p.Color = color;
        p.Brillo = true;
        Lista.Add(p);
    }

    public void Actualizar(float dt)
    {
        for (int i = Lista.Count - 1; i >= 0; i--)
        {
            Particula p = Lista[i];
            p.Vida -= dt;
            if (p.Vida <= 0) { Lista.RemoveAt(i); continue; }
            float k = 1f - Math.Min(1f, p.Arrastre * dt);
            p.VX *= k; p.VY *= k;
            p.VY += p.Gravedad * dt;
            p.X += p.VX * dt;
            p.Y += p.VY * dt;
        }
    }

    public void Limpiar() { Lista.Clear(); }
}

public class Proyectil
{
    public float X, Y, VX, VY;
    public float Vida = 1.2f;
    public float Radio = 7f;
    public bool DelJugador;
    public double Dano;
    public Hostil Origen;
    public Color Color;
    public bool Quitar;
}

public class ObjetoSuelo
{
    public Objeto Objeto;
    public float X, Y;
    public float Tiempo;
    public float Inmunidad = 0.6f;  // no se recoge instantáneamente
}

public class TextoFlotante
{
    public float X, Y;
    public string Texto;
    public Color Color;
    public float Vida = 1.0f;
    public float VidaMax = 1.0f;
    public float Escala = 1f;
}

/// <summary>Anillo expansivo (pulso del guardián, impactos de habilidades).</summary>
public class Onda
{
    public float X, Y;
    public float Radio;
    public float RadioMax;
    public float Velocidad;
    public Color Color;
    public bool Danina;
    public bool Aplicada;
    public Enemigo Origen;
    public bool Quitar;
}

/// <summary>Arco de ataque visible durante un golpe del jugador.</summary>
public class Tajo
{
    public float X, Y, DirX, DirY;
    public float Vida = 0.22f;
    public float VidaMax = 0.22f;
    public bool Critico;
}

public class SolicitudDialogo
{
    public string Titulo;
    public string Tipo = "info";     // anomalia, recurso, info, especial, peligro, senal, guardian
    public List<string> Lineas = new List<string>();
    public string[] Opciones;        // si es null se muestra "Continuar"
    public Action<int> AlResponder;
    public Color Acento = Color.FromArgb(53, 224, 255);
}

namespace NexusPOO.Entities;

/// <summary>Cualquier cosa con posición en el mundo 2D (coordenadas en píxeles de mundo, X/Y = centro).</summary>
public abstract class Entidad
{
    public float X;
    public float Y;
    public float Radio = 14f;
    /// <summary>Dirección hacia la que mira (vector unitario).</summary>
    public float DirX = 0f;
    public float DirY = 1f;
    /// <summary>Reloj de animación propio de la entidad.</summary>
    public float Anim;

    public float Distancia(Entidad otra)
    {
        float dx = otra.X - X, dy = otra.Y - Y;
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }

    public float Distancia(float x, float y)
    {
        float dx = x - X, dy = y - Y;
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }

    public void MirarHacia(float x, float y)
    {
        float dx = x - X, dy = y - Y;
        float l = (float)Math.Sqrt(dx * dx + dy * dy);
        if (l > 0.001f) { DirX = dx / l; DirY = dy / l; }
    }
}

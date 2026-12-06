namespace NexusPOO.GameEngine;

/// <summary>Cámara 2D que sigue al jugador con suavizado y no sale de los límites del mapa.</summary>
public class Camara
{
    public const float AnchoVista = 1280f;
    public const float AltoVista = 720f;

    public float X;
    public float Y;
    public float Ancho { get { return AnchoVista; } }
    public float Alto { get { return AltoVista; } }

    public void Centrar(float objetivoX, float objetivoY)
    {
        X = objetivoX - AnchoVista / 2f;
        Y = objetivoY - AltoVista / 2f;
    }

    public void Seguir(float objetivoX, float objetivoY, float dt, float mundoAncho, float mundoAlto)
    {
        float tx = objetivoX - AnchoVista / 2f;
        float ty = objetivoY - AltoVista / 2f;
        float k = 1f - (float)Math.Exp(-7.5 * dt);
        X += (tx - X) * k;
        Y += (ty - Y) * k;
        Limitar(mundoAncho, mundoAlto);
    }

    public void Limitar(float mundoAncho, float mundoAlto)
    {
        // Si el mundo es menor que la vista se centra; si no, se limita a los bordes
        if (mundoAncho <= AnchoVista) X = (mundoAncho - AnchoVista) / 2f;
        else X = Math.Max(0f, Math.Min(mundoAncho - AnchoVista, X));
        if (mundoAlto <= AltoVista) Y = (mundoAlto - AltoVista) / 2f;
        else Y = Math.Max(0f, Math.Min(mundoAlto - AltoVista, Y));
    }
}

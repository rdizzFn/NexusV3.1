using NexusPOO.Configuration;

namespace NexusPOO.Services;

/// <summary>Estado del teclado (teclas pulsadas) compartido por el juego.</summary>
public class EntradaTeclado
{
    private readonly HashSet<Keys> pulsadas = new HashSet<Keys>();

    public void Pulsar(Keys k) { pulsadas.Add(k); }
    public void Soltar(Keys k) { pulsadas.Remove(k); }
    public void Limpiar() { pulsadas.Clear(); }
    public bool Esta(Keys k) { return pulsadas.Contains(k); }

    public bool Esta(AccionJuego a)
    {
        if (pulsadas.Contains(Servicios.Config.Tecla(a))) return true;
        switch (a)
        {
            case AccionJuego.MoverArriba: return pulsadas.Contains(Keys.Up);
            case AccionJuego.MoverAbajo: return pulsadas.Contains(Keys.Down);
            case AccionJuego.MoverIzquierda: return pulsadas.Contains(Keys.Left);
            case AccionJuego.MoverDerecha: return pulsadas.Contains(Keys.Right);
        }
        return false;
    }

    public void Movimiento(out float x, out float y)
    {
        x = 0; y = 0;
        if (Esta(AccionJuego.MoverIzquierda)) x -= 1;
        if (Esta(AccionJuego.MoverDerecha)) x += 1;
        if (Esta(AccionJuego.MoverArriba)) y -= 1;
        if (Esta(AccionJuego.MoverAbajo)) y += 1;
    }
}

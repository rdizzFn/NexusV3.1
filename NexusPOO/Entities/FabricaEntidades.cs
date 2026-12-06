using NexusPOO.Models;

namespace NexusPOO.Entities;

/// <summary>Crea enemigos y robots con las estadísticas originales (escaladas por nivel).</summary>
public static class FabricaEntidades
{
    public static Hostil Crear(TipoHostil tipo, int nivel)
    {
        int bono = Math.Max(0, nivel - 1);
        Hostil h;
        switch (tipo)
        {
            case TipoHostil.Sombra:
                h = new Enemigo("SOMBRA DEL VACÍO", 35 + bono * 5, 7 + bono, HabilidadEnemiga.Interferencia, false, tipo);
                h.Velocidad = 88f; h.RadioAgro = 270f; break;
            case TipoHostil.Devorador:
                h = new Enemigo("DEVORADOR DE ENERGÍA", 40 + bono * 5, 6 + bono, HabilidadEnemiga.Drenaje, false, tipo);
                h.Velocidad = 78f; h.RadioAgro = 250f; h.Radio = 16f; break;
            case TipoHostil.Espectro:
                h = new Enemigo("ESPECTRO IRIS", 30 + bono * 5, 9 + bono, HabilidadEnemiga.Ninguna, false, tipo);
                h.Velocidad = 118f; h.RadioAgro = 300f; break;
            case TipoHostil.Dron:
                h = new Robot("DRON VIGÍA", 40 + bono * 5, 5 + bono, tipo);
                h.Velocidad = 105f; h.RadioAgro = 330f; h.AtacaADistancia = true; break;
            case TipoHostil.Automata:
                h = new Robot("AUTÓMATA GUARDIÁN", 55 + bono * 5, 6 + bono, tipo);
                h.Velocidad = 68f; h.RadioAgro = 250f; h.Radio = 18f; h.TamanoSprite = 1.15f; h.AlcanceAtaque = 52f; break;
            case TipoHostil.Centinela:
                h = new Robot("CENTINELA MK-II", 45 + bono * 5, 7 + bono, tipo);
                h.Velocidad = 62f; h.RadioAgro = 360f; h.AtacaADistancia = true; h.Radio = 16f; break;
            default: // Guardián (jefe)
                h = new Enemigo("GUARDIÁN DE LA ANOMALÍA", (60 + bono * 5) * 4, 9 + bono, HabilidadEnemiga.Pulso, true, TipoHostil.Guardian);
                h.Velocidad = 82f; h.RadioAgro = 520f; h.Radio = 34f; h.TamanoSprite = 2.2f; h.AlcanceAtaque = 78f; break;
        }
        return h;
    }

    public static Hostil CrearAleatoria(int nivel, Random azar)
    {
        // 55% enemigo, 45% robot (proporción original)
        if (azar.Next(100) < 55)
        {
            TipoHostil[] e = { TipoHostil.Sombra, TipoHostil.Devorador, TipoHostil.Espectro };
            return Crear(e[azar.Next(e.Length)], nivel);
        }
        TipoHostil[] r = { TipoHostil.Dron, TipoHostil.Automata, TipoHostil.Centinela };
        return Crear(r[azar.Next(r.Length)], nivel);
    }

    public static Hostil CrearRobotAleatorio(int nivel, Random azar)
    {
        TipoHostil[] r = { TipoHostil.Dron, TipoHostil.Automata, TipoHostil.Centinela };
        return Crear(r[azar.Next(r.Length)], nivel);
    }

    public static Hostil CrearEnemigoAleatorio(int nivel, Random azar)
    {
        TipoHostil[] e = { TipoHostil.Sombra, TipoHostil.Devorador, TipoHostil.Espectro };
        return Crear(e[azar.Next(e.Length)], nivel);
    }
}

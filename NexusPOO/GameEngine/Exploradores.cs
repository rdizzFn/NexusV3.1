using NexusPOO.Models;

namespace NexusPOO.GameEngine;

/// <summary>Catálogo de exploradores seleccionables y de dificultades (espejo de las tablas Exploradores y Dificultades).</summary>
public static class Catalogos
{
    public static readonly DatosExplorador[] Exploradores =
    {
        new DatosExplorador { Id = 1, Clase = ClaseExplorador.Vanguardia, Nombre = "VANGUARDIA",
            Descripcion = "Combatiente de primera línea. Mucha energía y golpes más fuertes (+3 de daño).",
            EnergiaBase = 100, EstabilidadBase = 70, BonoAtaque = 3, EscudoInicial = 0 },
        new DatosExplorador { Id = 2, Clase = ClaseExplorador.Analista, Nombre = "ANALISTA",
            Descripcion = "Especialista en datos. Enlace muy estable, escaneos gratuitos y un analizador extra.",
            EnergiaBase = 85, EstabilidadBase = 90, BonoAtaque = 0, EscudoInicial = 0 },
        new DatosExplorador { Id = 3, Clase = ClaseExplorador.Ingeniero, Nombre = "INGENIERO",
            Descripcion = "Experto en equipo. Comienza con escudo activo y el módulo de ataque cargado.",
            EnergiaBase = 90, EstabilidadBase = 80, BonoAtaque = 0, EscudoInicial = 25 }
    };

    public static DatosExplorador Explorador(int id)
    {
        foreach (DatosExplorador e in Exploradores) if (e.Id == id) return e;
        return Exploradores[0];
    }

    public static string NombreDificultad(NivelDificultad d)
    {
        switch (d)
        {
            case NivelDificultad.Facil: return "Fácil";
            case NivelDificultad.Dificil: return "Difícil";
            default: return "Normal";
        }
    }

    public static string DescripcionDificultad(NivelDificultad d)
    {
        switch (d)
        {
            case NivelDificultad.Facil: return "Enemigos con 80% de vida y 75% de daño. Ideal para aprender.";
            case NivelDificultad.Dificil: return "Enemigos con 130% de vida y daño, y 25% más de experiencia.";
            default: return "La experiencia equilibrada de NEXUS.";
        }
    }

    public static void Multiplicadores(NivelDificultad d, out double dano, out double vida, out double xp)
    {
        switch (d)
        {
            case NivelDificultad.Facil: dano = 0.75; vida = 0.80; xp = 1.0; break;
            case NivelDificultad.Dificil: dano = 1.30; vida = 1.30; xp = 1.25; break;
            default: dano = 1.0; vida = 1.0; xp = 1.0; break;
        }
    }
}

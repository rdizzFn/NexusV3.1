using NexusPOO.GameEngine;

namespace NexusPOO.Systems;

public class DefinicionLogro
{
    public string Codigo;
    public string Nombre;
    public string Descripcion;
    public DefinicionLogro(string c, string n, string d) { Codigo = c; Nombre = n; Descripcion = d; }
}

/// <summary>
/// Catálogo de logros y reglas para detectarlos. Los códigos coinciden con la tabla Logros de SQL Server.
/// </summary>
public static class Logros
{
    public static readonly DefinicionLogro[] Catalogo =
    {
        new DefinicionLogro("PRIMER_CONTACTO", "Primer contacto", "Derrota a tu primera entidad."),
        new DefinicionLogro("CAZADOR", "Cazador de entidades", "Derrota a 10 entidades."),
        new DefinicionLogro("GUARDIAN", "Rompe-guardianes", "Derrota al Guardián de la Anomalía."),
        new DefinicionLogro("MISION_PRINCIPAL", "La anomalía perdida", "Completa la misión principal."),
        new DefinicionLogro("CARTOGRAFO", "Cartógrafo NEXUS", "Visita las tres realidades IRIS."),
        new DefinicionLogro("RESONANCIA", "Sincronización total", "Alcanza la resonancia NEXUS."),
        new DefinicionLogro("RANGO_5", "Cadete veterano", "Alcanza el rango 5."),
        new DefinicionLogro("COLECCIONISTA", "Coleccionista", "Recoge 15 objetos."),
        new DefinicionLogro("ANALISTA", "Analista de anomalías", "Analiza 3 anomalías desde la terminal."),
        new DefinicionLogro("SUPERVIVIENTE", "Superviviente", "Regresa a la vida tras caer en combate.")
    };

    public static DefinicionLogro Buscar(string codigo)
    {
        foreach (DefinicionLogro d in Catalogo) if (d.Codigo == codigo) return d;
        return null;
    }

    /// <summary>Devuelve los códigos de logros cuya condición se cumple ahora mismo.</summary>
    public static List<string> Cumplidos(Nexus n)
    {
        List<string> l = new List<string>();
        if (n.Estadisticas.EntidadesDerrotadas >= 1) l.Add("PRIMER_CONTACTO");
        if (n.Estadisticas.EntidadesDerrotadas >= 10) l.Add("CAZADOR");
        if (n.Estadisticas.JefesDerrotados >= 1) l.Add("GUARDIAN");
        if (n.MisionPrincipal.Completada) l.Add("MISION_PRINCIPAL");
        if (n.Estadisticas.ZonasVisitadas >= 3) l.Add("CARTOGRAFO");
        if (n.ResonanciaActivada) l.Add("RESONANCIA");
        if (n.Cadete.Rango >= 5) l.Add("RANGO_5");
        if (n.Estadisticas.ObjetosRecogidos >= 15) l.Add("COLECCIONISTA");
        if (n.Estadisticas.AnomaliasAnalizadas >= 3) l.Add("ANALISTA");
        if (n.Estadisticas.Muertes >= 1) l.Add("SUPERVIVIENTE");
        return l;
    }
}

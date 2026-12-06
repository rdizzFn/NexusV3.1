using NexusPOO.Models;

namespace NexusPOO.Systems;

/// <summary>Contadores de la partida actual (se guardan en SQL Server).</summary>
public class Estadisticas
{
    public int EntidadesDerrotadas;
    public int JefesDerrotados;
    public double DanoCausado;
    public double DanoRecibido;
    public int ObjetosRecogidos;
    public int ObjetosUsados;
    public int AnomaliasAnalizadas;
    public int Muertes;
    public int ZonasVisitadas;

    public DatosEstadisticas Exportar()
    {
        return new DatosEstadisticas
        {
            EntidadesDerrotadas = EntidadesDerrotadas,
            JefesDerrotados = JefesDerrotados,
            DanoCausado = DanoCausado,
            DanoRecibido = DanoRecibido,
            ObjetosRecogidos = ObjetosRecogidos,
            ObjetosUsados = ObjetosUsados,
            AnomaliasAnalizadas = AnomaliasAnalizadas,
            Muertes = Muertes,
            ZonasVisitadas = ZonasVisitadas
        };
    }

    public void Importar(DatosEstadisticas d)
    {
        if (d == null) return;
        EntidadesDerrotadas = d.EntidadesDerrotadas;
        JefesDerrotados = d.JefesDerrotados;
        DanoCausado = d.DanoCausado;
        DanoRecibido = d.DanoRecibido;
        ObjetosRecogidos = d.ObjetosRecogidos;
        ObjetosUsados = d.ObjetosUsados;
        AnomaliasAnalizadas = d.AnomaliasAnalizadas;
        Muertes = d.Muertes;
        ZonasVisitadas = d.ZonasVisitadas;
    }
}

using NexusPOO.Models;

namespace NexusPOO.Systems;

public class Objeto
{
    public string Nombre { get; private set; }
    public TipoObjeto Tipo { get; private set; }
    public string Descripcion { get; private set; }

    public Objeto(string nombre, TipoObjeto tipo, string descripcion)
    {
        Nombre = nombre;
        Tipo = tipo;
        Descripcion = descripcion;
    }

    public static Objeto Crear(TipoObjeto tipo)
    {
        switch (tipo)
        {
            case TipoObjeto.CelulaEnergia: return new Objeto("CÉLULA DE ENERGÍA", tipo, "Restaura 25 de energía");
            case TipoObjeto.Escudo: return new Objeto("ESCUDO", tipo, "Absorbe 25 de daño");
            case TipoObjeto.ModuloAtaque: return new Objeto("MÓDULO DE ATAQUE", tipo, "+10 daño x3 ataques");
            case TipoObjeto.Analizador: return new Objeto("ANALIZADOR", tipo, "Expone el punto débil");
            case TipoObjeto.NucleoResonancia: return new Objeto("NÚCLEO DE RESONANCIA", tipo, "Objetivo de misión");
            default: return new Objeto("MÓDULO DESCONOCIDO", tipo, "+30 energía +15 estab.");
        }
    }

    public static Objeto Aleatorio(Random azar)
    {
        int tirada = azar.Next(100);
        if (tirada < 35) return Crear(TipoObjeto.CelulaEnergia);
        if (tirada < 60) return Crear(TipoObjeto.Escudo);
        if (tirada < 80) return Crear(TipoObjeto.ModuloAtaque);
        return Crear(TipoObjeto.Analizador);
    }

    public static bool TryParseTipo(string texto, out TipoObjeto tipo)
    {
        return Enum.TryParse<TipoObjeto>(texto, out tipo);
    }
}

/// <summary>Inventario de 8 ranuras. Los índices de la lista coinciden con las teclas 1-8 del HUD.</summary>
public class Inventario
{
    public const int Capacidad = 8;
    private readonly List<Objeto> objetos = new List<Objeto>();

    public int Cantidad { get { return objetos.Count; } }
    public bool EstaLleno { get { return objetos.Count >= Capacidad; } }
    public List<Objeto> Lista { get { return new List<Objeto>(objetos); } }

    public Objeto En(int indice)
    {
        if (indice < 0 || indice >= objetos.Count) return null;
        return objetos[indice];
    }

    public bool Agregar(Objeto objeto)
    {
        if (objeto == null || EstaLleno) return false;
        objetos.Add(objeto);
        return true;
    }

    public bool Contiene(Objeto objeto) { return objetos.Contains(objeto); }

    public bool Tiene(TipoObjeto tipo)
    {
        foreach (Objeto o in objetos) if (o.Tipo == tipo) return true;
        return false;
    }

    public bool Eliminar(Objeto objeto) { return objetos.Remove(objeto); }

    public void EliminarTipo(TipoObjeto tipo)
    {
        for (int i = objetos.Count - 1; i >= 0; i--)
            if (objetos[i].Tipo == tipo) objetos.RemoveAt(i);
    }

    public void Vaciar() { objetos.Clear(); }
}

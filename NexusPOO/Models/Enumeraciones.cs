namespace NexusPOO.Models;

/// <summary>Objetos que puede llevar el cadete (idénticos a los de la versión original).</summary>
public enum TipoObjeto
{
    CelulaEnergia,
    Escudo,
    ModuloAtaque,
    Analizador,
    NucleoResonancia,
    ModuloDesconocido
}

/// <summary>Tono de los mensajes que el motor envía a la interfaz.</summary>
public enum TipoMensaje { Info, Exito, Aviso, Peligro, Mision, Logro }

public enum NivelDificultad { Facil = 1, Normal = 2, Dificil = 3 }

public enum ClaseExplorador { Vanguardia = 1, Analista = 2, Ingeniero = 3 }

public enum TipoHostil { Sombra, Devorador, Espectro, Dron, Automata, Centinela, Guardian }

public enum HabilidadEnemiga { Ninguna, Interferencia, Drenaje, Pulso }

public enum EstadoIA { Reposo, Persecucion, Preparando, Recuperando, Muriendo }

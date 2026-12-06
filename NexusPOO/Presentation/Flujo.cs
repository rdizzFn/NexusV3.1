using NexusPOO.Data;
using NexusPOO.GameEngine;
using NexusPOO.Models;
using NexusPOO.Presentation.Screens;
using NexusPOO.Services;

namespace NexusPOO.Presentation;

/// <summary>Navegación de alto nivel: salir al menú, cargar partidas, cerrar el juego con confirmación.</summary>
public static class Flujo
{
    /// <summary>La pantalla de juego activa (si hay una partida en curso).</summary>
    public static PantallaJuego JuegoActual;

    public static bool HayCambiosSinGuardar
    {
        get { return JuegoActual != null && JuegoActual.Sesion.CambiosSinGuardar; }
    }

    public static void IrAlMenu()
    {
        Servicios.Pantallas.Cambiar(new PantallaMenuPrincipal());
    }

    /// <summary>Vuelve al menú principal pidiendo confirmación si hay cambios sin guardar.</summary>
    public static void SalirAlMenu()
    {
        if (HayCambiosSinGuardar) ConfirmarCambios(false);
        else IrAlMenu();
    }

    public static void CerrarAplicacion()
    {
        if (HayCambiosSinGuardar) { ConfirmarCambios(true); return; }
        PantallaDialogo.Confirmar("SALIR DE NEXUS", "¿Seguro que quieres cerrar el juego?", "SALIR", "CANCELAR",
            delegate { if (Servicios.CerrarJuego != null) Servicios.CerrarJuego(); });
    }

    /// <summary>Se llama desde el botón X de la ventana. Devuelve true si hay que cancelar el cierre para preguntar.</summary>
    public static bool SolicitarCierreVentana()
    {
        if (HayCambiosSinGuardar)
        {
            ConfirmarCambios(true);
            return true;
        }
        return false;
    }

    private static void ConfirmarCambios(bool cerrarJuego)
    {
        string guardarTxt = ServicioGuardado.PuedeGuardar ? "GUARDAR Y SALIR" : "SALIR SIN GUARDAR";
        string[] opciones = ServicioGuardado.PuedeGuardar
            ? new string[] { "GUARDAR Y SALIR", "SALIR SIN GUARDAR", "CANCELAR" }
            : new string[] { "SALIR SIN GUARDAR", "CANCELAR" };
        string texto = ServicioGuardado.PuedeGuardar
            ? "Tienes progreso sin guardar en \"" + JuegoActual.Sesion.NombrePartida + "\".\n¿Quieres guardarlo antes de salir?"
            : "Tienes progreso sin guardar y no hay conexión con SQL Server.\nSi sales ahora se perderá.";
        PantallaDialogo.Elegir("CAMBIOS SIN GUARDAR", texto, opciones, delegate (int i)
        {
            bool guardar = ServicioGuardado.PuedeGuardar && i == 0;
            bool salir = ServicioGuardado.PuedeGuardar ? i == 1 : i == 0;
            if (guardar)
            {
                string msg;
                if (!ServicioGuardado.Guardar(JuegoActual.Sesion, JuegoActual.Mundo, out msg))
                {
                    PantallaDialogo.Aviso("NO SE PUDO GUARDAR", msg, null, true);
                    return;
                }
                Terminar(cerrarJuego);
            }
            else if (salir) Terminar(cerrarJuego);
        });
    }

    private static void Terminar(bool cerrarJuego)
    {
        if (JuegoActual != null) JuegoActual.Sesion.CambiosSinGuardar = false;
        if (cerrarJuego) { if (Servicios.CerrarJuego != null) Servicios.CerrarJuego(); }
        else IrAlMenu();
    }

    // ------------------------------------------------------------------ carga
    public static void Continuar()
    {
        if (Servicios.Perfil == null || !Servicios.BDDisponible)
        {
            PantallaDialogo.Aviso("SIN CONEXIÓN", "No hay conexión con SQL Server, así que no se pueden recuperar partidas.\n" + Servicios.EstadoBD, null, true);
            return;
        }
        try
        {
            int id = RepositorioPartidas.UltimaPartida(Servicios.Perfil.Id);
            if (id <= 0) { PantallaDialogo.Aviso("SIN PARTIDAS", "Todavía no tienes partidas guardadas. Empieza una nueva partida."); return; }
            Cargar(id);
        }
        catch (ErrorBaseDatos ex) { PantallaDialogo.Aviso("ERROR DE BASE DE DATOS", ex.Message, null, true); }
    }

    public static void Cargar(int partidaId)
    {
        DatosPartida datos;
        string msg;
        Nexus n = ServicioGuardado.Cargar(partidaId, out datos, out msg);
        if (n == null) { PantallaDialogo.Aviso("NO SE PUDO CARGAR LA PARTIDA", msg, null, true); return; }
        Servicios.Sfx("guardar");
        Servicios.Pantallas.Cambiar(new PantallaJuego(n, false, datos.PosX, datos.PosY));
    }
}

using NexusPOO.Presentation.UI;
using NexusPOO.Services;

namespace NexusPOO.Presentation.Screens;

/// <summary>Menú de pausa: el motor del juego queda detenido mientras esté abierto.</summary>
public class PantallaPausa : PantallaMenu
{
    private readonly PantallaJuego juego;
    private string estadoGuardado = "";

    public override bool EsOverlay { get { return true; } }

    public PantallaPausa(PantallaJuego juego)
    {
        this.juego = juego;
        ConFondo = false;
    }

    public override void AlEntrar()
    {
        float x = Tema.Ancho / 2f - 180f, y = 188f, w = 360f, h = 46f, sep = 8f;
        Boton continuar = new Boton("CONTINUAR", Continuar, EstiloBoton.Principal);
        Boton guardar = new Boton("GUARDAR PARTIDA", Guardar);
        guardar.Subtexto = ServicioGuardado.PuedeGuardar ? "Se almacena en SQL Server" : "Sin conexión con SQL Server";
        guardar.Habilitado = ServicioGuardado.PuedeGuardar;
        Boton cargar = new Boton("CARGAR PARTIDA", delegate { Gestor.Apilar(new PantallaCargarPartida(true)); });
        cargar.Habilitado = ServicioGuardado.PuedeGuardar;
        Boton config = new Boton("CONFIGURACIÓN", delegate { Gestor.Apilar(new PantallaConfiguracion(true)); });
        Boton ayuda = new Boton("AYUDA / TUTORIAL", delegate { juego.AbrirAyuda(); });
        Boton reiniciar = new Boton("VOLVER AL PUNTO DE CONTROL", Reiniciar);
        Boton menu = new Boton("MENÚ PRINCIPAL", delegate { Flujo.SalirAlMenu(); }, EstiloBoton.Peligro);

        Boton[] lista = { continuar, guardar, cargar, config, ayuda, reiniciar, menu };
        foreach (Boton b in lista)
        {
            b.Rect = new RectangleF(x, y, w, h);
            y += h + sep;
            Agregar(b);
        }
        base.AlEntrar();
    }

    private void Continuar()
    {
        Servicios.Sfx("cerrar");
        Gestor.Cerrar(this);
    }

    private void Guardar()
    {
        if (juego.GuardarPartida(true)) estadoGuardado = "Guardado a las " + DateTime.Now.ToString("HH:mm:ss");
    }

    private void Reiniciar()
    {
        PantallaDialogo.Confirmar("VOLVER AL PUNTO DE CONTROL",
            "Regresarás al último punto de control (⌂). Conservas tu progreso, objetos y experiencia.",
            "VOLVER", "CANCELAR", delegate
            {
                Gestor.Cerrar(this);
                juego.Mundo.VolverAlCheckpoint();
            });
    }

    protected override void AlCancelar() { Continuar(); }

    public override void Dibujar(Graphics g)
    {
        using (SolidBrush b = new SolidBrush(Color.FromArgb(185, 2, 5, 14))) g.FillRectangle(b, 0, 0, Tema.Ancho, Tema.Alto);
        RectangleF panel = new RectangleF(Tema.Ancho / 2f - 230f, 70f, 460f, 580f);
        Dibujo.Panel(g, panel, Tema.Cian, 235, 18f);
        Dibujo.TextoLuz(g, "PAUSA", Tema.Fuente(44f, true), Tema.Cian, new RectangleF(panel.X, 84f, panel.Width, 56f));
        Dibujo.TextoCentradoX(g, juego.Sesion.NombrePartida ?? "", Tema.Fuente(16f), Tema.TextoTenue, Tema.Ancho / 2f, 142f);
        bool sucio = juego.Sesion.CambiosSinGuardar;
        Dibujo.TextoCentradoX(g, sucio ? "● Cambios sin guardar" : "● Todo guardado", Tema.Fuente(14f, true), sucio ? Tema.Ambar : Tema.Verde, Tema.Ancho / 2f, 164f);
        foreach (ElementoUI e in Elementos) e.Dibujar(g, Reloj);
        if (!string.IsNullOrEmpty(estadoGuardado))
            Dibujo.TextoCentradoX(g, estadoGuardado, Tema.Fuente(14f), Tema.Verde, Tema.Ancho / 2f, 622f);
        if (!ServicioGuardado.PuedeGuardar)
            Dibujo.TextoCentradoX(g, "Sin SQL Server: no se puede guardar ni cargar", Tema.Fuente(13f), Tema.Ambar, Tema.Ancho / 2f, 622f);
    }
}

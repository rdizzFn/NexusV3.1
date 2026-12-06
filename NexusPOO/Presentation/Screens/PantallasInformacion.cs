using NexusPOO.Data;
using NexusPOO.Models;
using NexusPOO.Presentation.Rendering;
using NexusPOO.Presentation.UI;
using NexusPOO.Systems;
using NexusPOO.Services;

namespace NexusPOO.Presentation.Screens;

/// <summary>Estadísticas acumuladas del perfil (suma de todas sus partidas en SQL Server).</summary>
public class PantallaEstadisticas : PantallaMenu
{
    private EstadisticasTotales totales;
    private int logrosObtenidos, logrosTotales;
    private string error = "";

    public PantallaEstadisticas()
    {
        Titulo = "ESTADÍSTICAS";
        Subtitulo = Servicios.Perfil != null ? "Jugador: " + Servicios.Perfil.Nombre : "Sin perfil";
    }

    public override void AlEntrar()
    {
        if (Servicios.Perfil == null || !Servicios.BDDisponible) error = "Necesitas un perfil y conexión con SQL Server para ver tus estadísticas.\n" + Servicios.EstadoBD;
        else
        {
            try
            {
                totales = RepositorioPartidas.Totales(Servicios.Perfil.Id);
                List<DatosLogro> l = RepositorioLogros.Listar(Servicios.Perfil.Id);
                logrosTotales = l.Count;
                foreach (DatosLogro d in l) if (d.Desbloqueado) logrosObtenidos++;
            }
            catch (ErrorBaseDatos ex) { error = ex.Message; }
        }
        Boton volver = new Boton("VOLVER", AlCancelar);
        volver.Rect = new RectangleF(70f, 640f, 240f, 50f);
        Agregar(volver);
        base.AlEntrar();
    }

    protected override void AlCancelar() { Gestor.Cambiar(new PantallaMenuPrincipal()); }

    protected override void DibujarEncima(Graphics g)
    {
        if (totales == null)
        {
            Dibujo.Panel(g, new RectangleF(70f, 160f, 780f, 130f), Tema.Rojo, 210, 12f, false);
            Dibujo.Parrafo(g, error, Tema.Fuente(17f), Tema.Texto, 94f, 184f, 730f);
            return;
        }
        int min = totales.TiempoTotalSeg / 60;
        string[,] datos =
        {
            { "PARTIDAS", totales.Partidas.ToString() },
            { "MISIONES COMPLETADAS", totales.PartidasCompletadas.ToString() },
            { "TIEMPO DE JUEGO", min / 60 + " h " + min % 60 + " min" },
            { "ENTIDADES DERROTADAS", totales.EntidadesDerrotadas.ToString() },
            { "GUARDIANES DERROTADOS", totales.JefesDerrotados.ToString() },
            { "DAÑO CAUSADO", ((int)totales.DanoCausado).ToString() },
            { "DAÑO RECIBIDO", ((int)totales.DanoRecibido).ToString() },
            { "OBJETOS RECOGIDOS", totales.ObjetosRecogidos.ToString() },
            { "OBJETOS USADOS", totales.ObjetosUsados.ToString() },
            { "ANOMALÍAS ANALIZADAS", totales.AnomaliasAnalizadas.ToString() },
            { "VECES DERROTADO", totales.Muertes.ToString() },
            { "RANGO MÁS ALTO", (totales.ExperienciaMaxima / 100).ToString() },
            { "LOGROS", logrosObtenidos + " / " + logrosTotales }
        };
        Color[] colores = { Tema.Cian, Tema.Verde, Tema.Azul, Tema.Rojo, Tema.Violeta, Tema.Ambar };
        for (int i = 0; i < datos.GetLength(0); i++)
        {
            int col = i % 3, fila = i / 3;
            RectangleF r = new RectangleF(70f + col * 392f, 150f + fila * 92f, 372f, 80f);
            Color c = colores[i % colores.Length];
            Dibujo.Panel(g, r, c, 195, 10f, false);
            Dibujo.Texto(g, datos[i, 0], Tema.Fuente(13f, true), Tema.TextoTenue, r.X + 18f, r.Y + 12f);
            Dibujo.Texto(g, datos[i, 1], Tema.Fuente(30f, true), c, r.X + 18f, r.Y + 32f);
        }
    }
}

/// <summary>Catálogo de logros con su estado de desbloqueo.</summary>
public class PantallaLogros : PantallaMenu
{
    private List<DatosLogro> logros = new List<DatosLogro>();
    private string aviso = "";

    public PantallaLogros()
    {
        Titulo = "LOGROS";
    }

    public override void AlEntrar()
    {
        if (Servicios.Perfil != null && Servicios.BDDisponible)
        {
            try { logros = RepositorioLogros.Listar(Servicios.Perfil.Id); }
            catch (ErrorBaseDatos ex) { aviso = ex.Message; }
        }
        else aviso = "Sin conexión con SQL Server: se muestran los logros sin progreso.";
        if (logros.Count == 0)
        {
            int id = 1;
            foreach (DefinicionLogro d in Logros.Catalogo)
                logros.Add(new DatosLogro { LogroId = id++, Codigo = d.Codigo, Nombre = d.Nombre, Descripcion = d.Descripcion, Puntos = 10 });
        }
        int ok = 0, pts = 0;
        foreach (DatosLogro d in logros) if (d.Desbloqueado) { ok++; pts += d.Puntos; }
        Subtitulo = ok + " de " + logros.Count + " desbloqueados · " + pts + " puntos";
        Boton volver = new Boton("VOLVER", AlCancelar);
        volver.Rect = new RectangleF(70f, 650f, 240f, 46f);
        Agregar(volver);
        base.AlEntrar();
    }

    protected override void AlCancelar() { Gestor.Cambiar(new PantallaMenuPrincipal()); }

    protected override void DibujarEncima(Graphics g)
    {
        for (int i = 0; i < logros.Count; i++)
        {
            DatosLogro d = logros[i];
            int col = i % 2, fila = i / 2;
            RectangleF r = new RectangleF(70f + col * 580f, 146f + fila * 98f, 560f, 86f);
            Color c = d.Desbloqueado ? Color.FromArgb(255, 220, 80) : Tema.TextoTenue;
            Dibujo.Panel(g, r, c, d.Desbloqueado ? 215 : 150, 10f, d.Desbloqueado);
            float cx = r.X + 46f, cy = r.Y + 43f;
            if (d.Desbloqueado) Dibujo.Brillo(g, cx, cy, 40f, c, 0.5f);
            Dibujo.Elipse(g, cx, cy, 26f, 26f, Color.FromArgb(220, 6, 12, 28));
            Dibujo.Aro(g, cx, cy, 26f, c, 2.5f);
            Dibujo.TextoCentrado(g, d.Desbloqueado ? "★" : "—", Tema.Fuente(26f, true), c, new RectangleF(cx - 26f, cy - 18f, 52f, 36f));
            Dibujo.Texto(g, d.Nombre, Tema.Fuente(19f, true), d.Desbloqueado ? Tema.Texto : Tema.TextoTenue, r.X + 88f, r.Y + 14f);
            Dibujo.Texto(g, d.Descripcion, Tema.Fuente(14f), Tema.TextoTenue, r.X + 88f, r.Y + 42f);
            string pie = d.Desbloqueado && d.Fecha.HasValue ? "Desbloqueado el " + d.Fecha.Value.ToString("dd/MM/yyyy") : "Bloqueado";
            Dibujo.Texto(g, pie + "  ·  " + d.Puntos + " pts", Tema.Fuente(12f, true), d.Desbloqueado ? Tema.Verde : Tema.TextoTenue, r.X + 88f, r.Y + 64f);
        }
        if (!string.IsNullOrEmpty(aviso)) Dibujo.Texto(g, aviso, Tema.Fuente(14f), Tema.Ambar, 340f, 664f);
    }
}

/// <summary>Créditos con desplazamiento automático.</summary>
public class PantallaCreditos : Pantalla
{
    private float t;
    private static readonly string[] lineas =
    {
        "#NEXUS TRAINING", "Un videojuego 2D de exploración y supervivencia", "",
        "#PROYECTO ORIGINAL", "Simulación de consola NEXUS: cadete, robots, enemigos, inventario,", "misiones, realidades IRIS y comunicación con NEXUS.",
        "Su lógica se conserva y se amplía en esta versión.", "",
        "#DIRECCIÓN, DISEÑO Y PROGRAMACIÓN", "Equipo NEXUS", "",
        "#MOTOR Y ARTE", "Motor 2D propio en C# · Windows Forms · GDI+", "Sprites, terrenos, efectos e interfaz generados por código.", "",
        "#MÚSICA Y SONIDO", "Música del menú y jingles de inicio: recursos originales de NEXUS.",
        "Música de exploración, combate y todos los efectos:", "sintetizados con Tools/generar_audio.py (sin licencias externas).", "Reproducción con NAudio (licencia MIT).", "",
        "#DATOS", "SQL Server · ADO.NET · Microsoft.Data.SqlClient (licencia MIT)", "",
        "#TIPOGRAFÍA", "Bahnschrift / Segoe UI del sistema", "",
        "#GRACIAS POR JUGAR"
    };

    public override void AlEntrar() { Servicios.Musica("MusicaMenu"); }

    public override void Actualizar(float dt)
    {
        t += dt;
        FondoAnimado.Actualizar(dt);
    }

    private void Salir() { Gestor.Cambiar(new PantallaMenuPrincipal()); }
    public override void TeclaAbajo(Keys k) { if (k == Keys.Escape || k == Keys.Return || k == Keys.Space) Salir(); }
    public override void MouseAbajo(float x, float y, MouseButtons b) { Salir(); }

    public override void Dibujar(Graphics g)
    {
        FondoAnimado.Dibujar(g, 0.35f);
        float y = Tema.Alto - t * 55f;
        float alturaTotal = lineas.Length * 30f + 260f;
        if (y < -alturaTotal) t = 0f;
        FondoAnimado.Logo(g, Tema.Ancho / 2f, y + 30f, 0.7f, t);
        y += 190f;
        foreach (string l in lineas)
        {
            if (l.StartsWith("#"))
            {
                y += 14f;
                Dibujo.TextoCentradoX(g, l.Substring(1), Tema.Fuente(22f, true), Tema.Cian, Tema.Ancho / 2f, y);
                y += 34f;
            }
            else
            {
                if (l.Length > 0) Dibujo.TextoCentradoX(g, l, Tema.Fuente(17f), Tema.Texto, Tema.Ancho / 2f, y);
                y += 26f;
            }
        }
        Dibujo.TextoCentradoX(g, "Pulsa ESC para volver", Tema.Fuente(14f), Tema.TextoTenue, Tema.Ancho / 2f, Tema.Alto - 30f);
    }
}

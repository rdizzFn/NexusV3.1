using System.Drawing.Drawing2D;
using NexusPOO.Data;
using NexusPOO.GameEngine;
using NexusPOO.Models;
using NexusPOO.Presentation.Rendering;
using NexusPOO.Presentation.UI;
using NexusPOO.Services;

namespace NexusPOO.Presentation.Screens;

/// <summary>Asistente de 3 pasos: identificación del cadete, selección de explorador y dificultad.</summary>
public class PantallaNuevaPartida : PantallaMenu
{
    private int paso;
    private CampoTexto campoNombre, campoEdad, campoRealidad, campoPartida;
    private Selector selDificultad;
    private int explorador;
    private int dificultad;
    private string textoNombre = "", textoEdad = "", textoRealidad = "", textoPartida = "";
    private readonly RectangleF[] tarjetas = new RectangleF[3];

    public PantallaNuevaPartida()
    {
        dificultad = Math.Max(0, Math.Min(2, Servicios.Config.Dificultad - 1));
        textoNombre = Servicios.Perfil != null ? Servicios.Perfil.Nombre : "";
        for (int i = 0; i < 3; i++) tarjetas[i] = new RectangleF(80f + i * 380f, 170f, 360f, 410f);
        textoPartida = "Misión " + DateTime.Now.ToString("dd-MM HH:mm");
    }

    public override void AlEntrar()
    {
        Construir();
        base.AlEntrar();
    }

    private void GuardarCampos()
    {
        if (campoNombre != null) textoNombre = campoNombre.Valor;
        if (campoEdad != null) textoEdad = campoEdad.Valor;
        if (campoRealidad != null) textoRealidad = campoRealidad.Valor;
        if (campoPartida != null) textoPartida = campoPartida.Valor;
    }

    private void Construir()
    {
        GuardarCampos();
        LimpiarElementos();
        campoNombre = campoEdad = campoRealidad = campoPartida = null;
        selDificultad = null;
        switch (paso)
        {
            case 0:
                Titulo = "NUEVA PARTIDA · 1/3";
                Subtitulo = "Identificación del cadete";
                campoNombre = new CampoTexto("NOMBRE DEL CADETE", 24, delegate (char c) { return char.IsLetter(c) || c == ' '; });
                campoNombre.Valor = textoNombre; campoNombre.Sugerencia = "Ej.: Alex";
                campoNombre.Rect = new RectangleF(80f, 210f, 520f, 50f);
                campoEdad = new CampoTexto("EDAD (10 - 100)", 3, delegate (char c) { return char.IsDigit(c); });
                campoEdad.Valor = textoEdad; campoEdad.Sugerencia = "Ej.: 21";
                campoEdad.Rect = new RectangleF(80f, 306f, 250f, 50f);
                campoRealidad = new CampoTexto("REALIDAD DE ORIGEN", 30, delegate (char c) { return char.IsLetter(c) || c == ' ' || c == '-'; });
                campoRealidad.Valor = textoRealidad; campoRealidad.Sugerencia = "Ej.: Terra Prime";
                campoRealidad.Rect = new RectangleF(80f, 402f, 520f, 50f);
                Agregar(campoNombre); Agregar(campoEdad); Agregar(campoRealidad);
                campoNombre.AlEnter = Siguiente; campoEdad.AlEnter = Siguiente; campoRealidad.AlEnter = Siguiente;
                Boton volver = new Boton("VOLVER AL MENÚ", delegate { Gestor.Cambiar(new PantallaMenuPrincipal()); });
                volver.Rect = new RectangleF(80f, 600f, 250f, 50f);
                Boton sig = new Boton("SIGUIENTE", Siguiente, EstiloBoton.Principal);
                sig.Rect = new RectangleF(350f, 600f, 250f, 50f);
                Agregar(volver); Agregar(sig);
                break;
            case 1:
                Titulo = "NUEVA PARTIDA · 2/3";
                Subtitulo = "Selección de explorador";
                Boton atras = new Boton("ATRÁS", delegate { paso = 0; Construir(); });
                atras.Rect = new RectangleF(80f, 618f, 250f, 50f);
                Boton sig2 = new Boton("SIGUIENTE", Siguiente, EstiloBoton.Principal);
                sig2.Rect = new RectangleF(350f, 618f, 250f, 50f);
                Agregar(atras); Agregar(sig2);
                EstablecerFoco(1, false);
                break;
            default:
                Titulo = "NUEVA PARTIDA · 3/3";
                Subtitulo = "Dificultad y nombre de la partida";
                selDificultad = new Selector("DIFICULTAD", new string[] { "Fácil", "Normal", "Difícil" }, dificultad, delegate (int i) { dificultad = i; });
                selDificultad.Rect = new RectangleF(80f, 200f, 560f, 56f);
                campoPartida = new CampoTexto("NOMBRE DE LA PARTIDA", 40, delegate (char c) { return !char.IsControl(c); });
                campoPartida.Valor = textoPartida; campoPartida.Sugerencia = "Mi primera misión";
                campoPartida.Rect = new RectangleF(80f, 380f, 560f, 50f);
                Agregar(selDificultad); Agregar(campoPartida);
                campoPartida.AlEnter = Comenzar;
                Boton atras3 = new Boton("ATRÁS", delegate { paso = 1; Construir(); });
                atras3.Rect = new RectangleF(80f, 600f, 250f, 54f);
                Boton go = new Boton("COMENZAR MISIÓN", Comenzar, EstiloBoton.Principal);
                go.Rect = new RectangleF(350f, 600f, 290f, 54f);
                Agregar(atras3); Agregar(go);
                EstablecerFoco(Elementos.Count - 1, false);
                break;
        }
    }

    protected override void AlCancelar()
    {
        if (paso == 0) Gestor.Cambiar(new PantallaMenuPrincipal());
        else { paso--; Construir(); }
    }

    private void Siguiente()
    {
        if (paso == 0)
        {
            GuardarCampos();
            string nombre = textoNombre.Trim();
            int edad;
            if (nombre.Length == 0) { PantallaDialogo.Aviso("DATOS INCOMPLETOS", "El nombre del cadete no puede estar vacío.", null, true); return; }
            if (!int.TryParse(textoEdad, out edad) || edad < 10 || edad > 100) { PantallaDialogo.Aviso("EDAD NO VÁLIDA", "Introduce una edad entre 10 y 100 años.", null, true); return; }
            if (textoRealidad.Trim().Length == 0) { PantallaDialogo.Aviso("DATOS INCOMPLETOS", "Indica tu realidad de origen.", null, true); return; }
            paso = 1;
            Construir();
        }
        else if (paso == 1) { paso = 2; Construir(); }
    }

    private void Comenzar()
    {
        GuardarCampos();
        string nombrePartida = textoPartida.Trim();
        if (nombrePartida.Length == 0) { PantallaDialogo.Aviso("DATOS INCOMPLETOS", "Ponle un nombre a la partida.", null, true); return; }
        int edad = int.Parse(textoEdad);
        NivelDificultad dif = (NivelDificultad)(dificultad + 1);
        Nexus n = Nexus.NuevaPartida(textoNombre.Trim(), edad, textoRealidad.Trim(), Catalogos.Exploradores[explorador], dif);
        n.NombrePartida = nombrePartida;

        Zona inicial = Zona.CrearTodas()[0];
        float px = (inicial.BaseCol + 0.5f) * Zona.Casilla, py = (inicial.BaseFila + 0.5f) * Zona.Casilla + 30f;
        n.CheckpointZona = inicial.Nombre; n.CheckpointX = px; n.CheckpointY = py;

        if (Servicios.Perfil != null && Servicios.BDDisponible)
        {
            try { foreach (string c in RepositorioLogros.CodigosDesbloqueados(Servicios.Perfil.Id)) n.LogrosPerfil.Add(c); }
            catch (ErrorBaseDatos) { }
        }

        string msg;
        bool creada = ServicioGuardado.Crear(n, px, py, out msg);
        if (creada) { Iniciar(n); return; }
        PantallaDialogo.Confirmar("PARTIDA SIN GUARDADO",
            msg + "\n\nPuedes jugar igualmente, pero el progreso no se guardará en SQL Server.",
            "JUGAR SIN GUARDAR", "CANCELAR", delegate { Iniciar(n); });
    }

    private void Iniciar(Nexus n)
    {
        Servicios.Config.Dificultad = dificultad + 1;
        Servicios.GuardarConfiguracion(Servicios.Config.Clonar());
        Servicios.Sfx("inicio2");
        Gestor.Cambiar(new PantallaJuego(n, true, 0, 0));
    }

    // ----------------------------------------------------------------- selección con teclado/ratón
    public override void TeclaAbajo(Keys k)
    {
        if (paso == 1 && (k == Keys.Left || k == Keys.Right))
        {
            explorador = (explorador + (k == Keys.Right ? 1 : 2)) % 3;
            Servicios.Sfx("hover");
            return;
        }
        base.TeclaAbajo(k);
    }

    public override void MouseAbajo(float x, float y, MouseButtons b)
    {
        if (paso == 1 && b == MouseButtons.Left)
            for (int i = 0; i < 3; i++)
                if (tarjetas[i].Contains(x, y)) { if (explorador != i) Servicios.Sfx("click"); explorador = i; }
        base.MouseAbajo(x, y, b);
    }

    protected override void DibujarEncima(Graphics g)
    {
        if (paso == 0) DibujarFichaCadete(g);
        else if (paso == 1) DibujarTarjetas(g);
        else DibujarResumen(g);
    }

    private void DibujarFichaCadete(Graphics g)
    {
        RectangleF p = new RectangleF(700f, 170f, 500f, 440f);
        Dibujo.Panel(g, p, Tema.Cian, 195, 14f);
        Dibujo.Texto(g, "REGISTRO DE INGRESO", Tema.Fuente(22f, true), Tema.Cian, p.X + 24f, p.Y + 20f);
        Dibujo.Linea(g, p.X + 24f, p.Y + 56f, p.Right - 24f, p.Y + 56f, Tema.Alfa(Tema.Cian, 120), 1.5f);
        Bitmap sp = Recursos.Sprite("cad" + (explorador + 1) + "_0_" + (1 + (int)(Reloj * 8f) % 4));
        if (sp != null) g.DrawImage(sp, new RectangleF(p.X + 30f, p.Y + 80f, 160f, 180f));
        string n = (campoNombre != null && campoNombre.Valor.Length > 0) ? campoNombre.Valor : "—";
        string e = (campoEdad != null && campoEdad.Valor.Length > 0) ? campoEdad.Valor + " años" : "—";
        string r = (campoRealidad != null && campoRealidad.Valor.Length > 0) ? campoRealidad.Valor : "—";
        Dibujo.Texto(g, "CADETE", Tema.Fuente(13f, true), Tema.TextoTenue, p.X + 220f, p.Y + 90f);
        Dibujo.Texto(g, n.ToUpperInvariant(), Tema.Fuente(24f, true), Tema.Texto, p.X + 220f, p.Y + 106f);
        Dibujo.Texto(g, "EDAD", Tema.Fuente(13f, true), Tema.TextoTenue, p.X + 220f, p.Y + 148f);
        Dibujo.Texto(g, e, Tema.Fuente(20f, true), Tema.Texto, p.X + 220f, p.Y + 164f);
        Dibujo.Texto(g, "REALIDAD DE ORIGEN", Tema.Fuente(13f, true), Tema.TextoTenue, p.X + 220f, p.Y + 202f);
        Dibujo.Texto(g, r, Tema.Fuente(20f, true), Tema.Texto, p.X + 220f, p.Y + 218f);
        Dibujo.Parrafo(g, "NEXUS evaluará tus condiciones de ingreso y te asignará a una expedición de reconocimiento en las realidades IRIS.", Tema.Fuente(15f), Tema.TextoTenue, p.X + 24f, p.Y + 290f, 450f);
    }

    private void DibujarTarjetas(Graphics g)
    {
        for (int i = 0; i < 3; i++)
        {
            DatosExplorador d = Catalogos.Exploradores[i];
            RectangleF r = tarjetas[i];
            bool sel = i == explorador;
            Color c = i == 0 ? Tema.Rojo : (i == 1 ? Tema.Azul : Tema.Ambar);
            if (sel) Dibujo.Brillo(g, r.X + r.Width / 2f, r.Y + r.Height / 2f, 300f, c, 0.22f);
            Dibujo.Panel(g, r, sel ? c : Tema.TextoTenue, sel ? 235 : 170, 14f, sel);
            Bitmap sp = Recursos.Sprite("cad" + (i + 1) + "_0_" + (sel ? 1 + (int)(Reloj * 8f) % 4 : 0));
            if (sp != null) g.DrawImage(sp, new RectangleF(r.X + r.Width / 2f - 70f, r.Y + 16f, 140f, 157f));
            Dibujo.TextoCentradoX(g, d.Nombre, Tema.Fuente(26f, true), sel ? c : Tema.Texto, r.X + r.Width / 2f, r.Y + 180f);
            Dibujo.Parrafo(g, d.Descripcion, Tema.Fuente(14f), Tema.Texto, r.X + 22f, r.Y + 216f, r.Width - 44f);
            float y = r.Y + 296f;
            Dibujo.Texto(g, "ENERGÍA", Tema.Fuente(11f, true), Tema.TextoTenue, r.X + 22f, y);
            Dibujo.Barra(g, new RectangleF(r.X + 100f, y, r.Width - 124f, 10f), d.EnergiaBase / 100f, Tema.Verde, Tema.Cian);
            Dibujo.Texto(g, "ESTABILIDAD", Tema.Fuente(11f, true), Tema.TextoTenue, r.X + 22f, y + 22f);
            Dibujo.Barra(g, new RectangleF(r.X + 100f, y + 22f, r.Width - 124f, 10f), d.EstabilidadBase / 100f, Tema.Violeta, Color.FromArgb(240, 140, 255));
            Dibujo.Texto(g, "ATAQUE", Tema.Fuente(11f, true), Tema.TextoTenue, r.X + 22f, y + 44f);
            Dibujo.Barra(g, new RectangleF(r.X + 100f, y + 44f, r.Width - 124f, 10f), (10 + d.BonoAtaque) / 16f, Tema.Rojo, Tema.Ambar);
            Dibujo.Texto(g, "EQUIPO", Tema.Fuente(11f, true), Tema.TextoTenue, r.X + 22f, y + 66f);
            string equipo = i == 0 ? "Golpes potentes" : (i == 1 ? "Escaneo gratis · 2 analizadores" : "Escudo 25 · Módulo cargado");
            Dibujo.Texto(g, equipo, Tema.Fuente(13f, true), c, r.X + 100f, y + 64f);
        }
        Dibujo.TextoCentradoX(g, "← →  o clic para elegir", Tema.Fuente(14f), Tema.TextoTenue, Tema.Ancho / 2f, 586f);
    }

    private void DibujarResumen(Graphics g)
    {
        DatosExplorador d = Catalogos.Exploradores[explorador];
        NivelDificultad dif = (NivelDificultad)(dificultad + 1);
        RectangleF info = new RectangleF(80f, 270f, 560f, 90f);
        Dibujo.Parrafo(g, Catalogos.DescripcionDificultad(dif), Tema.Fuente(16f), Tema.Texto, info.X + 6f, info.Y, info.Width);
        RectangleF p = new RectangleF(720f, 170f, 480f, 440f);
        Dibujo.Panel(g, p, Tema.Verde, 195, 14f);
        Dibujo.Texto(g, "RESUMEN DE LA MISIÓN", Tema.Fuente(22f, true), Tema.Verde, p.X + 24f, p.Y + 20f);
        Dibujo.Linea(g, p.X + 24f, p.Y + 56f, p.Right - 24f, p.Y + 56f, Tema.Alfa(Tema.Verde, 120), 1.5f);
        Bitmap sp = Recursos.Sprite("cad" + (explorador + 1) + "_0_" + (1 + (int)(Reloj * 8f) % 4));
        if (sp != null) g.DrawImage(sp, new RectangleF(p.X + 24f, p.Y + 76f, 130f, 146f));
        Dibujo.Texto(g, textoNombre.ToUpperInvariant(), Tema.Fuente(22f, true), Tema.Texto, p.X + 170f, p.Y + 84f);
        Dibujo.Texto(g, d.Nombre + " · " + textoEdad + " años", Tema.Fuente(16f, true), Tema.Cian, p.X + 170f, p.Y + 116f);
        Dibujo.Texto(g, "Origen: " + textoRealidad, Tema.Fuente(15f), Tema.TextoTenue, p.X + 170f, p.Y + 142f);
        Dibujo.Texto(g, "Energía " + d.EnergiaBase + " · Estabilidad " + d.EstabilidadBase, Tema.Fuente(14f), Tema.Texto, p.X + 170f, p.Y + 170f);
        Dibujo.Texto(g, "Dificultad: " + Catalogos.NombreDificultad(dif), Tema.Fuente(14f), Tema.Ambar, p.X + 170f, p.Y + 194f);
        string guardado = Servicios.Perfil != null && Servicios.BDDisponible
            ? "La partida se guardará en SQL Server en el perfil \"" + Servicios.Perfil.Nombre + "\"."
            : "ATENCIÓN: sin conexión con SQL Server no se podrá guardar el progreso.";
        Dibujo.Parrafo(g, guardado, Tema.Fuente(14f), Servicios.Perfil != null && Servicios.BDDisponible ? Tema.Verde : Tema.Ambar, p.X + 24f, p.Y + 250f, p.Width - 48f);
        Dibujo.Parrafo(g, "Objetivo: investiga la anomalía de IRIS, recupera el núcleo de resonancia, derrota a su guardián y regresa al punto de extracción.", Tema.Fuente(14f), Tema.TextoTenue, p.X + 24f, p.Y + 320f, p.Width - 48f);
    }
}

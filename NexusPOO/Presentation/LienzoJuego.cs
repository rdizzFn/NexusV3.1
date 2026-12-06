using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using NexusPOO.Services;

namespace NexusPOO.Presentation;

/// <summary>
/// Superficie de dibujo del juego. Renderiza todo en un búfer interno de 1280x720 y lo escala
/// a la ventana manteniendo la proporción. Contiene el bucle del juego y recoge teclado y ratón.
/// </summary>
public class LienzoJuego : Control
{
    private readonly Bitmap buffer;
    private readonly Graphics gb;
    private readonly System.Windows.Forms.Timer temporizador;
    private readonly Stopwatch reloj = new Stopwatch();
    private long ultimoTick;
    private RectangleF destino;
    private float escala = 1f;
    private bool errorMostrado;

    public LienzoJuego()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
        TabStop = true;
        BackColor = Color.Black;
        Dock = DockStyle.Fill;
        buffer = new Bitmap(Tema.Ancho, Tema.Alto, PixelFormat.Format32bppPArgb);
        gb = Graphics.FromImage(buffer);
        Dibujo.Calidad(gb);
        temporizador = new System.Windows.Forms.Timer();
        temporizador.Interval = 8;
        temporizador.Tick += delegate { Paso(); };
    }

    public void Iniciar()
    {
        reloj.Start();
        ultimoTick = reloj.ElapsedTicks;
        temporizador.Start();
        Focus();
    }

    private void Paso()
    {
        try
        {
            long ahora = reloj.ElapsedTicks;
            float dt = (float)(ahora - ultimoTick) / Stopwatch.Frequency;
            ultimoTick = ahora;
            if (dt > 0.05f) dt = 0.05f;
            if (dt < 0f) dt = 0f;

            if (Servicios.Audio != null) Servicios.Audio.Actualizar(dt);
            Servicios.Pantallas.Actualizar(dt);

            gb.ResetTransform();
            gb.ResetClip();
            gb.Clear(Tema.Fondo);
            Servicios.Pantallas.Dibujar(gb);
            Invalidate();
        }
        catch (Exception ex)
        {
            temporizador.Stop();
            Registro.Error(ex);
            if (!errorMostrado)
            {
                errorMostrado = true;
                MessageBox.Show("Se produjo un error inesperado en el juego:\n\n" + ex.Message + "\n\nEl detalle se guardó en:\n" + Registro.Ruta,
                    "NEXUS", MessageBoxButtons.OK, MessageBoxIcon.Error);
                FindForm().Close();
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Color.Black);
        float cw = ClientSize.Width, ch = ClientSize.Height;
        if (cw < 1 || ch < 1) return;
        escala = Math.Min(cw / Tema.Ancho, ch / Tema.Alto);
        float w = Tema.Ancho * escala, h = Tema.Alto * escala;
        destino = new RectangleF((cw - w) / 2f, (ch - h) / 2f, w, h);
        g.InterpolationMode = Math.Abs(escala - 1f) < 0.001f ? InterpolationMode.NearestNeighbor : InterpolationMode.Bilinear;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(buffer, destino, new RectangleF(0, 0, Tema.Ancho, Tema.Alto), GraphicsUnit.Pixel);
    }

    protected override void OnPaintBackground(PaintEventArgs pevent) { }

    // ----------------------------------------------------------------- teclado
    protected override bool IsInputKey(Keys keyData) { return true; }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        e.Handled = true;   // (no se usa SuppressKeyPress: haría falta KeyPress para escribir texto)
        Keys k = e.KeyCode;
        if (k == Keys.F11 || (k == Keys.Enter && e.Alt))
        {
            Configuration.ConfiguracionJuego c = Servicios.Config.Clonar();
            c.PantallaCompleta = !c.PantallaCompleta;
            Servicios.GuardarConfiguracion(c);
            if (Servicios.AplicarVideo != null) Servicios.AplicarVideo();
            return;
        }
        Servicios.Entrada.Pulsar(k);
        Servicios.Pantallas.TeclaAbajo(k);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        e.Handled = true;
        Servicios.Entrada.Soltar(e.KeyCode);
        Servicios.Pantallas.TeclaArriba(e.KeyCode);
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (!char.IsControl(e.KeyChar)) Servicios.Pantallas.Caracter(e.KeyChar);
        e.Handled = true;
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Servicios.Entrada.Limpiar();
    }

    // ----------------------------------------------------------------- ratón
    private bool Convertir(int px, int py, out float x, out float y)
    {
        x = (px - destino.X) / Math.Max(0.0001f, escala);
        y = (py - destino.Y) / Math.Max(0.0001f, escala);
        return true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        float x, y; Convertir(e.X, e.Y, out x, out y);
        Servicios.Pantallas.MouseMover(x, y);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        float x, y; Convertir(e.X, e.Y, out x, out y);
        Servicios.Pantallas.MouseAbajo(x, y, e.Button);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        float x, y; Convertir(e.X, e.Y, out x, out y);
        Servicios.Pantallas.MouseArriba(x, y, e.Button);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        Servicios.Pantallas.Rueda(e.Delta);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            temporizador.Stop();
            temporizador.Dispose();
            gb.Dispose();
            buffer.Dispose();
        }
        base.Dispose(disposing);
    }
}

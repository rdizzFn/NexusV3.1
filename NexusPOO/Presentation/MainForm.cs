using NexusPOO.Presentation.Screens;
using NexusPOO.Services;

namespace NexusPOO.Presentation;

/// <summary>Ventana principal: solo aloja el lienzo del juego y aplica vídeo (resolución / pantalla completa).</summary>
public class MainForm : Form
{
    private readonly LienzoJuego lienzo;
    private bool cierreForzado;

    public MainForm()
    {
        Text = "NEXUS — Training System";
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.Black;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(640, 400);
        DoubleBuffered = true;
        lienzo = new LienzoJuego();
        Controls.Add(lienzo);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        ServicioConfiguracion.Cargar();
        Servicios.RaizAssets = Path.Combine(AppContext.BaseDirectory, "Assets");
        Servicios.Audio = new ServicioAudio(Path.Combine(Servicios.RaizAssets, "Audio"));
        Servicios.Pantallas = new GestorPantallas();
        Servicios.AplicarVideo = AplicarVideo;
        Servicios.CerrarJuego = delegate { cierreForzado = true; Close(); };
        AplicarVideo();
        Servicios.Pantallas.Instalar(new PantallaSplash());
        lienzo.Iniciar();
    }

    public void AplicarVideo()
    {
        Configuration.ConfiguracionJuego cfg = Servicios.Config;
        if (cfg.PantallaCompleta)
        {
            if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
        }
        else
        {
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.Sizable;
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int w = Math.Min(cfg.ResolucionAncho, area.Width - 20);
            int h = Math.Min(cfg.ResolucionAlto, area.Height - 60);
            // mantiene la proporción 16:9 si hubo que reducir
            if (w * 9 > h * 16) w = h * 16 / 9;
            else h = w * 9 / 16;
            ClientSize = new Size(w, h);
            Location = new Point(area.X + (area.Width - Width) / 2, area.Y + Math.Max(0, (area.Height - Height) / 2));
        }
        lienzo.Focus();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!cierreForzado && e.CloseReason == CloseReason.UserClosing && Flujo.SolicitarCierreVentana())
        {
            e.Cancel = true;
            return;
        }
        base.OnFormClosing(e);
        if (Servicios.Audio != null) Servicios.Audio.Dispose();
    }
}

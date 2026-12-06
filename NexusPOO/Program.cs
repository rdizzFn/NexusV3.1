using NexusPOO.Presentation;
using NexusPOO.Services;

namespace NexusPOO;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += delegate (object s, System.Threading.ThreadExceptionEventArgs e)
        {
            Registro.Error(e.Exception);
            MessageBox.Show("Error inesperado: " + e.Exception.Message + "\n\nDetalle en: " + Registro.Ruta, "NEXUS", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };
        Application.Run(new MainForm());
    }
}

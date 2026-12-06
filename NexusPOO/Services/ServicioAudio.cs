using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace NexusPOO.Services;

/// <summary>
/// Música (con fundido entre pistas) y efectos de sonido mezclados con NAudio.
/// Si no hay dispositivo de audio, el juego sigue funcionando en silencio.
/// </summary>
public sealed class ServicioAudio : IDisposable
{
    private const int Hz = 44100;

    private readonly string raiz;
    private readonly Dictionary<string, float[]> cache = new Dictionary<string, float[]>();
    private readonly Dictionary<string, long> ultimoSonido = new Dictionary<string, long>();
    private readonly System.Diagnostics.Stopwatch reloj = System.Diagnostics.Stopwatch.StartNew();
    private readonly List<string> colaCarga = new List<string>();
    private int cargados;

    private MixingSampleProvider mezclador;
    private WaveOutEvent salidaSfx;
    private WaveOutEvent salidaMusica;
    private PistaMusica pista;
    private string pistaActual = "";
    private string pendiente;
    private bool pendienteBucle;
    private float fundido;     // 0..1
    private bool bajando;

    public bool Disponible { get; private set; }
    public int TotalCarga { get { return colaCarga.Count; } }
    public int Cargados { get { return cargados; } }

    public ServicioAudio(string carpetaAudio)
    {
        raiz = carpetaAudio;
        try
        {
            mezclador = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(Hz, 2));
            mezclador.ReadFully = true;
            salidaSfx = new WaveOutEvent();
            salidaSfx.DesiredLatency = 90;
            salidaSfx.Init(new SampleToWaveProvider16(mezclador));
            salidaSfx.Play();
            Disponible = true;
        }
        catch (Exception)
        {
            Disponible = false;
        }

        string sfx = Path.Combine(raiz, "Sfx");
        if (Directory.Exists(sfx))
            foreach (string f in Directory.GetFiles(sfx, "*.wav")) colaCarga.Add(f);
        string inicio2 = Path.Combine(raiz, "Musica", "Inicio2.wav");
        if (File.Exists(inicio2)) colaCarga.Add(inicio2);
    }

    // ------------------------------------------------------------------ carga
    public bool CargarSiguiente()
    {
        if (cargados >= colaCarga.Count) return false;
        string ruta = colaCarga[cargados++];
        try { cache[Path.GetFileNameWithoutExtension(ruta).ToLowerInvariant()] = LeerWav(ruta); }
        catch (Exception) { /* un archivo dañado no impide jugar */ }
        return cargados < colaCarga.Count;
    }

    private static ISampleProvider Normalizar(ISampleProvider sp)
    {
        if (sp.WaveFormat.Channels == 1) sp = new MonoToStereoSampleProvider(sp);
        if (sp.WaveFormat.SampleRate != Hz) sp = new WdlResamplingSampleProvider(sp, Hz);
        return sp;
    }

    private static float[] LeerWav(string ruta)
    {
        using (AudioFileReader lector = new AudioFileReader(ruta))
        {
            ISampleProvider sp = Normalizar(lector);
            List<float> datos = new List<float>();
            float[] buf = new float[8192];
            int n;
            while ((n = sp.Read(buf, 0, buf.Length)) > 0)
                for (int i = 0; i < n; i++) datos.Add(buf[i]);
            return datos.ToArray();
        }
    }

    // ------------------------------------------------------------------ efectos
    public void Sfx(string nombre, float volumen = 1f)
    {
        if (!Disponible || string.IsNullOrEmpty(nombre)) return;
        string clave = nombre.ToLowerInvariant();
        float[] datos;
        if (!cache.TryGetValue(clave, out datos))
        {
            string ruta = Path.Combine(raiz, "Sfx", clave + ".wav");
            if (!File.Exists(ruta)) return;
            try { datos = LeerWav(ruta); cache[clave] = datos; } catch (Exception) { return; }
        }
        long ahora = reloj.ElapsedMilliseconds;
        long ultimo;
        if (ultimoSonido.TryGetValue(clave, out ultimo) && ahora - ultimo < 45) return;
        ultimoSonido[clave] = ahora;
        float v = volumen * Servicios.Config.VolumenGeneral / 100f * Servicios.Config.VolumenEfectos / 100f;
        if (v <= 0.001f) return;
        try { mezclador.AddMixerInput(new ReproductorSfx(datos, v)); } catch (Exception) { }
    }

    // ------------------------------------------------------------------ música
    public void Musica(string nombre, bool bucle = true)
    {
        if (!Disponible) return;
        if (pistaActual == nombre && pista != null && !pista.Fin && pendiente == null) return;
        pendiente = nombre;
        pendienteBucle = bucle;
        if (pista == null) { IniciarPendiente(); fundido = 0f; bajando = false; }
        else bajando = true;
    }

    public void DetenerMusica()
    {
        pendiente = null;
        bajando = false;
        LiberarPista();
        pistaActual = "";
    }

    public string PistaActual { get { return pistaActual; } }

    private void IniciarPendiente()
    {
        string nombre = pendiente;
        pendiente = null;
        LiberarPista();
        if (string.IsNullOrEmpty(nombre)) return;
        string ruta = Path.Combine(raiz, "Musica", nombre + ".wav");
        if (!File.Exists(ruta)) { pistaActual = ""; return; }
        try
        {
            pista = new PistaMusica(ruta, pendienteBucle);
            pista.Volumen = 0f;
            salidaMusica = new WaveOutEvent();
            salidaMusica.DesiredLatency = 150;
            salidaMusica.Init(new SampleToWaveProvider16(pista));
            salidaMusica.Play();
            pistaActual = nombre;
        }
        catch (Exception)
        {
            LiberarPista();
            pistaActual = "";
        }
    }

    private void LiberarPista()
    {
        try { if (salidaMusica != null) { salidaMusica.Stop(); salidaMusica.Dispose(); } } catch (Exception) { }
        try { if (pista != null) pista.Dispose(); } catch (Exception) { }
        salidaMusica = null;
        pista = null;
    }

    /// <summary>Llamar cada fotograma: gestiona los fundidos y los cambios de volumen.</summary>
    public void Actualizar(float dt)
    {
        if (!Disponible) return;
        if (bajando)
        {
            fundido -= dt / 0.45f;
            if (fundido <= 0f)
            {
                fundido = 0f;
                bajando = false;
                IniciarPendiente();
            }
        }
        else if (fundido < 1f) fundido = Math.Min(1f, fundido + dt / 0.8f);

        if (pista != null)
            pista.Volumen = fundido * Servicios.Config.VolumenGeneral / 100f * Servicios.Config.VolumenMusica / 100f;
    }

    public void Dispose()
    {
        LiberarPista();
        try { if (salidaSfx != null) { salidaSfx.Stop(); salidaSfx.Dispose(); } } catch (Exception) { }
        salidaSfx = null;
        Disponible = false;
    }

    // ------------------------------------------------------------------ clases auxiliares
    private sealed class ReproductorSfx : ISampleProvider
    {
        private readonly float[] datos;
        private readonly float volumen;
        private int pos;
        public WaveFormat WaveFormat { get; private set; }

        public ReproductorSfx(float[] d, float v)
        {
            datos = d; volumen = v;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(Hz, 2);
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int n = Math.Min(count, datos.Length - pos);
            for (int i = 0; i < n; i++) buffer[offset + i] = datos[pos + i] * volumen;
            pos += n;
            return n;
        }
    }

    private sealed class PistaMusica : ISampleProvider, IDisposable
    {
        private readonly AudioFileReader lector;
        private readonly ISampleProvider fuente;
        private readonly bool bucle;
        public volatile float Volumen = 1f;
        public volatile bool Fin;
        public WaveFormat WaveFormat { get { return fuente.WaveFormat; } }

        public PistaMusica(string ruta, bool bucle)
        {
            lector = new AudioFileReader(ruta);
            fuente = Normalizar(lector);
            this.bucle = bucle;
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int total = 0;
            int reinicios = 0;
            while (total < count)
            {
                int r = fuente.Read(buffer, offset + total, count - total);
                if (r == 0)
                {
                    if (!bucle || reinicios > 0) { Fin = true; break; }
                    lector.Position = 0;
                    reinicios++;
                    continue;
                }
                reinicios = 0;
                total += r;
            }
            float v = Volumen;
            for (int i = 0; i < total; i++) buffer[offset + i] *= v;
            return total;
        }

        public void Dispose() { lector.Dispose(); }
    }
}

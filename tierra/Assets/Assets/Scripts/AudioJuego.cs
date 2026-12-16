using UnityEngine;

public enum PistaMusica { Menu, Primavera, Verano, Otono, Invierno, Extra, Online }
public enum Sonido { Boton, Cubo, Recoger, Error, Victoria, Reiniciar, Deshacer, Cuenta, InicioRonda, FinRonda }

// Música y efectos originales sintetizados en el juego: no necesitan archivos ni conexión a Internet.
public sealed class AudioJuego : MonoBehaviour
{
    public static AudioJuego I { get; private set; }
    public const int Frecuencia = 22050;
    const float DosPi = Mathf.PI * 2f;

    readonly AudioClip[] musica = new AudioClip[7];
    readonly AudioClip[] efectos = new AudioClip[10];
    AudioSource fuenteA, fuenteB, fuenteEfectos, activa, anterior;
    float mezcla = 1f;
    bool iniciada;
    public PistaMusica PistaActual { get; private set; }

    struct TemaMusical
    {
        public float bpm;
        public int baseNota, timbre;
        public int[] acordes, melodia;
        public bool menor, bateria, suave;
    }

    void Awake()
    {
        if (I != null && I != this) { Destroy(this); return; }
        I = this;
        fuenteA = CrearFuente(true); fuenteB = CrearFuente(true); fuenteEfectos = CrearFuente(false);
        activa = fuenteA;
    }

    AudioSource CrearFuente(bool bucle)
    {
        var fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.loop = bucle; fuente.spatialBlend = 0f; fuente.volume = 0f;
        return fuente;
    }

    void Update()
    {
        if (anterior != null && mezcla < 1f)
        {
            mezcla = Mathf.MoveTowards(mezcla, 1f, Time.unscaledDeltaTime / 0.8f);
            if (mezcla >= 1f) { anterior.Stop(); anterior = null; }
        }
        float volumen = Ajustes.VolumenGeneral * Ajustes.VolumenMusica;
        if (activa != null) activa.volume = volumen * mezcla;
        if (anterior != null) anterior.volume = volumen * (1f - mezcla);
        if (fuenteEfectos != null) fuenteEfectos.volume = Ajustes.VolumenGeneral * Ajustes.VolumenEfectos;
    }

    public static PistaMusica ParaMundo(int mundo)
    {
        switch (mundo)
        {
            case Levels.Verano: return PistaMusica.Verano;
            case Levels.Otono: return PistaMusica.Otono;
            case Levels.Invierno: return PistaMusica.Invierno;
            case Levels.Extra: return PistaMusica.Extra;
            default: return PistaMusica.Primavera;
        }
    }

    public static void Musica(PistaMusica pista) { if (I != null) I.Seleccionar(pista); }
    public static void Reproducir(Sonido sonido) { if (I != null) I.Tocar(sonido); }

    public void Seleccionar(PistaMusica pista)
    {
        if (iniciada && PistaActual == pista) return;
        PistaActual = pista; iniciada = true;
        if (Application.isBatchMode) return;
        var clip = ClipMusica(pista);
        if (activa != null && activa.isPlaying)
        {
            if (anterior != null) anterior.Stop();
            anterior = activa;
            activa = activa == fuenteA ? fuenteB : fuenteA;
            mezcla = 0f;
        }
        else mezcla = 1f;
        activa.clip = clip;
        activa.volume = Ajustes.VolumenGeneral * Ajustes.VolumenMusica * mezcla;
        activa.Play();
    }

    public AudioClip ClipMusica(PistaMusica pista)
    {
        int i = (int)pista;
        if (musica[i] == null) musica[i] = CrearMusica(pista);
        return musica[i];
    }

    public AudioClip ClipEfecto(Sonido sonido)
    {
        int i = (int)sonido;
        if (efectos[i] == null) efectos[i] = CrearEfecto(sonido);
        return efectos[i];
    }

    void Tocar(Sonido sonido)
    {
        if (Application.isBatchMode || Ajustes.VolumenGeneral <= 0f || Ajustes.VolumenEfectos <= 0f) return;
        if (sonido == Sonido.Boton && fuenteEfectos.isPlaying) return;
        fuenteEfectos.volume = Ajustes.VolumenGeneral * Ajustes.VolumenEfectos;
        fuenteEfectos.PlayOneShot(ClipEfecto(sonido), 1f);
    }

    static TemaMusical Tema(PistaMusica pista)
    {
        switch (pista)
        {
            case PistaMusica.Primavera:
                return new TemaMusical { bpm = 92f, baseNota = 62, timbre = 0, acordes = new[] { 0, 7, 9, 5, 0, 7, 2, 7 }, melodia = new[] { 0, 4, 7, 9, 7, 4, 2, 4, 0, 4, 7, 12, 9, 7, 4, 2 }, suave = true };
            case PistaMusica.Verano:
                return new TemaMusical { bpm = 110f, baseNota = 64, timbre = 1, acordes = new[] { 0, 5, 7, 0, 9, 5, 7, 0 }, melodia = new[] { 7, 9, 12, 9, 7, 4, 2, 4, 7, 9, 12, 14, 12, 9, 7, 4 }, bateria = true };
            case PistaMusica.Otono:
                return new TemaMusical { bpm = 82f, baseNota = 57, timbre = 2, acordes = new[] { 0, 8, 3, 10, 0, 8, 5, 7 }, melodia = new[] { 0, 3, 7, 10, 7, 3, 5, 7, 0, 3, 7, 12, 10, 7, 3, 2 }, menor = true, suave = true };
            case PistaMusica.Invierno:
                return new TemaMusical { bpm = 66f, baseNota = 60, timbre = 3, acordes = new[] { 0, 3, 8, 7, 0, 3, 10, 7 }, melodia = new[] { 0, 7, 12, 10, 7, 3, 5, 7, 0, 3, 7, 10, 12, 7, 3, 0 }, menor = true, suave = true };
            case PistaMusica.Extra:
                return new TemaMusical { bpm = 74f, baseNota = 62, timbre = 4, acordes = new[] { 0, 5, 8, 10, 0, 3, 5, 7 }, melodia = new[] { 0, 7, 10, 12, 14, 12, 10, 7, 3, 7, 10, 12, 10, 7, 5, 3 }, menor = true, bateria = true };
            case PistaMusica.Online:
                return new TemaMusical { bpm = 126f, baseNota = 57, timbre = 5, acordes = new[] { 0, 3, 7, 5, 0, 8, 10, 7 }, melodia = new[] { 0, 7, 12, 7, 10, 7, 5, 3, 0, 7, 12, 15, 12, 10, 7, 3 }, menor = true, bateria = true };
            default:
                return new TemaMusical { bpm = 76f, baseNota = 60, timbre = 1, acordes = new[] { 0, 5, 9, 7, 0, 5, 2, 7 }, melodia = new[] { 0, 4, 7, 9, 7, 4, 2, 4, 0, 4, 7, 9, 12, 9, 7, 4 }, suave = true };
        }
    }

    public static AudioClip CrearMusica(PistaMusica pista)
    {
        var tema = Tema(pista);
        float beat = 60f / tema.bpm, duracion = beat * 32f;
        int muestras = Mathf.RoundToInt(duracion * Frecuencia);
        var datos = new float[muestras];
        int semilla = 31 + (int)pista * 97;
        for (int bar = 0; bar < 8; bar++)
        {
            float inicio = bar * 4f * beat;
            int raiz = tema.baseNota + tema.acordes[bar];
            int tercera = tema.menor ? 3 : 4;
            Pad(datos, inicio, beat * 4f, raiz - 12, 0.045f, semilla);
            Pad(datos, inicio, beat * 4f, raiz - 12 + tercera, 0.032f, semilla + 1);
            Pad(datos, inicio, beat * 4f, raiz - 12 + 7, 0.028f, semilla + 2);
            for (int b = 0; b < 4; b++)
            {
                if (b == 0 || b == 2 || (pista == PistaMusica.Online && b == 3))
                    Nota(datos, inicio + b * beat, beat * 0.75f, raiz - 24, 0.18f, 6, semilla);
                if (tema.bateria && pista == PistaMusica.Online)
                {
                    if (b == 0 || b == 2) Percusion(datos, inicio + b * beat, 0, 0.21f, semilla + b);
                    if (b == 1 || b == 3) Percusion(datos, inicio + b * beat, 1, 0.13f, semilla + b);
                }
                else if (tema.bateria && b == 0 && pista == PistaMusica.Verano)
                    Percusion(datos, inicio, 0, 0.075f, semilla);
            }
            for (int paso = 0; paso < 8; paso++)
            {
                int indice = (paso + (bar % 2) * 8) % tema.melodia.Length;
                if (tema.suave && paso == 7 && bar % 2 == 1) continue;
                int nota = tema.baseNota + 12 + tema.melodia[indice];
                float volumen = (paso % 2 == 0 ? 0.19f : 0.13f) * (bar >= 4 ? 1.06f : 1f);
                Nota(datos, inicio + paso * beat * 0.5f, beat * (tema.timbre == 3 ? 1.05f : 0.72f), nota, volumen, tema.timbre, semilla + paso);
                if (tema.bateria && (pista == PistaMusica.Online || (pista == PistaMusica.Verano && paso % 2 == 1)))
                    Percusion(datos, inicio + paso * beat * 0.5f, 2, pista == PistaMusica.Online ? 0.055f : 0.025f, semilla + paso);
            }
            if (pista == PistaMusica.Extra && bar % 2 == 0)
                Nota(datos, inicio + beat * 3.5f, beat * 1.3f, raiz + 19, 0.065f, 3, semilla + 7);
        }
        Normalizar(datos, 0.78f);
        return Clip("L'horta - " + pista, datos);
    }

    public static AudioClip CrearEfecto(Sonido sonido)
    {
        float duracion = sonido == Sonido.Victoria ? 0.9f : (sonido == Sonido.FinRonda ? 0.65f : (sonido == Sonido.Cubo ? 0.48f : 0.28f));
        var datos = new float[Mathf.CeilToInt(duracion * Frecuencia)];
        switch (sonido)
        {
            case Sonido.Boton: NotaEfecto(datos, 0f, 0.1f, 660f, 0.23f, 1); break;
            case Sonido.Cubo:
                NotaEfecto(datos, 0f, 0.34f, 320f, 0.32f, 7); NotaEfecto(datos, 0.08f, 0.28f, 520f, 0.15f, 7); RuidoEfecto(datos, 0f, 0.24f, 0.1f, 31); break;
            case Sonido.Recoger: NotaEfecto(datos, 0f, 0.22f, 480f, 0.24f, 1); NotaEfecto(datos, 0.08f, 0.2f, 720f, 0.14f, 1); break;
            case Sonido.Error: NotaEfecto(datos, 0f, 0.18f, 180f, 0.28f, 2); NotaEfecto(datos, 0.1f, 0.17f, 145f, 0.18f, 2); break;
            case Sonido.Victoria:
                NotaEfecto(datos, 0f, 0.35f, 523.25f, 0.25f, 3); NotaEfecto(datos, 0.14f, 0.35f, 659.25f, 0.25f, 3); NotaEfecto(datos, 0.28f, 0.4f, 783.99f, 0.25f, 3); NotaEfecto(datos, 0.45f, 0.45f, 1046.5f, 0.22f, 3); break;
            case Sonido.Reiniciar: NotaEfecto(datos, 0f, 0.18f, 660f, 0.2f, 1); NotaEfecto(datos, 0.1f, 0.18f, 440f, 0.18f, 1); break;
            case Sonido.Deshacer: NotaEfecto(datos, 0f, 0.18f, 540f, 0.22f, 1); NotaEfecto(datos, 0.08f, 0.17f, 400f, 0.16f, 1); break;
            case Sonido.Cuenta: NotaEfecto(datos, 0f, 0.12f, 760f, 0.2f, 3); break;
            case Sonido.InicioRonda: NotaEfecto(datos, 0f, 0.18f, 660f, 0.25f, 3); NotaEfecto(datos, 0.13f, 0.18f, 990f, 0.22f, 3); break;
            case Sonido.FinRonda: NotaEfecto(datos, 0f, 0.25f, 392f, 0.22f, 3); NotaEfecto(datos, 0.2f, 0.4f, 261.63f, 0.2f, 3); break;
        }
        Normalizar(datos, 0.8f);
        return Clip("L'horta - " + sonido, datos);
    }

    static AudioClip Clip(string nombre, float[] datos)
    {
        var clip = AudioClip.Create(nombre, datos.Length, 1, Frecuencia, false);
        clip.SetData(datos, 0);
        return clip;
    }

    static void Nota(float[] datos, float inicio, float duracion, int midi, float volumen, int timbre, int semilla)
    {
        float frecuencia = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        int desde = Mathf.RoundToInt(inicio * Frecuencia), cantidad = Mathf.CeilToInt(duracion * Frecuencia);
        for (int i = 0; i < cantidad; i++)
        {
            float t = i / (float)Frecuencia, fase = DosPi * frecuencia * t;
            float envolvente = Mathf.Clamp01(t / 0.025f) * Mathf.Clamp01((duracion - t) / 0.12f);
            if (timbre == 1 || timbre == 2 || timbre == 3) envolvente *= Mathf.Exp(-t * (timbre == 3 ? 3f : 5f));
            float v = Onda(fase, timbre, t, semilla) * envolvente * volumen;
            datos[(desde + i) % datos.Length] += v;
        }
    }

    static void Pad(float[] datos, float inicio, float duracion, int midi, float volumen, int semilla)
    {
        float frecuencia = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        int desde = Mathf.RoundToInt(inicio * Frecuencia), cantidad = Mathf.CeilToInt(duracion * Frecuencia);
        for (int i = 0; i < cantidad; i++)
        {
            float t = i / (float)Frecuencia, fase = DosPi * frecuencia * t;
            float envolvente = Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((duracion - t) / 0.4f);
            float v = (Mathf.Sin(fase) + 0.18f * Mathf.Sin(fase * 2f + 0.3f) + 0.08f * Mathf.Sin(fase * 0.5f)) * envolvente * volumen;
            datos[(desde + i) % datos.Length] += v;
        }
    }

    static float Onda(float fase, int timbre, float t, int semilla)
    {
        switch (timbre)
        {
            case 0: return Mathf.Sin(fase + 0.025f * Mathf.Sin(t * 23f)) + 0.18f * Mathf.Sin(fase * 2f) + 0.06f * Mathf.Sin(fase * 3f);
            case 1: return Mathf.Sin(fase) + 0.35f * Mathf.Sin(fase * 2f) + 0.12f * Mathf.Sin(fase * 3f);
            case 2: return Mathf.Sin(fase) + 0.24f * Mathf.Sin(fase * 2f) + 0.08f * Mathf.Sin(fase * 4f);
            case 3: return Mathf.Sin(fase) + 0.42f * Mathf.Sin(fase * 2.01f) + 0.17f * Mathf.Sin(fase * 3.02f);
            case 4: return Mathf.Sin(fase + 0.05f * Mathf.Sin(t * 18f)) + 0.3f * Mathf.Sin(fase * 3f) + 0.1f * Mathf.Sin(fase * 5f);
            case 5: return Mathf.Sin(fase) + 0.28f * Mathf.Sin(fase * 3f) + 0.12f * Mathf.Sin(fase * 5f) + 0.06f * Mathf.Sin(fase * 7f);
            case 6: return Mathf.Sin(fase) + 0.18f * Mathf.Sin(fase * 2f);
            default: return Mathf.Sin(fase);
        }
    }

    static void Percusion(float[] datos, float inicio, int tipo, float volumen, int semilla)
    {
        float duracion = tipo == 0 ? 0.22f : (tipo == 1 ? 0.18f : 0.075f);
        int desde = Mathf.RoundToInt(inicio * Frecuencia), cantidad = Mathf.CeilToInt(duracion * Frecuencia);
        for (int i = 0; i < cantidad; i++)
        {
            float t = i / (float)Frecuencia, v;
            if (tipo == 0) v = Mathf.Sin(DosPi * (48f * t + 40f * (1f - Mathf.Exp(-t * 22f)) / 22f)) * Mathf.Exp(-t * 16f);
            else
            {
                float ruido = Ruido(i, semilla);
                v = (ruido - Ruido(i - 1, semilla) * 0.75f) * Mathf.Exp(-t * (tipo == 1 ? 22f : 55f));
                if (tipo == 1) v += Mathf.Sin(DosPi * 190f * t) * Mathf.Exp(-t * 25f) * 0.35f;
            }
            datos[(desde + i) % datos.Length] += v * volumen;
        }
    }

    static void NotaEfecto(float[] datos, float inicio, float duracion, float frecuencia, float volumen, int timbre)
    {
        int desde = Mathf.RoundToInt(inicio * Frecuencia), cantidad = Mathf.CeilToInt(duracion * Frecuencia);
        for (int i = 0; i < cantidad && desde + i < datos.Length; i++)
        {
            float t = i / (float)Frecuencia;
            float f = timbre == 7 ? frecuencia * (1f - 0.45f * t / duracion) : frecuencia;
            float env = Mathf.Clamp01(t / 0.012f) * Mathf.Clamp01((duracion - t) / 0.08f) * Mathf.Exp(-t * 5f);
            datos[desde + i] += Onda(DosPi * f * t, timbre == 7 ? 6 : timbre, t, 1) * env * volumen;
        }
    }

    static void RuidoEfecto(float[] datos, float inicio, float duracion, float volumen, int semilla)
    {
        int desde = Mathf.RoundToInt(inicio * Frecuencia), cantidad = Mathf.CeilToInt(duracion * Frecuencia);
        for (int i = 0; i < cantidad && desde + i < datos.Length; i++)
        {
            float t = i / (float)Frecuencia;
            datos[desde + i] += Ruido(i, semilla) * Mathf.Exp(-t * 18f) * Mathf.Clamp01((duracion - t) / 0.08f) * volumen;
        }
    }

    static float Ruido(int i, int semilla)
    {
        unchecked
        {
            uint x = (uint)(i + 1) * 374761393u + (uint)semilla * 668265263u;
            x = (x ^ (x >> 13)) * 1274126177u;
            return ((x ^ (x >> 16)) & 0xFFFFFF) / 8388607.5f - 1f;
        }
    }

    static void Normalizar(float[] datos, float maximo)
    {
        float pico = 0f;
        for (int i = 0; i < datos.Length; i++) pico = Mathf.Max(pico, Mathf.Abs(datos[i]));
        if (pico <= maximo || pico <= 0f) return;
        float escala = maximo / pico;
        for (int i = 0; i < datos.Length; i++) datos[i] *= escala;
    }

    void OnDestroy()
    {
        if (I != this) return;
        I = null;
        foreach (var clip in musica) if (clip != null) Destroy(clip);
        foreach (var clip in efectos) if (clip != null) Destroy(clip);
    }
}

using System.Collections;
using UnityEngine;

// Parte visual de una casilla: dibuja el suelo, el agua o el cultivo y se encarga
// de todas sus animaciones. La lógica del juego está en GameManager.
public class CasillaVista : MonoBehaviour
{
    SpriteRenderer baseR, coverR, extraR, overlayR, marcaR;
    Transform baseT, coverT, extraT, marcaT;

    TipoCasilla tipo;
    public Cobertura Mostrada { get; private set; }
    int fuentes;
    int fila;

    Vector3 casa;
    float fase;
    float escalaAparecer = 1f;
    float presion, presionActual;
    float flash;
    Vector3 offsetSacudida, offsetSalto;
    bool coverOcupada;   // una animación está controlando la cobertura
    bool aguaVisible;

    Coroutine coCover, coBase, coSacudir, coAparecer, coCelebrar;

    static readonly Vector3 PosCultivo = new Vector3(0f, -0.42f, 0f);
    const int OrdenAgua = 3, OrdenOverlay = 5;

    public static CasillaVista Crear(Transform padre, TipoCasilla tipo, int variante)
    {
        var go = new GameObject("Casilla");
        go.transform.SetParent(padre, false);
        var v = go.AddComponent<CasillaVista>();
        v.Construir(tipo, variante);
        return v;
    }

    void Construir(TipoCasilla t, int variante)
    {
        tipo = t;
        fase = Random.value * 4f;
        baseR = Hijo("Suelo", out baseT);
        coverR = Hijo("Cobertura", out coverT);
        extraR = Hijo("Cubo", out extraT);
        Transform tOverlay;
        overlayR = Hijo("Resaltado", out tOverlay);
        overlayR.sprite = SpriteFactory.Blanco;
        overlayR.color = Color.clear;
        overlayR.sortingOrder = OrdenOverlay;
        marcaR = Hijo("RiegoArido", out marcaT);
        marcaR.sortingOrder = 4;
        marcaT.localPosition = new Vector3(-0.29f, 0.29f, 0f);
        marcaT.localScale = new Vector3(0.43f, 0.43f, 1f);
        baseR.sortingOrder = 0;
        coverR.flipX = Random.value > 0.5f;
        if (t == TipoCasilla.Roca) baseR.sprite = Tema.Rocas[variante % Tema.Rocas.Length];
        else if (t == TipoCasilla.Muro) baseR.sprite = SpriteFactory.Muro;
        else baseR.sprite = SpriteSuelo(0);
        ActualizarMarca(0);
    }

    SpriteRenderer Hijo(string nombre, out Transform tr)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(transform, false);
        tr = go.transform;
        return go.AddComponent<SpriteRenderer>();
    }

    // Posición en el tablero y fila (para que los cultivos de abajo tapen a los de arriba).
    public void SetCasa(Vector3 pos, int filaOrden)
    {
        casa = pos;
        fila = filaOrden;
        transform.localPosition = casa;
        if (Mostrada == Cobertura.Cultivo) coverR.sortingOrder = OrdenCultivo();
        extraR.sortingOrder = 1000 + fila;
    }

    int OrdenCultivo() { return 10 + fila * 2; }

    public void SetOverlay(Color c) { overlayR.color = c; }
    public void SetPresion(bool p) { presion = p ? 1f : 0f; }

    void Update()
    {
        presionActual = Mathf.MoveTowards(presionActual, presion, Time.deltaTime * 8f);
        float s = escalaAparecer * (1f - 0.1f * presionActual);
        transform.localScale = new Vector3(s, s, 1f);
        transform.localPosition = casa + offsetSacudida + offsetSalto;

        if (flash > 0f) flash = Mathf.Max(0f, flash - Time.deltaTime * 3f);
        baseR.color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.4f), flash);

        if (aguaVisible)
        {
            int f = (int)((Time.time * 3.5f + fase) % 4f);
            coverR.sprite = SpriteFactory.Agua[Mathf.Clamp(f, 0, 3)];
        }
        if (Mostrada == Cobertura.Cultivo && !coverOcupada)
            coverT.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.8f + fase * 1.7f) * 5f);
    }

    void Reiniciar(ref Coroutine co, IEnumerator rutina)
    {
        if (co != null) StopCoroutine(co);
        co = StartCoroutine(rutina);
    }

    void Parar(ref Coroutine co)
    {
        if (co != null) StopCoroutine(co);
        co = null;
    }

    void LimpiarCover()
    {
        coverOcupada = false;
        aguaVisible = false;
        coverR.sprite = null;
        coverR.color = Color.white;
        coverT.localPosition = Vector3.zero;
        coverT.localRotation = Quaternion.identity;
        coverT.localScale = Vector3.one;
        extraR.sprite = null;
        extraR.color = Color.white;
        extraT.localPosition = Vector3.zero;
        extraT.localRotation = Quaternion.identity;
    }

    void MostrarAgua()
    {
        aguaVisible = !Tema.CubosCongelados;
        coverT.localPosition = Vector3.zero;
        coverR.sortingOrder = OrdenAgua;
        coverR.sprite = Tema.CubosCongelados ? Tema.AguaCongelada : SpriteFactory.Agua[0];
    }

    void MostrarCultivo(Sprite s)
    {
        aguaVisible = false;
        coverR.sprite = s;
        coverT.localPosition = PosCultivo;
        coverR.sortingOrder = OrdenCultivo();
    }

    // =====================================================================
    // Aparición del tablero
    // =====================================================================
    public void Aparecer(float retardo)
    {
        escalaAparecer = 0f;
        transform.localScale = Vector3.zero;
        Reiniciar(ref coAparecer, AnimAparecer(retardo));
    }

    IEnumerator AnimAparecer(float retardo)
    {
        if (retardo > 0f) yield return new WaitForSeconds(retardo);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
        {
            escalaAparecer = Ease.OutBack(t);
            yield return null;
        }
        escalaAparecer = 1f;
    }

    IEnumerator AnimPop()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f)
        {
            escalaAparecer = 1f + Mathf.Sin(t * Mathf.PI) * 0.12f;
            yield return null;
        }
        escalaAparecer = 1f;
    }

    // =====================================================================
    // Suelo seco / húmedo
    // =====================================================================
    Sprite SpriteSuelo(int n)
    {
        if (tipo == TipoCasilla.Arida)
            return n == 0 ? SpriteFactory.TierraArida : (n == 1 ? SpriteFactory.TierraAridaParcial : SpriteFactory.TierraAridaHumeda);
        return n > 0 ? SpriteFactory.TierraHumeda : SpriteFactory.TierraSeca;
    }

    void ActualizarMarca(int n)
    {
        if (tipo == TipoCasilla.Arida) marcaR.sprite = SpriteFactory.MarcaArida[Mathf.Clamp(n, 0, 2)];
    }

    public void SetRiego(int n, float retardo)
    {
        if (!ReglasRiego.EsFertil(tipo)) return;
        n = tipo == TipoCasilla.Arida ? Mathf.Clamp(n, 0, 2) : (n > 0 ? 1 : 0);
        if (n == fuentes) return;
        bool antes = ReglasRiego.Humeda(tipo, fuentes);
        fuentes = n;
        ActualizarMarca(n);
        Reiniciar(ref coBase, AnimRiego(n, retardo, !antes && ReglasRiego.Humeda(tipo, n)));
    }

    IEnumerator AnimRiego(int n, float retardo, bool acabaDeMojarse)
    {
        if (retardo > 0f) yield return new WaitForSeconds(retardo);
        baseR.sprite = SpriteSuelo(n);
        if (acabaDeMojarse && Fx.I != null) Fx.I.Destello(transform.position);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
        {
            float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.07f;
            baseT.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        baseT.localScale = Vector3.one;
    }

    // Pone el estado de golpe (al deshacer), con un pequeño rebote si algo cambió.
    public void Restaurar(Cobertura c, int n)
    {
        if (!ReglasRiego.EsFertil(tipo)) return;
        n = tipo == TipoCasilla.Arida ? Mathf.Clamp(n, 0, 2) : (n > 0 ? 1 : 0);
        bool cambio = c != Mostrada || n != fuentes;
        if (!cambio) return;
        Parar(ref coCover);
        Parar(ref coBase);
        fuentes = n;
        baseR.sprite = SpriteSuelo(n);
        ActualizarMarca(n);
        baseT.localScale = Vector3.one;
        Mostrada = c;
        LimpiarCover();
        if (c == Cobertura.Agua) MostrarAgua();
        else if (c == Cobertura.Cultivo) MostrarCultivo(Tema.CultivoFinal);
        Reiniciar(ref coAparecer, AnimPop());
    }

    // =====================================================================
    // Agua
    // =====================================================================
    public void PonerAgua()
    {
        Mostrada = Cobertura.Agua;
        Reiniciar(ref coCover, AnimPonerAgua());
    }

    IEnumerator AnimPonerAgua()
    {
        LimpiarCover();
        coverOcupada = true;
        extraR.sprite = SpriteFactory.Cubo;
        extraR.sortingOrder = 1000 + fila;
        Vector3 ini = new Vector3(0.25f, 2.2f, 0f), fin = new Vector3(0.3f, 0.65f, 0f);

        // el cubo cae
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.22f)
        {
            extraT.localPosition = Vector3.Lerp(ini, fin, Ease.InQuad(t));
            extraR.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 3f));
            yield return null;
        }
        extraT.localPosition = fin;
        extraR.color = Color.white;

        // se inclina
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f)
        {
            extraT.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 115f, Ease.OutCubic(t)));
            yield return null;
        }

        // vierte el agua y el cubo se va
        MostrarAgua();
        coverT.localScale = Vector3.zero;
        if (Fx.I != null)
        {
            if (Tema.CubosCongelados) Fx.I.Congelar(transform.position);
            else Fx.I.Salpicadura(transform.position);
        }
        Vector3 salida = fin + new Vector3(0.6f, 0.9f, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
        {
            float k = Ease.OutBack(t * 1.3f);
            coverT.localScale = new Vector3(k, k, 1f);
            extraT.localPosition = Vector3.Lerp(fin, salida, Ease.OutCubic(t));
            extraR.color = new Color(1f, 1f, 1f, 1f - t);
            yield return null;
        }
        coverT.localScale = Vector3.one;
        extraR.sprite = null;
        extraT.localRotation = Quaternion.identity;
        coverOcupada = false;
    }

    public void QuitarAgua()
    {
        Mostrada = Cobertura.Nada;
        Reiniciar(ref coCover, AnimQuitarAgua());
    }

    IEnumerator AnimQuitarAgua()
    {
        coverOcupada = true;
        if (Fx.I != null) Fx.I.Salpicadura(transform.position, 6);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.22f)
        {
            float k = 1f - Ease.InBack(t);
            coverT.localScale = new Vector3(k, k, 1f);
            yield return null;
        }
        LimpiarCover();
    }

    // =====================================================================
    // Cultivos
    // =====================================================================
    public void Plantar(float retardo)
    {
        Mostrada = Cobertura.Cultivo;
        Reiniciar(ref coCover, AnimPlantar(retardo));
    }

    IEnumerator AnimPlantar(float retardo)
    {
        LimpiarCover();
        coverOcupada = true;
        if (retardo > 0f) yield return new WaitForSeconds(retardo);
        if (Fx.I != null) Fx.I.Polvo(transform.position + Vector3.down * 0.3f, new Color(0.55f, 0.4f, 0.27f), 4);

        Sprite[] etapas = { SpriteFactory.Brote, SpriteFactory.Joven, Tema.CultivoFinal };
        float[] duracion = { 0.12f, 0.12f, 0.32f };
        MostrarCultivo(etapas[0]);
        for (int e = 0; e < etapas.Length; e++)
        {
            coverR.sprite = etapas[e];
            for (float t = 0f; t < 1f; t += Time.deltaTime / duracion[e])
            {
                float k = e < etapas.Length - 1 ? Ease.OutCubic(t) : Ease.OutBack(t);
                coverT.localScale = new Vector3(Mathf.LerpUnclamped(1.25f, 1f, k), Mathf.LerpUnclamped(0.55f, 1f, k), 1f);
                yield return null;
            }
        }
        coverT.localScale = Vector3.one;
        if (Fx.I != null) Fx.I.Hojas(transform.position + Vector3.up * 0.2f, new Color(0.5f, 0.85f, 0.35f), 2);
        coverOcupada = false;
    }

    public void Arrancar()
    {
        Mostrada = Cobertura.Nada;
        Reiniciar(ref coCover, AnimArrancar());
    }

    IEnumerator AnimArrancar()
    {
        coverOcupada = true;
        Vector3 p0 = coverT.localPosition;
        if (Fx.I != null) Fx.I.Polvo(transform.position + Vector3.down * 0.3f, new Color(0.55f, 0.4f, 0.27f), 6);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
        {
            coverT.localPosition = p0 + Vector3.up * 0.7f * Ease.OutCubic(t);
            coverT.localRotation = Quaternion.Euler(0f, 0f, 50f * t);
            coverR.color = new Color(1f, 1f, 1f, 1f - t);
            yield return null;
        }
        LimpiarCover();
    }

    public void Secar(float retardo)
    {
        Mostrada = Cobertura.Nada;
        Reiniciar(ref coCover, AnimSecar(retardo));
    }

    IEnumerator AnimSecar(float retardo)
    {
        coverOcupada = true;
        if (retardo > 0f) yield return new WaitForSeconds(retardo);
        coverR.sprite = SpriteFactory.Seco;
        coverT.localRotation = Quaternion.identity;
        if (Fx.I != null) Fx.I.Hojas(transform.position + Vector3.up * 0.2f, new Color(0.62f, 0.45f, 0.25f), 4);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
        {
            float k = Ease.InCubic(t);
            coverT.localScale = new Vector3(1f + 0.2f * t, Mathf.Lerp(1f, 0.2f, k), 1f);
            coverR.color = new Color(1f, 1f, 1f, 1f - k);
            yield return null;
        }
        LimpiarCover();
    }

    // =====================================================================
    // Error y celebración
    // =====================================================================
    public void Sacudir()
    {
        flash = 1f;
        Reiniciar(ref coSacudir, AnimSacudir());
    }

    IEnumerator AnimSacudir()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
        {
            offsetSacudida = new Vector3(Mathf.Sin(t * 40f) * 0.1f * (1f - t), 0f, 0f);
            yield return null;
        }
        offsetSacudida = Vector3.zero;
    }

    public void Celebrar(float retardo)
    {
        if (!ReglasRiego.EsFertil(tipo)) return;
        Reiniciar(ref coCelebrar, AnimCelebrar(retardo));
    }

    IEnumerator AnimCelebrar(float retardo)
    {
        if (retardo > 0f) yield return new WaitForSeconds(retardo);
        if (Fx.I != null)
        {
            if (Mostrada == Cobertura.Cultivo) Fx.I.Chispas(transform.position + Vector3.up * 0.3f, 2, new Color(1f, 0.9f, 0.4f));
            else if (Mostrada == Cobertura.Agua)
            {
                if (Tema.CubosCongelados) Fx.I.Congelar(transform.position);
                else Fx.I.Salpicadura(transform.position, 5);
            }
        }
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
        {
            offsetSalto = Vector3.up * 0.3f * Mathf.Sin(t * Mathf.PI);
            yield return null;
        }
        offsetSalto = Vector3.zero;
    }
}

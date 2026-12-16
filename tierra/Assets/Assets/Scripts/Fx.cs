using System.Collections.Generic;
using UnityEngine;

// Sistema de partículas sencillo (con reutilización de objetos) para salpicaduras,
// hojas, chispas, polvo y confeti.
public class Fx : MonoBehaviour
{
    public static Fx I;

    class Particula
    {
        public Transform t;
        public SpriteRenderer sr;
        public Vector3 vel;
        public float grav, vida, edad, rotVel, s0, s1, arrastre;
        public Color c0, c1;
    }

    readonly List<Particula> activas = new List<Particula>();
    readonly Stack<Particula> libres = new Stack<Particula>();
    Transform contenedor;

    const int OrdenParticulas = 3000;

    void Awake()
    {
        I = this;
        contenedor = new GameObject("Particulas").transform;
    }

    public void Emitir(Sprite s, Vector3 pos, Vector3 vel, float vida, Color c0, Color c1, float s0, float s1,
                       float grav = 0f, float rotVel = 0f, float arrastre = 0f, int orden = OrdenParticulas)
    {
        Particula p = libres.Count > 0 ? libres.Pop() : Nueva();
        p.t.gameObject.SetActive(true);
        p.t.position = new Vector3(pos.x, pos.y, 0f);
        p.t.rotation = rotVel != 0f ? Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)) : Quaternion.identity;
        p.t.localScale = Vector3.one * s0;
        p.sr.sprite = s;
        p.sr.sortingOrder = orden;
        p.sr.color = c0;
        p.vel = vel; p.vida = Mathf.Max(0.01f, vida); p.edad = 0f;
        p.c0 = c0; p.c1 = c1; p.s0 = s0; p.s1 = s1;
        p.grav = grav; p.rotVel = rotVel; p.arrastre = arrastre;
        activas.Add(p);
    }

    Particula Nueva()
    {
        var go = new GameObject("p");
        go.transform.SetParent(contenedor, false);
        return new Particula { t = go.transform, sr = go.AddComponent<SpriteRenderer>() };
    }

    public void Limpiar()
    {
        for (int i = activas.Count - 1; i >= 0; i--)
        {
            activas[i].t.gameObject.SetActive(false);
            libres.Push(activas[i]);
        }
        activas.Clear();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        for (int i = activas.Count - 1; i >= 0; i--)
        {
            var p = activas[i];
            p.edad += dt;
            float k = p.edad / p.vida;
            if (k >= 1f)
            {
                p.t.gameObject.SetActive(false);
                libres.Push(p);
                activas.RemoveAt(i);
                continue;
            }
            p.vel.y -= p.grav * dt;
            if (p.arrastre > 0f) p.vel *= Mathf.Max(0f, 1f - p.arrastre * dt);
            p.t.position += p.vel * dt;
            if (p.rotVel != 0f) p.t.Rotate(0f, 0f, p.rotVel * dt);
            p.t.localScale = Vector3.one * Mathf.Lerp(p.s0, p.s1, k);
            p.sr.color = Color.Lerp(p.c0, p.c1, k);
        }
    }

    // ------------------------------------------------------------------
    // Efectos preparados
    // ------------------------------------------------------------------
    static Color A(Color c, float a) { c.a = a; return c; }

    public void Salpicadura(Vector3 pos, int n = 12)
    {
        Color agua = new Color(0.55f, 0.82f, 1f);
        for (int i = 0; i < n; i++)
        {
            float ang = Random.Range(25f, 155f) * Mathf.Deg2Rad;
            float v = Random.Range(2f, 4.5f);
            Emitir(SpriteFactory.Gota, pos + Vector3.up * 0.1f,
                new Vector3(Mathf.Cos(ang) * v * 0.7f, Mathf.Sin(ang) * v, 0f),
                Random.Range(0.4f, 0.65f), agua, A(agua, 0f), Random.Range(0.22f, 0.32f), 0.1f, 12f);
        }
        Emitir(SpriteFactory.Circulo, pos, Vector3.zero, 0.35f, A(Color.white, 0.7f), A(Color.white, 0f), 0.6f, 1.8f);
    }

    public void Congelar(Vector3 pos)
    {
        Color hielo = Tema.Extra ? new Color(0.75f, 0.61f, 1f) : new Color(0.72f, 0.92f, 1f);
        Emitir(SpriteFactory.Marco, pos, Vector3.zero, 0.45f, A(hielo, 0.95f), A(hielo, 0f), 0.6f, 1.65f, 0f, 0f, 0f, 2500);
        for (int i = 0; i < 6; i++)
        {
            float ang = i * Mathf.PI / 3f;
            Vector3 v = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * Random.Range(0.7f, 1.4f);
            Sprite s = Tema.Extra ? (i % 2 == 0 ? SpriteFactory.BrilloExtra : SpriteFactory.CristalExtra) : SpriteFactory.Copo;
            Color c = Tema.Extra && i % 2 == 0 ? Tema.ColorBrilloExtra(i) : Color.white;
            Emitir(s, pos, v, Random.Range(0.4f, 0.65f), c, A(hielo, 0f),
                Random.Range(0.16f, 0.25f), 0.08f, 0f, Random.Range(-90f, 90f), 1f);
        }
    }

    // Cuadrado que se expande mostrando el área que riega un cubo.
    public void Onda(Vector3 pos, float tam)
    {
        Color c = new Color(0.6f, 0.9f, 1f);
        Emitir(SpriteFactory.Marco, pos, Vector3.zero, 0.7f, A(c, 0.95f), A(c, 0f), 0.6f, tam * 1.06f, 0f, 0f, 0f, 2500);
    }

    public void Destello(Vector3 pos)
    {
        Color c = new Color(0.6f, 0.85f, 1f);
        Emitir(SpriteFactory.Circulo, pos, Vector3.zero, 0.4f, A(c, 0.45f), A(c, 0f), 0.4f, 1.3f, 0f, 0f, 0f, 2000);
    }

    public void Polvo(Vector3 pos, Color color, int n = 6)
    {
        for (int i = 0; i < n; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            Vector3 v = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang) * 0.5f + 0.4f, 0f) * Random.Range(0.6f, 1.4f);
            Emitir(SpriteFactory.Circulo, pos, v, Random.Range(0.35f, 0.55f), A(color, 0.7f), A(color, 0f),
                Random.Range(0.25f, 0.4f), Random.Range(0.6f, 0.9f), 0f, 0f, 3f);
        }
    }

    public void Hojas(Vector3 pos, Color color, int n = 3)
    {
        for (int i = 0; i < n; i++)
        {
            Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(1.5f, 3f), 0f);
            Emitir(SpriteFactory.Hoja, pos, v, Random.Range(0.6f, 0.9f), color, A(color, 0f),
                Random.Range(0.28f, 0.38f), 0.2f, 5f, Random.Range(-400f, 400f), 1f);
        }
    }

    public void Chispas(Vector3 pos, int n, Color color)
    {
        for (int i = 0; i < n; i++)
        {
            Vector3 v = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.5f, 2f), 0f);
            Emitir(SpriteFactory.Chispa, pos + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.1f, 0.3f), 0f), v,
                Random.Range(0.5f, 0.8f), color, A(color, 0f), Random.Range(0.35f, 0.5f), 0f, 0f, 200f, 1.5f);
        }
    }

    public void Confeti(Vector3 centro, float ancho, float alto, int n)
    {
        Color[] paleta =
        {
            new Color(1f, 0.82f, 0.25f), new Color(0.45f, 0.85f, 0.35f), new Color(0.4f, 0.75f, 1f),
            new Color(1f, 0.45f, 0.5f), new Color(1f, 1f, 1f), new Color(0.8f, 0.55f, 1f),
        };
        for (int i = 0; i < n; i++)
        {
            Color c = paleta[Random.Range(0, paleta.Length)];
            Vector3 p = centro + new Vector3(Random.Range(-ancho * 0.6f, ancho * 0.6f), alto * 0.5f + Random.Range(0.5f, 3f), 0f);
            Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-0.5f, 2.5f), 0f);
            float vida = Random.Range(2.2f, 3.4f);
            Emitir(SpriteFactory.Blanco, p, v, vida, c, A(c, 0f), Random.Range(0.14f, 0.22f), 0.12f, 2.5f,
                Random.Range(-500f, 500f), 0.9f, 3500);
        }
    }
}

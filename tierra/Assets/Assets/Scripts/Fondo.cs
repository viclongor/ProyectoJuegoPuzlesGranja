using System.Collections.Generic;
using UnityEngine;

// Fondo: césped estacional, hierbas y adornos alrededor del tablero, sombras de nubes
// y hojas, copos o brillos según el mundo.
public class Fondo : MonoBehaviour
{
    SpriteRenderer cesped;
    Transform deco;
    readonly List<Transform> nubes = new List<Transform>();
    readonly List<float> velNubes = new List<float>();
    Vector2 centro, extension;
    const float RecorridoNubes = 30f;

    class HojaCayendo { public Transform t; public SpriteRenderer sr; public float vel, fase, giro, amplitud; }
    readonly List<HojaCayendo> hojas = new List<HojaCayendo>();
    const int NumHojas = 16;

    public void Construir(int dw, int dh, int semilla)
    {
        centro = new Vector2(dw / 2f, dh / 2f);
        extension = new Vector2(dw / 2f + 7f, dh / 2f + 7f);

        if (cesped == null)
        {
            var go = new GameObject("Cesped");
            go.transform.SetParent(transform, false);
            cesped = go.AddComponent<SpriteRenderer>();
            cesped.drawMode = SpriteDrawMode.Tiled;
            cesped.tileMode = SpriteTileMode.Continuous;
            cesped.sortingOrder = -100;
        }
        cesped.sprite = Tema.Cesped;
        cesped.size = new Vector2(160f, 160f);
        cesped.transform.position = new Vector3(centro.x, centro.y, 0f);

        if (deco != null) Destroy(deco.gameObject);
        deco = new GameObject("Decoracion").transform;
        deco.SetParent(transform, false);

        var rnd = new System.Random(semilla);
        var adornos = Tema.Adornos;
        int colocados = 0;
        for (int i = 0; i < 500 && colocados < 120; i++)
        {
            float x = (float)(rnd.NextDouble() * (dw + 18) - 9);
            float y = (float)(rnd.NextDouble() * (dh + 18) - 9);
            if (x > -0.9f && x < dw + 0.9f && y > -0.9f && y < dh + 0.9f) continue; // no encima del tablero
            var go = new GameObject("d");
            go.transform.SetParent(deco, false);
            go.transform.position = new Vector3(x, y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            bool adorno = rnd.NextDouble() < (Tema.Otono || Tema.Extra ? 0.45 : (Tema.Verano || Tema.Invierno ? 0.4 : 0.3));
            sr.sprite = adorno ? adornos[rnd.Next(adornos.Length)] : Tema.Hierba;
            sr.sortingOrder = -50;
            float s = adorno ? 0.32f + (float)rnd.NextDouble() * 0.18f : 0.45f + (float)rnd.NextDouble() * 0.35f;
            go.transform.localScale = new Vector3(s, s, 1f);
            if (adorno && Tema.Otono) go.transform.rotation = Quaternion.Euler(0f, 0f, (float)rnd.NextDouble() * 360f);
            colocados++;
        }

        if (nubes.Count == 0)
        {
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("SombraNube");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteFactory.Nube;
                sr.color = new Color(0f, 0f, 0f, 0.1f);
                sr.sortingOrder = 4000;
                float s = Random.Range(2f, 3.2f);
                go.transform.localScale = new Vector3(s, s, 1f);
                nubes.Add(go.transform);
                velNubes.Add(Random.Range(0.25f, 0.55f));
            }
        }
        for (int i = 0; i < nubes.Count; i++)
        {
            nubes[i].GetComponent<SpriteRenderer>().color = Tema.Extra ? new Color(0.08f, 0.02f, 0.15f, 0.18f) : new Color(0f, 0f, 0f, 0.1f);
            nubes[i].position = new Vector3(centro.x + Random.Range(-RecorridoNubes, RecorridoNubes),
                                            centro.y + Random.Range(-dh * 0.7f - 2f, dh * 0.7f + 2f), 0f);
        }

        // hojas en otoño, copos en invierno y brillos en Extra
        if (hojas.Count == 0)
        {
            for (int i = 0; i < NumHojas; i++)
            {
                var go = new GameObject("HojaCayendo");
                go.transform.SetParent(transform, false);
                var h = new HojaCayendo { t = go.transform, sr = go.AddComponent<SpriteRenderer>() };
                h.sr.sprite = SpriteFactory.Hoja;
                h.sr.sortingOrder = 3900;
                h.sr.color = Tema.ColorHojaCayendo(i);
                hojas.Add(h);
            }
        }
        for (int i = 0; i < hojas.Count; i++)
        {
            hojas[i].t.gameObject.SetActive(Tema.Otono || Tema.Nieve || Tema.Extra);
            hojas[i].sr.sprite = Tema.Extra ? SpriteFactory.BrilloExtra : (Tema.Nieve ? SpriteFactory.Copo : SpriteFactory.Hoja);
            hojas[i].sr.color = Tema.Extra ? Tema.ColorBrilloExtra(i) : (Tema.Nieve ? new Color(0.87f, 0.96f, 1f, 0.8f) : Tema.ColorHojaCayendo(i));
            ReiniciarHoja(hojas[i], true);
        }
    }

    void ReiniciarHoja(HojaCayendo h, bool enCualquierAltura)
    {
        float y = enCualquierAltura ? Random.Range(-extension.y, extension.y) : (Tema.Extra ? -extension.y - Random.Range(0f, 2f) : extension.y + Random.Range(0f, 2f));
        h.t.position = new Vector3(centro.x + Random.Range(-extension.x, extension.x), centro.y + y, 0f);
        h.vel = Tema.Extra ? Random.Range(0.18f, 0.4f) : (Tema.Nieve ? Random.Range(0.3f, 0.65f) : Random.Range(0.5f, 1f));
        h.fase = Random.Range(0f, 10f);
        h.giro = Tema.Extra ? Random.Range(-18f, 18f) : (Tema.Nieve ? Random.Range(-25f, 25f) : Random.Range(-120f, 120f));
        h.amplitud = Tema.Extra ? Random.Range(0.7f, 1.3f) : Random.Range(0.4f, 1f);
        float s = Tema.Extra ? Random.Range(0.2f, 0.32f) : (Tema.Nieve ? Random.Range(0.2f, 0.35f) : Random.Range(0.3f, 0.45f));
        h.t.localScale = new Vector3(s, s, 1f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        for (int i = 0; i < nubes.Count; i++)
        {
            Vector3 p = nubes[i].position;
            p.x += velNubes[i] * dt;
            if (p.x > centro.x + RecorridoNubes) p.x = centro.x - RecorridoNubes;
            nubes[i].position = p;
        }

        if (!Tema.Otono && !Tema.Nieve && !Tema.Extra) return;
        float t = Time.time;
        foreach (var h in hojas)
        {
            Vector3 p = h.t.position;
            p.y += (Tema.Extra ? h.vel : -h.vel) * dt;  // los brillos ascienden, no son copos
            p.x += Mathf.Sin(t * 1.5f + h.fase) * h.amplitud * dt;
            h.t.position = p;
            h.t.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2f + h.fase) * 40f + h.giro * Mathf.Sin(t * 0.5f + h.fase));
            float escalaX = Tema.Extra ? 0.75f + 0.25f * Mathf.Sin(t * 2.5f + h.fase) : (Tema.Nieve ? 1f : Mathf.Abs(Mathf.Sin(t * 2.5f + h.fase)) * 0.7f + 0.3f);
            Vector3 esc = h.t.localScale;
            h.t.localScale = new Vector3(esc.y * escalaX, esc.y, 1f);
            if (Tema.Extra ? p.y > centro.y + extension.y + 1f : p.y < centro.y - extension.y - 1f) ReiniciarHoja(h, false);
        }
    }
}

using UnityEngine;

// Curvas de animación (t de 0 a 1).
public static class Ease
{
    const float C1 = 1.70158f;
    const float C3 = C1 + 1f;

    public static float OutBack(float t)
    {
        t = Mathf.Clamp01(t);
        float u = t - 1f;
        return 1f + C3 * u * u * u + C1 * u * u;
    }

    public static float InBack(float t)
    {
        t = Mathf.Clamp01(t);
        return C3 * t * t * t - C1 * t * t;
    }

    public static float OutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        float u = 1f - t;
        return 1f - u * u * u;
    }

    public static float InCubic(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * t;
    }

    public static float InQuad(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t;
    }

    public static float OutElastic(float t)
    {
        t = Mathf.Clamp01(t);
        if (t <= 0f || t >= 1f) return t;
        const float c4 = (2f * Mathf.PI) / 3f;
        return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
    }
}

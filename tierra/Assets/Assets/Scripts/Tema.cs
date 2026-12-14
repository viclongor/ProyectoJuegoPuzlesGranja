using UnityEngine;

// Aspecto del mundo actual (primavera u otoño).
public static class Tema
{
    public static bool Otono;

    public static Sprite Cesped { get { return Otono ? SpriteFactory.CespedOtono : SpriteFactory.Cesped; } }
    public static Sprite Hierba { get { return Otono ? SpriteFactory.HierbaSeca : SpriteFactory.Hierba; } }
    public static Sprite[] Adornos { get { return Otono ? SpriteFactory.HojasSuelo : SpriteFactory.Flores; } }
    public static Sprite[] Rocas { get { return Otono ? SpriteFactory.RocaOtono : SpriteFactory.Roca; } }
    public static Sprite CultivoFinal { get { return Otono ? SpriteFactory.Calabaza : SpriteFactory.Maduro; } }
    public static Texture IconoCultivo { get { return CultivoFinal.texture; } }

    public static Color FondoCamara { get { return Otono ? new Color(0.55f, 0.38f, 0.19f) : new Color(0.33f, 0.55f, 0.26f); } }
    public static Color Panel { get { return Otono ? new Color(0.3f, 0.17f, 0.08f, 0.9f) : new Color(0.16f, 0.24f, 0.12f, 0.9f); } }
    public static Color Cabecera { get { return Otono ? new Color(0.82f, 0.45f, 0.15f) : new Color(0.33f, 0.6f, 0.25f); } }
    public static Color TituloNivel { get { return Otono ? new Color(1f, 0.88f, 0.62f) : new Color(1f, 0.95f, 0.75f); } }

    public static Color ColorHojaCayendo(int i)
    {
        switch (i % 4)
        {
            case 0: return new Color(0.93f, 0.52f, 0.15f);
            case 1: return new Color(0.82f, 0.26f, 0.14f);
            case 2: return new Color(0.96f, 0.77f, 0.25f);
            default: return new Color(0.7f, 0.4f, 0.15f);
        }
    }
}

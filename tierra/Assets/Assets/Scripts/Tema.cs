using UnityEngine;

// Aspecto del mundo actual: primavera, verano, otoño, invierno y el desafío extra.
public static class Tema
{
    public static bool Otono, Verano, Invierno, Extra;
    // Extra conserva la mecánica de hielo, pero no el paisaje de nieve de Invierno.
    public static bool Nieve { get { return Invierno && !Extra; } }
    public static bool CubosCongelados { get { return Invierno || Extra; } }

    public static Sprite Cesped { get { return Extra ? SpriteFactory.CespedExtra : (Invierno ? SpriteFactory.CespedInvierno : (Verano ? SpriteFactory.CespedVerano : (Otono ? SpriteFactory.CespedOtono : SpriteFactory.Cesped))); } }
    public static Sprite Hierba { get { return Extra ? SpriteFactory.HierbaExtra : (Invierno ? SpriteFactory.HierbaInvierno : (Verano ? SpriteFactory.HierbaVerano : (Otono ? SpriteFactory.HierbaSeca : SpriteFactory.Hierba))); } }
    public static Sprite[] Adornos { get { return Extra ? SpriteFactory.AdornosExtra : (Invierno ? SpriteFactory.AdornosInvierno : (Verano ? SpriteFactory.AdornosVerano : (Otono ? SpriteFactory.HojasSuelo : SpriteFactory.Flores))); } }
    public static Sprite[] Rocas { get { return Extra ? SpriteFactory.RocaExtra : (Invierno ? SpriteFactory.RocaInvierno : (Otono || Verano ? SpriteFactory.RocaOtono : SpriteFactory.Roca)); } }
    public static Sprite CultivoFinal { get { return Extra ? SpriteFactory.CultivoExtra : (Invierno ? SpriteFactory.CultivoInvierno : (Verano ? SpriteFactory.Girasol : (Otono ? SpriteFactory.Calabaza : SpriteFactory.Maduro))); } }
    public static Sprite AguaCongelada { get { return Extra ? SpriteFactory.HieloExtra : SpriteFactory.Hielo; } }
    public static Texture IconoCultivo { get { return CultivoFinal.texture; } }

    public static Color FondoCamara { get { return Extra ? new Color(0.21f, 0.15f, 0.31f) : (Invierno ? new Color(0.53f, 0.75f, 0.88f) : (Verano ? new Color(0.66f, 0.49f, 0.23f) : (Otono ? new Color(0.55f, 0.38f, 0.19f) : new Color(0.33f, 0.55f, 0.26f)))); } }
    public static Color Panel { get { return Extra ? new Color(0.23f, 0.18f, 0.38f, 0.9f) : (Invierno ? new Color(0.12f, 0.28f, 0.42f, 0.9f) : (Verano ? new Color(0.37f, 0.23f, 0.09f, 0.9f) : (Otono ? new Color(0.3f, 0.17f, 0.08f, 0.9f) : new Color(0.16f, 0.24f, 0.12f, 0.9f)))); } }
    public static Color Cabecera { get { return ColorCabecera(Extra ? Levels.Extra : (Invierno ? Levels.Invierno : (Verano ? Levels.Verano : (Otono ? Levels.Otono : Levels.Primavera)))); } }
    public static Color TituloNivel { get { return Extra ? new Color(1f, 0.9f, 0.75f) : (Invierno ? new Color(0.85f, 0.97f, 1f) : (Otono || Verano ? new Color(1f, 0.88f, 0.62f) : new Color(1f, 0.95f, 0.75f))); } }

    public static Color ColorCabecera(int mundo)
    {
        if (mundo == Levels.Extra) return new Color(0.48f, 0.31f, 0.68f);
        if (mundo == Levels.Invierno) return new Color(0.22f, 0.56f, 0.76f);
        if (mundo == Levels.Verano) return new Color(0.9f, 0.57f, 0.13f);
        if (mundo == Levels.Otono) return new Color(0.82f, 0.45f, 0.15f);
        return new Color(0.33f, 0.6f, 0.25f);
    }

    public static Color ColorMundo(int mundo)
    {
        if (mundo == Levels.Extra) return new Color(0.42f, 0.23f, 0.61f);
        if (mundo == Levels.Invierno) return new Color(0.15f, 0.4f, 0.6f);
        if (mundo == Levels.Verano) return new Color(0.72f, 0.4f, 0.06f);
        if (mundo == Levels.Otono) return new Color(0.75f, 0.4f, 0.12f);
        return new Color(0.25f, 0.5f, 0.18f);
    }

    public static Color ColorCompletado(int mundo)
    {
        if (mundo == Levels.Extra) return new Color(0.82f, 0.72f, 0.95f);
        if (mundo == Levels.Invierno) return new Color(0.67f, 0.88f, 0.98f);
        if (mundo == Levels.Verano) return new Color(1f, 0.85f, 0.48f);
        if (mundo == Levels.Otono) return new Color(0.98f, 0.75f, 0.5f);
        return new Color(0.72f, 0.9f, 0.56f);
    }

    public static Color ColorTransicion(int mundo)
    {
        if (mundo == Levels.Extra) return new Color(0.3f, 0.21f, 0.48f);
        if (mundo == Levels.Invierno) return new Color(0.18f, 0.38f, 0.6f);
        if (mundo == Levels.Verano) return new Color(0.56f, 0.32f, 0.08f);
        if (mundo == Levels.Otono) return new Color(0.45f, 0.25f, 0.1f);
        return new Color(0.2f, 0.4f, 0.15f);
    }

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

    public static Color ColorBrilloExtra(int i)
    {
        switch (i % 3)
        {
            case 0: return new Color(1f, 0.83f, 0.4f, 0.9f);
            case 1: return new Color(0.62f, 0.93f, 0.8f, 0.85f);
            default: return new Color(0.84f, 0.63f, 1f, 0.9f);
        }
    }
}

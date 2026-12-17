using UnityEngine;

public partial class Interfaz
{
    Pantalla pantallaAnteriorAjustes;
    GUIStyle sSlider, sPulgar;

    public void AbrirAjustes()
    {
        if (pantalla == Pantalla.Ajustes) return;
        pantallaAnteriorAjustes = pantalla;
        pantalla = Pantalla.Ajustes;
        tPantalla = Time.time;
        mensaje = null;
        GUIUtility.keyboardControl = 0;
    }

    public void CerrarAjustes()
    {
        Ajustes.Guardar();
        pantalla = pantallaAnteriorAjustes;
        tPantalla = Time.time;
    }

    void EstiloAjustes()
    {
        if (sSlider != null) { sPulgar.fixedWidth = sPulgar.fixedHeight = Mathf.Max(22f, u * 0.5f); return; }
        sSlider = new GUIStyle(GUI.skin.horizontalSlider);
        sSlider.normal.background = null; sSlider.hover.background = null; sSlider.active.background = null;
        sSlider.fixedHeight = 0f; sSlider.padding = new RectOffset(0, 0, 0, 0); sSlider.margin = new RectOffset(0, 0, 0, 0);
        sPulgar = new GUIStyle(GUI.skin.horizontalSliderThumb);
        sPulgar.normal.background = SpriteFactory.TexRedondo; sPulgar.hover.background = SpriteFactory.TexRedondo; sPulgar.active.background = SpriteFactory.TexRedondo;
        sPulgar.border = new RectOffset(18, 18, 18, 18);
        sPulgar.fixedWidth = Mathf.Max(22f, u * 0.5f); sPulgar.fixedHeight = Mathf.Max(22f, u * 0.5f);
    }

    void PanelAjustes()
    {
        Velo(0.65f);
        EstiloAjustes();
        bool horizontal = sa.width >= sa.height * 1.15f && sa.width >= u * 12.5f;
        float hFila = Mathf.Max(u * 0.9f, 44f), hIdioma = Mathf.Max(u * 1.2f, 52f), hResol = Mathf.Max(u * 1.2f, 52f);
        float hFooter = Mathf.Max(u * 0.9f, 44f), gap = u * 0.08f;
        float w = Mathf.Min(sa.width - u * 0.4f, u * (horizontal ? 13.2f : 8.4f));
        float h = horizontal ? Mathf.Max(u * 7.4f, u * 1.3f + Mathf.Max(3f * hFila + 2f * gap, hIdioma + hResol + hFila + 2f * gap) + hFooter + gap + u * 0.3f)
            : u * 1.3f + 3f * hFila + hIdioma + hResol + hFila + hFooter + 5f * gap + u * 0.25f;
        Matrix4x4 prev;
        Rect r = AbrirPanel(w, h, Textos.T("settings.title"), out prev);
        float x = r.x + u * 0.4f, ancho = r.width - u * 0.8f, y = r.y + u * 1.3f;
        if (horizontal)
        {
            float col = (ancho - u * 0.5f) / 2f, x2 = x + col + u * 0.5f;
            FilaVolumen(new Rect(x, y, col, hFila), "settings.master", Ajustes.VolumenGeneral, Ajustes.CambiarVolumenGeneral);
            FilaVolumen(new Rect(x, y + hFila + gap, col, hFila), "settings.music", Ajustes.VolumenMusica, Ajustes.CambiarVolumenMusica);
            FilaVolumen(new Rect(x, y + 2f * (hFila + gap), col, hFila), "settings.effects", Ajustes.VolumenEfectos, Ajustes.CambiarVolumenEfectos);
            FilaIdioma(new Rect(x2, y, col, hIdioma));
            FilaResolucion(new Rect(x2, y + hIdioma + gap, col, hResol));
            FilaPantalla(new Rect(x2, y + hIdioma + hResol + 2f * gap, col, hFila));
        }
        else
        {
            FilaVolumen(new Rect(x, y, ancho, hFila), "settings.master", Ajustes.VolumenGeneral, Ajustes.CambiarVolumenGeneral); y += hFila + gap;
            FilaVolumen(new Rect(x, y, ancho, hFila), "settings.music", Ajustes.VolumenMusica, Ajustes.CambiarVolumenMusica); y += hFila + gap;
            FilaVolumen(new Rect(x, y, ancho, hFila), "settings.effects", Ajustes.VolumenEfectos, Ajustes.CambiarVolumenEfectos); y += hFila + gap;
            FilaIdioma(new Rect(x, y, ancho, hIdioma)); y += hIdioma + gap;
            FilaResolucion(new Rect(x, y, ancho, hResol)); y += hResol + gap;
            FilaPantalla(new Rect(x, y, ancho, hFila));
        }

        float bw = (ancho - u * 0.25f) / 2f, by = r.yMax - u * 0.25f - hFooter;
        if (Boton(new Rect(x, by, bw, hFooter), Crema, null, null, MarronTexto)) Ajustes.Restablecer();
        Texto(new Rect(x, by, bw, hFooter), Textos.T("settings.reset"), Mathf.Max(u * 0.28f, 12f), MarronTexto, TextAnchor.MiddleCenter, true, false);
        if (Boton(new Rect(x + bw + u * 0.25f, by, bw, hFooter), Amarillo, null, null, MarronTexto)) CerrarAjustes();
        Texto(new Rect(x + bw + u * 0.25f, by, bw, hFooter), Textos.T("settings.done"), Mathf.Max(u * 0.28f, 12f), MarronTexto, TextAnchor.MiddleCenter, true, false);
        GUI.matrix = prev;
    }

    void FilaVolumen(Rect r, string clave, float valor, System.Action<float> cambiar)
    {
        float tam = Mathf.Max(u * 0.28f, 12f), alto = Mathf.Max(u * 0.3f, 16f);
        Texto(new Rect(r.x, r.y, r.width - u * 1.2f, alto), Textos.T(clave), tam, MarronTexto, TextAnchor.MiddleLeft, true, false);
        Texto(new Rect(r.xMax - u * 1.1f, r.y, u * 1.1f, alto), Mathf.RoundToInt(valor * 100f) + "%", tam, MenuVerde, TextAnchor.MiddleRight, true, false);
        float barraH = Mathf.Max(8f, u * 0.16f), cy = r.yMax - Mathf.Max(13f, u * 0.3f);
        Rect barra = new Rect(r.x, cy - barraH / 2f, r.width, barraH);
        Caja(barra, new Color(0.2f, 0.3f, 0.22f), sPildora);
        if (valor > 0f) Caja(new Rect(barra.x, barra.y, Mathf.Max(barraH, barra.width * valor), barraH), Amarillo, sPildora);
        Color old = GUI.color; GUI.color = Amarillo;
        float altoSlider = Mathf.Max(28f, u * 0.6f);
        float nuevo = GUI.HorizontalSlider(new Rect(r.x, cy - altoSlider / 2f, r.width, altoSlider), valor, 0f, 1f, sSlider, sPulgar);
        GUI.color = old;
        if (Mathf.Abs(nuevo - valor) > 0.001f) cambiar(nuevo);
    }

    void FilaIdioma(Rect r)
    {
        float alto = Mathf.Max(u * 0.3f, 16f), bh = Mathf.Max(u * 0.65f, 32f);
        Texto(new Rect(r.x, r.y, r.width, alto), Textos.T("settings.language"), Mathf.Max(u * 0.28f, 12f), MarronTexto, TextAnchor.MiddleLeft, true, false);
        float gap = u * 0.08f, bw = (r.width - 2f * gap) / 3f, y = r.yMax - bh;
        for (int i = 0; i < 3; i++)
        {
            Rect b = new Rect(r.x + i * (bw + gap), y, bw, bh);
            var idioma = (Idioma)i;
            if (Boton(b, Ajustes.Idioma == idioma ? Amarillo : MenuSuave, null, null, MarronTexto)) Ajustes.CambiarIdioma(idioma);
            Texto(b, i == 0 ? "Español" : (i == 1 ? "Valencià" : "English"), Mathf.Max(u * 0.25f, 11f), MarronTexto, TextAnchor.MiddleCenter, true, false);
        }
    }

    void FilaResolucion(Rect r)
    {
        float alto = Mathf.Max(u * 0.3f, 16f), bh = Mathf.Max(u * 0.65f, 32f);
        Texto(new Rect(r.x, r.y, r.width, alto), Textos.T("settings.resolution"), Mathf.Max(u * 0.28f, 12f), MarronTexto, TextAnchor.MiddleLeft, true, false);
        float bw = Mathf.Max(u * 0.8f, 34f), y = r.yMax - bh;
        if (Boton(new Rect(r.x, y, bw, bh), MenuSuave, null, null, MarronTexto, Ajustes.IndiceResolucion > 0 && !Application.isMobilePlatform)) Ajustes.CambiarResolucion(-1);
        Texto(new Rect(r.x, y, bw, bh), "‹", Mathf.Max(u * 0.38f, 18f), MarronTexto, TextAnchor.MiddleCenter, true, false);
        if (Boton(new Rect(r.xMax - bw, y, bw, bh), MenuSuave, null, null, MarronTexto, Ajustes.IndiceResolucion < Ajustes.CantidadResoluciones - 1 && !Application.isMobilePlatform)) Ajustes.CambiarResolucion(1);
        Texto(new Rect(r.xMax - bw, y, bw, bh), "›", Mathf.Max(u * 0.38f, 18f), MarronTexto, TextAnchor.MiddleCenter, true, false);
        var res = Ajustes.ResolucionActual;
        string etiqueta = Application.isMobilePlatform ? Textos.T("settings.native") + " · " + Screen.width + " × " + Screen.height : res.width + " × " + res.height;
        Texto(new Rect(r.x + bw + u * 0.08f, y, r.width - 2f * (bw + u * 0.08f), bh), etiqueta, Mathf.Max(u * 0.27f, 11f), MarronTexto, TextAnchor.MiddleCenter, true, false);
    }

    void FilaPantalla(Rect r)
    {
        if (!Application.isMobilePlatform)
        {
            if (Boton(r, MenuSuave, null, null, MarronTexto)) Ajustes.CambiarPantallaCompleta(!Ajustes.PantallaCompleta);
            Texto(r, Textos.T("settings.fullscreen") + ": " + Textos.T(Ajustes.PantallaCompleta ? "common.yes" : "common.no"), Mathf.Max(u * 0.28f, 12f), MarronTexto, TextAnchor.MiddleCenter, true, false);
            return;
        }
        float bw = Mathf.Max(u * 0.8f, 34f), alto = Mathf.Max(u * 0.3f, 16f);
        Texto(new Rect(r.x, r.y, r.width, alto), Textos.T("settings.scale"), Mathf.Max(u * 0.28f, 12f), MarronTexto, TextAnchor.MiddleLeft, true, false);
        float y = r.yMax - Mathf.Max(u * 0.6f, 28f), bh = r.yMax - y;
        if (Boton(new Rect(r.x, y, bw, bh), MenuSuave, null, null, MarronTexto, Ajustes.IndiceEscala > 0)) Ajustes.SiguienteEscala(-1);
        Texto(new Rect(r.x, y, bw, bh), "−", Mathf.Max(u * 0.33f, 15f), MarronTexto, TextAnchor.MiddleCenter, true, false);
        if (Boton(new Rect(r.xMax - bw, y, bw, bh), MenuSuave, null, null, MarronTexto, Ajustes.IndiceEscala < 2)) Ajustes.SiguienteEscala(1);
        Texto(new Rect(r.xMax - bw, y, bw, bh), "+", Mathf.Max(u * 0.33f, 15f), MarronTexto, TextAnchor.MiddleCenter, true, false);
        Texto(new Rect(r.x + bw, y, r.width - 2f * bw, bh), Mathf.RoundToInt(Ajustes.Escala * 100f) + "%", Mathf.Max(u * 0.28f, 12f), MarronTexto, TextAnchor.MiddleCenter, true, false);
    }
}

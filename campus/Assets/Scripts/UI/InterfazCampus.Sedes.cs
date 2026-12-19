using System.Collections;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Dos selectores independientes. Cada sede conserva su recorrido y su encuadre.</summary>
public partial class InterfazCampus
{
    private const float AltoSelector = UIRapida.ToqueMinimo + 2 * UIRapida.Esp2;
    private bool enCalle100, vista3D, ajustarSedes, pantallaMapa;
    private PinesMapa3D pines3D;

    // Los puntos de los lugares solo se ven en el 3D de Cajicá y con el mapa a la vista
    private void ActualizarPines3D() { if (pines3D != null) pines3D.Mostrar(pantallaMapa && !enCalle100 && vista3D); }
    private RectTransform selectorSedes, controlesCampus, panelCalle, marcoCampus, marcoCalle;
    private RectTransform fondoPlano, accesosCalle;
    private TMP_Text avisoMapa3D;
    // Selector de sede (menú desplegable en el subtítulo del encabezado) e interruptor 2D/3D
    private RectTransform marcaCajica, tituloCalle, menuSede, pistaVista, perillaVista;
    private TMP_Text subtituloCajica, subtituloCalle, texto2D, texto3D, opcionTextoCampus, opcionTextoCalle;
    private Coroutine animacionVista;
    private ClimaController climaSede;
    private float posVista = -1f;   // 0 = 2D, 1 = 3D (-1 = sin dibujar aún)
    private Image pistaVistaImg;
    private readonly List<(TMP_Text sub, RectTransform flecha, RectTransform zona, bool lista)> selectoresSede = new List<(TMP_Text, RectTransform, RectTransform, bool)>();
    private GameObject cierreMenuSede;
    private const float AnchoInterruptor = 230f, AltoInterruptor = 96f;
    private PlanoSede planoCampus, planoCalle;
    private RedPlano redCalle;
    private RectTransform busquedaCalle;
    private Button reiniciarCalle, invertirCalle;
    private int inicioCalle = -1, finCalle = -1;
    private Vector2 ultimoTamanoMapa;
    private bool barraAnterior;

    private MapaCalle100 mapaCalle;
    private RectTransform fondoCabecera, accionesCalle, tarjetaCalle, perfilCalle;
    private TMP_Text textoTarjetaCalle;
    private TMP_Text creditosCalle;

    private void PrepararSedes(Mapbox.Unity.Map.AbstractMap mapa)
    {
        if (controlesCampus == null || lugares == null || comoLlegar == null) return;
        Transform raiz = controlesCampus.parent;
        fondoPlano = UIRapida.Panel("FondoPlano", raiz, UIRapida.Hex("#e5efdf")).rectTransform;
        UIRapida.Estirar(fondoPlano);
        fondoPlano.SetAsFirstSibling();
        avisoMapa3D = UIRapida.Texto(raiz, "EstadoMapa3D", "Esperando el mapa de Cajicá…",
            UIRapida.TamCuerpo, UIRapida.Oscuro, null, true, TextAlignmentOptions.Center);
        avisoMapa3D.rectTransform.sizeDelta = new Vector2(680, 120);
        avisoMapa3D.gameObject.SetActive(false);
        avisoMapa3D.transform.SetSiblingIndex(controlesCampus.GetSiblingIndex());
        marcoCampus = MarcoPlano(raiz, "PlanoCajica");
        marcoCampus.SetSiblingIndex(controlesCampus.GetSiblingIndex());
        planoCampus = CrearPlano(marcoCampus);
        planoCampus.ConfigurarCampus(lugares, comoLlegar, ubicacion, l => ElegirResultado(l, null));
        // Puntos de los lugares sobre el mapa 3D de Cajicá (sin nombre; al tocar uno se abre su ficha)
        pines3D = new GameObject("PinesCampus3D").AddComponent<PinesMapa3D>();
        pines3D.Configurar(mapa, lugares, camaraControles, ubicacion != null && ubicacion.MapaListo, l => ElegirResultado(l, null));
        CrearZoom(marcoCampus, () =>
        {
            planoCampus.CentrarOrigen();
            AvisarSiUbicacionAproximada();
        });

        panelCalle = UIRapida.Panel("SedeCalle100", raiz, UIRapida.FondoCampo).rectTransform;
        UIRapida.Estirar(panelCalle);
        PrepararCalle();
        if (planoCalle != null) mapaCalle = new MapaCalle100(mapa, camaraControles, ubicacion, planoCalle);

        // Contenedor sin fondo ni alto: la sede se elige en el subtítulo del encabezado y la perspectiva con el interruptor 2D/3D
        selectorSedes = UIRapida.Rect("SedeYVista", raiz);
        UIRapida.Anclar(selectorSedes, Vector2.up, Vector2.one, new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 0));
        CrearInterruptorVista(selectorSedes);
        ColocarClimaEnMapa();
        // El velo y la tarjeta van en la raíz del Canvas (igual que el menú de perfil): el velo cubre también la zona segura
        // y, estando en el mismo nivel, la tarjeta queda por encima de él
        CrearMenuSede(raiz.GetComponentInParent<Canvas>(true).rootCanvas.transform);
        ConectarSelectorSede(subtituloCajica, marcaCajica, "Campus Cajicá");
        ConectarSelectorSede(subtituloCalle, tituloCalle, "Calle 100");
        PrepararPath(raiz);
        vista3D = camaraControles.Es3D;
        AplicarVista();
    }

    private static RectTransform MarcoPlano(Transform padre, string nombre)
    {
        var marco = UIRapida.Panel(nombre, padre, UIRapida.Hex("#e5efdf")).rectTransform;
        marco.gameObject.AddComponent<RectMask2D>();
        UIRapida.Estirar(marco);
        return marco;
    }

    private static PlanoSede CrearPlano(RectTransform marco)
    {
        var rt = UIRapida.Rect("RedPeatonal", marco);
        UIRapida.Estirar(rt);
        rt.gameObject.AddComponent<CanvasRenderer>();
        return rt.gameObject.AddComponent<PlanoSede>();
    }

    // principal = true: Amarillo con texto Azul (acción); false: píldora AzulClaro como los chips de Cajicá
    private static Button Opcion(RectTransform padre, string texto, float desde, float hasta, UnityAction alTocar, bool principal = true)
    {
        Button b = UIRapida.Boton(padre, texto, texto, UIRapida.TamCuerpo,
            principal ? UIRapida.Primario : UIRapida.AzulClaro,
            principal ? UIRapida.SobrePrimario : UIRapida.SobreAzulClaro, null, alTocar);
        if (!principal) UIRapida.EstadosBotonClaro(b);
        UIRapida.Redondear(b.image);
        RectTransform rt = (RectTransform)b.transform;
        rt.anchorMin = new Vector2(desde, 0);
        rt.anchorMax = new Vector2(hasta, 1);
        rt.offsetMin = new Vector2(UIRapida.Esp1, UIRapida.Esp2);
        rt.offsetMax = -rt.offsetMin;
        return b;
    }

    // El clima va arriba a la izquierda del mapa, en la misma línea del interruptor 2D/3D (en Cajicá y en Calle 100)
    private void ColocarClimaEnMapa()
    {
        if (pildoraClima == null || selectorSedes == null) return;
        RectTransform zona = (RectTransform)pildoraClima.parent;
        encabezadoClima = selectorSedes;
        zona.SetParent(selectorSedes, false);
        LayoutElement le = zona.GetComponent<LayoutElement>();
        if (le == null) le = zona.gameObject.AddComponent<LayoutElement>();
        le.ignoreLayout = true;
        zona.anchorMin = zona.anchorMax = new Vector2(0f, 1f);
        zona.pivot = new Vector2(0f, 0.5f);
        zona.anchoredPosition = new Vector2(UIRapida.Esp3, -(AltoPath + UIRapida.Esp3 + AltoInterruptor / 2f));
        zona.SetAsLastSibling();
        AjustarPildoraClima();
    }

    // ---------- Selector de sede: el subtítulo del encabezado es un menú desplegable ----------
    private void ConectarSelectorSede(TMP_Text subtitulo, RectTransform padre, string sede)
    {
        if (subtitulo == null || padre == null) return;
        subtitulo.text = "UMNG · " + sede;
        subtitulo.raycastTarget = false;

        // Zona táctil detrás del texto: se ilumina (PresionadoClaro) al tocarla, como cualquier botón de la app
        Image zona = UIRapida.Panel("ZonaSede", padre, UIRapida.FondoCampo);   // siempre con su tinte azulado
        UIRapida.Redondear(zona, UIRapida.RadioControl);
        zona.transform.SetSiblingIndex(subtitulo.transform.GetSiblingIndex());
        Button b = zona.gameObject.AddComponent<Button>();
        b.targetGraphic = zona;
        UIRapida.EstadosBoton(b);   // normal: FondoCampo; al presionar se oscurece
        b.onClick.AddListener(AbrirMenuSede);

        // Flecha ▼ (ícono dibujado: la fuente no trae ese carácter) pegada al final del texto
        Image flecha = UIRapida.Panel("FlechaSede", padre, UIRapida.Azul);
        flecha.sprite = UIRapida.Icono("abajo");
        flecha.preserveAspect = true;
        flecha.raycastTarget = false;
        selectoresSede.Add((subtitulo, flecha.rectTransform, zona.rectTransform, false));
        PosicionarSelectoresSede();
    }

    // El ancho del texto solo se conoce con el objeto activo: se recalcula hasta que da una medida real
    private void PosicionarSelectoresSede()
    {
        for (int i = 0; i < selectoresSede.Count; i++)
        {
            var (sub, flecha, zona, lista) = selectoresSede[i];
            if (lista || sub == null || !sub.gameObject.activeInHierarchy) continue;
            float ancho = sub.GetPreferredValues(sub.text).x;
            if (ancho < 1f) continue;
            float lado = UIRapida.TamSubtitulo * 1.1f;
            UIRapida.Anclar(flecha, new Vector2(0, 0.45f), new Vector2(0, 0.45f), new Vector2(0, 0.5f),
                new Vector2(UIRapida.Margen + ancho + UIRapida.Esp1, -UIRapida.TamSubtitulo * 0.6f), new Vector2(lado, lado));
            UIRapida.Anclar(zona, new Vector2(0, 0.45f), new Vector2(0, 0.45f), new Vector2(0, 1),
                new Vector2(UIRapida.Margen - UIRapida.Esp2, 0), new Vector2(ancho + lado + UIRapida.Esp1 + 2 * UIRapida.Esp2, UIRapida.TamSubtitulo * 1.35f));
            selectoresSede[i] = (sub, flecha, zona, true);
        }
    }

    private void CrearMenuSede(Transform raiz)
    {
        TMP_FontAsset fuente = fichaNombre != null ? fichaNombre.font : TMP_Settings.defaultFontAsset;
        Image cierre = UIRapida.Panel("CierreMenuSede", raiz, UIRapida.Velo);   // oscurece el resto, como el menú de perfil; tocar fuera cierra
        cierre.gameObject.AddComponent<ZonaSegura.FueraDeZona>();   // el velo cubre también muesca y barra de gestos
        UIRapida.Estirar(cierre.rectTransform);
        cierre.gameObject.AddComponent<Button>().onClick.AddListener(CerrarMenuSede);
        cierreMenuSede = cierre.gameObject;

        Image cara = UIRapida.Panel("MenuSede", raiz, UIRapida.SuperficieOpaca);
        menuSede = cara.rectTransform;
        cara.gameObject.AddComponent<ZonaSegura.FueraDeZona>();   // hermana del velo, fuera de la zona segura: queda encima de él (igual que el menú de perfil)
        UIRapida.Anclar(menuSede, Vector2.up, Vector2.up, Vector2.up, Vector2.zero,
            new Vector2(UIRapida.AnchoModal * 0.7f, 2 * UIRapida.AltoFilaMenu + 2 * UIRapida.Esp2 + UIRapida.Esp1));
        ElevarConSombra(cara, UIRapida.RadioTarjeta);
        VerticalLayoutGroup v = menuSede.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset((int)UIRapida.Esp2, (int)UIRapida.Esp2, (int)UIRapida.Esp2, (int)UIRapida.Esp2);
        v.spacing = UIRapida.Esp1;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;    // las filas ocupan todo el ancho de la tarjeta (si no, el texto se parte letra por letra)
        v.childForceExpandHeight = false;
        opcionTextoCampus = ItemMenu(menuSede, "pin", "Campus Cajicá", UIRapida.Azul, UIRapida.Oscuro, fuente, () => { CerrarMenuSede(); CambiarSede(false); });
        opcionTextoCalle = ItemMenu(menuSede, "pin", "Calle 100", UIRapida.Azul, UIRapida.Oscuro, fuente, () => { CerrarMenuSede(); CambiarSede(true); });
        cierreMenuSede.SetActive(false);
        menuSede.gameObject.SetActive(false);
    }

    private void AbrirMenuSede()
    {
        TMP_Text sub = enCalle100 ? subtituloCalle : subtituloCajica;
        if (menuSede == null || sub == null) return;
        UIRapida.Peso(opcionTextoCampus, !enCalle100);
        UIRapida.Peso(opcionTextoCalle, enCalle100);
        cierreMenuSede.SetActive(true);
        menuSede.gameObject.SetActive(true);
        cierreMenuSede.transform.SetAsLastSibling();
        menuSede.SetAsLastSibling();
        Canvas.ForceUpdateCanvases();
        RectTransform padre = (RectTransform)menuSede.parent;
        // Como el menú de perfil: la tarjeta cuelga justo debajo de lo que se tocó (aquí, la zona del subtítulo + flecha)
        RectTransform zona = null;
        foreach (var par in selectoresSede) if (par.sub == sub) zona = par.zona;
        (zona != null ? zona : sub.rectTransform).GetWorldCorners(esquinas);
        Vector3 l = padre.InverseTransformPoint(esquinas[0]);   // esquina inferior izquierda
        menuSede.anchoredPosition = new Vector2(l.x - padre.rect.xMin + (zona != null ? UIRapida.Esp2 : 0f) - UIRapida.Esp2,
                                                l.y - padre.rect.yMax - UIRapida.Esp2);
    }

    private void CerrarMenuSede()
    {
        if (menuSede != null) menuSede.gameObject.SetActive(false);
        if (cierreMenuSede != null) cierreMenuSede.SetActive(false);
    }

    // ---------- Interruptor 2D / 3D: arriba a la derecha del mapa ----------
    private void CrearInterruptorVista(RectTransform padre)
    {
        TMP_FontAsset fuente = fichaNombre != null ? fichaNombre.font : TMP_Settings.defaultFontAsset;
        pistaVistaImg = UIRapida.Panel("InterruptorVista", padre, UIRapida.AzulClaro);
        UIRapida.RedondearPildora(pistaVistaImg);
        pistaVista = pistaVistaImg.rectTransform;
        // Justo debajo de la fila Lugares / Patroclo / Eventos / Mi perfil, a la derecha
        UIRapida.Anclar(pistaVista, Vector2.one, Vector2.one, Vector2.one,
            new Vector2(-UIRapida.Esp3, -(AltoPath + UIRapida.Esp3)), new Vector2(AnchoInterruptor, AltoInterruptor));
        Button b = pistaVistaImg.gameObject.AddComponent<Button>();
        b.targetGraphic = pistaVistaImg;
        UIRapida.EstadosBoton(b);
        b.onClick.AddListener(() => CambiarVista(!vista3D));

        float lado = AltoInterruptor - 2 * UIRapida.Esp1;
        // Las dos etiquetas existen siempre: "3D" a la izquierda (se ve con la perilla a la derecha) y "2D" a la derecha
        texto3D = UIRapida.Texto(pistaVista, "Texto3D", "3D", UIRapida.TamCuerpo, UIRapida.SobreColor, fuente, true, TextAlignmentOptions.Left);
        UIRapida.Estirar(texto3D.rectTransform, UIRapida.Esp3, 0, lado + UIRapida.Esp2, 0);
        texto2D = UIRapida.Texto(pistaVista, "Texto2D", "2D", UIRapida.TamCuerpo, UIRapida.SobreAzulClaro, fuente, true, TextAlignmentOptions.Right);
        UIRapida.Estirar(texto2D.rectTransform, lado + UIRapida.Esp2, 0, UIRapida.Esp3, 0);
        Image perilla = UIRapida.Panel("Perilla", pistaVista, Color.white);
        perilla.sprite = UIRapida.Circulo();
        perilla.raycastTarget = false;
        perillaVista = perilla.rectTransform;
        perillaVista.sizeDelta = new Vector2(lado, lado);
        ColocarInterruptor(vista3D ? 1f : 0f);
        posVista = vista3D ? 1f : 0f;
    }

    // Lleva el interruptor a la posición actual de la vista: con animación fluida (perilla que se desliza, color que se funde)
    private void ActualizarInterruptorVista(bool animar)
    {
        if (pistaVista == null) return;
        float destino = vista3D ? 1f : 0f;
        if (animacionVista != null) { StopCoroutine(animacionVista); animacionVista = null; }
        if (!animar || !isActiveAndEnabled) { ColocarInterruptor(destino); posVista = destino; return; }
        animacionVista = StartCoroutine(AnimarInterruptor(posVista, destino));
    }

    private IEnumerator AnimarInterruptor(float desde, float hasta)
    {
        const float duracion = 0.22f;
        float t0 = Time.unscaledTime;
        while (true)
        {
            CamaraMapa.Despertar();   // la animación necesita cuadros aunque la cámara esté en reposo
            float k = Mathf.Clamp01((Time.unscaledTime - t0) / duracion);
            float e = 1f - (1f - k) * (1f - k) * (1f - k);   // desaceleración suave, como el resto de animaciones de la app
            posVista = Mathf.Lerp(desde, hasta, e);
            ColocarInterruptor(posVista);
            if (k >= 1f) break;
            yield return null;
        }
        posVista = hasta;
        animacionVista = null;
    }

    // t = 0 → 2D (apagado, azul claro, perilla a la izquierda); t = 1 → 3D (encendido, azul, perilla a la derecha)
    private void ColocarInterruptor(float t)
    {
        pistaVistaImg.color = Color.Lerp(UIRapida.AzulClaro, UIRapida.Azul, t);
        perillaVista.anchorMin = perillaVista.anchorMax = new Vector2(t, 0.5f);
        perillaVista.pivot = new Vector2(t, 0.5f);
        perillaVista.anchoredPosition = new Vector2(Mathf.Lerp(UIRapida.Esp1, -UIRapida.Esp1, t), 0);
        Color c3 = texto3D.color; c3.a = t; texto3D.color = c3;
        Color c2 = texto2D.color; c2.a = 1f - t; texto2D.color = c2;
    }

    // Controles redondos sobre el mapa (+, −, Yo), el mismo grupo y tamaño que en el mapa 3D de Cajicá:
    // no gastan una franja del alto de la pantalla.
    private void CrearZoom(RectTransform marco, UnityAction yo, PlanoSede plano = null, string textoYo = "Yo")
    {
        TMP_FontAsset fuente = fichaNombre != null ? fichaNombre.font : TMP_Settings.defaultFontAsset;
        PlanoSede destino = plano != null ? plano : planoCampus;
        RectTransform grupo = UIRapida.GrupoControlesMapa(marco, "ControlesPlano");
        UIRapida.BotonMapa(grupo, "BotonZoomMas", "mas", () => destino.Acercar(1f / 0.75f));
        UIRapida.BotonMapa(grupo, "BotonZoomMenos", "menos", () => destino.Acercar(0.75f));
        UIRapida.BotonMapaTexto(grupo, "BotonYo", textoYo, fuente, yo);
    }

    private void PrepararCalle()
    {
        var archivo = Resources.Load<TextAsset>("Sedes/RedCalle100");
        var imagen = Resources.Load<Texture2D>("Sedes/Calle100");
        if (archivo == null || imagen == null) return;
        redCalle = JsonUtility.FromJson<RedPlano>(archivo.text);
        redCalle.Preparar();
        marcoCalle = MarcoPlano(panelCalle, "PlanoCalle100");
        var proyeccion = UIRapida.Rect("Proyeccion", marcoCalle);
        UIRapida.Estirar(proyeccion);
        var baseMapa = UIRapida.Rect("Suelo", proyeccion).gameObject.AddComponent<RawImage>();
        baseMapa.texture = imagen;
        baseMapa.raycastTarget = false;
        planoCalle = CrearPlano(marcoCalle);
        planoCalle.ConfigurarCalle(redCalle, baseMapa, ElegirNodoCalle);
        CrearZoom(marcoCalle, UsarGpsPath, planoCalle);

        // Dejar libre la ventana central para los gestos nativos de CamaraMapa.
        // Mismo encabezado que Cajicá: bloque blanco con las esquinas de abajo redondeadas (las de arriba quedan fuera de pantalla)
        var caraCabecera = UIRapida.Panel("FondoCabecera", panelCalle, UIRapida.SuperficieOpaca);
        UIRapida.Redondear(caraCabecera, UIRapida.RadioTarjeta);
        fondoCabecera = caraCabecera.rectTransform;
        UIRapida.Anclar(fondoCabecera, Vector2.up, Vector2.one, Vector2.up, new Vector2(0, UIRapida.RadioTarjeta), Vector2.zero);
        // Créditos de la cartografía: pequeños, abajo a la izquierda del mapa (antes iban en la franja de botones)
        creditosCalle = UIRapida.Texto(marcoCalle, "Cartografia", "", UIRapida.TamMinimo,
            UIRapida.Oscuro, null, false, TextAlignmentOptions.BottomLeft);
        UIRapida.Anclar(creditosCalle.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero,
            new Vector2(UIRapida.Esp2, UIRapida.Esp2), new Vector2(360, 100));
        creditosCalle.raycastTarget = true;
        creditosCalle.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            Application.OpenURL("https://www.openstreetmap.org/copyright"));

        var titulo = UIRapida.Panel("Cabecera", panelCalle, UIRapida.Transparente);   // sin fondo: va sobre el bloque blanco
        UIRapida.Anclar(titulo.rectTransform, Vector2.up, Vector2.one, Vector2.up,
            new Vector2(0, -UIRapida.Esp4), new Vector2(0, UIRapida.AltoBarraSuperior));   // Esp4 de aire arriba
        // Igual que el de Cajicá: "Campus Conecta" grande en Azul y debajo "UMNG · Calle 100" en Gris
        var nombre = UIRapida.Texto(titulo.transform, "Titulo", "Campus Conecta",
            UIRapida.TamTituloPantalla, UIRapida.Azul, null, true, TextAlignmentOptions.BottomLeft);
        UIRapida.Anclar(nombre.rectTransform, new Vector2(0, 0.45f), Vector2.one, new Vector2(0.5f, 0.5f),
            new Vector2(0, 0), new Vector2(0, 0));
        UIRapida.Estirar(nombre.rectTransform, UIRapida.Margen, 0, 200, 0);
        nombre.rectTransform.anchorMin = new Vector2(0, 0.45f);
        nombre.textWrappingMode = TextWrappingModes.NoWrap;
        tituloCalle = titulo.rectTransform;
        var subtitulo = UIRapida.Texto(titulo.transform, "Subtitulo", "UMNG · Calle 100",
            UIRapida.TamSubtitulo, UIRapida.Gris, null, false, TextAlignmentOptions.TopLeft);
        UIRapida.Estirar(subtitulo.rectTransform, UIRapida.Margen, 0, 200, 0);
        subtitulo.rectTransform.anchorMax = new Vector2(1, 0.45f);
        subtitulo.textWrappingMode = TextWrappingModes.NoWrap;
        subtituloCalle = subtitulo;
        // Botón de perfil igual al de Cajicá (mismo ícono y mismo menú: "Menú principal" está ahí)
        var avatar = UIRapida.Panel("BotonPerfil", titulo.transform, Color.white);
        if (btnPerfil != null && btnPerfil.targetGraphic is Image imagenPerfil) avatar.sprite = imagenPerfil.sprite;
        avatar.preserveAspect = true;
        perfilCalle = avatar.rectTransform;
        UIRapida.Anclar(perfilCalle, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f),
            new Vector2(-UIRapida.Esp3, 0), new Vector2(UIRapida.TamBotonMapa, UIRapida.TamBotonMapa));
        var botonAvatar = avatar.gameObject.AddComponent<Button>();
        botonAvatar.targetGraphic = avatar;
        UIRapida.EstadosBoton(botonAvatar);
        botonAvatar.onClick.AddListener(() => MostrarMenuPerfil(CapaAbierta() != Capa.MenuPerfil));

        // Buscador de lugares de Calle 100 (lupa + campo, como el de Cajicá); al enviar abre el directorio con ese término
        TMP_FontAsset fuenteBusqueda = fichaNombre != null ? fichaNombre.font : TMP_Settings.defaultFontAsset;
        busquedaCalle = UIRapida.Rect("BuscarCalle", panelCalle);
        UIRapida.Anclar(busquedaCalle, Vector2.up, Vector2.one, new Vector2(0.5f, 1),
            Vector2.zero, new Vector2(-UIRapida.Esp4, AltoSelector));
        Image lupa = UIRapida.Panel("Lupa", busquedaCalle, UIRapida.Azul);
        lupa.sprite = UIRapida.Icono("lupa");
        lupa.preserveAspect = true;
        lupa.raycastTarget = false;
        UIRapida.Anclar(lupa.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
            new Vector2(UIRapida.Esp1, 0), new Vector2(UIRapida.TamIconoGrande, UIRapida.TamIconoGrande));
        TMP_InputField campoBusqueda = UIRapida.Campo(busquedaCalle, "Campo", "¿A dónde quieres ir? (Ej. Biblioteca)", fuenteBusqueda);
        UIRapida.Estirar((RectTransform)campoBusqueda.transform, UIRapida.Esp1 + UIRapida.TamIconoGrande + UIRapida.Esp2,
                         UIRapida.Esp1, UIRapida.Esp1, UIRapida.Esp1);
        campoBusqueda.onSubmit.AddListener(texto =>
        {
            campoBusqueda.text = "";
            DirectorioPath(texto);
        });

        accesosCalle = UIRapida.Rect("Lugares", panelCalle);
        UIRapida.Anclar(accesosCalle, Vector2.up, Vector2.one, new Vector2(0.5f, 1),
            new Vector2(0, -300), new Vector2(-UIRapida.Esp4, AltoSelector));
        botonGpsPath = Opcion(accesosCalle, "Mi ubicación", 0, 0.39f, UsarGpsPath, false);
        Opcion(accesosCalle, "Origen", 0.39f, 0.67f, () => DirectorioPath("", "", true), false);
        Opcion(accesosCalle, "Destino", 0.67f, 1, () => DirectorioPath(), false);

        var acciones = UIRapida.Rect("RutaCalle100", panelCalle);
        accionesCalle = acciones;
        UIRapida.Anclar(acciones, Vector2.up, Vector2.one, new Vector2(0.5f, 1),
            new Vector2(0, -UIRapida.AltoBarraSuperior), new Vector2(-UIRapida.Esp4, AltoSelector));
        invertirCalle = Opcion(acciones, "Invertir ruta", 0, 0.5f, () =>
        {
            usandoGpsPath = false;
            (inicioCalle, finCalle) = (finCalle, inicioCalle);
            ActualizarRutaCalle();
        });
        reiniciarCalle = Opcion(acciones, "Reiniciar", 0.5f, 1, ReiniciarCalle, false);
        CrearTarjetaRutaCalle();
        ActualizarRutaCalle();
    }

    // Tarjeta de ruta de Calle 100: la misma que la de Cajicá (ícono, destino, distancia y tiempo, "Terminar")
    private void CrearTarjetaRutaCalle()
    {
        var cara = UIRapida.Panel("TarjetaRuta", panelCalle, UIRapida.SuperficieOpaca);
        tarjetaCalle = cara.rectTransform;
        UIRapida.Anclar(tarjetaCalle, Vector2.zero, Vector2.right, new Vector2(0.5f, 0),
            new Vector2(0, UIRapida.Esp3), new Vector2(-2 * UIRapida.Esp3, UIRapida.AltoBarraRuta));
        ElevarConSombra(cara, UIRapida.RadioTarjeta);

        var icono = UIRapida.Panel("IconoRuta", tarjetaCalle, UIRapida.RutaColor);
        icono.sprite = UIRapida.Icono("ruta");
        icono.preserveAspect = true;
        icono.raycastTarget = false;
        UIRapida.Anclar(icono.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
            new Vector2(UIRapida.Esp3, 0), new Vector2(UIRapida.TamIconoGrande, UIRapida.TamIconoGrande));

        var boton = UIRapida.Boton(tarjetaCalle, "Terminar", "Terminar", UIRapida.TamCuerpo, UIRapida.Primario,
            UIRapida.SobrePrimario, null, ReiniciarCalle);
        UIRapida.RedondearPildora((Image)boton.targetGraphic);
        UIRapida.Peso(UIRapida.TextoDe(boton), true);
        UIRapida.Anclar((RectTransform)boton.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f),
            new Vector2(-UIRapida.Esp3, 0), new Vector2(UIRapida.AnchoBotonTerminar, UIRapida.ToqueMinimo));

        textoTarjetaCalle = UIRapida.Texto(tarjetaCalle, "Texto", "", UIRapida.TamCuerpo, UIRapida.Oscuro, null, false,
            TextAlignmentOptions.MidlineLeft);
        textoTarjetaCalle.textWrappingMode = TextWrappingModes.Normal;
        textoTarjetaCalle.overflowMode = TextOverflowModes.Ellipsis;
        textoTarjetaCalle.maxVisibleLines = 3;
        textoTarjetaCalle.lineSpacing = 0f;
        UIRapida.Estirar(textoTarjetaCalle.rectTransform, UIRapida.Esp3 + UIRapida.TamIconoGrande + UIRapida.Esp3, 0,
            UIRapida.Esp3 + UIRapida.AnchoBotonTerminar + UIRapida.Esp3, 0);
        tarjetaCalle.gameObject.SetActive(false);
    }

    private void ElegirNodoCalle(int indice)
    {
        if (inicioCalle < 0) inicioCalle = indice;
        else if (!usandoGpsPath && inicioCalle == indice)
        {
            ui.Avisar("Elige un punto de llegada distinto del origen.");
            return;
        }
        else finCalle = indice;
        ActualizarRutaCalle();
    }

    private void ReiniciarCalle()
    {
        usandoGpsPath = false;
        inicioCalle = finCalle = -1;
        ActualizarRutaCalle();
        planoCalle.Encuadrar();
    }

    private bool AtrasCalle()
    {
        if (inicioCalle < 0) return false;
        if (finCalle >= 0) finCalle = -1;
        else { inicioCalle = -1; usandoGpsPath = false; }
        ActualizarRutaCalle();
        return true;
    }

    private void ActualizarRutaCalle(bool encuadrar = true)
    {
        double metros = 0;
        bool gpsActivo = usandoGpsPath && lecturaPath.HasValue;
        var pasos = new List<int>();
        if (finCalle >= 0 && inicioCalle >= 0)
        {
            if (gpsActivo) pasos = redCalle.Desde(lecturaPath.Value, finCalle, out metros);
            else { pasos = redCalle.Ruta(inicioCalle, finCalle); metros = redCalle.Longitud(pasos); }
        }
        planoCalle.Trazar(inicioCalle, finCalle, pasos, gpsActivo, encuadrar);
        UIRapida.EstadoDeshabilitado(invertirCalle, pasos.Count == 0 || inicioCalle == finCalle);
        UIRapida.EstadoDeshabilitado(reiniciarCalle, inicioCalle < 0);
        // Sin texto de guía en el encabezado: con ruta, distancia y tiempo van en la tarjeta de abajo
        if (inicioCalle >= 0 && finCalle >= 0 && pasos.Count == 0) ui.Avisar("Sin conexión. Elige otro destino.");

        bool hayRuta = finCalle >= 0 && pasos.Count > 0 && (gpsActivo || inicioCalle != finCalle);
        if (tarjetaCalle != null)
        {
            tarjetaCalle.gameObject.SetActive(hayRuta);
            if (hayRuta)
            {
                string destino = Catalogo.calle.FirstOrDefault(l => l.nodo == finCalle)?.nombre ?? "Destino";
                textoTarjetaCalle.text = "<b>" + destino + "</b>\n" + TiempoPath(metros);
            }
        }
    }

    private void CambiarSede(bool calle)
    {
        if (calle == enCalle100) return;
        CerrarPath();
        if (calle && planoCalle == null) { ui.Avisar("No se pudo cargar el plano de Calle 100."); return; }
        CerrarCapasExcepto(Capa.Ninguna);
        preguntasPath.Clear();
        enCalle100 = calle;
        // El clima es el del lugar de la sede elegida
        if (climaSede == null) climaSede = FindFirstObjectByType<ClimaController>();
        if (climaSede != null)
        {
            if (calle) climaSede.CambiarLugar(MapaCalle100.Centro.x, MapaCalle100.Centro.y, "Calle 100: ");
            else climaSede.CambiarLugar(4.942334, -74.011848, "Cajicá: ");
        }
        ActualizarPinesPath();
        if (calle) LeerGpsPath();
        comoLlegar.Pausar(calle);
        AplicarVista();
    }

    private void CambiarVista(bool tresD)
    {
        if (vista3D == tresD) return;
        vista3D = tresD;
        AplicarVista();
    }

    private void AplicarVista()
    {
        ActualizarInterruptorVista(posVista >= 0f);   // la primera vez se dibuja de una; después se anima
        CerrarMenuSede();
        if (!enCalle100) mapaCalle?.Salir();
        else if (!vista3D) planoCalle.MostrarMapa(null); // conservar los mosaicos entre vistas
        panelCalle.gameObject.SetActive(enCalle100);
        fondoPlano.gameObject.SetActive(!enCalle100 && !vista3D);
        marcoCampus.gameObject.SetActive(!enCalle100 && !vista3D);
        controlesCampus.gameObject.SetActive(!enCalle100 && vista3D);
        if (enCalle100)
        {
            panelCalle.GetComponent<Image>().enabled = !vista3D;
            marcoCalle.GetComponent<Image>().enabled = !vista3D;
            creditosCalle.gameObject.SetActive(vista3D);
            if (vista3D) mapaCalle.Entrar();
        }
        else if (vista3D) camaraControles.Ver3D();
        else camaraControles.Ver2D();
        ajustarSedes = true;
        ActualizarPines3D();
        CamaraMapa.Despertar();
    }

    private void LateUpdate()
    {
        if (selectorSedes == null || !selectorSedes.gameObject.activeInHierarchy) return;
        PosicionarSelectoresSede();
        if (enCalle100 && vista3D)
        {
            if (!mapaCalle.Activo) { mapaCalle.Entrar(); ajustarSedes = true; }
            string fuente = mapaCalle.EnLinea ? "© Mapbox\n© OpenStreetMap" : "3D local\n© OpenStreetMap";
            if (creditosCalle.text != fuente) creditosCalle.text = fuente;
        }
        bool esperando = !enCalle100 && vista3D && ubicacion != null && !ubicacion.MapaListo;
        if (avisoMapa3D.gameObject.activeSelf != esperando) avisoMapa3D.gameObject.SetActive(esperando);
        var raiz = (RectTransform)selectorSedes.parent;
        bool barra = barraRuta != null && barraRuta.activeSelf;
        if (!ajustarSedes && ultimoTamanoMapa == raiz.rect.size && barra == barraAnterior) return;
        if (!FranjaLibre(out float arriba, out float abajo, false)) return;
        ajustarSedes = false;
        ultimoTamanoMapa = raiz.rect.size;
        barraAnterior = barra;
        float margenSuperior = raiz.rect.yMax - raiz.InverseTransformPoint(new Vector3(0, arriba)).y;
        float margenInferior = raiz.InverseTransformPoint(new Vector3(0, abajo)).y - raiz.rect.yMin;
        selectorSedes.anchoredPosition = new Vector2(0, -margenSuperior);
        barraPath.anchoredPosition = new Vector2(0, -margenSuperior);
        float tope = margenSuperior + AltoPath;
        if (barra) margenInferior += UIRapida.AltoBarraRuta + UIRapida.Esp2;
        float centroY = (margenInferior - tope) * 0.5f;
        avisoMapa3D.rectTransform.anchoredPosition = new Vector2(0, centroY);
        controlesCampus.anchoredPosition = new Vector2(-UIRapida.MargenControlesMapa, centroY);
        float libre = Mathf.Max(1, raiz.rect.height - tope - margenInferior);
        float altoGrupo = Mathf.Max(1, controlesCampus.rect.height);
        controlesCampus.localScale = Vector3.one * Mathf.Min(1, libre / altoGrupo);
        UIRapida.Estirar(marcoCampus, 0, margenInferior, 0, tope);
        if (marcoCalle != null)
        {
            fondoCabecera.sizeDelta = new Vector2(0, tope + UIRapida.RadioTarjeta);
            float fila = margenSuperior - AltoSelector;
            accesosCalle.anchoredPosition = new Vector2(0, -fila);
            accionesCalle.anchoredPosition = new Vector2(0, -(fila - AltoSelector));
            busquedaCalle.anchoredPosition = new Vector2(0, -(fila - 2 * AltoSelector));
            UIRapida.Estirar(marcoCalle, 0, 0, 0, tope);
            mapaCalle.AjustarMarco();
        }
    }
}

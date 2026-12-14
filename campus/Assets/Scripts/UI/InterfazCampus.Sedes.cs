using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Dos selectores independientes. Cada sede conserva su recorrido y su encuadre.</summary>
public partial class InterfazCampus
{
    private const float AltoSelector = UIRapida.ToqueMinimo + 2 * UIRapida.Esp2;
    private bool enCalle100, vista3D, ajustarSedes;
    private RectTransform selectorSedes, controlesCampus, panelCalle, marcoCampus, marcoCalle;
    private RectTransform fondoPlano, accesosCalle;
    private TMP_Text avisoMapa3D;
    private Button opcionCampus, opcionCalle, opcionPlano, opcion3D;
    private PlanoSede planoCampus, planoCalle;
    private RedPlano redCalle;
    private TMP_Text indicacionCalle;
    private Button reiniciarCalle, invertirCalle;
    private int inicioCalle = -1, finCalle = -1;
    private Vector2 ultimoTamanoMapa;
    private bool barraAnterior;

    private MapaCalle100 mapaCalle;
    private RectTransform fondoCabecera;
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
        CrearZoom(marcoCampus, planoCampus, true);

        panelCalle = UIRapida.Panel("SedeCalle100", raiz, UIRapida.FondoCampo).rectTransform;
        UIRapida.Estirar(panelCalle);
        PrepararCalle();
        if (planoCalle != null) mapaCalle = new MapaCalle100(mapa, camaraControles, ubicacion, planoCalle);

        var fondo = UIRapida.Panel("SedeYVista", raiz, UIRapida.SuperficieOpaca);
        UIRapida.Redondear(fondo);
        selectorSedes = fondo.rectTransform;
        UIRapida.Anclar(selectorSedes, Vector2.up, Vector2.one, new Vector2(0.5f, 1),
            Vector2.zero, new Vector2(-2 * UIRapida.Esp2, AltoSelector));
        opcionCampus = Opcion(selectorSedes, "Cajicá", 0, 0.235f, () => CambiarSede(false));
        opcionCalle = Opcion(selectorSedes, "Calle 100", 0.235f, 0.5f, () => CambiarSede(true));
        opcionPlano = Opcion(selectorSedes, "Simplificada", 0.52f, 0.84f, () => CambiarVista(false));
        opcion3D = Opcion(selectorSedes, "3D", 0.84f, 1, () => CambiarVista(true));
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
        UIRapida.Estirar(rt, 0, AltoSelector);
        rt.gameObject.AddComponent<CanvasRenderer>();
        return rt.gameObject.AddComponent<PlanoSede>();
    }

    private static Button Opcion(RectTransform padre, string texto, float desde, float hasta, UnityAction alTocar)
    {
        Button b = UIRapida.Boton(padre, texto, texto, UIRapida.TamCuerpo, UIRapida.Verde,
            UIRapida.SobreColor, null, alTocar);
        UIRapida.Redondear(b.image);
        RectTransform rt = (RectTransform)b.transform;
        rt.anchorMin = new Vector2(desde, 0);
        rt.anchorMax = new Vector2(hasta, 1);
        rt.offsetMin = new Vector2(UIRapida.Esp1, UIRapida.Esp2);
        rt.offsetMax = -rt.offsetMin;
        return b;
    }

    private void CrearZoom(RectTransform marco, PlanoSede plano, bool conGPS)
    {
        var grupo = UIRapida.Rect("ControlesPlano", marco);
        UIRapida.Anclar(grupo, Vector2.zero, Vector2.right, new Vector2(0.5f, 0),
            Vector2.zero, new Vector2(-UIRapida.Esp4, AltoSelector));
        Opcion(grupo, "Encuadrar", 0, 0.34f, plano.Encuadrar);
        if (conGPS)
            Opcion(grupo, "Mi ubicación", 0.34f, 0.69f, () =>
            {
                plano.CentrarOrigen();
                AvisarSiUbicacionAproximada();
            });
        Opcion(grupo, "−", 0.7f, 0.85f, () => plano.Acercar(0.75f));
        Opcion(grupo, "+", 0.85f, 1, () => plano.Acercar(1f / 0.75f));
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
        UIRapida.Estirar(proyeccion, 0, AltoSelector);
        var baseMapa = UIRapida.Rect("Suelo", proyeccion).gameObject.AddComponent<RawImage>();
        baseMapa.texture = imagen;
        baseMapa.raycastTarget = false;
        planoCalle = CrearPlano(marcoCalle);
        planoCalle.ConfigurarCalle(redCalle, baseMapa, ElegirNodoCalle);
        CrearZoom(marcoCalle, planoCalle, false);

        // Dejar libre la ventana central para los gestos nativos de CamaraMapa.
        fondoCabecera = UIRapida.Panel("FondoCabecera", panelCalle, UIRapida.FondoCampo).rectTransform;
        UIRapida.Anclar(fondoCabecera, Vector2.up, Vector2.one, Vector2.up, Vector2.zero, Vector2.zero);
        var pie = UIRapida.Panel("FondoControles", panelCalle, UIRapida.FondoCampo).rectTransform;
        UIRapida.Anclar(pie, Vector2.zero, Vector2.right, Vector2.zero, Vector2.zero, new Vector2(0, AltoSelector));
        var controles = marcoCalle.Find("ControlesPlano");
        var fondoZoom = UIRapida.Panel("FondoZoom", marcoCalle, UIRapida.FondoCampo).rectTransform;
        UIRapida.Anclar(fondoZoom, Vector2.zero, Vector2.right, Vector2.zero, Vector2.zero, new Vector2(0, AltoSelector));
        controles.SetAsLastSibling();
        creditosCalle = UIRapida.Texto(controles, "Cartografia", "", UIRapida.TamMinimo,
            UIRapida.Oscuro, null, false, TextAlignmentOptions.Center);
        UIRapida.Anclar(creditosCalle.rectTransform, new Vector2(0.34f, 0), new Vector2(0.70f, 1),
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        creditosCalle.raycastTarget = true;
        creditosCalle.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            Application.OpenURL("https://www.openstreetmap.org/copyright"));

        var titulo = UIRapida.Panel("Cabecera", panelCalle, UIRapida.Verde);
        UIRapida.Anclar(titulo.rectTransform, Vector2.up, Vector2.one, Vector2.up,
            Vector2.zero, new Vector2(0, UIRapida.AltoBarraSuperior));
        var nombre = UIRapida.Texto(titulo.transform, "Titulo", "UMNG · Calle 100",
            UIRapida.TamTitulo, UIRapida.SobreColor, null, true);
        UIRapida.Estirar(nombre.rectTransform, UIRapida.Margen, 0, 265);
        Opcion(titulo.rectTransform, "Menú", 0.76f, 0.98f, () => ui.IrRaiz(PMenu));

        indicacionCalle = UIRapida.Texto(panelCalle, "Indicacion", "", UIRapida.TamCuerpo,
            UIRapida.Oscuro, null, true, TextAlignmentOptions.Center);
        UIRapida.Anclar(indicacionCalle.rectTransform, Vector2.up, Vector2.one, Vector2.up,
            new Vector2(UIRapida.Margen, -UIRapida.AltoBarraSuperior), new Vector2(-2 * UIRapida.Margen, 150));

        accesosCalle = UIRapida.Rect("Lugares", panelCalle);
        UIRapida.Anclar(accesosCalle, Vector2.up, Vector2.one, new Vector2(0.5f, 1),
            new Vector2(0, -300), new Vector2(-UIRapida.Esp4, AltoSelector));
        Opcion(accesosCalle, "Biblioteca", 0, 0.34f, () => ElegirCercano(redCalle.biblioteca.x, redCalle.biblioteca.y));
        Opcion(accesosCalle, "Canchas", 0.34f, 0.65f, () => ElegirCercano(146, 339));
        Opcion(accesosCalle, "Parqueadero", 0.65f, 1, () => ElegirCercano(466, 356));

        var acciones = UIRapida.Rect("RutaCalle100", panelCalle);
        UIRapida.Anclar(acciones, Vector2.zero, Vector2.right, new Vector2(0.5f, 0),
            Vector2.zero, new Vector2(-UIRapida.Esp4, AltoSelector));
        invertirCalle = Opcion(acciones, "Invertir ruta", 0, 0.5f, () =>
        {
            (inicioCalle, finCalle) = (finCalle, inicioCalle);
            ActualizarRutaCalle();
        });
        reiniciarCalle = Opcion(acciones, "Reiniciar", 0.5f, 1, ReiniciarCalle);
        ActualizarRutaCalle();
    }

    private void ElegirCercano(float x, float y)
    {
        // Los accesos rápidos terminan sobre la red trazada, incluso si la referencia
        // (p. ej. el centro de la biblioteca) está en el interior de un edificio.
        float mejor = float.PositiveInfinity;
        int indice = -1;
        for (int i = 0; i < redCalle.nodos.Length; i++)
        {
            var n = redCalle.nodos[i];
            float d = new Vector2(n.x - x, n.y - y).sqrMagnitude;
            if (d >= mejor) continue;
            mejor = d;
            indice = i;
        }
        if (indice >= 0) ElegirNodoCalle(indice);
    }

    private void ElegirNodoCalle(int indice)
    {
        if (inicioCalle < 0) inicioCalle = indice;
        else if (inicioCalle == indice)
        {
            ui.Avisar("Elige un punto de llegada distinto del origen.");
            return;
        }
        else finCalle = indice;
        ActualizarRutaCalle();
    }

    private void ReiniciarCalle()
    {
        inicioCalle = finCalle = -1;
        ActualizarRutaCalle();
        planoCalle.Encuadrar();
    }

    private bool AtrasCalle()
    {
        if (inicioCalle < 0) return false;
        if (finCalle >= 0) finCalle = -1;
        else inicioCalle = -1;
        ActualizarRutaCalle();
        return true;
    }

    private void ActualizarRutaCalle()
    {
        var pasos = finCalle < 0 ? new List<int>() : redCalle.Ruta(inicioCalle, finCalle);
        planoCalle.Trazar(inicioCalle, finCalle, pasos);
        UIRapida.EstadoDeshabilitado(invertirCalle, pasos.Count == 0);
        UIRapida.EstadoDeshabilitado(reiniciarCalle, inicioCalle < 0);
        if (inicioCalle < 0) indicacionCalle.text = "Elige el origen en los caminos o accesos rápidos.";
        else if (finCalle < 0) indicacionCalle.text = "Origen en azul. Toca un punto de llegada.";
        else if (pasos.Count == 0) indicacionCalle.text = "Sin conexión. Elige otro destino.";
        else indicacionCalle.text = "Origen en azul · Destino en rojo\nToca otro punto para cambiar el destino.";
    }

    private void CambiarSede(bool calle)
    {
        if (calle == enCalle100) return;
        if (calle && planoCalle == null) { ui.Avisar("No se pudo cargar el plano de Calle 100."); return; }
        CerrarCapasExcepto(Capa.Ninguna);
        enCalle100 = calle;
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
        UIRapida.MarcarSeleccion(opcionCampus, !enCalle100);
        UIRapida.MarcarSeleccion(opcionCalle, enCalle100);
        UIRapida.MarcarSeleccion(opcionPlano, !vista3D);
        UIRapida.MarcarSeleccion(opcion3D, vista3D);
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
        CamaraMapa.Despertar();
    }

    private void LateUpdate()
    {
        if (selectorSedes == null || !selectorSedes.gameObject.activeInHierarchy) return;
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
        float tope = margenSuperior + AltoSelector;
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
            fondoCabecera.sizeDelta = new Vector2(0, tope);
            float fila = margenSuperior - AltoSelector;
            accesosCalle.anchoredPosition = new Vector2(0, -fila);
            indicacionCalle.rectTransform.sizeDelta = new Vector2(-2 * UIRapida.Margen, fila - UIRapida.AltoBarraSuperior);
            UIRapida.Estirar(marcoCalle, 0, AltoSelector, 0, tope);
            mapaCalle.AjustarMarco();
        }
    }
}

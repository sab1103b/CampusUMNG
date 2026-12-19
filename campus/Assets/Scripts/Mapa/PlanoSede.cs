using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Plano táctil con coordenadas locales. La cámara del plano es independiente por sede.</summary>
[DefaultExecutionOrder(200)]
public sealed partial class PlanoSede : MaskableGraphic, IDragHandler, IPointerClickHandler,
    IPointerDownHandler, IPointerUpHandler, IScrollHandler
{
    private RedPlano calle;
    private RawImage suelo;
    private LugaresService datos;
    private ComoLlegarController guia;
    private UbicacionController gps;
    private Action<LugaresService.Lugar> elegir;
    private Action<int> elegirNodo;
    private readonly Dictionary<int, Vector2> nodos = new Dictionary<int, Vector2>();
    private readonly List<(Vector2 a, Vector2 b)> caminos = new List<(Vector2, Vector2)>();
    private readonly List<Vector2> ruta = new List<Vector2>();
    private readonly List<Vector2> lugares = new List<Vector2>();
    private readonly List<TMP_Text> nombres = new List<TMP_Text>();
    private readonly List<Rect> ocupadas = new List<Rect>();
    private LugaresService.RedDto redCargada;
    private List<LugaresService.Lugar> listaCargada;
    private RedCaminos.Ruta rutaCargada;
    private int seleccionado = -1;
    private bool seguirOrigen;
    private Vector2? origen;
    private Vector2? destino;
    private Vector2 centro, dimensiones, foco;
    private float zoom = 1f;
    private float escala;
    private Vector2 tamAnterior;
    private MapaCalle100 mapa3D;
    internal bool EnMapa3D => mapa3D != null;
    private readonly DetectorToque toque = new DetectorToque();
    private readonly Dictionary<Vector2, Vector3> mundo = new Dictionary<Vector2, Vector3>();
    private readonly Dictionary<Vector2, Vector2> pantalla = new Dictionary<Vector2, Vector2>();
    private int poseAnterior = -1;
    private static readonly Vector2 Oculto = new Vector2(-100000, -100000);

    public void ConfigurarCampus(LugaresService servicio, ComoLlegarController controlador,
                                 UbicacionController ubicacion, Action<LugaresService.Lugar> alElegir)
    {
        datos = servicio;
        guia = controlador;
        gps = ubicacion;
        elegir = alElegir;
        ActualizarCampus();
    }

    public void ConfigurarCalle(RedPlano red, RawImage imagen, Action<int> alElegir)
    {
        calle = red;
        suelo = imagen;
        elegirNodo = alElegir;
        dimensiones = new Vector2(red.ancho, red.alto);
        centro = foco = dimensiones / 2f;
        RecargarTramos();
    }

    internal void RecargarTramos()
    {
        RedPlano red = calle;
        caminos.Clear();
        for (int i = 0; i < red.nodos.Length; i++)
        {
            nodos[i] = Pixel(red.nodos[i]);
            foreach (int j in red.Vecinos(i))
                if (j > i) caminos.Add((nodos[i], Pixel(red.nodos[j])));
        }
        ActualizarVista();
    }

    private Vector2 Pixel(RedPlano.Punto p) => new Vector2(p.x, calle.alto - p.y);

    internal void MostrarMapa(MapaCalle100 mapa)
    {
        moverAccesosPath = true;
        mapa3D = mapa;
        suelo.gameObject.SetActive(mapa == null);
        raycastTarget = mapa == null;
        dedos.Clear();
        toque.Reiniciar();
        if (mapa != null) ProyectarRed();
        else ActualizarVista();
    }

    internal void ProyectarRed()
    {
        mundo.Clear();
        foreach (var p in nodos.Values) mundo[p] = mapa3D.Posicion(p.x, calle.alto - p.y);
        if (puntoGps.HasValue)
        {
            Vector2 g = puntoGps.Value;
            mundo[g] = mapa3D.Posicion(g.x, calle.alto - g.y);
        }
        pantalla.Clear();
        poseAnterior = -1;
        SetVerticesDirty();
    }

    private void ProyectarPantalla()
    {
        poseAnterior = CamaraMapa.VersionPose;
        foreach (var par in mundo)
        {
            Vector3 pixel = mapa3D.Camara.WorldToScreenPoint(par.Value);
            pantalla[par.Key] = pixel.z > mapa3D.Camara.nearClipPlane &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, pixel, null, out var local)
                ? local : Oculto;
        }
    }

    private Vector2? puntoGps;

    internal void PosicionarGps(RedPlano.Ajuste? lectura)
    {
        puntoGps = lectura.HasValue ? new Vector2(lectura.Value.x, calle.alto - lectura.Value.y) : (Vector2?)null;
        if (mapa3D != null) ProyectarRed();
        SetVerticesDirty();
    }

    public void Trazar(int inicio, int fin, List<int> pasos, bool conGps = false, bool encuadrar = true)
    {
        origen = inicio < 0 ? (Vector2?)null : nodos[inicio];
        destino = fin < 0 ? (Vector2?)null : nodos[fin];
        ruta.Clear();
        if (conGps && puntoGps.HasValue)
        {
            origen = puntoGps;
            ruta.Add(puntoGps.Value);
        }
        foreach (int i in pasos) ruta.Add(nodos[i]);
        if (fin >= 0 && encuadrar) Encuadrar();
        SetVerticesDirty();
    }

    // Proyección local en metros, centrada cerca de Cajicá para conservar precisión en float.
    private static Vector2 Local(double lat, double lon) =>
        new Vector2((float)((lon + 74.012) * 110905), (float)((lat - 4.943) * 111320));

    private void CargarCampus()
    {
        redCargada = datos.Red;
        listaCargada = datos.Lugares;
        nodos.Clear();
        caminos.Clear();
        lugares.Clear();
        var limites = new Bounds();
        foreach (var n in redCargada.nodos)
        {
            Vector2 punto = Local(n.latitud, n.longitud);
            if (nodos.Count == 0) limites.center = punto;
            limites.Encapsulate(punto);
            nodos[n.id] = punto;
        }
        foreach (var e in redCargada.conexiones)
            if (nodos.TryGetValue(e.nodo_a, out var a) && nodos.TryGetValue(e.nodo_b, out var b))
                caminos.Add((a, b));

        foreach (var lugar in listaCargada)
        {
            Vector2 p = Local(lugar.latitud, lugar.longitud);
            limites.Encapsulate(p);
            lugares.Add(p);
            if (nombres.Count < lugares.Count)
            {
                var t = UIRapida.Texto(transform, "Lugar", "", UIRapida.TamMinimo,
                    UIRapida.Oscuro, null, true, TextAlignmentOptions.Center);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.overflowMode = TextOverflowModes.Ellipsis;
                t.richText = false;
                nombres.Add(t);
            }
            nombres[lugares.Count - 1].text = lugar.nombre;
        }
        for (int i = lugares.Count; i < nombres.Count; i++) nombres[i].gameObject.SetActive(false);
        centro = limites.center;
        dimensiones = Vector2.Max(limites.size, new Vector2(20, 20));
        Encuadrar();
    }

    private void LateUpdate()
    {
        if (mapa3D != null)
        {
            if (poseAnterior != CamaraMapa.VersionPose) SetVerticesDirty();
            if (toque.Actualizar(out var pixel) &&
                RectTransformUtility.RectangleContainsScreenPoint(rectTransform, pixel) &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, pixel, null, out var punto))
            {
                ProyectarPantalla();
                ElegirPunto(punto, null);
            }
        }
        if (datos != null) ActualizarCampus();
        if (tamAnterior != rectTransform.rect.size) ActualizarVista();
        AcomodarAccesosPath();
    }

    private void ActualizarCampus()
    {
        if (datos.Red?.nodos == null || datos.Red.conexiones == null) return;
        if (redCargada != datos.Red || listaCargada != datos.Lugares) CargarCampus();
        Vector2? posicion = null;
        if (guia.OrigenManual.HasValue) posicion = Local(guia.OrigenManual.Value.x, guia.OrigenManual.Value.y);
        else if (gps != null && gps.TieneOrigen) posicion = Local(gps.UbicacionActual.x, gps.UbicacionActual.y);
        if (origen != posicion)
        {
            origen = posicion;
            if (seguirOrigen && origen.HasValue)
            {
                foco = origen.Value;
                ActualizarVista();
            }
            else SetVerticesDirty();
        }

        var nueva = guia.UltimaRuta;
        var lugar = guia.DestinoVisible;
        int id = lugar != null ? lugar.id : -1;
        if (nueva == rutaCargada && id == seleccionado) return;
        bool cambio = id != seleccionado || (rutaCargada == null && nueva != null);
        seleccionado = id;
        rutaCargada = nueva;
        ruta.Clear();
        if (nueva != null)
            foreach (var p in nueva.puntos) ruta.Add(Local(p.x, p.y));

        destino = lugar == null ? (Vector2?)null : Local(lugar.latitud, lugar.longitud);
        if (ruta.Count > 0) destino = ruta[ruta.Count - 1];
        if (cambio && destino.HasValue) Encuadrar();
        else ActualizarVista();
    }

    public void Encuadrar()
    {
        if (mapa3D != null) { mapa3D.Encuadrar(); return; }
        seguirOrigen = false;
        zoom = 1;
        foco = centro;
        if (ruta.Count == 0 && destino.HasValue)
        {
            foco = destino.Value;
            zoom = 2f;
        }
        if (ruta.Count > 1)
        {
            var limites = new Bounds(ruta[0], Vector3.zero);
            foreach (var p in ruta) limites.Encapsulate(p);
            foco = limites.center;
            zoom = Mathf.Clamp(0.74f * Mathf.Min(dimensiones.x / Mathf.Max(limites.size.x, 1),
                                                dimensiones.y / Mathf.Max(limites.size.y, 1)), 1, 6);
        }
        ActualizarVista();
    }

    public void CentrarOrigen()
    {
        if (!origen.HasValue) { Encuadrar(); return; }
        seguirOrigen = true;
        foco = origen.Value;
        zoom = Mathf.Max(zoom, 2f);
        ActualizarVista();
    }

    private Vector2 Proyectar(Vector2 p) => mapa3D == null ? (p - foco) * escala : pantalla.TryGetValue(p, out var v) ? v : Oculto;

    private void ActualizarVista()
    {
        moverAccesosPath = true;
        tamAnterior = rectTransform.rect.size;
        if (tamAnterior.x <= 0 || tamAnterior.y <= 0 || dimensiones.x <= 0) return;
        escala = zoom * 0.91f * Mathf.Min(tamAnterior.x / dimensiones.x, tamAnterior.y / dimensiones.y);
        Vector2 margen = dimensiones * 0.5f;
        foco = Vector2.Min(centro + margen, Vector2.Max(centro - margen, foco));
        if (suelo != null)
        {
            suelo.rectTransform.sizeDelta = dimensiones * escala;
            suelo.rectTransform.anchoredPosition = (centro - foco) * escala;
        }
        ColocarNombres();
        SetVerticesDirty();
    }

    private void ColocarNombres()
    {
        if (listaCargada == null) return;
        ocupadas.Clear();
        for (int i = 0; i < lugares.Count; i++)
        {
            TMP_Text t = nombres[i];
            Vector2 pos = Proyectar(lugares[i]) + new Vector2(0, -35);
            Vector2 tam = new Vector2(Mathf.Min(t.preferredWidth + 16, 330), 36);
            Rect caja = new Rect(pos - tam / 2, tam);
            bool cabe = rectTransform.rect.Contains(caja.min) && rectTransform.rect.Contains(caja.max);
            for (int j = 0; cabe && j < lugares.Count; j++)
                if (j != i && caja.Contains(Proyectar(lugares[j]))) cabe = false;
            foreach (Rect otra in ocupadas)
                if (otra.Overlaps(caja)) { cabe = false; break; }
            t.gameObject.SetActive(cabe);
            if (!cabe) continue;
            ocupadas.Add(caja);
            t.rectTransform.sizeDelta = tam;
            t.rectTransform.anchoredPosition = pos;
        }
    }

    public void Acercar(float factor)
    {
        if (mapa3D != null) mapa3D.Acercar(factor);
        else CambiarZoom(factor, Vector2.zero);
    }

    private void CambiarZoom(float factor, Vector2 ancla)
    {
        if (escala <= 0) return;
        float nuevo = Mathf.Clamp(zoom * factor, 0.85f, 10f);
        foco += (ancla / escala) * (1f - zoom / nuevo);
        zoom = nuevo;
        ActualizarVista();
    }

    private Vector2 Posicion(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out var p);
        return p;
    }

    public void OnScroll(PointerEventData e) => CambiarZoom(Mathf.Pow(1.15f, e.scrollDelta.y), Posicion(e));

    private readonly Dictionary<int, Vector2> dedos = new Dictionary<int, Vector2>();
    private bool pellizco;

    public void OnPointerDown(PointerEventData e)
    {
        dedos[e.pointerId] = Posicion(e);
        pellizco = dedos.Count > 1;
    }

    public void OnPointerUp(PointerEventData e) => dedos.Remove(e.pointerId);

    protected override void OnDisable()
    {
        dedos.Clear();
        base.OnDisable();
    }

    public void OnDrag(PointerEventData e)
    {
        if (escala <= 0 || !dedos.TryGetValue(e.pointerId, out var antes)) return;
        Vector2 ahora = Posicion(e);
        dedos[e.pointerId] = ahora;
        foreach (var otro in dedos)
        {
            if (otro.Key == e.pointerId) continue;
            float inicio = Vector2.Distance(antes, otro.Value);
            if (inicio > 1) CambiarZoom(Vector2.Distance(ahora, otro.Value) / inicio, otro.Value);
            return;
        }
        seguirOrigen = false;
        foco -= (ahora - antes) / escala;
        ActualizarVista();
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (pellizco || e.dragging || escala <= 0 || e.button != PointerEventData.InputButton.Left) return;
        if (mapa3D == null) ElegirPunto(Posicion(e), e);
    }

    private void ElegirPunto(Vector2 p, PointerEventData e)
    {
        int indice = -1;
        float radio = UIRapida.ToqueMinimo / 2;
        int cantidad = calle != null ? calle.nodos.Length : lugares.Count;
        for (int i = 0; i < cantidad; i++)
        {
            float distancia = Vector2.Distance(p, Proyectar(calle != null ? nodos[i] : lugares[i]));
            if (distancia < radio) { indice = i; radio = distancia; }
        }
        if (calle == null)
        {
            for (int i = 0; i < lugares.Count; i++)
                if (nombres[i].gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(
                    nombres[i].rectTransform, e.position, e.pressEventCamera))
                {
                    indice = i;
                    break;
                }
        }
        if (indice < 0) return;
        if (calle != null) elegirNodo(indice);
        else elegir(listaCargada[indice]);
    }
}

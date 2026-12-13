using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Plano táctil con coordenadas locales. La cámara del plano es independiente por sede.</summary>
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
    private Quaternion rotacion = Quaternion.identity;
    private bool volumen;
    private Vector2 tamAnterior;
    private const float Inclinacion = 46f;
    private const float Giro = -18f;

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
        for (int i = 0; i < red.nodos.Length; i++)
        {
            nodos[i] = Pixel(red.nodos[i]);
            foreach (int j in red.Vecinos(i))
                if (j > i) caminos.Add((nodos[i], Pixel(red.nodos[j])));
        }
        ActualizarVista();
    }

    private Vector2 Pixel(RedPlano.Punto p) => new Vector2(p.x, calle.alto - p.y);

    public void MostrarVolumen(bool activo)
    {
        volumen = activo;
        rotacion = activo ? Quaternion.Euler(Inclinacion, 0, Giro) : Quaternion.identity;
        ActualizarVista();
    }

    public void Trazar(int inicio, int fin, List<int> pasos)
    {
        origen = inicio < 0 ? (Vector2?)null : nodos[inicio];
        destino = fin < 0 ? (Vector2?)null : nodos[fin];
        ruta.Clear();
        foreach (int i in pasos) ruta.Add(nodos[i]);
        if (fin >= 0) Encuadrar();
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
        if (datos != null) ActualizarCampus();
        if (tamAnterior != rectTransform.rect.size) ActualizarVista();
    }

    private void ActualizarCampus()
    {
        if (datos.Red?.nodos == null || datos.Red.conexiones == null) return;
        if (redCargada != datos.Red || listaCargada != datos.Lugares) CargarCampus();
        Vector2? posicion = null;
        if (gps != null && gps.TieneOrigen) posicion = Local(gps.UbicacionActual.x, gps.UbicacionActual.y);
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

    private Vector2 Proyectar(Vector2 p, float altura = 0)
    {
        Vector2 d = p - foco;
        return (Vector2)(rotacion * new Vector3(d.x, d.y, -altura)) * escala;
    }

    private Vector2 DesproyectarDelta(Vector2 d)
    {
        if (volumen) d.y /= Mathf.Cos(Inclinacion * Mathf.Deg2Rad);
        return Quaternion.Euler(0, 0, volumen ? -Giro : 0) * (d / escala);
    }

    private void ActualizarVista()
    {
        tamAnterior = rectTransform.rect.size;
        if (tamAnterior.x <= 0 || tamAnterior.y <= 0 || dimensiones.x <= 0) return;
        Vector3 ejeX = rotacion * Vector3.right * dimensiones.x;
        Vector3 ejeY = rotacion * Vector3.up * dimensiones.y;
        float ancho = Mathf.Abs(ejeX.x) + Mathf.Abs(ejeY.x);
        float alto = Mathf.Abs(ejeX.y) + Mathf.Abs(ejeY.y);
        escala = zoom * 0.91f * Mathf.Min(tamAnterior.x / ancho, tamAnterior.y / alto);
        Vector2 margen = dimensiones * 0.5f;
        foco = Vector2.Min(centro + margen, Vector2.Max(centro - margen, foco));
        if (suelo != null)
        {
            // La imagen queda coplanaria con el canvas aun con mucho zoom.
            // Giro en Z seguido de compresión vertical = proyección del suelo.
            suelo.transform.parent.localScale = new Vector3(1, volumen ? Mathf.Cos(Inclinacion * Mathf.Deg2Rad) : 1, 1);
            suelo.rectTransform.localRotation = Quaternion.Euler(0, 0, volumen ? Giro : 0);
            suelo.rectTransform.sizeDelta = dimensiones * escala;
            suelo.rectTransform.anchoredPosition = suelo.rectTransform.localRotation * ((centro - foco) * escala);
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

    public void Acercar(float factor) => CambiarZoom(factor, Vector2.zero);

    private void CambiarZoom(float factor, Vector2 ancla)
    {
        if (escala <= 0) return;
        float nuevo = Mathf.Clamp(zoom * factor, 0.85f, 10f);
        foco += DesproyectarDelta(ancla) * (1f - zoom / nuevo);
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
        foco -= DesproyectarDelta(ahora - antes);
        ActualizarVista();
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (pellizco || e.dragging || escala <= 0 || e.button != PointerEventData.InputButton.Left) return;
        Vector2 p = Posicion(e);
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

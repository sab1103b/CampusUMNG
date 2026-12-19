using System;
using System.Collections.Generic;
using Mapbox.Unity.Map;
using Mapbox.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Toque = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>
/// Puntos de los lugares del campus sobre el mapa 3D de Cajicá: un círculo por lugar, del color de su categoría
/// (el mismo de la vista simplificada), SIN nombre. Al tocar un punto se llama a "alElegir" con ese lugar
/// (la interfaz abre su ficha, igual que en la vista 2D). Cada punto es un cartel que mira a la cámara, con un
/// tamaño mínimo en pantalla para que siga siendo tocable al alejarse. Solo está activo en 3D de Cajicá
/// (Mostrar); apagado no dibuja ni lee toques. Se redibuja solo cuando la base de datos recarga los lugares.
/// </summary>
public class PinesMapa3D : MonoBehaviour
{
    private const float DiametroM = 6f;          // tamaño real del punto
    private const float DiametroMinimoPx = 26f;  // y nunca menos de esto en pantalla
    private const float AlturaM = 8f;            // se levanta del suelo para no quedar dentro de los edificios
    private const float ProporcionRelleno = 0.68f;
    private const float ToqueMaxSegundos = 0.45f;
    private const float ToqueMaxPixeles = 24f;

    private AbstractMap mapa;
    private LugaresService lugares;
    private Camera cam;
    private Action<LugaresService.Lugar> alElegir;

    private sealed class Punto { public LugaresService.Lugar lugar; public Transform raiz; }
    private readonly List<Punto> puntos = new List<Punto>();
    private Sprite circulo;
    private Material material;
    private bool mapaListo, visible, geometriaSucia = true;
    private int versionPose = -1, altoPantalla;

    // Toque en curso: solo cuenta como "tocar" si es un dedo, sin moverse y corto (si no, es arrastrar el mapa)
    private bool candidato;
    private Vector2 inicio;
    private float tiempoInicio;

    public void Configurar(AbstractMap mapaCampus, LugaresService servicio, CamaraMapa camara, bool mapaYaIniciado,
                           Action<LugaresService.Lugar> elegir)
    {
        Desuscribir();
        mapa = mapaCampus;
        lugares = servicio;
        cam = camara != null ? camara.GetComponent<Camera>() : null;
        alElegir = elegir;
        mapaListo |= mapaYaIniciado;
        if (mapa != null) { mapa.OnInitialized += AlIniciarMapa; mapa.OnUpdated += Reubicar; }
        if (lugares != null) lugares.LugaresCargados += AlCargarLugares;
        gameObject.SetActive(false);   // oculto hasta que la vista 3D de Cajicá lo pida
        Redibujar();
    }

    /// <summary>Muestra u oculta todos los puntos (y la lectura de toques).</summary>
    public void Mostrar(bool mostrar)
    {
        if (visible == mostrar) return;
        visible = mostrar;
        candidato = false;
        gameObject.SetActive(mostrar);
        if (mostrar) { geometriaSucia = true; Redibujar(); CamaraMapa.Despertar(); }
    }

    private void AlIniciarMapa() { mapaListo = true; Redibujar(); }
    private void AlCargarLugares(List<LugaresService.Lugar> _) => Redibujar();
    private void Reubicar() { geometriaSucia = true; Ubicar(); }

    private void Desuscribir()
    {
        if (mapa != null) { mapa.OnInitialized -= AlIniciarMapa; mapa.OnUpdated -= Reubicar; }
        if (lugares != null) lugares.LugaresCargados -= AlCargarLugares;
    }

    private void OnDestroy()
    {
        Desuscribir();
        if (material != null) Destroy(material);
        if (circulo != null) { Destroy(circulo.texture); Destroy(circulo); }
    }

    private void Redibujar()
    {
        if (!mapaListo || lugares == null || cam == null) return;
        if (!visible) { BorrarPuntos(); return; }   // apagado: se crean al mostrarlos
        BorrarPuntos();
        PrepararRecursos();
        foreach (LugaresService.Lugar l in lugares.Lugares)
        {
            if (l == null || (l.latitud == 0d && l.longitud == 0d)) continue;
            Transform raiz = new GameObject("Punto_" + l.id).transform;
            raiz.SetParent(transform, false);
            Pieza(raiz, Color.white, 1f, 0);
            Pieza(raiz, ColorDe(l.categoria), ProporcionRelleno, 1);
            puntos.Add(new Punto { lugar = l, raiz = raiz });
        }
        geometriaSucia = true;
        Ubicar();
        CamaraMapa.Despertar();
    }

    private void BorrarPuntos()
    {
        foreach (Punto p in puntos) if (p.raiz != null) Destroy(p.raiz.gameObject);
        puntos.Clear();
    }

    private void Pieza(Transform padre, Color color, float proporcion, int orden)
    {
        GameObject go = new GameObject(orden == 0 ? "Borde" : "Relleno");
        go.transform.SetParent(padre, false);
        go.transform.localScale = new Vector3(proporcion, proporcion, 1f);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = circulo;
        r.color = color;
        r.sharedMaterial = material;
        r.sortingOrder = 100 + orden;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // Color por categoría: el mismo que los puntos de la vista simplificada
    private static Color ColorDe(string categoria) => PlanoSede.ColorCategoria(categoria);

    private void PrepararRecursos()
    {
        if (circulo == null)
        {
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "PuntoCampus", wrapMode = TextureWrapMode.Clamp };
            Color32[] px = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    byte a = (byte)(255f * Mathf.Clamp01(c - d + 0.5f));   // borde suavizado de 1 px
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            circulo = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);   // mide 1 unidad
        }
        if (material == null)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s != null)
            {
                material = new Material(s) { name = "PuntosCampus" };
                material.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);   // se ven aunque haya un edificio delante
            }
        }
    }

    // Posición en el mapa (cambia solo si el mapa se actualiza)
    private void Ubicar()
    {
        if (!mapaListo || mapa == null) return;
        float altura = AlturaM * GeoMapa.UnidadesPorMetro(mapa);
        foreach (Punto p in puntos)
        {
            if (p.raiz == null) continue;
            Vector3 suelo = mapa.GeoToWorldPosition(new Vector2d(p.lugar.latitud, p.lugar.longitud), false);
            p.raiz.position = new Vector3(suelo.x, altura, suelo.z);
        }
    }

    private void Update()
    {
        if (!visible || cam == null || puntos.Count == 0) return;

        // Escala y giro solo cuando la cámara se movió (o cambió la pantalla)
        if (geometriaSucia || versionPose != CamaraMapa.VersionPose || altoPantalla != Screen.height)
        {
            geometriaSucia = false;
            versionPose = CamaraMapa.VersionPose;
            altoPantalla = Screen.height;
            float diametro = DiametroM * GeoMapa.UnidadesPorMetro(mapa);
            Quaternion giro = cam.transform.rotation;
            float altoPx = Mathf.Max(1, cam.pixelHeight);
            float tanMedio = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            foreach (Punto p in puntos)
            {
                if (p.raiz == null) continue;
                float porPixel = cam.orthographic ? 2f * cam.orthographicSize / altoPx
                                                  : 2f * Vector3.Distance(cam.transform.position, p.raiz.position) * tanMedio / altoPx;
                float escala = Mathf.Max(diametro, DiametroMinimoPx * porPixel);
                p.raiz.localScale = new Vector3(escala, escala, escala);
                p.raiz.rotation = giro;
            }
        }

        if (TocoTerminado(out Vector2 pos)) Elegir(pos);
    }

    // true el cuadro en que un toque corto, sin moverse y fuera de la interfaz termina; pos = dónde
    private bool TocoTerminado(out Vector2 pos)
    {
        pos = default;
        var toques = Toque.activeTouches;
        if (toques.Count > 0)
        {
            if (toques.Count > 1) { candidato = false; return false; }   // pellizco: no es un toque
            Toque t = toques[0];
            switch (t.phase)
            {
                case UnityEngine.InputSystem.TouchPhase.Began:
                    Empezar(t.screenPosition);
                    break;
                case UnityEngine.InputSystem.TouchPhase.Moved:
                case UnityEngine.InputSystem.TouchPhase.Stationary:
                    Seguir(t.screenPosition);
                    break;
                case UnityEngine.InputSystem.TouchPhase.Ended:
                    pos = t.screenPosition;
                    return Terminar(pos);
                default:
                    candidato = false;
                    break;
            }
            return false;
        }

        Mouse m = Mouse.current;
        if (m == null) return false;
        Vector2 p = m.position.ReadValue();
        if (m.leftButton.wasPressedThisFrame) Empezar(p);
        else if (m.leftButton.isPressed) Seguir(p);
        if (m.leftButton.wasReleasedThisFrame) { pos = p; return Terminar(p); }
        return false;
    }

    private void Empezar(Vector2 p)
    {
        candidato = !EntradaMapa.SobreUI(p);
        inicio = p;
        tiempoInicio = Time.unscaledTime;
    }

    private void Seguir(Vector2 p)
    {
        if (candidato && (p - inicio).sqrMagnitude > ToqueMaxPixeles * ToqueMaxPixeles) candidato = false;
    }

    private bool Terminar(Vector2 p)
    {
        bool ok = candidato && (p - inicio).sqrMagnitude <= ToqueMaxPixeles * ToqueMaxPixeles
                  && Time.unscaledTime - tiempoInicio <= ToqueMaxSegundos;
        candidato = false;
        return ok;
    }

    // El punto más cercano al toque, dentro de un radio cómodo para el dedo
    private void Elegir(Vector2 pos)
    {
        float radio = Mathf.Max(40f, Screen.height * 0.035f);
        Punto mejor = null;
        foreach (Punto p in puntos)
        {
            if (p.raiz == null) continue;
            Vector3 sp = cam.WorldToScreenPoint(p.raiz.position);
            if (sp.z <= 0f) continue;
            float d = Vector2.Distance(pos, new Vector2(sp.x, sp.y));
            if (d < radio) { radio = d; mejor = p; }
        }
        if (mejor != null) alElegir?.Invoke(mejor.lugar);
    }
}

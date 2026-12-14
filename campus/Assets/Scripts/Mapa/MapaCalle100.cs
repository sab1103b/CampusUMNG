using System.Collections.Generic;
using Mapbox.Unity.Map;
using Mapbox.Unity.MeshGeneration.Enums;
using Mapbox.Unity.Utilities;
using Mapbox.Utils;
using UnityEngine;

/// <summary>
/// Reutiliza la cámara, las subcapas building/road y la escala de la escena.
/// La malla local está fuera del alcance de la cámara de Cajicá para que los
/// mosaicos que aún se descargan nunca se dibujen encima de ella.
/// </summary>
internal sealed class MapaCalle100
{
    internal static readonly Vector2d Centro = new Vector2d(4.68306, -74.04194);
    private static readonly Vector3 OrigenLocal = new Vector3(3000, 0, 0);
    private const float EscalaLocal = 100f / 305.7481f; // prefabricado Map, zoom 17
    private readonly GeometriaCalle100 geometria = new GeometriaCalle100();
    private readonly AbstractMap mapa;
    private readonly CamaraMapa control;
    private readonly UbicacionController gps;
    private readonly PlanoSede plano;
    private GameObject local;
    private Mesh malla;
    private Vector2d centroAnterior;
    private float zoomAnterior, revisarEn;
    private bool solicitado, sinVolumen;
    private readonly List<MeshFilter> filtros = new List<MeshFilter>();
    private readonly Vector3[] bordes = new Vector3[4];
    public bool Activo { get; private set; }
    public bool EnLinea { get; private set; }
    public Camera Camara { get; }

    public MapaCalle100(AbstractMap mapa, CamaraMapa control, UbicacionController gps, PlanoSede plano)
    {
        this.mapa = mapa;
        this.control = control;
        this.gps = gps;
        this.plano = plano;
        Camara = control.GetComponent<Camera>();
    }

    public void Entrar()
    {
        if (Activo)
        {
            plano.MostrarMapa(this);
            return;
        }
        if (local == null)
        {
            var archivo = Resources.Load<TextAsset>("Sedes/GeometriaCalle100");
            local = geometria.Crear(archivo, out malla);
            local.transform.position = OrigenLocal;
            local.transform.localScale = Vector3.one * EscalaLocal;
        }
        sinVolumen = false;
        Activo = true;
        local.SetActive(true);
        if (gps != null) gps.MostrarMarcadorCampus(false);
        control.EntrarCalle(OrigenLocal, EscalaLocal);
        plano.MostrarMapa(this);
        revisarEn = 0;
        Actualizar();
    }

    public void Actualizar()
    {
        if (!Activo || EnLinea || sinVolumen || mapa == null || gps == null || !gps.MapaListo) return;
        if (!solicitado)
        {
            centroAnterior = mapa.CenterLatitudeLongitude;
            zoomAnterior = mapa.Zoom;
            solicitado = true;
            mapa.UpdateMap(Centro, zoomAnterior);
        }
        if (Time.unscaledTime < revisarEn) return;
        revisarEn = Time.unscaledTime + 0.4f;
        // El bloque principal cruza dos mosaicos y las canchas otros dos.
        // Si falla la red, se conserva la sede completa sin mezclar geometrías.
        if (!Cargado(4.68375, -74.04265) || !Cargado(4.68375, -74.04130) ||
            !Cargado(4.68240, -74.04265) || !Cargado(4.68240, -74.04130)) return;
        // Una respuesta de red válida también puede traer solo calles.
        // No abandonar la malla local por una capa sin edificios extruidos.
        if (!HayEdificios())
        {
            sinVolumen = true;
            return;
        }
        EnLinea = true;
        local.SetActive(false);
        control.TrasladarCalle(mapa.GeoToWorldPosition(Centro, false), GeoMapa.UnidadesPorMetro(mapa));
        if (plano.EnMapa3D) plano.ProyectarRed();
    }

    private bool HayEdificios()
    {
        var id = Conversions.LatitudeLongitudeToTileId(Centro.x, Centro.y, mapa.AbsoluteZoom);
        if (!mapa.MapVisualizer.ActiveTiles.TryGetValue(id, out var tile) || tile == null) return false;
        tile.GetComponentsInChildren(false, filtros);
        float minimo = GeoMapa.UnidadesPorMetro(mapa) * 1.5f;
        foreach (var filtro in filtros)
        {
            Mesh mesh = filtro.sharedMesh;
            if (mesh != null && mesh.bounds.size.y * Mathf.Abs(filtro.transform.lossyScale.y) > minimo)
                return true;
        }
        return false;
    }

    private bool Cargado(double lat, double lon)
    {
        var id = Conversions.LatitudeLongitudeToTileId(lat, lon, mapa.AbsoluteZoom);
        return mapa.MapVisualizer.ActiveTiles.TryGetValue(id, out var tile) && tile != null &&
               tile.VectorDataState == TilePropertyState.Loaded && tile.VectorData != null;
    }

    public void AjustarMarco()
    {
        if (!Activo || !plano.EnMapa3D) return;
        plano.rectTransform.GetWorldCorners(bordes);
        Vector2 a = RectTransformUtility.WorldToScreenPoint(null, bordes[0]);
        Vector2 b = RectTransformUtility.WorldToScreenPoint(null, bordes[2]);
        if (b.x <= a.x || b.y <= a.y) return;
        control.AjustarMarcoCalle(new Rect(a.x / Screen.width, a.y / Screen.height,
            (b.x - a.x) / Screen.width, (b.y - a.y) / Screen.height));
        plano.SetVerticesDirty();
    }

    public void Encuadrar() => control.EncuadrarCalle();

    public void Acercar(float factor)
    {
        if (factor > 1) control.ZoomMas();
        else control.ZoomMenos();
    }

    public void Salir()
    {
        if (!Activo) return;
        Activo = EnLinea = false;
        filtros.Clear();
        if (local != null) local.SetActive(false);
        if (plano != null) plano.MostrarMapa(null);
        if (control != null) control.SalirCalle();
        if (solicitado && mapa != null && mapa.isActiveAndEnabled)
            mapa.UpdateMap(centroAnterior, zoomAnterior);
        solicitado = false;
        if (gps != null) gps.MostrarMarcadorCampus(true);
    }

    public void Liberar()
    {
        Salir();
        if (local != null) Object.Destroy(local);
        if (malla != null) Object.Destroy(malla);
    }

    // El plano de material-extra no tiene escala uniforme. Se interpolan ejes
    // medidos en el sistema del predio (canchas, bloque, parqueadero y vía).
    // Son referencias aproximadas para la red dibujada, no lecturas de GPS.
    private static readonly float[] X = { 0, 79, 150, 229, 249, 297, 333, 441, 498, 530, 657, 709 };
    private static readonly float[] Este = { -98, -87, -66, -45, -40, -22, -11, 19, 38, 42, 75, 90 };
    private static readonly float[] Y = { 0, 57, 125, 168, 231, 278, 300, 337, 369, 418, 445, 536, 608 };
    private static readonly float[] Norte = { 72, 56, 32, 21, 3, -7, -12, -22, -31, -44, -49, -77, -93 };

    private static float Eje(float valor, float[] origen, float[] destino)
    {
        int i = 1;
        while (i < origen.Length - 1 && valor > origen[i]) i++;
        float t = Mathf.InverseLerp(origen[i-1], origen[i], valor);
        return Mathf.Lerp(destino[i-1], destino[i], t);
    }

    internal static Vector2d Coordenada(float x, float y)
    {
        float u = Eje(x, X, Este), v = Eje(y, Y, Norte);
        // En el acceso occidental el lindero se retranquea junto al edificio.
        float acceso = (1f - Mathf.InverseLerp(46, 107, x)) * (1f - Mathf.InverseLerp(249, 300, y));
        u = Mathf.Lerp(u, -83.7f, acceso);
        v = Mathf.Lerp(v, 3.5f, acceso);
        return new Vector2d(Centro.x + (0.897 * v - 0.442 * u) / 110580.0,
                            Centro.y + (0.897 * u + 0.442 * v) / 110950.0);
    }

    public Vector3 Posicion(float x, float y)
    {
        Vector2d geo = Coordenada(x, y);
        return EnLinea ? mapa.GeoToWorldPosition(geo, false) : local.transform.TransformPoint(geometria.Metros(geo));
    }
}

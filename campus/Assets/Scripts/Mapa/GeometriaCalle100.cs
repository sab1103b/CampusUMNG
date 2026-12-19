using System;
using System.Collections.Generic;
using Assets.Mapbox.Unity.MeshGeneration.Modifiers.MeshModifiers;
using Mapbox.Unity.Utilities;
using Mapbox.Utils;
using UnityEngine;

/// <summary>
/// Malla de respaldo del predio, en metros Mercator. Los contornos proceden de
/// OpenStreetMap (ODbL, ver GeometriaCalle100.json). Las alturas son ilustrativas.
/// Se triangula una vez con el mismo Earcut que usa el SDK de Mapbox.
/// </summary>
internal sealed class GeometriaCalle100
{
    [Serializable] private class Datos { public Elemento[] elementos; }
    [Serializable] private class Elemento
    {
        public string tipo;
        public float altura, ancho;
        public double[] latLon;
        public int[] patios;
    }

    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly Dictionary<Color, List<int>> indices = new Dictionary<Color, List<int>>();
    private readonly Vector2d centro = Conversions.LatLonToMeters(MapaCalle100.Centro);

    internal static Func<double, double, bool> Limite(TextAsset archivo)
    {
        var elementos = JsonUtility.FromJson<Datos>(archivo.text).elementos;
        var puntos = Array.Find(elementos, e => e.tipo == "predio")?.latLon;
        return (lat, lon) =>
        {
            if (puntos == null) return false;
            bool dentro = false;
            for (int i=0, j=puntos.Length-2; i<puntos.Length; j=i, i+=2)
            {
                double a = puntos[i], b = puntos[j];
                if ((a > lat) != (b > lat) && lon < puntos[i+1] + (puntos[j+1]-puntos[i+1]) * (lat-a)/(b-a))
                    dentro = !dentro;
            }
            return dentro;
        };
    }

    public Vector3 Metros(Vector2d geo)
    {
        Vector2d p = Conversions.LatLonToMeters(geo);
        return new Vector3((float)(p.x - centro.x), 0, (float)(p.y - centro.y));
    }

    public GameObject Crear(TextAsset archivo, out Mesh malla)
    {
        var datos = JsonUtility.FromJson<Datos>(archivo.text);
        foreach (var e in datos.elementos)
        {
            var puntos = new Vector3[e.latLon.Length / 2];
            for (int i = 0; i < puntos.Length; i++)
                puntos[i] = Metros(new Vector2d(e.latLon[2 * i], e.latLon[2 * i + 1]));
            if (e.ancho > 0) Camino(puntos, e.ancho);
            else Poligono(puntos, e);
        }

        var objeto = new GameObject("Calle 100 · OpenStreetMap");
        malla = new Mesh { name = "Predio UMNG Calle 100", subMeshCount = indices.Count };
        malla.SetVertices(vertices);
        var materiales = new List<Material>();
        foreach (var par in indices)
        {
            malla.SetTriangles(par.Value, materiales.Count);
            materiales.Add(GeoMapa.Material(par.Key));
        }
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        objeto.AddComponent<MeshFilter>().sharedMesh = malla;
        objeto.AddComponent<MeshRenderer>().sharedMaterials = materiales.ToArray();
        return objeto;
    }

    private List<int> Capa(Color color)
    {
        if (!indices.TryGetValue(color, out var lista)) indices[color] = lista = new List<int>();
        return lista;
    }

    private void Cara(List<int> capa, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        int n = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        capa.Add(n); capa.Add(n+1); capa.Add(n+2);
        capa.Add(n); capa.Add(n+2); capa.Add(n+3);
    }

    private void Camino(Vector3[] p, float ancho)
    {
        var capa = Capa(GeoMapa.ColorCalles);
        // Uniones biseladas. En los giros cortos del estacionamiento la
        // intersección de dos bordes a inglete invertiría algunos triángulos.
        Vector3 elevacion = Vector3.up * (ancho > 2 ? 0.18f : 0.23f);
        Vector3 anterior = Vector3.zero;
        for (int i = 1; i < p.Length; i++)
        {
            Vector3 a = p[i-1] + elevacion, b = p[i] + elevacion;
            Vector3 borde = Vector3.Cross(Vector3.up, (b - a).normalized) * (ancho * 0.5f);
            Cara(capa, a - borde, b - borde, b + borde, a + borde);
            float giro = Vector3.Cross(anterior, borde).y;
            if (Mathf.Abs(giro) > 0.0001f)
            {
                int n = vertices.Count;
                vertices.Add(a);
                vertices.Add(giro < 0 ? a + borde : a - anterior);
                vertices.Add(giro < 0 ? a + anterior : a - borde);
                capa.Add(n); capa.Add(n+1); capa.Add(n+2);
            }
            anterior = borde;
        }
    }

    private void Poligono(Vector3[] p, Elemento e)
    {
        Color color = e.tipo switch
        {
            "predio" => UIRapida.Hex("#c7dfb5"),
            "plaza" => UIRapida.Hex("#f2ecda"),
            "parqueadero" => UIRapida.Hex("#c3c9c7"),
            "cancha" => UIRapida.Hex("#78ada6"),
            _ => GeoMapa.ColorEdificio
        };
        float h = e.altura > 0 ? e.altura : e.tipo == "predio" ? 0 : e.tipo == "cancha" ? 0.13f : 0.08f;
        var plano = new List<float>(2 * p.Length);
        int offset = vertices.Count;
        foreach (Vector3 v in p)
        {
            plano.Add(v.x); plano.Add(v.z);
            vertices.Add(v + Vector3.up * h);
        }
        var patios = new List<int>(e.patios ?? Array.Empty<int>());
        var tris = EarcutLibrary.Earcut(plano, patios, 2);
        var techo = Capa(color);
        for (int i = 0; i < tris.Count; i += 3)
        {
            int a = tris[i], b = tris[i+1], c = tris[i+2];
            if (Vector3.Cross(p[b] - p[a], p[c] - p[a]).y < 0) (b, c) = (c, b);
            techo.Add(offset + a); techo.Add(offset + b); techo.Add(offset + c);
        }
        if (e.altura <= 0) return;

        // Los muros de los patios miran hacia dentro del anillo.
        var muros = Capa(UIRapida.Hex("#c2b8a3"));
        patios.Add(p.Length);
        int inicio = 0;
        foreach (int fin in patios)
        {
            float area = 0;
            for (int i = inicio; i < fin; i++)
                area += Vector3.Cross(p[i], p[i+1 == fin ? inicio : i+1]).y;
            bool invertir = (area > 0) != (inicio > 0);
            for (int i = inicio; i < fin; i++)
            {
                Vector3 a = p[i], b = p[i+1 == fin ? inicio : i+1];
                if (invertir) (a, b) = (b, a);
                Cara(muros, a, a + Vector3.up * h, b + Vector3.up * h, b);
            }
            inicio = fin;
        }
    }
}

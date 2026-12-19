using UnityEngine;
using UnityEngine.UI;

public sealed partial class PlanoSede
{
    private static readonly Color BordeCamino = UIRapida.Hex("#cad9c7");
    private static readonly Color PuntoCamino = UIRapida.Hex("#394e53");

    protected override void OnPopulateMesh(VertexHelper m)
    {
        m.Clear();
        if (escala <= 0) return;
        if (mapa3D != null) ProyectarPantalla();
        if (calle == null)
        {
            foreach (var tramo in caminos)
                Linea(m, Proyectar(tramo.a), Proyectar(tramo.b), 17, BordeCamino);
            foreach (var tramo in caminos)
                Linea(m, Proyectar(tramo.a), Proyectar(tramo.b), 12, Color.white);
            foreach (Rect caja in ocupadas)
                Cara(m, caja.min, new Vector2(caja.xMin, caja.yMax), caja.max,
                     new Vector2(caja.xMax, caja.yMin), UIRapida.Superficie);
            for (int i = 0; i < lugares.Count; i++)
            {
                var p = Proyectar(lugares[i]);
                Marca(m, p, 14, ColorCategoria(listaCargada[i].categoria));
            }
        }
        else
        {
            foreach (var tramo in caminos)
                Linea(m, Proyectar(tramo.a), Proyectar(tramo.b), 4, UIRapida.ConAlfa(Color.white, 0.75f));
            foreach (var p in nodos.Values) Marca(m, Proyectar(p), mapa3D == null ? 8 : 6, PuntoCamino);
        }

        if (ruta.Count > 1)
        {
            DibujarRuta(m, 18, Color.white);
            DibujarRuta(m, 11, UIRapida.RutaColor);
        }
        if (origen.HasValue) Marca(m, Proyectar(origen.Value), 21, UIRapida.RutaColor);
        if (puntoGps.HasValue) Marca(m, Proyectar(puntoGps.Value), 15, UIRapida.Hex("#006e85"));
        if (destino.HasValue) Marca(m, Proyectar(destino.Value), 23, UIRapida.Rojo);
    }

    /// <summary>Color del punto de un lugar según su categoría (lo usan la vista simplificada y los puntos del 3D).</summary>
    internal static Color ColorCategoria(string categoria) => categoria switch
    {
        "Parqueadero" => UIRapida.Gris,
        "Salud" => UIRapida.Rojo,
        "Cafetería" => UIRapida.Acento,
        "Laboratorio" => UIRapida.Hex("#6745a3"),
        "Aulas" => UIRapida.Hex("#006e85"),
        _ => UIRapida.Azul
    };

    private void DibujarRuta(VertexHelper m, float ancho, Color colorRuta)
    {
        Vector2 anterior = Proyectar(origen ?? ruta[0]);
        for (int i = 1; i < ruta.Count; i++)
        {
            Vector2 p = Proyectar(ruta[i]);
            Linea(m, anterior, p, ancho, colorRuta);
            Disco(m, p, ancho / 2, colorRuta);
            anterior = p;
        }
    }

    private static void Linea(VertexHelper m, Vector2 a, Vector2 b, float ancho, Color tono)
    {
        if (a == Oculto || b == Oculto) return;
        Vector2 n = Vector2.Perpendicular((b - a).normalized) * (ancho * 0.5f);
        Cara(m, a - n, a + n, b + n, b - n, tono);
    }

    private static void Cara(VertexHelper m, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tono)
    {
        int i = m.currentVertCount;
        m.AddVert(a, tono, Vector2.zero);
        m.AddVert(b, tono, Vector2.zero);
        m.AddVert(c, tono, Vector2.zero);
        m.AddVert(d, tono, Vector2.zero);
        m.AddTriangle(i, i + 1, i + 2);
        m.AddTriangle(i, i + 2, i + 3);
    }

    private static void Marca(VertexHelper m, Vector2 p, float radio, Color tono)
    {
        Disco(m, p, radio + 3, Color.white);
        Disco(m, p, radio, tono);
    }

    private static void Disco(VertexHelper m, Vector2 p, float radio, Color tono)
    {
        if (p == Oculto) return;
        const int lados = 12;
        int inicio = m.currentVertCount;
        m.AddVert(p, tono, Vector2.zero);
        for (int i = 0; i < lados; i++)
        {
            float angulo = -2f * Mathf.PI * i / lados;
            m.AddVert(p + new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * radio, tono, Vector2.zero);
            m.AddTriangle(inicio, inicio + 1 + i, inicio + 1 + (i + 1) % lados);
        }
    }
}

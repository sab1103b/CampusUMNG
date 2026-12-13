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
        if (volumen) DibujarBloques(m);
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
                Color categoria = listaCargada[i].categoria switch
                {
                    "Parqueadero" => UIRapida.Gris,
                    "Salud" => UIRapida.Rojo,
                    "Cafetería" => UIRapida.Acento,
                    "Laboratorio" => UIRapida.Hex("#6745a3"),
                    "Aulas" => UIRapida.Hex("#006e85"),
                    _ => UIRapida.Verde
                };
                Marca(m, p, 14, categoria);
            }
        }
        else
        {
            foreach (var tramo in caminos)
                Linea(m, Proyectar(tramo.a), Proyectar(tramo.b), 4, UIRapida.ConAlfa(Color.white, 0.75f));
            foreach (var p in nodos.Values) Marca(m, Proyectar(p), 8, PuntoCamino);
        }

        if (ruta.Count > 1)
        {
            DibujarRuta(m, 18, Color.white);
            DibujarRuta(m, 11, UIRapida.RutaColor);
        }
        if (origen.HasValue) Marca(m, Proyectar(origen.Value), 21, UIRapida.RutaColor);
        if (destino.HasValue) Marca(m, Proyectar(destino.Value), 23, UIRapida.Rojo);
    }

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

    // Volumetría esquemática trazada sobre el plano de Calle 100. El alto es
    // ilustrativo, en unidades del dibujo. No se usa para estimar recorridos.
    private void DibujarBloques(VertexHelper m)
    {
        Bloque(m, 96, 57, 192, 135, 24, "#788ed0");
        Bloque(m, 96, 135, 192, 154, 14, "#f35d5c");
        Bloque(m, 298, 81, 333, 102, 20, "#e96168");
        Bloque(m, 332, 60, 441, 125, 26, "#e96168");
        Bloque(m, 298, 111, 333, 137, 20, "#e96168");
        Bloque(m, 333, 168, 440, 231, 24, "#4fc0ed");
        Bloque(m, 297, 137, 333, 249, 24, "#4fc0ed");
        Bloque(m, 442, 68, 495, 274, 32, "#4abd88");
        Bloque(m, 77, 230, 136, 288, 12, "#ff8953");
        Bloque(m, 297, 250, 333, 316, 20, "#f4de54");
        Bloque(m, 332, 278, 441, 337, 20, "#f4de54");
        Bloque(m, 464, 278, 530, 319, 18, "#e656aa");
        Bloque(m, 445, 309, 498, 345, 15, "#e656aa");
        Bloque(m, 615, 281, 642, 333, 12, "#40cfcf");
        Bloque(m, 264, 317, 332, 387, 20, "#ffb649");
        Bloque(m, 286, 388, 369, 444, 16, "#ac52c9");
        Bloque(m, 669, 247, 701, 276, 12, "#5652d9");
        Bloque(m, 663, 280, 696, 372, 12, "#8782be");
    }

    private void Bloque(VertexHelper m, float x1, float y1, float x2, float y2, float h, string tono)
    {
        Vector2 a = new Vector2(x1, calle.alto - y1);
        Vector2 b = new Vector2(x2, a.y);
        Vector2 c = new Vector2(x2, calle.alto - y2);
        Vector2 d = new Vector2(x1, c.y);
        Color techo = UIRapida.Hex(tono);
        Color lateral = techo * new Color(0.59f, 0.59f, 0.59f, 1);
        Color frente = techo * new Color(0.78f, 0.78f, 0.78f, 1);
        Cara(m, Proyectar(b), Proyectar(b, h), Proyectar(c, h), Proyectar(c), lateral);
        Cara(m, Proyectar(d), Proyectar(d, h), Proyectar(c, h), Proyectar(c), frente);
        Cara(m, Proyectar(a, h), Proyectar(b, h), Proyectar(c, h), Proyectar(d, h), techo);
    }

    private static void Linea(VertexHelper m, Vector2 a, Vector2 b, float ancho, Color tono)
    {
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

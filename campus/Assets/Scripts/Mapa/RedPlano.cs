using System;
using System.Collections.Generic;

// Datos de material-extra/src/lib/rutasDibujadas.json. Los enlaces se guardan
// como objetos {a,b} para JsonUtility, que no admite arreglos anidados.
[Serializable]
public sealed class RedPlano
{
    [Serializable]
    public class Punto
    {
        public float x, y;
    }

    [Serializable]
    public sealed class Nodo : Punto
    {
        public string id;
    }

    [Serializable]
    public sealed class Enlace
    {
        public string a, b;
    }

    public int ancho, alto;
    public Punto biblioteca;
    public Nodo[] nodos;
    public Enlace[] enlaces;

    // La escala física depende de la calibración de la sede. El coste y la
    // heurística usan las mismas unidades del plano, nunca metros supuestos.
    private List<int>[] vecinos;
    public IReadOnlyList<int> Vecinos(int i) => vecinos[i];

    public void Preparar()
    {
        var indices = new Dictionary<string, int>();
        vecinos = new List<int>[nodos.Length];
        for (int i = 0; i < nodos.Length; i++)
        {
            indices.Add(nodos[i].id, i);
            vecinos[i] = new List<int>();
        }
        foreach (Enlace e in enlaces)
        {
            int a = indices[e.a], b = indices[e.b];
            vecinos[a].Add(b);
            vecinos[b].Add(a);
        }
    }

    private double Distancia(int a, int b)
    {
        double dx = nodos[a].x - nodos[b].x;
        double dy = nodos[a].y - nodos[b].y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    // A* sobre senderos que admiten ambos sentidos.
    public List<int> Ruta(int origen, int destino)
    {
        int n = nodos.Length;
        var coste = new double[n];
        var previo = new int[n];
        for (int i = 0; i < n; i++) coste[i] = double.PositiveInfinity;
        coste[origen] = 0;
        var abiertos = new SortedSet<(double estimado, int nodo)>();
        abiertos.Add((Distancia(origen, destino), origen));
        while (abiertos.Count > 0)
        {
            var actual = abiertos.Min;
            abiertos.Remove(actual);
            int u = actual.nodo;
            if (u == destino)
            {
                var camino = new List<int> { u };
                while (u != origen)
                {
                    u = previo[u];
                    camino.Add(u);
                }
                camino.Reverse();
                return camino;
            }
            foreach (int v in vecinos[u])
            {
                double siguiente = coste[u] + Distancia(u, v);
                if (siguiente >= coste[v]) continue;
                double h = Distancia(v, destino);
                abiertos.Remove((coste[v] + h, v));
                previo[v] = u;
                coste[v] = siguiente;
                abiertos.Add((siguiente + h, v));
            }
        }
        return new List<int>();
    }
}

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

    private List<int>[] vecinos;
    private Mapbox.Utils.Vector2d[] geo;
    public IReadOnlyList<int> Vecinos(int i) => vecinos[i];
    public static string Tramo(int a, int b) => Math.Min(a,b) + "/" + Math.Max(a,b);

    public void Preparar() => Configurar(new CatalogoPath());

    // Modifica la red sólo si las conexiones conservan todos los destinos accesibles.
    internal bool Configurar(CatalogoPath datos)
    {
        var indices = new Dictionary<string, int>();
        var nuevos = new List<int>[nodos.Length];
        geo = new Mapbox.Utils.Vector2d[nodos.Length];
        for (int i = 0; i < nodos.Length; i++)
        {
            indices.Add(nodos[i].id, i);
            nuevos[i] = new List<int>();
            geo[i] = MapaCalle100.Coordenada(nodos[i].x, nodos[i].y);
        }
        void Unir(int a, int b)
        {
            if (nuevos[a].Contains(b)) return;
            nuevos[a].Add(b);
            nuevos[b].Add(a);
        }
        foreach (var e in enlaces)
        {
            int a = indices[e.a], b = indices[e.b];
            if (!datos.cerrados.Contains(Tramo(a,b))) Unir(a,b);
        }
        foreach (string t in datos.agregados)
        {
            string[] par = t.Split('/');
            Unir(int.Parse(par[0]), int.Parse(par[1]));
        }
        var cola = new Queue<int>();
        var vistos = new HashSet<int> { 0 };
        cola.Enqueue(0);
        while (cola.Count > 0)
            foreach (int i in nuevos[cola.Dequeue()]) if (vistos.Add(i)) cola.Enqueue(i);
        if (vistos.Count != nodos.Length) return false;
        vecinos = nuevos;
        return true;
    }

    // Distancia y heurística en el mismo sistema, tanto para A* como para el tiempo a pie.
    public double Distancia(int a, int b) => RedCaminos.Metros(geo[a], geo[b]);
    public double Longitud(List<int> ruta)
    {
        double metros = 0;
        for (int i = 1; i < ruta.Count; i++) metros += Distancia(ruta[i-1], ruta[i]);
        return metros;
    }

    // Ajuste sobre un tramo, no sobre el nodo más próximo. Sólo se usa dentro del predio.
    public struct Ajuste
    {
        public int a, b;
        public float x, y;
        public double hastaA, hastaB, error;
        public int Cercano => hastaA <= hastaB ? a : b;
    }

    public Ajuste Proyectar(double lat, double lon)
    {
        var mejor = new Ajuste { error = double.PositiveInfinity };
        for (int i = 0; i < nodos.Length; i++)
        foreach (int j in vecinos[i])
        {
            if (i >= j) continue;
            double ax = (geo[i].y-lon)*110950, ay = (geo[i].x-lat)*110580;
            double dx = (geo[j].y-geo[i].y)*110950, dy = (geo[j].x-geo[i].x)*110580;
            double t = Math.Min(1, Math.Max(0, -(ax*dx+ay*dy)/Math.Max(1e-8, dx*dx+dy*dy)));
            double x = ax+t*dx, y = ay+t*dy, d = Math.Sqrt(x*x+y*y);
            if (d >= mejor.error) continue;
            double longitud = Distancia(i,j);
            mejor = new Ajuste { a=i,b=j, hastaA=t*longitud,hastaB=(1-t)*longitud,error=d,
                x=(float)(nodos[i].x+t*(nodos[j].x-nodos[i].x)), y=(float)(nodos[i].y+t*(nodos[j].y-nodos[i].y)) };
        }
        return mejor;
    }

    public List<int> Desde(Ajuste gps, int destino, out double metros)
    {
        var a = Ruta(gps.a, destino);
        var b = Ruta(gps.b, destino);
        double da = gps.hastaA + Longitud(a), db = gps.hastaB + Longitud(b);
        metros = Math.Min(da,db);
        return da <= db ? a : b;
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

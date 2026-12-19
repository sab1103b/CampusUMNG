#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Se ejecuta sobre copias en memoria. Nunca usa los datos personales del teléfono o del Editor.
internal static class VerificacionPath
{
    [MenuItem("Campus/Verificar UMNG Path")]
    private static void Verificar()
    {
        void Exigir(bool bien, string mensaje)
        {
            if (!bien) throw new InvalidOperationException("UMNG Path · "+mensaje);
        }
        var plano=Resources.Load<TextAsset>("Sedes/RedCalle100");
        var predio=Resources.Load<TextAsset>("Sedes/GeometriaCalle100");
        Exigir(plano!=null && predio!=null,"Faltan datos de Calle 100.");
        var red=JsonUtility.FromJson<RedPlano>(plano.text);
        var dentro=GeometriaCalle100.Limite(predio);
        int n=red.nodos.Length;
        var datos=new DatosPath();
        var c=datos.catalogo;
        Exigir(c.Valido(n) && red.Configurar(c),"Red inicial desconectada o catálogo inválido.");
        Exigir(!dentro(4.942334,-74.011848),"Cajicá no puede activar el GPS de Calle 100.");
        var d=new double[n,n];
        for (int i=0;i<n;i++)
        for (int j=0;j<n;j++)
            d[i,j]=i==j ? 0 : red.Vecinos(i).Contains(j) ? red.Distancia(i,j) : double.PositiveInfinity;
        for (int k=0;k<n;k++)
        for (int i=0;i<n;i++)
        for (int j=0;j<n;j++) d[i,j]=Math.Min(d[i,j],d[i,k]+d[k,j]);
        for (int i=0;i<n;i++)
        {
            var g=MapaCalle100.Coordenada(red.nodos[i].x,red.nodos[i].y);
            var p=red.Proyectar(g.x,g.y);
            Exigir(dentro(g.x,g.y) && p.error<.01,"Coordenadas del nodo "+i);
            for (int j=0;j<n;j++)
            {
                if (i==j) continue;
                var r=red.Ruta(i,j);
                red.Desde(p,j,out double metros);
                Exigir(r.Count>0 && r[0]==i && r[r.Count-1]==j && Math.Abs(red.Longitud(r)-d[i,j])<.01 &&
                    Math.Abs(metros-d[i,j])<.01,"Diferencia en la ruta "+i+" → "+j);
            }
        }
        c.cerrados=red.Vecinos(0).Select(i=>RedPlano.Tramo(0,i)).ToList();
        Exigir(!red.Configurar(c) && red.Ruta(0,1).Count>0,"Se aceptó un cierre que aísla un punto.");
        c.cerrados.Clear();
        Exigir(DatosPath.LeerFecha("14/12/2026 10:00",out long a) &&
            DatosPath.Fecha(a)=="14/12/2026 10:00" && DateTimeOffset.FromUnixTimeSeconds(a).Hour==15,"Hora de Bogotá.");
        var e=new EventoPath {id="test",titulo="Ejemplo de prueba",lugar="b-canchas",inicio=a,fin=a+3600};
        Exigir(!e.Avisar(a-901) && e.Avisar(a-900) && e.EnCurso(a) && !e.Avisar(e.fin),"Intervalos de avisos.");
        c.eventos.Add(e);
        datos.personal.Visitar("c-1"); datos.personal.Visitar("c-1");
        PersonalPath.Alternar(datos.personal.favoritos,"b-canchas");
        var copia=JsonUtility.FromJson<DatosPath>(JsonUtility.ToJson(datos));
        Exigir(copia.personal.recientes.Count==1 && copia.personal.favoritos.Count==1 &&
            copia.catalogo.Valido(n) && copia.catalogo.eventos.Count==1,"Serialización del perfil y la agenda.");
        Exigir(!JsonUtility.ToJson(copia.catalogo).Contains("favoritos"),"Datos privados en el catálogo.");
        Exigir(BuscadorPath.Buscar(c.calle,"¿Dónde puedo estudiar?").FirstOrDefault()?.id=="b-biblioteca","Búsqueda por intención.");
        var basePrueba=new CajicaPath {
            lugares=new System.Collections.Generic.List<LugaresService.Lugar> {
                new LugaresService.Lugar {id=1,nombre="Prueba",categoria="Prueba"} },
            servicios=new System.Collections.Generic.List<LugaresService.Servicio>(),
            modelos=new System.Collections.Generic.List<LugaresService.Modelo>(),
            nodos=new[]{new LugaresService.NodoDto {id=1},new LugaresService.NodoDto {id=2,lugar_id=1}},
            conexiones=new[]{new LugaresService.ConexionDto {id=1,nodo_a=1,nodo_b=2}}
        };
        var serie=basePrueba.Texto();
        var vuelta=JsonUtility.FromJson<CajicaPath>(serie);
        Exigir(vuelta.Valido() && CajicaPath.Huella(serie)==CajicaPath.Huella(vuelta.Texto()),"Catálogo de Cajicá.");
        vuelta.conexiones[0].nodo_b=3;
        Exigir(!vuelta.Valido(),"Se aceptó un tramo con un extremo inexistente.");
        Debug.Log("UMNG Path · OK · "+n+" puntos y "+(n*(n-1))+" recorridos. Catálogo, alertas y perfil verificados.");
    }
}
#endif

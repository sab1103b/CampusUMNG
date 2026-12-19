using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class PlanoSede
{
    private readonly List<(int indice,RectTransform rt)> accesosPath = new List<(int,RectTransform)>();
    private bool moverAccesosPath;
    private int ultimaPosePath = -1;

    internal void EtiquetasPath(List<LugarPath> lugaresCalle, HashSet<string> conEvento, Action<LugarPath> elegirLugar)
    {
        foreach (var a in accesosPath)
        {
            a.rt.gameObject.SetActive(false);
            Destroy(a.rt.gameObject);
        }
        accesosPath.Clear();
        foreach (var l in lugaresCalle)
        {
            var b=UIRapida.Boton(transform,"Acceso",l.nombre,28,conEvento.Contains(l.id) ? UIRapida.Azul :
                UIRapida.SuperficieOpaca, conEvento.Contains(l.id) ? Color.white : UIRapida.SobreAzulClaro, null,()=>elegirLugar(l));
            var texto=UIRapida.TextoDe(b);
            texto.richText=false;
            UIRapida.Redondear(b.image);
            var rt=(RectTransform)b.transform;
            rt.sizeDelta=new Vector2(Mathf.Clamp(texto.preferredWidth+38,158,310),76);
            accesosPath.Add((l.nodo,rt));
        }
        moverAccesosPath=true;
    }

    private void AcomodarAccesosPath()
    {
        if (accesosPath.Count==0 || (!moverAccesosPath && (mapa3D==null || ultimaPosePath==CamaraMapa.VersionPose))) return;
        moverAccesosPath=false;
        ultimaPosePath=CamaraMapa.VersionPose;
        if (mapa3D!=null) ProyectarPantalla();
        ocupadas.Clear();
        var area=rectTransform.rect;
        foreach (var (indice,rt) in accesosPath)
        {
            var ancla=Proyectar(nodos[indice]);
            Vector2 tam=rt.sizeDelta;
            bool visible=false;
            for (int lado=1;lado>=-1;lado-=2)
            {
                var pos=ancla+Vector2.up*(lado*72);
                Rect caja=new Rect(pos-tam/2,tam);
                if (!area.Contains(caja.min) || !area.Contains(caja.max)) continue;
                bool ocupado=false;
                foreach (var previo in ocupadas) if (previo.Overlaps(caja)) {ocupado=true;break;}
                if (ocupado) continue;
                ocupadas.Add(caja);
                rt.anchoredPosition=pos;
                visible=true;
                break;
            }
            if (rt.gameObject.activeSelf!=visible) rt.gameObject.SetActive(visible);
        }
    }
}

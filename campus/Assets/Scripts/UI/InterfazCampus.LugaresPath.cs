using System;
using System.Collections.Generic;
using System.Linq;
using Mapbox.Utils;
using UnityEngine;

public partial class InterfazCampus
{
    private IEnumerable<LugarPath> ListaPath(bool calle)
    {
        if (calle) return Catalogo.calle;
        return lugares.Lugares.Select(l => new LugarPath {
            id="c-"+l.id, nombre=l.nombre, categoria=l.categoria, horario=l.horario,
            descripcion=string.Join("\n",new[]{l.descripcion,l.indicacion}.Where(x=>!string.IsNullOrWhiteSpace(x))),
            pisos=string.Join("\n",lugares.ServiciosDe(l.id).Select(s=>
                (string.IsNullOrWhiteSpace(s.piso) ? "" : "Piso "+s.piso+" · ") + s.nombre +
                (string.IsNullOrWhiteSpace(s.categoria) ? "" : " · "+s.categoria) +
                (string.IsNullOrWhiteSpace(s.descripcion) ? "" : " · "+s.descripcion) +
                (string.IsNullOrWhiteSpace(s.indicacion) ? "" : " · "+s.indicacion) +
                (string.IsNullOrWhiteSpace(s.horario) ? "" : " · "+s.horario)))
        });
    }

    private LugarPath LugarPorIdPath(string id) =>
        string.IsNullOrEmpty(id) ? null : ListaPath(id.StartsWith("b-")).FirstOrDefault(l=>l.id==id);

    private static string TiempoPath(double metros) =>
        metros < 1 ? "Misma entrada" : Math.Round(metros) + " m · " + Math.Max(1, (int)Math.Ceiling(metros/80.0)) + " min a pie";

    private double? DistanciaPath(LugarPath hasta, LugarPath desde = null)
    {
        if (hasta.Calle)
        {
            if (redCalle == null) return null;
            if (desde == null && lecturaPath.HasValue && (usandoGpsPath || inicioCalle < 0))
            {
                redCalle.Desde(lecturaPath.Value, hasta.nodo, out double metros);
                return metros;
            }
            int origen = desde?.nodo ?? inicioCalle;
            if (origen < 0) return null;
            var pasos = redCalle.Ruta(origen,hasta.nodo);
            if (pasos.Count == 0) return null;
            return redCalle.Longitud(pasos);
        }
        var inicial = desde == null ? null : lugares.BuscarPorId(desde.IdCampus);
        if (inicial == null && (ubicacion == null || !ubicacion.TieneOrigen)) return null;
        Vector2d p = inicial == null ? ubicacion.UbicacionActual : new Vector2d(inicial.latitud,inicial.longitud);
        var r = comoLlegar.EstimarPath(p,lugares.BuscarPorId(hasta.IdCampus));
        if (r == null || (!r.porCaminos && r.motivoRecta != "el destino está muy cerca")) return null;
        return r.metrosTotal;
    }

    private void DirectorioPath(string buscar="", string categoria="", bool origen=false,
        LugarPath desde=null, Action<LugarPath> elegir=null, Action volver=null)
    {
        HojaPath(origen ? "Elegir origen" : desde != null ? "Elegir destino" : "Lugares",volver);
        if (desde != null) TextoPath("Desde "+desde.nombre,true);
        else if (elegir!=null && origen) TextoPath("Selecciona el punto de partida para continuar.");
        var campo = CampoPath("Buscar un lugar, servicio o piso",buscar);
        void Buscar() => DirectorioPath(campo.text,categoria,origen,desde,elegir,volver);
        campo.onSubmit.AddListener(_=>Buscar());
        void Aqui() => DirectorioPath(buscar,categoria,origen,desde,elegir,volver);
        AccionesPath(("Buscar",Buscar), (categoria=="" ? "Categorías" : "Quitar filtro", () =>
        {
            if (categoria!="") { DirectorioPath(campo.text,"",origen,desde,elegir,volver); return; }
            string q = campo.text;
            HojaPath("Categorías",Aqui);
            var categorias = ListaPath(enCalle100).Select(l=>l.categoria);
            if (!enCalle100) categorias=categorias.Concat(lugares.Servicios.Select(s=>s.categoria));
            foreach (string c in categorias.Where(c=>!string.IsNullOrWhiteSpace(c)).Distinct().OrderBy(c=>c))
                BotonPath(c,()=>DirectorioPath(q,c,origen,desde,elegir,volver));
        }));
        if (elegir == null && !origen && desde == null)
            AccionesPath(("Cerca de ti",()=>CercanosPath(Aqui)),("Guardados",PerfilPath));
        if (origen && enCalle100 && elegir==null) BotonPath("Usar mi ubicación",()=>{CerrarPath();UsarGpsPath();});
        var lista = BuscadorPath.Buscar(ListaPath(enCalle100).Where(l=>(categoria=="" || categoria==l.categoria ||
                (!l.Calle && lugares.Servicios.Any(s=>s.lugar_id==l.IdCampus && s.categoria==categoria)))
            && l.id!=desde?.id),buscar);
        TextoPath((categoria=="" ? "Resultados" : categoria) + " · " + lista.Count,true);
        if (lista.Count == 0) TextoPath("Sin coincidencias. Prueba otro término o quita el filtro.");
        foreach (var l in lista)
        {
            BotonPath(l.nombre+"\n"+l.categoria,()=>{
                if (elegir!=null) elegir(l);
                else if (origen) OrigenPath(l);
                else if (desde!=null) RutaPath(l,desde);
                else FichaPath(l,Aqui);
            });
        }
    }

    private void CercanosPath(Action volver)
    {
        HojaPath("Cerca de ti",volver);
        if (enCalle100) LeerGpsPath();
        if (enCalle100 && inicioCalle<0 && !lecturaPath.HasValue)
        {
            TextoPath("Para ordenar por recorrido, selecciona tu punto de partida.");
            BotonPath("Elegir origen",()=>DirectorioPath("","",true,null,l=>{
                usandoGpsPath=false; inicioCalle=l.nodo; finCalle=-1; ActualizarRutaCalle(); CercanosPath(volver);
            },()=>CercanosPath(volver)),true);
            return;
        }
        TextoPath(enCalle100 ? (inicioCalle>=0 && !usandoGpsPath ? "Desde el origen seleccionado" : "Desde la posición GPS ajustada al camino")
            : ubicacion != null && ubicacion.OrigenAnclado ? "Desde la entrada principal" : "Desde tu ubicación");
        var cerca = ListaPath(enCalle100).Select(l=>(l,m:DistanciaPath(l))).Where(e=>e.m.HasValue && e.m.Value>1)
            .OrderBy(e=>e.m.Value).Take(8).ToList();
        if (cerca.Count==0) TextoPath("Aún no hay un origen o recorridos disponibles.");
        foreach (var e in cerca) BotonPath(e.l.nombre+"\n"+TiempoPath(e.m.Value),()=>FichaPath(e.l,()=>CercanosPath(volver)));
    }

    private void OrigenPath(LugarPath l)
    {
        if (!l.Calle) { DirectorioPath("","",false,l); return; }
        CerrarPath();
        usandoGpsPath=false;
        inicioCalle=l.nodo;
        if (finCalle==inicioCalle) finCalle=-1;
        ActualizarRutaCalle();
        if (finCalle<0 && !vista3D) planoCalle.CentrarOrigen();
    }

    private void RutaPath(LugarPath destino, LugarPath desde=null)
    {
        if (destino == null || destino.Calle!=enCalle100 || (desde!=null && desde.Calle!=destino.Calle)) return;
        if (destino.Calle)
        {
            LeerGpsPath();
            if (desde!=null) { inicioCalle=desde.nodo; usandoGpsPath=false; }
            else if (inicioCalle<0 && lecturaPath.HasValue) { usandoGpsPath=true; inicioCalle=lecturaPath.Value.Cercano; }
            if (inicioCalle<0)
            {
                DirectorioPath("","",true,null,l=>RutaPath(destino,l),()=>FichaPath(destino,null));
                return;
            }
            if (!usandoGpsPath && inicioCalle==destino.nodo)
            {
                AvisoPath("El origen y el destino comparten la misma entrada.");
                return;
            }
            finCalle=destino.nodo;
            ActualizarRutaCalle();
        }
        else
        {
            var l = lugares.BuscarPorId(destino.IdCampus);
            if (l==null) { AvisoPath("El destino ya no existe."); return; }
            comoLlegar.PlanearPath(desde==null ? null : lugares.BuscarPorId(desde.IdCampus),l);
        }
        RegistrarVisitaPath(destino.id);
        CerrarPath();
    }

    private void FichaPath(LugarPath l, Action volver)
    {
        HojaPath(l.nombre,volver);
        RegistrarVisitaPath(l.id);
        void Aqui()=>FichaPath(l,volver);
        TextoPath(l.categoria,true);
        if (!string.IsNullOrWhiteSpace(l.horario)) TextoPath("Horario · "+l.horario);
        TextoPath(l.descripcion);
        double? m=DistanciaPath(l);
        if (m.HasValue) TextoPath(TiempoPath(m.Value) + (!l.Calle && ubicacion.OrigenAnclado ? " desde la entrada" : " · Aprox."));
        BotonPath("Cómo llegar",()=>RutaPath(l),true);
        AccionesPath(("Usar como origen",()=>OrigenPath(l)),(Persona.favoritos.Contains(l.id) ? "Quitar de guardados" : "Guardar lugar",()=>{
            PersonalPath.Alternar(Persona.favoritos,l.id); Aqui(); GuardarPath();
        }));
        if (!string.IsNullOrWhiteSpace(l.pisos))
        {
            TextoPath("Pisos y servicios",true);
            foreach (var piso in l.pisos.Split('\n')) TextoPath(piso);
        }
        if (!l.Calle)
        {
            foreach (var s in lugares.ServiciosDe(l.IdCampus))
                BotonPath("Ir a "+s.nombre,()=>{ CerrarPath(); comoLlegar.LimpiarRuta(); comoLlegar.IrAServicio(s); });
        }
        foreach (var e in VigentesPath(enCalle100).Where(e=>e.lugar==l.id)) TarjetaEventoPath(e,Aqui);
    }
}

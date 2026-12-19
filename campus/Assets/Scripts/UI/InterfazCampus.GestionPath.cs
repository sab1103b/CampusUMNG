using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public partial class InterfazCampus
{
    private void AdministrarPath(bool calle)
    {
        if (!PuedeEditarPath) return;
        HojaPath("Mapas y eventos");
        void Aqui()=>AdministrarPath(calle);
        AccionesPath(("Cajicá",()=>AdministrarPath(false)),("Calle 100",()=>AdministrarPath(true)));
        TextoPath(SedePath(calle),true);
        if (!calle)
        {
            BotonPath("Editar mapa y caminos de Cajicá",()=>{CerrarPath();ui.Ir(EditorMapa.NombrePantalla);});
            BotonPath("Gestionar lugares de Cajicá",CerrarPath);
        }
        else
        {
            BotonPath("Lugares, pisos y servicios",GestionLugaresPath);
            BotonPath("Editar conexiones peatonales",()=>TramosPath());
        }
        BotonPath("Sincronización y estadísticas",()=>DistribucionPath(Aqui));
        TextoPath("Agenda · "+SedePath(calle),true);
        BotonPath("Crear evento",()=>EditarEventoPath(calle,null),true);
        foreach (var e in Catalogo.eventos.Where(e=>e.lugar.StartsWith(calle ? "b-" : "c-")).OrderByDescending(e=>e.inicio))
            BotonPath(e.titulo+"\n"+DatosPath.Fecha(e.inicio)+" · "+SitioPath(e),()=>EditarEventoPath(calle,e));
    }

    private void DistribucionPath(Action volver)
    {
        if (!PuedeEditarPath) return;
        HojaPath("Sincronización",volver);
        TextoPath(EstadoRedPath());
        OpcionesRedPath(()=>DistribucionPath(volver));
    }

    private static T CopiaPath<T>(T valor) => JsonUtility.FromJson<T>(JsonUtility.ToJson(valor));

    private bool AplicarCatalogoPath(CatalogoPath nuevo, bool local, string revision)
    {
        if (local && !PuedeEditarPath) { CerrarPath(); return false; }
        if (redCalle==null || nuevo==null || !nuevo.Valido(redCalle.nodos.Length) || !redCalle.Configurar(nuevo))
        {
            AvisoPath("Datos inválidos o caminos desconectados. No se realizaron cambios.");
            return false;
        }
        var anterior=Catalogo;
        bool nuevaRed=!anterior.cerrados.SequenceEqual(nuevo.cerrados) || !anterior.agregados.SequenceEqual(nuevo.agregados);
        string previa=path.revision;
        bool sucio=path.cambios;
        path.catalogo=nuevo; path.revision=revision; path.cambios=local;
        if (!GuardarPath())
        {
            path.catalogo=anterior; path.revision=previa; path.cambios=sucio;
            redCalle.Configurar(anterior);
            return false;
        }
        foreach (var viejo in anterior.eventos)
        {
            var e=nuevo.eventos.Find(v=>v.id==viejo.id);
            if (e==null || e.Clave!=viejo.Clave) AlertasPath.Cancelar(viejo.id);
        }
        Persona.favoritos.RemoveAll(id=>id.StartsWith("b-") && !nuevo.calle.Exists(l=>l.id==id));
        Persona.recientes.RemoveAll(id=>id.StartsWith("b-") && !nuevo.calle.Exists(l=>l.id==id));
        PrepararAgendaPath();
        GuardarPath();
        if (nuevaRed)
        {
            planoCalle.RecargarTramos();
            lecturaPath=null;
            planoCalle.PosicionarGps(null);
            if (enCalle100) LeerGpsPath();
            if (!lecturaPath.HasValue) usandoGpsPath=false;
            ActualizarRutaCalle(false);
        }
        cambioAgendaPath=0;
        ActualizarPinesPath();
        return true;
    }

    private void EditarEventoPath(bool calle, EventoPath original)
    {
        if (!PuedeEditarPath) return;
        void Volver()=>AdministrarPath(calle);
        HojaPath(original==null ? "Crear evento" : "Editar evento",Volver);
        string lugar=original?.lugar;
        var titulo=CampoPath("Nombre del evento",original?.titulo,90);
        var categoria=CampoPath("Categoría",original?.categoria ?? "Campus",40);
        long ahora=DatosPath.Ahora;
        TextoPath("Hora de Bogotá · dd/mm/aaaa hh:mm");
        var inicio=CampoPath("Inicio",DatosPath.Fecha(original?.inicio ?? ahora+3600),16);
        var fin=CampoPath("Fin",DatosPath.Fecha(original?.fin ?? ahora+7200),16);
        var detalle=CampoPath("Descripción",original?.detalle,750,true);
        var seleccion=UIRapida.Texto(cuerpoPath,"Lugar","",34,UIRapida.SobreAzulClaro,null,true);
        seleccion.richText=false;
        ColocarPath(seleccion.rectTransform,110);
        void Seleccionar(string id)
        {
            lugar=id;
            seleccion.text="Lugar · "+(LugarPorIdPath(lugar)?.nombre ?? "Selecciona un lugar de la lista");
        }
        Seleccionar(lugar);
        BotonPath("Guardar evento",()=>{
            if (!PuedeEditarPath) return;
            if (titulo.text.Trim().Length<2 || categoria.text.Trim().Length==0 || !ListaPath(calle).Any(l=>l.id==lugar))
            { AvisoPath("Revisa el nombre, la categoría y el lugar."); return; }
            if (!DatosPath.LeerFecha(inicio.text,out long a) || !DatosPath.LeerFecha(fin.text,out long b) || b<=a || b<=DatosPath.Ahora)
            { AvisoPath("Revisa las fechas. El fin debe ser posterior al inicio y estar en el futuro.");return; }
            var nuevo=CopiaPath(Catalogo);
            string id=original?.id ?? Guid.NewGuid().ToString("N");
            nuevo.eventos.RemoveAll(v=>v.id==id);
            nuevo.eventos.Add(new EventoPath{id=id,lugar=lugar,titulo=titulo.text.Trim(),categoria=categoria.text.Trim(),
                inicio=a,fin=b,detalle=detalle.text.Trim()});
            if (AplicarCatalogoPath(nuevo,true,path.revision)) Volver();
        },true);
        if (original!=null) BotonPath("Eliminar evento",()=>ConfirmarPath("¿Eliminar "+original.titulo+" y sus avisos?",()=>{
            var nuevo=CopiaPath(Catalogo);
            nuevo.eventos.RemoveAll(e=>e.id==original.id);
            if (AplicarCatalogoPath(nuevo,true,path.revision)) Volver();
        },()=>EditarEventoPath(calle,original)),false,true);
        TextoPath("Elegir lugar · "+SedePath(calle),true);
        foreach (var l in ListaPath(calle).OrderBy(l=>l.nombre))
            BotonPath(l.nombre,()=>{Seleccionar(l.id);scrollPath.verticalNormalizedPosition=1;});
    }

    private void GestionLugaresPath()
    {
        if (!PuedeEditarPath) return;
        HojaPath("Lugares · Calle 100",()=>AdministrarPath(true));
        BotonPath("Agregar lugar",()=>EditarLugarPath(null),true);
        foreach (var l in Catalogo.calle.OrderBy(l=>l.nombre))
            BotonPath(l.nombre+"\n"+l.categoria+" · Punto "+(l.nodo+1),()=>EditarLugarPath(l));
    }

    private void PlanoAdminPath(Action<int> tocar, int a=-1, int b=-1)
    {
        TextoPath("Toca un punto del camino. Amplía con dos dedos o con los botones.");
        var marco=MarcoPlano(cuerpoPath,"ElegirPunto");
        ColocarPath(marco,Mathf.Clamp(cuerpoPath.rect.width*.88f+128,600,1080));
        var recorte=UIRapida.Rect("Recorte",marco);
        UIRapida.Estirar(recorte);
        var imagen=UIRapida.Rect("Plano",recorte).gameObject.AddComponent<RawImage>();
        imagen.raycastTarget=false;
        imagen.texture=Resources.Load<Texture2D>("Sedes/Calle100");
        var plano=CrearPlano(marco);
        void Pintar() => plano.Trazar(a,b,new List<int>(),false,false);
        plano.ConfigurarCalle(redCalle,imagen,i=>{a=i;b=-1;Pintar();tocar(i);});
        Pintar();
        CrearZoom(marco,plano.Encuadrar,plano,"Todo");
    }

    private void EditarLugarPath(LugarPath original)
    {
        if (!PuedeEditarPath) return;
        HojaPath(original==null ? "Crear lugar" : "Editar lugar",GestionLugaresPath);
        var nombre=CampoPath("Nombre",original?.nombre,90);
        var categoria=CampoPath("Categoría",original?.categoria,50);
        var horario=CampoPath("Horario",original?.horario,100);
        var descripcion=CampoPath("Descripción",original?.descripcion,500,true);
        var pisos=CampoPath("Pisos y servicios · uno por línea",original?.pisos,1200,true);
        int nodo=original?.nodo ?? -1;
        void Seleccionar(int i) { nodo=i; AvisoPath(i<0 ? "Marca la entrada en el mapa." : "Entrada · punto "+(i+1)); }
        Seleccionar(nodo);
        PlanoAdminPath(Seleccionar,nodo);
        BotonPath("Guardar lugar",()=>{
            if (!PuedeEditarPath) return;
            if (nombre.text.Trim().Length<2 || categoria.text.Trim()=="" || nodo<0)
            { AvisoPath("Faltan nombre, categoría o entrada.");return; }
            if (Catalogo.calle.Any(l=>l.id!=original?.id && BuscadorPath.Normal(nombre.text)==BuscadorPath.Normal(l.nombre)))
            { AvisoPath("Ya existe un lugar con ese nombre."); return; }
            var nuevo=CopiaPath(Catalogo);
            var l=new LugarPath{id=original?.id ?? "b-"+Guid.NewGuid().ToString("N"),nombre=nombre.text.Trim(),nodo=nodo,
                horario=horario.text.Trim(),categoria=categoria.text.Trim(),descripcion=descripcion.text.Trim(),pisos=pisos.text.Trim()};
            nuevo.calle.RemoveAll(v=>v.id==l.id);
            nuevo.calle.Add(l);
            if (AplicarCatalogoPath(nuevo,true,path.revision)) GestionLugaresPath();
        },true);
        if (original!=null) BotonPath("Eliminar lugar",()=>{
            if (Catalogo.eventos.Any(e=>e.lugar==original.id))
            { AvisoPath("Primero reasigna o elimina los eventos de este lugar."); return; }
            ConfirmarPath("¿Eliminar "+original.nombre+"?",()=>{
                var nuevo=CopiaPath(Catalogo);
                nuevo.calle.RemoveAll(l=>l.id==original.id);
                if (AplicarCatalogoPath(nuevo,true,path.revision)) GestionLugaresPath();
            },()=>EditarLugarPath(original));
        },false,true);
    }

    private void TramosPath(int a=-1,int b=-1)
    {
        if (!PuedeEditarPath) return;
        HojaPath("Caminos · Calle 100",()=>AdministrarPath(true));
        TextoPath(a<0 ? "Elige el primer punto." : b<0 ? "Desde el punto "+(a+1)+". Elige el segundo." :
            "Puntos "+(a+1)+" y "+(b+1)+" · "+Math.Round(redCalle.Distancia(a,b))+" m",true);
        PlanoAdminPath(i=>{ if (a<0 || b>=0) TramosPath(i); else if (a!=i) TramosPath(a,i); },a,b);
        if (b>=0)
        {
            bool quitar=redCalle.Vecinos(a).Contains(b);
            string tramo=RedPlano.Tramo(a,b);
            string accion=quitar ? "Cerrar conexión" : "Conectar puntos";
            BotonPath(accion,()=>ConfirmarPath(accion+" "+(a+1)+" → "+(b+1)+" junto a un camino verificado?",()=>{
                var nuevo=CopiaPath(Catalogo);
                if (quitar) { if (!nuevo.agregados.Remove(tramo)) nuevo.cerrados.Add(tramo); }
                else if (!nuevo.cerrados.Remove(tramo)) nuevo.agregados.Add(tramo);
                if (AplicarCatalogoPath(nuevo,true,path.revision)) TramosPath();
            },()=>TramosPath(a,b)),true);
        }
        BotonPath("Reiniciar selección",()=>TramosPath());
        if (Catalogo.cerrados.Count+Catalogo.agregados.Count>0)
            BotonPath("Restablecer conexiones originales",()=>ConfirmarPath("¿Descartar las ediciones de caminos?",()=>{
                var nuevo=CopiaPath(Catalogo);
                nuevo.cerrados.Clear();nuevo.agregados.Clear();
                if (AplicarCatalogoPath(nuevo,true,path.revision)) TramosPath();
            },()=>TramosPath()),false,true);
    }
}

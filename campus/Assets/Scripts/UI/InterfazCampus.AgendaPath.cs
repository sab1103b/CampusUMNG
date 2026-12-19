using System;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public partial class InterfazCampus
{
    private Action refrescarAgendaPath;
    private long cambioAgendaPath;

    private IEnumerable<EventoPath> VigentesPath(bool calle)
    {
        long ahora = DatosPath.Ahora;
        return Catalogo.eventos.Where(e=>e.lugar.StartsWith(calle ? "b-" : "c-") && e.fin>ahora)
            .OrderBy(e=>e.inicio);
    }

    private string SitioPath(EventoPath e) => (LugarPorIdPath(e.lugar)?.nombre ?? "Lugar no disponible")
        +" · "+SedePath(e.lugar.StartsWith("b-"));

    private void PrepararAgendaPath()
    {
        foreach (var id in Persona.alertas.ToArray())
        {
            var e=Catalogo.eventos.Find(x=>x.id==id);
            if (e!=null && e.fin>DatosPath.Ahora) AlertasPath.Programar(e,SitioPath(e));
            else { AlertasPath.Cancelar(id); Persona.alertas.Remove(id); }
        }
        Persona.avisados.RemoveAll(a=>!Catalogo.eventos.Any(e=>e.Clave==a && e.fin>DatosPath.Ahora));
    }

    private void RevisarAvisosPath()
    {
        long ahora=DatosPath.Ahora;
        if (refrescarAgendaPath!=null && ahora>=cambioAgendaPath) refrescarAgendaPath();
        if (ui.AvisoVisible || pathAdmin || !Application.isFocused) return;
        foreach (var e in Catalogo.eventos)
        {
            if (!Persona.alertas.Contains(e.id) || !e.Avisar(ahora) || Persona.avisados.Contains(e.Clave)) continue;
            Persona.avisados.Add(e.Clave);
            GuardarPath();
            string cuando = e.inicio<=ahora ? "En curso" : "En "+(long)Math.Ceiling((e.inicio-ahora)/60.0)+" min";
            string aviso = cuando+" · "+e.titulo+" · "+SitioPath(e);
            if (ventanaPath!=null) AvisoPath(aviso); else ui.Avisar(UIRapida.TextoSeguro(aviso));
            break;
        }
    }

    private void AlternarAlertaPath(EventoPath e, Action volver)
    {
        bool marcar=PersonalPath.Alternar(Persona.alertas,e.id);
        if (!marcar)
        {
            AlertasPath.Cancelar(e.id);
            Persona.avisados.Remove(e.Clave);
        }
        volver();
        if (!GuardarPath() || !marcar) return;
        proximoAvisoPath=0;
        StartCoroutine(AlertasPath.Permiso(permitido=>{
            var actual=Catalogo.eventos.Find(x=>x.id==e.id);
            if (actual==null || !Persona.alertas.Contains(e.id)) return;
            if (permitido) AlertasPath.Programar(actual,SitioPath(actual));
            else AvisoPath("Aviso guardado. Sin permiso, sólo aparece dentro de la app.");
        }));
    }

    private void AgendaPath(int filtro=0, string texto="")
    {
        HojaPath("Eventos");
        long ahora=DatosPath.Ahora;
        DateTime hoy=DatosPath.Bogota(ahora).Date;
        void Aqui()=>AgendaPath(filtro,texto);
        refrescarAgendaPath=Aqui;
        cambioAgendaPath=new DateTimeOffset(hoy.AddDays(1),TimeSpan.FromHours(-5)).ToUnixTimeSeconds();
        var c=CampoPath("Buscar por evento, lugar o categoría",texto);
        c.onSubmit.AddListener(_=>AgendaPath(filtro,c.text));
        AccionesPath(("Buscar",()=>AgendaPath(filtro,c.text)),("Limpiar",()=>AgendaPath()));
        AccionesPath(("Todos",()=>AgendaPath(0,c.text)),("Hoy",()=>AgendaPath(1,c.text)),
            ("En curso",()=>AgendaPath(2,c.text)),("Mis avisos",()=>AgendaPath(3,c.text)));
        TextoPath(new[]{"Agenda de la sede","Hoy","En curso","Mis avisos"}[filtro],true);
        TextoPath("Hora de Bogotá · "+EstadoRedPath());
        int cuenta=0;
        foreach (var e in VigentesPath(enCalle100))
        {
            cambioAgendaPath=Math.Min(cambioAgendaPath,e.inicio>ahora ? e.inicio : e.fin);
            if (filtro==1 && DatosPath.Bogota(e.inicio).Date>hoy || filtro==2 && !e.EnCurso(ahora) ||
                filtro==3 && !Persona.alertas.Contains(e.id)) continue;
            if (!BuscadorPath.Normal(e.titulo+" "+e.categoria+" "+SitioPath(e)+" "+e.detalle)
                .Contains(BuscadorPath.Normal(texto))) continue;
            TarjetaEventoPath(e,Aqui); cuenta++;
        }
        if (cuenta==0) TextoPath("Sin eventos para esta selección.");
        if (admin!=null && admin.EstaAutenticado) TextoPath("Para editar eventos abre Administración y elige Mapas y eventos.");
    }

    private void TarjetaEventoPath(EventoPath e, Action volver)
    {
        string estado=e.EnCurso(DatosPath.Ahora) ? "En curso" : DatosPath.Fecha(e.inicio);
        BotonPath(e.titulo+"\n"+estado+" · "+SitioPath(e)+(Persona.alertas.Contains(e.id) ? " · Aviso activo" : ""),
            ()=>DetalleEventoPath(e.id,volver));
    }

    private void DetalleEventoPath(string id, Action volver)
    {
        var e=Catalogo.eventos.Find(x=>x.id==id);
        if (e==null) { volver(); return; }
        HojaPath("Evento",volver);
        void Aqui()=>DetalleEventoPath(id,volver);
        TextoPath(e.titulo,true);
        TextoPath(e.categoria+" · "+SitioPath(e));
        TextoPath(DatosPath.Fecha(e.inicio)+" – "+DatosPath.Fecha(e.fin)+"\nHora de Bogotá");
        TextoPath(e.detalle);
        if (e.fin<=DatosPath.Ahora) { TextoPath("Finalizado"); return; }
        refrescarAgendaPath=Aqui;
        cambioAgendaPath=e.inicio>DatosPath.Ahora ? e.inicio : e.fin;
        if (e.inicio>DatosPath.Ahora || Persona.alertas.Contains(id))
            BotonPath(Persona.alertas.Contains(id) ? "Quitar recordatorio" : "Avisarme 15 minutos antes",()=>AlternarAlertaPath(e,Aqui),true);
        var l=LugarPorIdPath(e.lugar);
        if (l==null) return;
        AccionesPath(("Ver lugar",()=>{ CambiarSede(l.Calle); FichaPath(l,Aqui); }),
            ("Cómo llegar",()=>{ CambiarSede(l.Calle); RutaPath(l); }));
    }
}

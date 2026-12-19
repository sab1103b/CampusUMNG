using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

public partial class InterfazCampus
{
    [Serializable] private class ConfigPath { public string url = ""; public bool estadisticas = false; }
    private string servidorPath, estadoRedPath, estadoCajica;
    private bool ocupadoPath, enviarUsoPath;
    private float consultarPath;
    private readonly Dictionary<string,float> ultimaSeleccionPath = new Dictionary<string,float>();

    private const string PreferenciaServidor = "campus.servidor.multisede";
    private const string PreferenciaUso = "campus.uso.multisede";
    private static string DireccionCentral(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim().TrimEnd('/'),UriKind.Absolute,out var u)
            || u.Scheme!="https" || u.UserInfo!="" || u.Query!="" || u.Fragment!="" ||
            !u.AbsolutePath.EndsWith("/catalogo",StringComparison.Ordinal)) return null;
        return new Uri(u,".").AbsoluteUri;
    }

    private void PrepararRedPath()
    {
        var archivo=Resources.Load<TextAsset>("Sedes/AgendaPath");
        ConfigPath config=null;
        try { if (archivo!=null) config=JsonUtility.FromJson<ConfigPath>(archivo.text); }
        catch (ArgumentException) { Debug.LogWarning("AgendaPath.json inválido. Se usará la preferencia local."); }
        servidorPath=DireccionCentral(PlayerPrefs.GetString(PreferenciaServidor,config?.url ?? ""));
        enviarUsoPath=servidorPath!=null && PlayerPrefs.GetInt(PreferenciaUso,config?.estadisticas==true ? 1 : 0)==1;
    }

    private void AjustarServidorPath(Action volver)
    {
        if (!PuedeEditarPath) return;
        HojaPath("Conexión del dispositivo",volver);
        TextoPath("Usa únicamente el servidor del equipo. La dirección debe ser HTTPS y terminar en /catalogo. Una dirección nueva requiere revisar la primera descarga.");
        var campo=CampoPath("Dirección del catálogo",servidorPath==null ? "" : servidorPath+"catalogo",300);
        void Aplicar(string url,bool uso)
        {
            if (!PuedeEditarPath) return;
            if (ocupadoPath) { AvisoPath("Termina primero la operación en curso."); return; }
            string destino=DireccionCentral(url);
            if (destino==null && url!="") { AvisoPath("Revisa la URL HTTPS y la terminación /catalogo."); return; }
            if (destino!=servidorPath)
            {
                path.revisionCajica=path.revision="";
                estadoCajica=estadoRedPath=null;
                if (!GuardarPath()) return;
            }
            servidorPath=destino;
            enviarUsoPath=uso && destino!=null;
            PlayerPrefs.SetString(PreferenciaServidor,destino==null ? "" : destino+"catalogo");
            PlayerPrefs.SetInt(PreferenciaUso,enviarUsoPath ? 1 : 0);
            PlayerPrefs.Save();
            consultarPath=0;
            volver();
        }
        BotonPath("Conectar solo el catálogo",()=> {
            if (campo.text.Trim()=="") { AvisoPath("Introduce una dirección."); return; }
            Aplicar(campo.text.Trim(),false);
        },true);
        TextoPath("Las estadísticas son opcionales. Al activarlas se enviarán los recuentos diarios pendientes de este equipo, sin nombres ni GPS.");
        BotonPath("Conectar catálogo y estadísticas",()=>{
            string url=campo.text.Trim();
            if (DireccionCentral(url)==null) { AvisoPath("Revisa la dirección del catálogo."); return; }
            ConfirmarPath("¿Enviar también los recuentos a "+url+"?",()=>Aplicar(url,true),()=>AjustarServidorPath(volver));
        });
        BotonPath("Usar solo datos locales",()=>Aplicar("",false));
    }

    private string EstadoRedPath() => servidorPath==null ? "Modo local · cambios solo en este dispositivo" :
        path.cambios ? "Agenda y Calle 100 · cambios locales sin publicar" : estadoRedPath ?? "Agenda y Calle 100 · pendientes de consulta";

    private void ConsultarRedPath()
    {
        if (servidorPath==null || ocupadoPath || Time.unscaledTime<consultarPath ||
            !Application.isFocused || !BaseDatosLocal.Lista || !lugares.CargaTerminada ||
            ui.PantallaActual!=PUsuario || ventanaPath!=null) return;
        consultarPath=Time.unscaledTime+45;
        StartCoroutine(ActualizarCentral());
    }

    private bool ConsultaSegura => ui!=null && ui.PantallaActual==PUsuario && ventanaPath==null &&
        Application.isFocused && CapaAbierta()==Capa.Ninguna;

    private IEnumerator ActualizarCentral()
    {
        if (!ConsultaSegura) { consultarPath=Time.unscaledTime+5; yield break; }
        if (comoLlegar==null || !comoLlegar.RutaActiva)
            yield return TransferirPath("cajica",null,null);
        if (!ocupadoPath && ConsultaSegura && !path.cambios)
            yield return TransferirPath("catalogo",null,null);
        if (!ocupadoPath && enviarUsoPath && ConsultaSegura)
        {
            ocupadoPath=true;
            try { yield return SubirUso(); }
            finally { ocupadoPath=false; }
        }
    }

    private void OpcionesRedPath(Action volver)
    {
        BotonPath("Configurar conexión",()=>AjustarServidorPath(volver));
        if (servidorPath==null) return;
        TextoPath("Destino · "+servidorPath);
        TextoPath(estadoCajica ?? "Cajicá · pendiente de consulta");
        TextoPath("La agenda incluye los eventos de las dos sedes y el plano de Calle 100. Publica primero los lugares nuevos de Cajicá.");
        var clave=CampoPath("Clave de publicación del servidor","",256);
        clave.contentType=TMP_InputField.ContentType.Password;
        clave.ForceLabelUpdate();
        void Accion(string recurso, bool publicar)
        {
            if (!PuedeEditarPath) return;
            if (ocupadoPath) { AvisoPath("Espera a que termine la sincronización."); return; }
            string token=publicar ? clave.text.Trim() : null;
            if (publicar && string.IsNullOrEmpty(token)) { AvisoPath("Falta la clave de publicación."); return; }
            if (publicar && token.Any(c=>c<32 || c>126)) { AvisoPath("La clave del servidor solo admite caracteres ASCII imprimibles."); return; }
            clave.text="";
            if (publicar) StartCoroutine(TransferirPath(recurso,token,volver));
            else ConfirmarPath("¿Reemplazar los cambios locales de "+(recurso=="cajica" ? "Cajicá" : "la agenda y Calle 100")+
                " por la última versión publicada?",()=>{
                    if (PuedeEditarPath && !ocupadoPath) StartCoroutine(TransferirPath(recurso,null,volver));
                },volver);
        }
        TextoPath("Cajicá · lugares, servicios, caminos y modelos",true);
        AccionesPath(("Publicar",()=>Accion("cajica",true)),("Descargar",()=>Accion("cajica",false)));
        TextoPath("Agenda y Calle 100",true);
        AccionesPath(("Publicar",()=>Accion("catalogo",true)),("Descargar",()=>Accion("catalogo",false)));
        BotonPath("Consultar ranking del mes",()=>Accion("ranking",true));
        TextoPath(enviarUsoPath ? "Se envían recuentos diarios de consultas sin nombre, ubicación ni identificador de dispositivo." :
            "Envío de estadísticas desactivado en esta instalación.");
    }

    private void ResultadoCentral(string recurso,string mensaje,bool informar)
    {
        if (recurso=="cajica") estadoCajica="Cajicá · "+mensaje;
        else if (recurso=="catalogo") estadoRedPath="Agenda y Calle 100 · "+mensaje;
        if (informar && PuedeEditarPath) AvisoPath(mensaje);
    }

    private IEnumerator TransferirPath(string recurso,string clave,Action volver)
    {
        bool manual=volver!=null, ranking=recurso=="ranking", cajica=recurso=="cajica";
        bool publicar=clave!=null && !ranking;
        if (ocupadoPath || (manual && !PuedeEditarPath)) yield break;
        ocupadoPath=true;
        var referencia=Catalogo;
        var hoja=ventanaPath;
        string anterior=cajica ? path.revisionCajica : path.revision;
        string antes=null, falla=null;
        try
        {
            if (cajica)
            {
                try { antes=RepositorioCampus.ExportarCajica().Texto(); }
                catch (Exception) { falla="No se pudo leer la base local."; }
                if (falla!=null) { ResultadoCentral(recurso,falla,manual); yield break; }
                if (!manual && !string.IsNullOrEmpty(path.baseCajica) && CajicaPath.Huella(antes)!=path.baseCajica)
                { ResultadoCentral(recurso,"cambios locales sin publicar",false); yield break; }
            }
            string url=servidorPath+recurso;
            string texto=publicar ? (cajica ? antes : JsonUtility.ToJson(referencia)) : null;
            using (var r=publicar ? UnityWebRequest.Put(url,Encoding.UTF8.GetBytes(texto)) : UnityWebRequest.Get(url))
            {
                r.timeout=12;
                r.redirectLimit=0;
                if (clave!=null) r.SetRequestHeader("Authorization","Bearer "+clave);
                if (publicar)
                {
                    r.SetRequestHeader("Content-Type","application/json");
                    r.SetRequestHeader("If-Match",string.IsNullOrEmpty(anterior) ? "\"0\"" : anterior);
                }
                else if (!manual && !string.IsNullOrEmpty(anterior)) r.SetRequestHeader("If-None-Match",anterior);
                if (manual) AvisoPath("Conectando con el servidor…");
                yield return r.SendWebRequest();
                if (manual && (!PuedeEditarPath || hoja==null || ventanaPath!=hoja)) yield break;
                if (!manual && (!ConsultaSegura || (cajica && comoLlegar!=null && comoLlegar.RutaActiva))) yield break;
                if (r.responseCode==304) { ResultadoCentral(recurso,"al día",false); yield break; }
                if (r.result!=UnityWebRequest.Result.Success)
                {
                    string error=r.responseCode==412 ? "Existe otra versión. Conservamos tus cambios. Revisa antes de descargar." :
                        r.responseCode==401 ? "Clave de publicación incorrecta." :
                        r.responseCode==404 ? "Aún no hay una publicación en este servidor." :
                        r.responseCode==422 ? "Revisa los lugares de los eventos, datos y conexiones." :
                        r.responseCode==503 ? "El servidor no tiene configurada la clave." :
                        "Sin conexión o servicio no disponible. Se conservan los datos locales.";
                    ResultadoCentral(recurso,error,manual);
                    yield break;
                }
                try
                {
                    if (r.downloadedBytes>4000000) throw new ArgumentException();
                    if (ranking) MostrarRankingPath(JsonUtility.FromJson<RankingPath>(r.downloadHandler.text),volver);
                    else
                    {
                        string revision=r.GetResponseHeader("ETag");
                        if (string.IsNullOrEmpty(revision) || revision.Length>80) throw new ArgumentException();
                        if (cajica) falla=RecibirCajica(antes,publicar ? null : r.downloadHandler.text,revision,manual);
                        else if (referencia!=Catalogo || (!manual && path.cambios)) falla="Hubo cambios locales. Revisa el catálogo.";
                        else if (publicar)
                        {
                            path.cambios=false; path.revision=revision;
                            if (!GuardarPath()) { path.cambios=true; path.revision=anterior; falla="No se pudo guardar la revisión."; }
                        }
                        else if (!AplicarCatalogoPath(JsonUtility.FromJson<CatalogoPath>(r.downloadHandler.text),false,revision))
                            falla="No se aplicó la agenda recibida.";
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Sincronización de "+recurso+": "+ex.GetType().Name);
                    falla="No se pudo guardar o validar la respuesta.";
                }
                if (ranking && falla==null) yield break;
                ResultadoCentral(recurso,falla ?? "al día",manual);
                if (manual && falla==null) volver();
            }
        }
        finally { ocupadoPath=false; }
    }

    private string RecibirCajica(string antes,string recibido,string revision,bool manual)
    {
        if (!BaseDatosLocal.Lista || antes!=RepositorioCampus.ExportarCajica().Texto())
            return "El mapa cambió durante la operación. Se conserva la edición local.";
        if (recibido!=null)
        {
            var nuevo=JsonUtility.FromJson<CajicaPath>(recibido);
            if (nuevo==null || !nuevo.Valido()) return "Catálogo no válido.";
            if (nuevo.Texto()!=antes)
            {
                if (!manual && (Application.isEditor || (string.IsNullOrEmpty(path.baseCajica) &&
                    !BaseDatosLocal.InstalacionSinEdiciones()))) return "revisa y descarga desde administración";
                if (path.cambios && Catalogo.eventos.Any(e=>e.lugar.StartsWith("c-") &&
                    !nuevo.lugares.Exists(l=>"c-"+l.id==e.lugar))) return "Revisa los eventos locales antes de quitar sus lugares.";
                RepositorioCampus.ImportarCajica(nuevo);
                lugares.Recargar();
                antes=RepositorioCampus.ExportarCajica().Texto();
            }
        }
        path.baseCajica=CajicaPath.Huella(antes);
        path.revisionCajica=revision;
        return GuardarPath() ? null : "No se pudo guardar la revisión local.";
    }

    private void RegistrarUsoCentral(string id)
    {
        if (!enviarUsoPath || servidorPath==null || ui.PantallaActual!=PUsuario) return;
        float ahora=Time.realtimeSinceStartup;
        if (ultimaSeleccionPath.TryGetValue(id,out float ultima) && ahora-ultima<5f) return;
        try { UsoPath.Sumar(id); ultimaSeleccionPath[id]=ahora; }
        catch (Exception e) { Debug.LogWarning("Contador local: "+e.GetType().Name); }
    }

    [Serializable] private class AcuseUso { public bool ok=false; public string lote=""; }

    private IEnumerator SubirUso()
    {
        LotePath lote=null;
        try { lote=UsoPath.Pendiente(); }
        catch (Exception e) { Debug.LogWarning("Cola local: "+e.GetType().Name); }
        if (lote==null || servidorPath==null || !enviarUsoPath) yield break;
        using (var r=UnityWebRequest.Put(servidorPath+"uso",Encoding.UTF8.GetBytes(JsonUtility.ToJson(lote))))
        {
            r.method="POST"; r.timeout=10; r.redirectLimit=0;
            r.SetRequestHeader("Content-Type","application/json");
            yield return r.SendWebRequest();
            if (r.responseCode==422)
            {
                // Una sede sin publicar no debe bloquear las consultas de la otra.
                try { UsoPath.Posponer(lote.lote); }
                catch (Exception e) { Debug.LogWarning("Cola diferida: "+e.GetType().Name); }
                yield break;
            }
            if (r.result!=UnityWebRequest.Result.Success || r.responseCode!=200) yield break;
            try
            {
                var acuse=JsonUtility.FromJson<AcuseUso>(r.downloadHandler.text);
                if (acuse!=null && acuse.ok && acuse.lote==lote.lote) UsoPath.Confirmar(lote.lote);
            }
            catch (Exception e) { Debug.LogWarning("Confirmación local: "+e.GetType().Name); }
        }
    }

    private void MostrarRankingPath(RankingPath respuesta,Action volver)
    {
        if (respuesta?.items==null || !PuedeEditarPath) throw new ArgumentException();
        HojaPath("Consultas de ambas sedes",volver);
        TextoPath(respuesta.desde+" a "+respuesta.hasta+" · Hora de Bogotá");
        TextoPath("Aperturas de ficha o selecciones de destino. No miden asistencia.");
        var nombres=ListaPath(false).Concat(ListaPath(true)).ToDictionary(l=>l.id,l=>l.nombre);
        if (respuesta.items.Count==0) TextoPath("Sin consultas recibidas en este periodo.");
        foreach (var f in respuesta.items)
            TextoPath(f.cantidad+" · "+(nombres.TryGetValue(f.lugar,out string nombre) ? nombre : f.lugar)+
                      " · "+SedePath(f.sede=="calle100"));
    }
}

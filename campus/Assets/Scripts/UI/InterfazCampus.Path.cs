using System;
using System.Collections.Generic;
using System.Linq;
using Mapbox.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class InterfazCampus
{
    private const float AltoPath = UIRapida.ToqueMinimo + 16;
    private DatosPath path;
    private RectTransform barraPath, ventanaPath, cuerpoPath;
    private ScrollRect scrollPath;
    private float altoContenidoPath, proximaLecturaPath, proximoAvisoPath;
    private bool pathAdmin, usandoGpsPath;
    private Action volverPath;
    private Func<double,double,bool> dentroPath;
    private Button botonGpsPath;
    private RedPlano.Ajuste? lecturaPath;
    private Texture2D fotoPath;
    private TMP_Text mensajePath;
    private PersonalPath Persona => path.personal;
    private CatalogoPath Catalogo => path.catalogo;
    private bool PuedeEditarPath => admin != null && admin.EstaAutenticado && ui.PantallaActual == PAdmin;
    private static string SedePath(bool calle) => calle ? "Calle 100" : "Cajicá";

    private void PrepararPath(Transform raiz)
    {
        path = DatosPath.Leer(redCalle?.nodos.Length ?? 66, out bool recuperado);
        if (recuperado) ui.Avisar("Revisa tus datos locales. Se recuperó la última versión legible.", true);
        if (redCalle != null)
        {
            if (redCalle.Configurar(Catalogo)) planoCalle.RecargarTramos();
            var archivo = Resources.Load<TextAsset>("Sedes/GeometriaCalle100");
            if (archivo != null) dentroPath = GeometriaCalle100.Limite(archivo);
        }
        barraPath = UIRapida.Panel("ExplorarPath", raiz, UIRapida.SuperficieOpaca).rectTransform;
        UIRapida.Anclar(barraPath, Vector2.up, Vector2.one, new Vector2(.5f,1),
            Vector2.zero, new Vector2(-32,AltoPath));
        FilaPath(barraPath, ("Lugares", () => DirectorioPath()), ("Patroclo", () => AsistentePath("")),
            ("Eventos", () => AgendaPath()), ("Mi perfil", PerfilPath));
        PrepararAgendaPath();
        PrepararRedPath();
        ActualizarPinesPath();
    }

    private TMP_Text contadorPath;
    private long cambioPinesPath;

    private void ActualizarPinesPath()
    {
        long ahora=DatosPath.Ahora;
        var finDia=DatosPath.Bogota(ahora).Date.AddDays(1);
        cambioPinesPath=new DateTimeOffset(finDia,TimeSpan.FromHours(-5)).ToUnixTimeSeconds();
        var activos=Catalogo.eventos.Where(e=>e.fin>ahora && DatosPath.Bogota(e.inicio)<finDia).ToList();
        if (activos.Count>0) cambioPinesPath=Math.Min(cambioPinesPath,activos.Min(e=>e.fin));
        if (contadorPath!=null)
        {
            int n=activos.Count(e=>e.lugar.StartsWith(enCalle100 ? "b-" : "c-"));
            contadorPath.text=n==0 ? "Eventos" : "Eventos · "+n;
        }
        if (planoCalle!=null) planoCalle.EtiquetasPath(Catalogo.calle,
            new HashSet<string>(activos.Select(e=>e.lugar)),l=>FichaPath(l,null));
    }

    private void ActualizarPath()
    {
        if (path == null || ui == null) return;
        if (pathAdmin && !PuedeEditarPath) CerrarPath();
        ConsultarRedPath();
        if (Time.unscaledTime >= proximoAvisoPath)
        {
            proximoAvisoPath = Time.unscaledTime + 5;
            if (DatosPath.Ahora>=cambioPinesPath) ActualizarPinesPath();
            RevisarAvisosPath();
        }
        if (ui.PantallaActual == PUsuario && enCalle100 && Time.unscaledTime >= proximaLecturaPath)
        {
            proximaLecturaPath = Time.unscaledTime + 2;
            LeerGpsPath();
        }
    }

    private string estadoGpsPath;
    private void LeerGpsPath()
    {
        if (redCalle == null || ubicacion == null) return;
        var g = ubicacion.UbicacionReal;
        RedPlano.Ajuste? nuevo = null;
        if (!ubicacion.LecturaPathValida) estadoGpsPath = "Sin señal GPS precisa. Selecciona un origen manual.";
        else if (dentroPath == null || !dentroPath(g.x,g.y))
            estadoGpsPath = "Estás fuera de Calle 100. Elige un origen manual.";
        else
        {
            var a = redCalle.Proyectar(g.x,g.y);
            if (a.error > 28) estadoGpsPath = "No hay un camino cercano. Elige el origen en el plano.";
            else { nuevo = a; estadoGpsPath = null; }
        }
        var txt = UIRapida.TextoDe(botonGpsPath);
        if (txt != null) txt.text = nuevo.HasValue ? (ubicacion.PrecisionM>0 ? "GPS · ±" + Mathf.CeilToInt(ubicacion.PrecisionM) + " m" : "GPS simulado") : "Mi ubicación";
        if (!lecturaPath.HasValue && !nuevo.HasValue) return;
        if (lecturaPath.HasValue && nuevo.HasValue &&
            Math.Abs(lecturaPath.Value.x-nuevo.Value.x)+Math.Abs(lecturaPath.Value.y-nuevo.Value.y)<5) return;
        lecturaPath = nuevo;
        planoCalle.PosicionarGps(nuevo);
        if (!usandoGpsPath) return;
        if (nuevo.HasValue) inicioCalle = nuevo.Value.Cercano;
        else
        {
            usandoGpsPath = false;
            ui.Avisar("GPS interrumpido. La ruta conserva el último origen como punto fijo.");
        }
        ActualizarRutaCalle(false);
    }

    private void UsarGpsPath()
    {
        LeerGpsPath();
        if (!lecturaPath.HasValue) { ui.Avisar(estadoGpsPath ?? "GPS no disponible."); return; }
        usandoGpsPath = true;
        inicioCalle = lecturaPath.Value.Cercano;
        ActualizarRutaCalle();
        if (finCalle < 0)
        {
            if (vista3D) planoCalle.Encuadrar(); else planoCalle.CentrarOrigen();
        }
    }

    private bool GuardarPath()
    {
        if (path.Guardar()) return true;
        AvisoPath("No se pudo guardar en el dispositivo. Revisa el espacio disponible.");
        return false;
    }

    private void RegistrarVisitaPath(string id)
    {
        if (path == null || string.IsNullOrEmpty(id)) return;
        RegistrarUsoCentral(id);
        if (Persona.recientes.FirstOrDefault() == id) return;
        Persona.Visitar(id);
        GuardarPath();
    }

    private void AvisoPath(string mensaje)
    {
        if (mensajePath != null) mensajePath.text = mensaje;
        else ui.Avisar(mensaje);
    }

    private void CerrarPath()
    {
        if (ventanaPath != null)
        {
            ventanaPath.gameObject.SetActive(false);
            Destroy(ventanaPath.gameObject);
        }
        if (fotoPath != null) Destroy(fotoPath);
        fotoPath = null;
        ventanaPath = cuerpoPath = null;
        mensajePath = null;
        volverPath = null;
        refrescarAgendaPath = null;
        pathAdmin = false;
    }

    private void RetrocederPath()
    {
        var volver = volverPath;
        if (volver != null) volver(); else CerrarPath();
    }

    // Las hojas ocupan la zona segura del mismo canvas. Atrás nunca abandona una pantalla
    // de administración con una hoja abierta, y las escrituras vuelven a verificar la sesión.
    private void HojaPath(string titulo, Action volver = null)
    {
        bool edicion = ui.PantallaActual == PAdmin;
        CerrarPath();
        if (edicion && !PuedeEditarPath) return;
        if (!edicion) CerrarCapasExcepto(Capa.Ninguna);
        pathAdmin = edicion;
        volverPath = volver;
        Transform raiz = edicion ? ZonaSegura.En(btnAgregarLugar.GetComponentInParent<Canvas>(true).rootCanvas.gameObject)
                                  : selectorSedes.parent;
        ventanaPath = UIRapida.Panel("CampusPath", raiz, UIRapida.SuperficieOpaca).rectTransform;
        UIRapida.Estirar(ventanaPath);
        var barra = UIRapida.Panel("Cabecera", ventanaPath, UIRapida.SuperficieOpaca).rectTransform;
        UIRapida.LineaAcento(barra);
        UIRapida.Anclar(barra, Vector2.up, Vector2.one, Vector2.up, Vector2.zero, new Vector2(0,142));
        var nombre = UIRapida.Texto(barra,"Seccion",titulo,48,UIRapida.Azul,null,true);
        UIRapida.Estirar(nombre.rectTransform,36,0,254);
        nombre.enableAutoSizing = true;
        nombre.fontSizeMin = 29;
        nombre.fontSizeMax = 48;
        var b = UIRapida.Boton(barra,"Volver",volver == null ? "Cerrar" : "Atrás",34,
            UIRapida.Primario,UIRapida.SobrePrimario,null,RetrocederPath);
        UIRapida.Redondear(b.image);
        UIRapida.Anclar((RectTransform)b.transform,Vector2.one,Vector2.one,Vector2.one,new Vector2(-28,-20),new Vector2(200,102));

        mensajePath = UIRapida.Texto(ventanaPath,"Estado",edicion ? "Administración · " + admin.NicknameActual :
            SedePath(enCalle100),32,UIRapida.SobreAzulClaro,null,true,TextAlignmentOptions.Center);
        mensajePath.richText = false;
        UIRapida.Anclar(mensajePath.rectTransform,Vector2.up,Vector2.one,Vector2.up,new Vector2(24,-144),new Vector2(-48,86));
        mensajePath.enableAutoSizing = true;
        mensajePath.fontSizeMin = 24;
        mensajePath.fontSizeMax = 32;
        var zona = UIRapida.Panel("Vista",ventanaPath,UIRapida.FondoCampo).rectTransform;
        UIRapida.Estirar(zona,0,0,0,234);
        zona.gameObject.AddComponent<RectMask2D>();
        scrollPath = zona.gameObject.AddComponent<ScrollRect>();
        scrollPath.horizontal = false;
        scrollPath.movementType = ScrollRect.MovementType.Clamped;
        scrollPath.scrollSensitivity = 55;
        scrollPath.viewport = zona;
        cuerpoPath = UIRapida.Rect("Contenido", zona);
        UIRapida.Anclar(cuerpoPath,Vector2.up,Vector2.one,Vector2.up,new Vector2(30,0),new Vector2(-60,0));
        scrollPath.content = cuerpoPath;
        altoContenidoPath = 20;
        CamaraMapa.Despertar();
    }

    private void ColocarPath(RectTransform rt, float h)
    {
        UIRapida.Anclar(rt,Vector2.up,Vector2.one,Vector2.up,new Vector2(0,-altoContenidoPath),new Vector2(0,h));
        altoContenidoPath += h+16;
        cuerpoPath.sizeDelta = new Vector2(-60,altoContenidoPath+50);
    }

    private void TextoPath(string texto, bool titulo = false)
    {
        if (string.IsNullOrWhiteSpace(texto)) return;
        float tam = titulo ? 39 : 33;
        var t = UIRapida.Texto(cuerpoPath,"Texto",texto,tam,titulo ? UIRapida.Azul : UIRapida.Oscuro,null,titulo);
        t.richText = false;
        t.raycastTarget = false;
        float ancho = Mathf.Max(400,cuerpoPath.rect.width - 18);
        ColocarPath(t.rectTransform, Mathf.Max(tam*1.6f, t.GetPreferredValues(texto,ancho,Mathf.Infinity).y+18));
    }

    private TMP_InputField CampoPath(string etiqueta, string valor = "", int max = 80, bool largo = false)
    {
        TextoPath(etiqueta, true);
        var c = UIRapida.Campo(cuerpoPath,"Campo",etiqueta,null,largo,max);
        c.richText = false;
        c.textComponent.richText = false;
        c.text = valor ?? "";
        ColocarPath((RectTransform)c.transform,largo ? 225 : 112);
        return c;
    }

    private void FilaPath(RectTransform rt, params (string texto,Action accion)[] items)
    {
        for (int i=0;i<items.Length;i++)
        {
            var item = items[i];
            var b = UIRapida.Boton(rt,"Accion",item.texto,32,UIRapida.AzulClaro,UIRapida.SobreAzulClaro,null,()=>item.accion());
            UIRapida.TextoDe(b).richText = false;
            if (rt==barraPath && i==2) contadorPath=UIRapida.TextoDe(b);
            UIRapida.Redondear(b.image);
            var r = (RectTransform)b.transform;
            r.anchorMin = new Vector2((float)i/items.Length,0);
            r.anchorMax = new Vector2((i+1f)/items.Length,1);
            r.offsetMin = new Vector2(6,8); r.offsetMax = -r.offsetMin;
        }
    }

    private void AccionesPath(params (string texto,Action accion)[] items)
    {
        var fila = UIRapida.Rect("Opciones",cuerpoPath);
        ColocarPath(fila,120);
        FilaPath(fila,items);
    }

    private void BotonPath(string texto, Action accion, bool principal=false, bool rojo=false)
    {
        var b = UIRapida.Boton(cuerpoPath,"Accion",texto,34,rojo ? UIRapida.Rojo :
            principal ? UIRapida.Primario : UIRapida.SuperficieOpaca,
            rojo ? Color.white : principal ? UIRapida.SobrePrimario : UIRapida.SobreAzulClaro,null,()=>accion());
        UIRapida.TextoDe(b).richText = false;
        UIRapida.Redondear(b.image);
        ColocarPath((RectTransform)b.transform, texto.Contains("\n") ? 144 : 110);
    }

    private void ConfirmarPath(string pregunta, Action si, Action no)
    {
        HojaPath("Confirmar",no);
        TextoPath(pregunta,true);
        BotonPath("Cancelar", no);
        BotonPath("Confirmar", si, false, true);
    }
}

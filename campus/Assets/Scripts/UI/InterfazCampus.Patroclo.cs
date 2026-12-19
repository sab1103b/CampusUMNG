using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class InterfazCampus
{
    private readonly List<string> preguntasPath = new List<string>();

    private void AsistentePath(string pregunta)
    {
        HojaPath("Patroclo");
        string nombre = (Persona.nombre ?? "").Trim().Split(' ')[0];
        TextoPath("Hola"+(nombre.Length>0 ? ", "+nombre : "")+". Puedo buscar servicios, calcular rutas y consultar la agenda de "+SedePath(enCalle100)+".");
        var c = CampoPath("Pregúntale a Patroclo",pregunta,180);
        void Enviar() { if (c.text.Trim().Length>0) AsistentePath(c.text.Trim()); }
        c.onSubmit.AddListener(_=>Enviar());
        AccionesPath(("Preguntar",Enviar),("Limpiar",()=>{preguntasPath.Clear();AsistentePath("");}));
        void Aqui()=>AsistentePath(pregunta);
        if (!string.IsNullOrWhiteSpace(pregunta))
        {
            preguntasPath.Remove(pregunta);
            preguntasPath.Insert(0,pregunta);
            if (preguntasPath.Count>6) preguntasPath.RemoveAt(6);
            TextoPath("Patroclo",true);
            ResponderPath(BuscadorPath.Normal(pregunta),Aqui);
        }
        TextoPath("Preguntas sugeridas",true);
        foreach (var q in new[]{"¿Qué eventos hay hoy?","¿Qué hay cerca de mí?",enCalle100 ?
            "¿Cómo llego de biblioteca a canchas?" : "¿Dónde puedo comer?","¿Dónde queda el parqueadero?"})
            BotonPath(q,()=>AsistentePath(q));
        if (preguntasPath.Any(x=>x!=pregunta))
        {
            TextoPath("Consultas de esta sesión",true);
            foreach (var previa in preguntasPath.Where(x=>x!=pregunta)) BotonPath(previa,()=>AsistentePath(previa));
        }
    }

    private void ResponderPath(string q, Action volver)
    {
        bool Dice(string expresion) => Regex.IsMatch(q,@"\b("+expresion+@")\b");
        var todos=ListaPath(enCalle100).ToList();
        var mencion = todos.Select(l=>(l,n:BuscadorPath.Normal(l.nombre))).Where(a=>a.n!="" && (" "+q+" ").Contains(" "+a.n+" "))
            .OrderByDescending(a=>a.n.Length).Select(a=>a.l).FirstOrDefault();
        if (Dice("evento|eventos|agenda|actividad|actividades|programacion|que pasa"))
        {
            var dia = DatosPath.Bogota(DatosPath.Ahora).Date.AddDays(Dice("manana") ? 1 : 0);
            var lista=VigentesPath(enCalle100).Where(e=>(mencion==null || mencion.id==e.lugar) &&
                (!Dice("hoy|manana") || DatosPath.Bogota(e.inicio)<dia.AddDays(1) && DatosPath.Bogota(e.fin)>dia) &&
                (!Dice("ahora") || e.EnCurso(DatosPath.Ahora))).ToList();
            TextoPath(lista.Count==0 ? "No hay eventos registrados para esa consulta." : "Encontré "+lista.Count+" en la agenda.");
            foreach (var e in lista.Take(5)) TarjetaEventoPath(e,volver);
            BotonPath("Ver agenda completa",()=>AgendaPath());
            return;
        }
        if (Dice("cerca|cercano|cercanos|recomiendame")) { BotonPath("Ver por distancia a pie",()=>CercanosPath(volver),true); return; }
        if (Dice("guardados|favoritos|perfil|recordatorios")) { BotonPath("Abrir mi perfil",PerfilPath,true); return; }
        if (Dice("gracias|hola|ayuda") && q.Split(' ').Length<=2) { TextoPath("¡Con gusto! Prueba con un lugar o escribe «de origen a destino».");return; }

        var par = Regex.Match(q,@"(?:^| )(?:de|desde) (.+?) (?:a|hasta|hacia) (.+)$");
        var inverso = Regex.Match(q,@"(?:^| )a (.+?) desde (.+)$");
        if (par.Success || inverso.Success)
        {
            var a=BuscadorPath.Buscar(todos,par.Success ? par.Groups[1].Value : inverso.Groups[2].Value);
            var b=BuscadorPath.Buscar(todos,par.Success ? par.Groups[2].Value : inverso.Groups[1].Value);
            if (a.Count>0 && b.Count>0 && a[0].id!=b[0].id)
            {
                double? m=DistanciaPath(b[0],a[0]);
                TextoPath(a[0].nombre+" → "+b[0].nombre+(m.HasValue ? "\n"+TiempoPath(m.Value) : ""));
                BotonPath("Mostrar ruta",()=>RutaPath(b[0],a[0]),true);
                return;
            }
        }
        var resultado=mencion!=null ? new List<LugarPath>{mencion} :
            BuscadorPath.Buscar(todos, Regex.Replace(q,@"\b(horarios?|abre|abren|cierra|cierran|hora|servicios?|puedo|dime|pisos?|llevame|queda|por|favor|cuando|voy|vamos)\b",""));
        if (resultado.Count==0)
        {
            TextoPath("No encontré ese servicio en los datos de esta sede. Puedes revisar las categorías disponibles.");
            BotonPath("Explorar lugares",()=>DirectorioPath());
        }
        foreach(var l in resultado.Take(4))
        {
            var m=DistanciaPath(l);
            TextoPath(l.nombre+(m.HasValue ? " · "+TiempoPath(m.Value) : ""),true);
            if (!string.IsNullOrWhiteSpace(l.horario)) TextoPath(l.horario);
            if (resultado.Count==1)
            {
                TextoPath(l.descripcion);
                if (!string.IsNullOrWhiteSpace(l.pisos)) TextoPath(string.Join("\n",l.pisos.Split('\n').Take(3)));
            }
            AccionesPath(("Ver ficha",()=>FichaPath(l,volver)),("Cómo llegar",()=>RutaPath(l)));
        }
    }

    private void PerfilPath()
    {
        HojaPath("Mi perfil");
        TextoPath(string.IsNullOrWhiteSpace(Persona.nombre) ? "Visitante" : Persona.nombre,true);
        MostrarFotoPath(Persona.foto);
        TextoPath(string.Join(" · ",new[]{Persona.programa,Persona.semestre=="" ? "" : "Semestre "+Persona.semestre,Persona.codigo}
            .Where(s=>!string.IsNullOrWhiteSpace(s))));
        BotonPath("Editar perfil",EditarPerfilPath,true);
        TextoPath("Tus datos personales se guardan en este dispositivo. Las visitas corresponden a fichas y rutas consultadas.");
        if (enviarUsoPath) TextoPath("Este dispositivo comparte recuentos diarios de consultas por lugar. No se envían perfiles, textos del buscador ni ubicaciones.");
        var indice=ListaPath(false).Concat(ListaPath(true)).ToDictionary(l=>l.id);
        foreach (bool guardados in new[]{true,false})
        {
            var ids = (guardados ? Persona.favoritos : Persona.recientes).Where(indice.ContainsKey).ToList();
            TextoPath((guardados ? "Guardados" : "Lugares consultados")+" · "+ids.Count,true);
            if (ids.Count==0) TextoPath(guardados ? "Usa Guardar lugar en una ficha." : "Todavía no has consultado lugares.");
            foreach (var id in ids)
            {
                var l=indice[id];
                BotonPath(l.nombre+"\n"+SedePath(l.Calle),()=>{
                    CambiarSede(l.Calle);
                    if (enCalle100==l.Calle) FichaPath(l,PerfilPath);
                });
            }
        }
        if (Persona.recientes.Count>0 || preguntasPath.Count>0) BotonPath("Borrar historial",()=>ConfirmarPath("¿Borrar los lugares consultados?",()=>{
            preguntasPath.Clear(); Persona.recientes.Clear(); PerfilPath(); GuardarPath();
        },PerfilPath));
        TextoPath("Mis recordatorios",true);
        var pendientes=Catalogo.eventos.Where(e=>Persona.alertas.Contains(e.id) && e.fin>DatosPath.Ahora).OrderBy(e=>e.inicio).ToList();
        if (pendientes.Count==0) TextoPath("Activa un aviso desde Eventos.");
        foreach (var e in pendientes) TarjetaEventoPath(e,PerfilPath);
        BotonPath("Borrar datos personales",()=>ConfirmarPath("Se borrarán el perfil, la foto, los guardados, el historial y los recordatorios de este dispositivo.",()=>{
            foreach (var id in Persona.alertas) AlertasPath.Cancelar(id);
            preguntasPath.Clear();
            path.personal = new PersonalPath();
            PerfilPath(); GuardarPath();
        },PerfilPath),false,true);
    }

    private void MostrarFotoPath(string valor)
    {
        if (string.IsNullOrEmpty(valor)) return;
        try
        {
            fotoPath = new Texture2D(2,2);
            if (!fotoPath.LoadImage(Convert.FromBase64String(valor))) return;
            var fila = UIRapida.Rect("Foto",cuerpoPath);
            ColocarPath(fila,232);
            var imagen = UIRapida.Rect("Avatar",fila).gameObject.AddComponent<RawImage>();
            imagen.texture = fotoPath;
            imagen.raycastTarget = false;
            imagen.rectTransform.sizeDelta = new Vector2(220,220);
        }
        catch (FormatException) { AvisoPath("No se pudo leer la foto."); }
    }

    private void EditarPerfilPath() => DatosPerfilPath(new PersonalPath {nombre=Persona.nombre, programa=Persona.programa,
        semestre=Persona.semestre,codigo=Persona.codigo,foto=Persona.foto});

    private void DatosPerfilPath(PersonalPath d)
    {
        HojaPath("Editar perfil",PerfilPath);
        MostrarFotoPath(d.foto);
        var fila = UIRapida.Rect("Foto",cuerpoPath); ColocarPath(fila,120);
        var nombre=CampoPath("Nombre",d.nombre,60);
        var programa=CampoPath("Programa",d.programa,100);
        var semestre=CampoPath("Semestre",d.semestre,2);
        semestre.contentType=TMP_InputField.ContentType.IntegerNumber;
        var codigo=CampoPath("Código estudiantil (opcional)",d.codigo,28);
        void Leer()
        {
            d.nombre=nombre.text.Trim(); d.programa=programa.text.Trim();
            d.semestre=semestre.text.Trim(); d.codigo=codigo.text.Trim();
        }
        FilaPath(fila,("Elegir foto",()=>{
            Leer();
            var hoja=ventanaPath;
            StartCoroutine(FotoPerfilPath.Elegir((foto,error)=>{
                if (hoja==null || ventanaPath!=hoja) return;
                if (error!=null) AvisoPath(error);
                else if (foto!=null) { d.foto=foto; DatosPerfilPath(d); }
            }));
        }),("Quitar foto",()=>{Leer();d.foto="";DatosPerfilPath(d);}));
        BotonPath("Guardar perfil",()=>{
            Leer();
            if (d.semestre!="" && (!int.TryParse(d.semestre,out int n) || n<1 || n>30))
            { AvisoPath("Revisa el semestre."); return; }
            var previo=Persona;
            d.alertas=previo.alertas; d.avisados=previo.avisados;
            d.recientes=previo.recientes; d.favoritos=previo.favoritos;
            path.personal=d;
            if (GuardarPath()) PerfilPath(); else path.personal=previo;
        },true);
    }
}

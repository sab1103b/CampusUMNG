using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

// Se serializan únicamente las cinco colecciones públicas. Las cuentas, los códigos,
// las búsquedas y los textos introducidos en el buscador no salen de la base maestra.
[Serializable]
internal sealed class CajicaPath
{
    public List<LugaresService.Lugar> lugares;
    public List<LugaresService.Servicio> servicios;
    public LugaresService.NodoDto[] nodos;
    public LugaresService.ConexionDto[] conexiones;
    public List<LugaresService.Modelo> modelos;

    internal string Texto()
    {
        lugares.Sort((a,b)=>a.id.CompareTo(b.id));
        servicios.Sort((a,b)=>a.id.CompareTo(b.id));
        Array.Sort(nodos,(a,b)=>a.id.CompareTo(b.id));
        Array.Sort(conexiones,(a,b)=>a.id.CompareTo(b.id));
        modelos.Sort((a,b)=>a.id.CompareTo(b.id));
        return JsonUtility.ToJson(this);
    }

    internal static string Huella(string texto)
    {
        using (var sha = SHA256.Create())
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(texto)));
    }

    internal bool Valido()
    {
        if (lugares == null || lugares.Count < 1 || servicios == null || nodos == null ||
            nodos.Length < 2 || conexiones == null || conexiones.Length < 1 || modelos == null) return false;
        var sitios = new HashSet<int>();
        var puntos = new HashSet<int>();
        foreach (var l in lugares)
            if (l == null || l.id <= 0 || !sitios.Add(l.id) || string.IsNullOrWhiteSpace(l.nombre) ||
                string.IsNullOrWhiteSpace(l.categoria)) return false;
        foreach (var n in nodos)
            if (n == null || n.id <= 0 || !puntos.Add(n.id) ||
                (n.lugar_id != 0 && !sitios.Contains(n.lugar_id))) return false;
        return servicios.All(s=>s!=null && s.id>0 && sitios.Contains(s.lugar_id)) &&
               conexiones.All(c=>c!=null && c.id>0 && c.nodo_a<c.nodo_b &&
                   puntos.Contains(c.nodo_a) && puntos.Contains(c.nodo_b)) &&
               modelos.All(m=>m!=null && m.id>0);
    }
}

public static partial class BaseDatosLocal
{
    // Un primer contacto no debe borrar un mapa ya editado, ni sobrescribir la maestra del Editor.
    internal static bool InstalacionSinEdiciones()
    {
        if (Application.isEditor) return false;
        string original = PlayerPrefs.GetString(PrefHuellaInstalada, "");
        return original.Length > 0 && original == HuellaContenido(RutaActiva);
    }
}

public static partial class RepositorioCampus
{
    internal static CajicaPath ExportarCajica()
    {
        var red = ObtenerRed();
        return new CajicaPath { lugares=ListarLugares(), servicios=ListarServicios(),
            nodos=red.nodos, conexiones=red.conexiones, modelos=ListarModelos() };
    }

    internal static void ImportarCajica(CajicaPath datos)
    {
        if (datos==null || !datos.Valido()) throw new ErrorCampus("Catálogo incompleto.");
        // Actualizar lugares por ID evita el borrado en cascada del historial en cada descarga.
        // SQLite del Editor es anterior a UPSERT. Todo se confirma o se deshace junto.
        Escribir(() =>
        {
            var retirar = new HashSet<int>(ListarLugares().Select(l=>l.id));
            Db.Execute("DELETE FROM conexiones");
            Db.Execute("DELETE FROM nodos");
            Db.Execute("DELETE FROM servicios");
            Db.Execute("DELETE FROM modelos");
            foreach (var l in datos.lugares)
            {
                string sql = retirar.Remove(l.id)
                    ? "UPDATE lugares SET nombre=?,categoria=?,descripcion=?,indicacion=?,horario=?,latitud=?,longitud=? WHERE id=?"
                    : "INSERT INTO lugares(nombre,categoria,descripcion,indicacion,horario,latitud,longitud,id) VALUES(?,?,?,?,?,?,?,?)";
                Db.Execute(sql,l.nombre,l.categoria,l.descripcion,l.indicacion,l.horario,l.latitud,l.longitud,l.id);
            }
            foreach (int id in retirar)
            {
                Db.Execute("CREATE TABLE IF NOT EXISTS busquedas_archivo (lugar_id INTEGER, nombre TEXT, fecha_hora TEXT)");
                Db.Execute(@"INSERT INTO busquedas_archivo SELECT b.lugar_id,l.nombre,b.fecha_hora
                             FROM busquedas_log b JOIN lugares l ON l.id=b.lugar_id WHERE l.id=?",id);
                Db.Execute("DELETE FROM lugares WHERE id=?",id);
            }
            foreach (var s in datos.servicios)
                Db.Execute(@"INSERT INTO servicios(id,lugar_id,nombre,categoria,piso,descripcion,indicacion,horario)
                             VALUES(?,?,?,?,?,?,?,?)",s.id,s.lugar_id,s.nombre,s.categoria,s.piso,s.descripcion,s.indicacion,s.horario);
            foreach (var n in datos.nodos)
                Db.Execute("INSERT INTO nodos(id,nombre,latitud,longitud,lugar_id) VALUES(?,?,?,?,NULLIF(?,0))",
                    n.id,n.nombre,n.latitud,n.longitud,n.lugar_id);
            foreach (var c in datos.conexiones)
                Db.Execute("INSERT INTO conexiones(id,nodo_a,nodo_b) VALUES(?,?,?)",c.id,c.nodo_a,c.nodo_b);
            foreach (var m in datos.modelos)
                Db.Execute(@"INSERT INTO modelos(id,tipo,nombre,latitud,longitud,rotacion,ancho,largo,alto)
                             VALUES(?,?,?,?,?,?,?,?,?)",m.id,m.tipo,m.nombre,m.latitud,m.longitud,m.rotacion,m.ancho,m.largo,m.alto);
        });
    }
}

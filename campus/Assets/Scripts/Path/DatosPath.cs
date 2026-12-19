using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

// El catálogo se puede distribuir entre dispositivos. Los datos personales nunca forman parte de él.
[Serializable]
internal sealed class LugarPath
{
    public string id, nombre, categoria, descripcion, horario, pisos;
    public int nodo;
    public bool Calle => id.StartsWith("b-", StringComparison.Ordinal);
    public int IdCampus => Calle ? -1 : int.Parse(id.Substring(2), CultureInfo.InvariantCulture);
}

[Serializable]
internal sealed class EventoPath
{
    public string id, titulo, lugar, detalle, categoria;
    public long inicio, fin;
    public bool EnCurso(long ahora) => inicio <= ahora && ahora < fin;
    public bool Avisar(long ahora) => ahora >= inicio - 900 && ahora < fin;
    public string Clave => id + "/" + inicio;
}

[Serializable]
internal sealed class CatalogoPath
{
    public int version = 1;
    public List<LugarPath> calle = new List<LugarPath>();
    public List<EventoPath> eventos = new List<EventoPath>();
    public List<string> cerrados = new List<string>();
    public List<string> agregados = new List<string>();

    public static CatalogoPath Inicial()
    {
        var c = new CatalogoPath();
        void Agregar(string id, string nombre, string categoria, int punto) =>
            c.calle.Add(new LugarPath {id = "b-" + id, nombre = nombre, categoria = categoria, nodo = punto - 1});
        // Índices estables de rutasDibujadas.json, sin atribuir oficinas a pisos no documentados.
        Agregar("biblioteca", "Biblioteca", "Estudio", 62);
        Agregar("canchas", "Canchas", "Deporte", 9);
        Agregar("parqueadero", "Parqueadero", "Movilidad", 1);
        Agregar("principal", "Edificio principal", "Académico", 39);
        return c;
    }

    public bool Valido(int n)
    {
        if (version != 1 || calle == null || eventos == null || cerrados == null || agregados == null ||
            calle.Count > 500 || eventos.Count > 2000 || cerrados.Count + agregados.Count > n*n) return false;
        var ids = new HashSet<string>();
        foreach (var l in calle)
            if (l == null || string.IsNullOrEmpty(l.id) || !l.Calle || !ids.Add(l.id) ||
                string.IsNullOrWhiteSpace(l.nombre) || string.IsNullOrWhiteSpace(l.categoria) ||
                l.nodo < 0 || l.nodo >= n) return false;
        foreach (var e in eventos)
            if (e == null || string.IsNullOrWhiteSpace(e.id) || !ids.Add(e.id) || string.IsNullOrWhiteSpace(e.titulo) ||
                string.IsNullOrEmpty(e.lugar) || e.inicio < 0 || e.fin <= e.inicio || e.fin > 253402282000L ||
                !(ids.Contains(e.lugar) && e.lugar.StartsWith("b-") ||
                  e.lugar.StartsWith("c-") && int.TryParse(e.lugar.Substring(2), out int num) && num > 0)) return false;
        foreach (var s in cerrados.Concat(agregados))
        {
            var p = s?.Split('/');
            if (p == null || p.Length != 2 || !int.TryParse(p[0], out int a) || !int.TryParse(p[1], out int b)
                || a < 0 || a >= b || b >= n || !ids.Add("tramo:" + s)) return false;
        }
        return true;
    }
}

[Serializable]
internal sealed class PersonalPath
{
    public string nombre = "", programa = "", semestre = "", codigo = "", foto = "";
    public List<string> favoritos = new List<string>(), recientes = new List<string>(),
        alertas = new List<string>(), avisados = new List<string>();
    public void Visitar(string id)
    {
        recientes.Remove(id);
        recientes.Insert(0, id);
    }
    public static bool Alternar(List<string> lista, string id)
    {
        if (lista.Remove(id)) return false;
        lista.Add(id);
        return true;
    }
}

[Serializable]
internal sealed class DatosPath
{
    public CatalogoPath catalogo = CatalogoPath.Inicial();
    public PersonalPath personal = new PersonalPath();
    public string revision = "";
    public string revisionCajica = "", baseCajica = "";
    public bool cambios;
    public static long Ahora => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public static DateTime Bogota(long segundos) =>
        DateTimeOffset.FromUnixTimeSeconds(segundos).ToOffset(TimeSpan.FromHours(-5)).DateTime;
    public static string Fecha(long segundos) => Bogota(segundos).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
    public static bool LeerFecha(string valor, out long fecha)
    {
        fecha = 0;
        if (!DateTime.TryParseExact(valor.Trim(), "dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var d) || d.Year < 1970 || d.Year > 9998) return false;
        fecha = new DateTimeOffset(d, TimeSpan.FromHours(-5)).ToUnixTimeSeconds();
        return true;
    }

    private static string Archivo => Path.Combine(Application.persistentDataPath, "campus-path-1.json");
    public static DatosPath Leer(int n, out bool recuperado)
    {
        recuperado = false;
        foreach (string ruta in new [] { Archivo, Archivo + ".tmp", Archivo + ".bak" })
        {
            if (!File.Exists(ruta)) continue;
            try
            {
                var d = JsonUtility.FromJson<DatosPath>(File.ReadAllText(ruta));
                if (d?.personal != null && d.catalogo != null && d.catalogo.Valido(n) &&
                    d.personal.favoritos != null && d.personal.recientes != null &&
                    d.personal.alertas != null && d.personal.avisados != null) return d;
            }
            catch (Exception) { }
            recuperado = true;
        }
        return new DatosPath();
    }

    public bool Guardar()
    {
        try
        {
            string f = Archivo;
            File.WriteAllText(f + ".tmp", JsonUtility.ToJson(this));
            if (File.Exists(f))
            {
                if (File.Exists(f + ".bak")) File.Delete(f + ".bak");
                File.Move(f, f + ".bak");
            }
            File.Move(f + ".tmp", f);
            // No conservar copias de una foto o perfil que se acaba de borrar.
            try { File.Delete(f + ".bak"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return true;
        }
        catch (Exception e) { Debug.LogWarning("No se pudo guardar Campus Path. " + e.GetType().Name); return false; }
    }
}

internal static class BuscadorPath
{
    public static string Normal(string valor)
    {
        var sb = new StringBuilder();
        foreach (var ch in (valor ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else if (sb.Length > 0 && sb[sb.Length-1] != ' ') sb.Append(' ');
        }
        return sb.ToString().Trim();
    }

    private static readonly HashSet<string> Relleno = new HashSet<string>(
        "que hay en hacia a del la las los al como llegar llego donde estan esta de el un una para puedo quiero ir buscar busco necesito queda quedan me muestra por favor tienes saber cual es se encuentra desde hasta cuantos metros queda lejos cerca mi ti mas ver camino ruta".Split(' '));
    private static readonly Dictionary<string,string[]> Sinonimos = new Dictionary<string,string[]>
    {
        ["comer"] = new[]{"cafeteria","comida","restaurante","alimentos"},
        ["comida"] = new[]{"cafeteria","restaurante","comer"},
        ["cafe"] = new[]{"cafeteria"}, ["estudiar"] = new[]{"biblioteca","estudio"},
        ["leer"] = new[]{"biblioteca"}, ["libros"] = new[]{"biblioteca"},
        ["medico"] = new[]{"enfermeria","salud"}, ["salud"] = new[]{"enfermeria"},
        ["parquear"] = new[]{"parqueadero"}, ["parqueo"] = new[]{"parqueadero"},
        ["banos"] = new[]{"bano","sanitario"}, ["deporte"] = new[]{"cancha","gimnasio"},
        ["wc"] = new[]{"sanitario","bano"}, ["cafeterias"] = new[]{"cafeteria"},
        ["laboratorios"] = new[]{"laboratorio"}, ["salones"] = new[]{"aula","salon"},
        ["lab"] = new[]{"laboratorio"}, ["entrada"] = new[]{"porteria","acceso"}
    };
    public static List<LugarPath> Buscar(IEnumerable<LugarPath> lista, string texto)
    {
        string q = Normal(texto);
        var terminos = q.Split(' ').Where(t => t != "" && !Relleno.Contains(t)).Distinct().ToList();
        if (terminos.Count == 0 && q != "") terminos.Add(q);
        int Puntaje(LugarPath l)
        {
            string nom = Normal(l.nombre), cat = Normal(l.categoria);
            if (q.Length == 0) return 1;
            if (nom == q) return 100;
            string detalle = Normal(l.pisos + " " + l.descripcion);
            int puntos = 0;
            foreach (string t in terminos)
            {
                int mejor = 0;
                foreach (string alt in Sinonimos.TryGetValue(t, out var otras) ? otras.Concat(new[]{t}) : new[]{t})
                {
                    bool Tiene(string s) => alt.Length < 3 ? (" "+s+" ").Contains(" "+alt+" ") : s.Contains(alt);
                    mejor = Math.Max(mejor, Tiene(nom) ? 8 : Tiene(cat) ? 5 : Tiene(detalle) ? 3 : 0);
                }
                if (mejor == 0) return 0;
                puntos += mejor;
            }
            return puntos;
        }
        return lista.Select(l => (l, p:Puntaje(l))).Where(x => x.p > 0)
            .OrderByDescending(x => x.p).ThenBy(x => x.l.nombre).Select(x => x.l).ToList();
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using SQLite4Unity3d;
using UnityEngine;

// Cola independiente de la maestra. Un lote no cambia después del primer intento.
// La fecha es el día de Bogotá, sin hora, usuario, teléfono, texto ni posición.
[Serializable] internal class CuentaPath
{
    public string sede, lugar, dia;
    public int cantidad;
}

[Serializable] internal class LotePath
{
    public string lote;
    public List<CuentaPath> items = new List<CuentaPath>();
}

[Serializable] internal class RankingPath
{
    public string desde, hasta;
    public List<CuentaPath> items;
}

internal static class UsoPath
{
    private class Fila
    {
        public int id {get;set;}
        public string sede {get;set;}
        public string lugar {get;set;}
        public string dia {get;set;}
        public int cantidad {get;set;}
    }

    private static SQLiteConnection Abrir()
    {
        var db = new SQLiteConnection(Path.Combine(Application.persistentDataPath, "campus-cola.db"));
        db.Execute(@"CREATE TABLE IF NOT EXISTS uso(id INTEGER PRIMARY KEY, sede TEXT, lugar TEXT,
                    dia TEXT, cantidad INTEGER, lote TEXT NOT NULL DEFAULT '')");
        return db;
    }

    internal static void Sumar(string id)
    {
        string dia=DatosPath.Bogota(DatosPath.Ahora).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string sede=id.StartsWith("b-",StringComparison.Ordinal) ? "calle100" : "cajica";
        using (var db=Abrir())
            db.RunInTransaction(() =>
            {
                int n=db.Execute(@"UPDATE uso SET cantidad=cantidad+1 WHERE id=(
                    SELECT id FROM uso WHERE lote='' AND lugar=? AND dia=? AND cantidad<10000 LIMIT 1)",id,dia);
                if(n==0) db.Execute("INSERT INTO uso(sede,lugar,dia,cantidad) VALUES(?,?,?,1)",sede,id,dia);
            });
    }

    internal static LotePath Pendiente()
    {
        LotePath datos=null;
        using (var db=Abrir())
            db.RunInTransaction(() =>
            {
                string corte=DatosPath.Bogota(DatosPath.Ahora).AddDays(-365).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
                db.Execute("DELETE FROM uso WHERE dia<? AND lote=''",corte);
                string lote=db.ExecuteScalar<string>("SELECT lote FROM uso ORDER BY id LIMIT 1");
                if (string.IsNullOrEmpty(lote))
                {
                    lote=Guid.NewGuid().ToString("N");
                    if (db.Execute("UPDATE uso SET lote=? WHERE id IN (SELECT id FROM uso WHERE lote='' AND sede=(SELECT sede FROM uso ORDER BY id LIMIT 1) ORDER BY id LIMIT 100)",lote)==0) return;
                }
                datos=new LotePath { lote=lote };
                foreach (var f in db.Query<Fila>("SELECT * FROM uso WHERE lote=? ORDER BY id",lote))
                    datos.items.Add(new CuentaPath {sede=f.sede,lugar=f.lugar,dia=f.dia,cantidad=f.cantidad});
            });
        return datos;
    }

    // El servidor rechazó el lote completo antes de contabilizarlo. Dejarlo al final
    // permite que otra sede continúe mientras el administrador publica sus lugares.
    internal static void Posponer(string lote)
    {
        using (var db=Abrir())
            db.RunInTransaction(() =>
            {
                db.Execute(@"INSERT INTO uso(sede,lugar,dia,cantidad)
                            SELECT sede,lugar,dia,cantidad FROM uso WHERE lote=?",lote);
                db.Execute("DELETE FROM uso WHERE lote=?",lote);
            });
    }

    internal static void Confirmar(string lote)
    {
        using (var db=Abrir()) db.Execute("DELETE FROM uso WHERE lote=?",lote);
    }
}

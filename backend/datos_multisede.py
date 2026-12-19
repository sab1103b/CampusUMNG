"""Tablas independientes de las tablas heredadas. SQLite local o PostgreSQL."""
import json
import os
import sqlite3
from contextlib import contextmanager
from pathlib import Path

import psycopg

DDL = (
    """CREATE TABLE IF NOT EXISTS cc_publicaciones (
        recurso TEXT NOT NULL, revision INTEGER NOT NULL, contenido TEXT NOT NULL,
        fecha TEXT NOT NULL, PRIMARY KEY (recurso,revision))""",
    """CREATE TABLE IF NOT EXISTS cc_lotes (
        lote TEXT PRIMARY KEY, resumen TEXT NOT NULL)""",
    """CREATE TABLE IF NOT EXISTS cc_totales (
        sede TEXT NOT NULL, lugar TEXT NOT NULL, dia TEXT NOT NULL,
        cantidad BIGINT NOT NULL, PRIMARY KEY (sede,lugar,dia))""",
)


class Conflicto(Exception):
    pass


class Datos:
    def __init__(self, destino=None):
        self.destino = str(destino or os.getenv("UMNG_DB") or
                           (Path.home() / "CampusConecta" / "central.sqlite"))
        self.postgres = self.destino.startswith(("postgresql://", "postgres://"))
        if not self.postgres:
            if "://" in self.destino:
                raise ValueError("UMNG_DB debe ser una ruta SQLite o una URL PostgreSQL.")
            Path(self.destino).parent.mkdir(parents=True, exist_ok=True)
        with self.transaccion(True) as q:
            for sql in DDL:
                q(sql)

    @contextmanager
    def transaccion(self, escritura=False):
        if self.postgres:
            con = psycopg.connect(self.destino, connect_timeout=8)
        else:
            con = sqlite3.connect(self.destino, timeout=12)
        try:
            if escritura and not self.postgres:
                con.execute("BEGIN IMMEDIATE")
            if escritura and self.postgres:
                # También serializa la primera publicación, cuando todavía no hay fila.
                con.execute("SELECT pg_advisory_xact_lock(873101)")
            def ejecutar(sql, args=()):
                return con.execute(sql.replace("?", "%s") if self.postgres else sql, args)
            yield ejecutar
            con.commit()
        except Exception:
            con.rollback()
            raise
        finally:
            con.close()

    @staticmethod
    def actual(q, recurso):
        return q("SELECT revision,contenido FROM cc_publicaciones WHERE recurso=? "
                 "ORDER BY revision DESC LIMIT 1", (recurso,)).fetchone()

    def obtener(self, recurso, revision=None):
        with self.transaccion() as q:
            if revision is None:
                return self.actual(q, recurso)
            return q("SELECT revision,contenido FROM cc_publicaciones WHERE recurso=? AND revision=?",
                     (recurso, revision)).fetchone()

    def publicar(self, recurso, previo, texto, fecha, verificar):
        with self.transaccion(True) as q:
            anterior = self.actual(q, recurso)
            numero = anterior[0] if anterior else 0
            if previo != numero:
                raise Conflicto
            otro = self.actual(q, "catalogo" if recurso == "cajica" else "cajica")
            verificar(recurso, json.loads(texto), json.loads(otro[1]) if otro else None)
            if anterior and texto == anterior[1]:
                return numero
            q("INSERT INTO cc_publicaciones(recurso,revision,contenido,fecha) VALUES(?,?,?,?)",
              (recurso, numero + 1, texto, fecha))
            return numero + 1

    def sumar(self, lote, resumen, filas):
        with self.transaccion(True) as q:
            previo = q("SELECT resumen FROM cc_lotes WHERE lote=?", (lote,)).fetchone()
            if previo:
                if previo[0] != resumen:
                    raise Conflicto
                return False
            sitios = {}
            for sede, lugar, _, _ in filas:
                if sede not in sitios:
                    fila = self.actual(q, "cajica" if sede=="cajica" else "catalogo")
                    if not fila:
                        raise ValueError("Sede sin publicar")
                    datos = json.loads(fila[1])
                    sitios[sede] = ({"c-"+str(l["id"]) for l in datos["lugares"]} if sede=="cajica"
                                    else {l["id"] for l in datos["calle"]})
                if lugar not in sitios[sede]:
                    # Se puede recibir una consulta pendiente de un lugar ya retirado.
                    # No aceptar claves inventadas en el ranking.
                    tabla = "cajica" if sede=="cajica" else "catalogo"
                    antes = q("SELECT contenido FROM cc_publicaciones WHERE recurso=? ORDER BY revision DESC LIMIT 20",
                              (tabla,)).fetchall()
                    campo = "lugares" if sede=="cajica" else "calle"
                    prefijo = "c-" if sede=="cajica" else ""
                    if not any(prefijo+str(l["id"])==lugar for row in antes
                               for l in json.loads(row[0])[campo]):
                        raise ValueError("Lugar desconocido")
                    sitios[sede].add(lugar)
            q("INSERT INTO cc_lotes(lote,resumen) VALUES(?,?)", (lote, resumen))
            for fila in filas:
                q("""INSERT INTO cc_totales(sede,lugar,dia,cantidad) VALUES(?,?,?,?)
                  ON CONFLICT(sede,lugar,dia) DO UPDATE
                  SET cantidad=cc_totales.cantidad+excluded.cantidad""", fila)
        return True

    def ranking(self, desde, hasta):
        with self.transaccion() as q:
            return [dict(sede=s, lugar=l, cantidad=int(c)) for s, l, c in q(
                "SELECT sede,lugar,SUM(cantidad) FROM cc_totales WHERE dia BETWEEN ? AND ? "
                "GROUP BY sede,lugar ORDER BY SUM(cantidad) DESC,sede,lugar LIMIT 500",
                (desde, hasta)).fetchall()]

"""Primera carga de datos públicos desde la SQLite de Unity. No modifica el original."""
import json
import sqlite3
from pathlib import Path
from datetime import datetime

from sincronizacion import central, verificar, BOG
from datos_multisede import Conflicto

RUTA = Path(__file__).resolve().parents[1] / "campus/Assets/StreamingAssets/campus.db"
COLUMNAS = {
    "lugares": "id,nombre,categoria,descripcion,indicacion,horario,latitud,longitud",
    "servicios": "id,lugar_id,nombre,categoria,piso,descripcion,indicacion,horario",
    "nodos": "id,nombre,latitud,longitud,lugar_id",
    "conexiones": "id,nodo_a,nodo_b",
    "modelos": "id,tipo,nombre,latitud,longitud,rotacion,ancho,largo,alto",
}


def extraer(ruta=RUTA):
    con = sqlite3.connect(ruta.resolve().as_uri()+"?mode=ro", uri=True)
    try:
        con.row_factory = sqlite3.Row
        con.execute("BEGIN")
        resultado = {}
        for tabla, columnas in COLUMNAS.items():
            registros = con.execute(f"SELECT {columnas} FROM {tabla} ORDER BY id")
            resultado[tabla] = [{k: v if v is not None else (0 if k=="lugar_id" else "")
                                 for k, v in dict(fila).items()} for fila in registros]
        return resultado
    finally:
        con.close()


def inicializar():
    db = central()
    if db.obtener("cajica"):
        print("Cajicá ya tiene una publicación. Se conserva intacta.")
        return
    obj = extraer()
    try:
        db.publicar("cajica", 0, json.dumps(obj, ensure_ascii=False, sort_keys=True,
                    separators=(",",":")), datetime.now(BOG).isoformat(), verificar)
        print("Cajicá importada.", {k:len(v) for k,v in obj.items()})
    except Conflicto:
        print("Otro proceso ya publicó el catálogo.")


if __name__ == "__main__":
    inicializar()

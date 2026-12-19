"""Arranca exclusivamente los recursos del piloto, sin exponer la API heredada."""
import json
import os
import secrets
import sys
from datetime import datetime
from pathlib import Path

import uvicorn
from datos_multisede import Conflicto
from inicializar import inicializar
from sincronizacion import BOG, central, verificar, app


def importar_anterior(archivo):
    if not archivo or central().obtener("catalogo"):
        return
    ruta = Path(archivo)
    if not ruta.is_file():
        raise ValueError("No se encontró el catálogo anterior.")
    if ruta.stat().st_size > 2097152:
        raise ValueError("El catálogo de origen es demasiado grande.")
    datos = json.loads(ruta.read_text(encoding="utf-8-sig"))
    texto = json.dumps(datos, ensure_ascii=False, allow_nan=False, sort_keys=True, separators=(",", ":"))
    try:
        central().publicar("catalogo",0,texto,datetime.now(BOG).isoformat(),verificar)
        print("Agenda importada. El JSON original queda intacto.")
    except Conflicto:
        print("La agenda ya tiene una publicación.")


def ejecutar():
    if sys.version_info < (3,10):
        raise SystemExit("Se necesita Python 3.10 o superior.")
    clave = os.environ.get("UMNG_PUBLICAR")
    if not clave:
        if not sys.stdin.isatty():
            raise SystemExit("Define UMNG_PUBLICAR antes de iniciar sin consola.")
        import getpass
        clave = getpass.getpass("Clave de publicación (Enter genera una temporal para el piloto): ")
        if not clave:
            clave = secrets.token_urlsafe(24)
            print("Clave temporal de esta sesión, no la compartas en capturas:", clave)
        os.environ["UMNG_PUBLICAR"] = clave
    if not 24 <= len(clave) <= 256 or not clave.isascii() or not clave.isprintable() or clave.strip()!=clave:
        raise SystemExit("Usa una clave de 24 a 256 caracteres ASCII, sin espacios en los extremos.")
    inicializar()
    importar_anterior(os.environ.get("UMNG_CATALOGO"))
    puerto = int(os.getenv("PORT","8731"))
    print(f"Comprobar en http://127.0.0.1:{puerto}/estado")
    print("Almacén:", "PostgreSQL" if central().postgres else central().destino)
    uvicorn.run(app, host="127.0.0.1", port=puerto, access_log=False)


if __name__ == "__main__":
    ejecutar()

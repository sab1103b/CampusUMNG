"""API común para el piloto. Arranque independiente sin la API heredada."""
import hashlib
import json
import os
import re
import secrets
from datetime import date, datetime, timedelta, timezone
from functools import lru_cache

from fastapi import APIRouter, FastAPI, HTTPException, Request, Response
from starlette.concurrency import run_in_threadpool

from datos_multisede import Conflicto, Datos
from validacion_multisede import entero, exigir, validar_cajica, validar_path, referencias

router = APIRouter()
BOG = timezone(timedelta(hours=-5))


@lru_cache(maxsize=1)
def central():
    return Datos()


def clave(request):
    valor = os.getenv("UMNG_PUBLICAR", "")
    if len(valor) < 24:
        raise HTTPException(503, "Publicación deshabilitada. Define UMNG_PUBLICAR.")
    recibido = request.headers.get("authorization", "")
    if not secrets.compare_digest(recibido.encode(), ("Bearer " + valor).encode()):
        raise HTTPException(401, "Se requiere la clave de publicación.")


async def leer(request, limite):
    if request.headers.get("content-type", "").split(";")[0].strip().lower() != "application/json":
        raise HTTPException(415, "Se requiere application/json.")
    datos = bytearray()
    async for parte in request.stream():
        if len(datos) + len(parte) > limite:
            raise HTTPException(413, "Se superó el límite de datos.")
        datos.extend(parte)
    try:
        obj = json.loads(datos.decode("utf-8"))
        texto = json.dumps(obj, ensure_ascii=False, allow_nan=False,
                           separators=(",", ":"), sort_keys=True)
        if len(texto.encode()) > limite:
            raise HTTPException(413, "Catálogo demasiado grande.")
        if not isinstance(obj, dict):
            raise ValueError
        return obj, texto
    except (ValueError, RecursionError):
        raise HTTPException(422, "JSON inválido.") from None


def verificar(recurso, actual, otro):
    if recurso == "cajica":
        validar_cajica(actual)
        referencias(actual, otro)
    else:
        validar_path(actual)
        referencias(otro, actual)


def etiqueta(n):
    return f'"{n}"'


def encabezados(n):
    return {"ETag": etiqueta(n), "Cache-Control": "no-cache, no-transform"}


@router.get("/estado")
def estado():
    db = central()
    return {"version": 1, "almacen": "postgresql" if db.postgres else "sqlite",
            "publicacion": len(os.getenv("UMNG_PUBLICAR", "")) >= 24,
            "revisiones": {r: (db.obtener(r) or (0,))[0] for r in ("cajica", "catalogo")}}


def recurso_de(request):
    return request.url.path.rstrip("/").split("/")[-1]


@router.get("/cajica")
@router.get("/catalogo")
def obtener(request: Request, revision: int | None = None):
    if revision is not None:
        clave(request)
    fila = central().obtener(recurso_de(request), revision)
    if not fila:
        raise HTTPException(404, "Sin publicación.", headers=encabezados(0))
    n, texto = fila
    if request.headers.get("if-none-match") == etiqueta(n):
        return Response(status_code=304, headers=encabezados(n))
    return Response(texto, headers=encabezados(n), media_type="application/json")


@router.put("/cajica")
@router.put("/catalogo")
async def publicar(request: Request):
    clave(request)
    recurso = recurso_de(request)
    previo = request.headers.get("if-match", "").strip()
    if not re.fullmatch(r'"[0-9]{1,10}"|[0-9]{1,10}', previo):
        raise HTTPException(428, "Falta la revisión de origen.")
    _, texto = await leer(request, 4_000_000 if recurso == "cajica" else 2_097_152)
    try:
        numero = await run_in_threadpool(central().publicar, recurso, int(previo.strip('"')),
                                         texto, datetime.now(BOG).isoformat(), verificar)
    except Conflicto:
        raise HTTPException(412, "Hay cambios remotos. Revisa la última versión.") from None
    except (ValueError, TypeError, KeyError, OverflowError, AttributeError):
        raise HTTPException(422, "Datos inválidos o referencias a lugares eliminados.") from None
    return Response(texto, headers=encabezados(numero), media_type="application/json")


@router.post("/uso")
async def uso(request: Request):
    # Solo contadores anónimos. No son una prueba de presencia ni de asistencia.
    datos, texto = await leer(request, 32768)
    try:
        exigir(set(datos) == {"lote","items"} and isinstance(datos["lote"], str)
               and re.fullmatch("[0-9a-f]{32}", datos["lote"]), "Lote")
        exigir(isinstance(datos["items"], list) and 1 <= len(datos["items"]) <= 100, "Tamaño")
        filas = []
        hoy = datetime.now(BOG).date()
        for x in datos["items"]:
            exigir(set(x) == {"sede","lugar","dia","cantidad"} and
                   x["sede"] in ("cajica","calle100") and
                   re.fullmatch(r"[A-Za-z0-9_-]{1,64}", x["lugar"]) and
                   entero(x["cantidad"], 1, 10000), "Dato")
            dia = date.fromisoformat(x["dia"])
            exigir(dia.isoformat() == x["dia"] and hoy-timedelta(days=365) <= dia <= hoy+timedelta(days=1), "Fecha")
            filas.append((x["sede"],x["lugar"],x["dia"],x["cantidad"]))
        nuevo = await run_in_threadpool(central().sumar, datos["lote"],
                                         hashlib.sha256(texto.encode()).hexdigest(), filas)
    except Conflicto:
        raise HTTPException(409, "Identificador de lote reutilizado.") from None
    except (ValueError, TypeError, KeyError):
        raise HTTPException(422, "Contadores inválidos.") from None
    return {"ok": True, "lote": datos["lote"], "nuevo": nuevo}


@router.get("/ranking")
def ranking(request: Request, desde: date | None = None, hasta: date | None = None):
    clave(request)
    hasta = hasta or datetime.now(BOG).date()
    desde = desde or hasta.replace(day=1)
    if desde > hasta or (hasta-desde).days > 366:
        raise HTTPException(422, "Periodo inválido.")
    return {"desde": desde, "hasta": hasta, "items": central().ranking(str(desde),str(hasta))}


app = FastAPI(title="Campus Conecta · Multisede", docs_url=None, redoc_url=None, openapi_url=None)
app.include_router(router)

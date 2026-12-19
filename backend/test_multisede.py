"""Ejecutar con pytest. Usa una base desechable o un esquema PostgreSQL temporal."""
import json
import os
import secrets
import uuid
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime

import psycopg
import pytest
from fastapi.testclient import TestClient

from inicializar import extraer, inicializar
from sincronizacion import app, central, BOG

@pytest.fixture
def api(tmp_path,monkeypatch):
    pg = os.getenv("UMNG_PRUEBA_PG")
    schema = "prueba_" + uuid.uuid4().hex
    if pg:
        with psycopg.connect(pg) as con:
            con.execute("CREATE SCHEMA " + schema)
        monkeypatch.setenv("UMNG_DB",pg+("&" if "?" in pg else "?")+"options=-csearch_path%3D"+schema)
    else:
        monkeypatch.setenv("UMNG_DB",str(tmp_path/"prueba.sqlite"))
    monkeypatch.setenv("UMNG_PUBLICAR",secrets.token_urlsafe(32))
    central.cache_clear()
    try:
        with TestClient(app) as cliente:
            yield cliente
    finally:
        central.cache_clear()
        if pg:
            with psycopg.connect(pg) as con:
                con.execute("DROP SCHEMA " + schema + " CASCADE")


def cab(n=0):
    return {"Authorization":"Bearer "+os.environ["UMNG_PUBLICAR"],"If-Match":f'"{n}"'}


def agenda():
    l=dict(id="b-biblioteca",nombre="Biblioteca",nodo=61,categoria="Estudio",pisos="",horario="",descripcion="")
    e=dict(id="test",titulo="Prueba",lugar=l["id"],inicio=2000000000,fin=2000003000,categoria="Campus",detalle="")
    return dict(version=1,calle=[l],eventos=[e],agregados=[],cerrados=[])


def test_arranque_y_privacidad(api):
    assert api.get("/catalogo").status_code==404
    inicializar()
    c=api.get("/cajica")
    assert c.json()==extraer()
    assert set(c.json())=={"lugares","servicios","nodos","conexiones","modelos"}
    assert "administradores" not in c.text and "llave_hash" not in c.text
    nuevo=c.json()
    nuevo["lugares"][0]["nombre"]="Cambio publicado"
    assert api.put("/cajica",json=nuevo,headers=cab(1)).status_code==200
    central.cache_clear()
    inicializar()
    assert api.get("/cajica").json()==nuevo
    assert api.get("/cajica?revision=1").status_code==401
    assert api.get("/cajica?revision=1",headers=cab()).json()==c.json()
    assert api.get("/estado").json()["revisiones"]["cajica"]==2


def test_dos_equipos(api):
    a=agenda()
    assert api.put("/catalogo",json=a).status_code==401
    assert api.put("/catalogo",json=a,headers={"Authorization":cab()["Authorization"]}).status_code==428
    res=api.put("/catalogo",json=a,headers=cab())
    assert res.status_code==200 and res.headers["etag"]=='"1"'
    assert api.get("/catalogo").json()==a
    assert api.get("/catalogo",headers={"If-None-Match":res.headers["etag"]}).status_code==304
    assert api.put("/catalogo",headers=cab(),json=a).status_code==412
    a["eventos"][0]["titulo"]="Taller"
    assert api.put("/catalogo",headers=cab(1),json=a).status_code==200
    assert api.get("/catalogo",headers={"If-None-Match":res.headers["etag"]}).json()==a


def test_competencia(api):
    def enviar(i):
        a=agenda()
        a["eventos"][0]["titulo"]=str(i)
        return api.put("/catalogo",json=a,headers=cab()).status_code
    central()
    with ThreadPoolExecutor(4) as pool:
        assert sorted(pool.map(enviar,range(4)))==[200,412,412,412]


def test_rechaza_incompletos(api):
    inicializar()
    c=extraer()
    for invalido in (dict(c,personal={}),dict(c,nodos=[]),dict(c,lugares=[]),dict(c,servicios=[{}])):
        assert api.put("/cajica",json=invalido,headers=cab(1)).status_code==422
    assert api.get("/cajica").json()==c
    a=agenda()
    for invalido in (dict(a,personal={}),dict(a,cerrados=["0/1","0/1"]),dict(a,calle=[]),
                      dict(a,agregados=[None]),dict(a,eventos=[dict(a["eventos"][0],foto="imagen")])):
        assert api.put("/catalogo",json=invalido,headers=cab()).status_code==422
    from inicializar import RUTA
    red=json.loads((RUTA.parents[1]/"Resources/Sedes/RedCalle100.json").read_text())
    nodos={x["id"]:i for i,x in enumerate(red["nodos"])}
    cortes=["0/"+str(max(nodos[x["a"]],nodos[x["b"]])) for x in red["enlaces"]
            if 0 in (nodos[x["a"]],nodos[x["b"]])]
    assert api.put("/catalogo",json=dict(a,cerrados=cortes),headers=cab()).status_code==422
    assert api.get("/catalogo").status_code==404
    assert api.put("/catalogo",headers=cab(),content=b"{}").status_code==415
    assert api.put("/catalogo",headers=dict(cab(),**{"Content-Type":"application/json"}),
                   content=b"x"*2097153).status_code==413


def test_referencia_entre_sedes(api):
    c=extraer()
    a=agenda()
    a["eventos"][0]["lugar"]="c-"+str(c["lugares"][0]["id"])
    assert api.put("/catalogo",json=a,headers=cab()).status_code==422
    inicializar()
    assert api.put("/catalogo",json=a,headers=cab()).status_code==200
    ident=c["lugares"].pop(0)["id"]
    c["servicios"]=[s for s in c["servicios"] if s["lugar_id"]!=ident]
    for n in c["nodos"]:
        if n["lugar_id"]==ident: n["lugar_id"]=0
    assert api.put("/cajica",json=c,headers=cab(1)).status_code==422
    assert api.put("/catalogo",json=agenda(),headers=cab(1)).status_code==200
    assert api.put("/cajica",json=c,headers=cab(1)).status_code==200


def test_uso_sin_duplicar(api):
    inicializar()
    api.put("/catalogo",json=agenda(),headers=cab())
    hoy=str(datetime.now(BOG).date())
    x=dict(sede="cajica",lugar="c-"+str(extraer()["lugares"][0]["id"]),dia=hoy,cantidad=2)
    y=dict(sede="calle100",lugar="b-biblioteca",dia=hoy,cantidad=1)
    lote=dict(lote=uuid.uuid4().hex,items=[x,y])
    assert api.post("/uso",json=dict(lote,perfil={})).status_code==422
    assert api.post("/uso",json=dict(lote,items=[x,dict(y,lugar="b-inventado")])).status_code==422
    assert api.post("/uso",json=lote).json()["nuevo"]
    central.cache_clear()
    assert api.post("/uso",json=lote).json()["nuevo"] is False
    assert api.post("/uso",json=dict(lote,items=[x])).status_code==409
    assert api.post("/uso",json=dict(lote,lote=uuid.uuid4().hex)).status_code==200
    assert api.get("/ranking").status_code==401
    assert [r["cantidad"] for r in api.get("/ranking",headers=cab()).json()["items"]]==[4,2]
    assert api.get("/ranking?desde=2026-05-04&hasta=2026-01-01",headers=cab()).status_code==422


def test_proteccion(api,monkeypatch):
    monkeypatch.delenv("UMNG_PUBLICAR")
    assert api.put("/catalogo",json=agenda()).status_code==503
    assert api.get("/ranking").status_code==503
    from main import app as original
    with TestClient(original) as cliente:
        assert cliente.get("/estado").status_code==200
        assert "/api/lugares" in original.openapi()["paths"]


def test_migracion_anterior(api,tmp_path):
    from arrancar import importar_anterior
    fichero=tmp_path/"anterior.json"
    a=agenda()
    fichero.write_text(json.dumps(a))
    importar_anterior(str(fichero))
    assert api.get("/catalogo").json()==a
    assert fichero.read_text()==json.dumps(a)
    a["eventos"]=[]
    api.put("/catalogo",json=a,headers=cab(1))
    importar_anterior(str(fichero))
    assert api.get("/catalogo").json()==a

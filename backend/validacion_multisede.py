"""Contrato público. Las listas de campos excluyen usuarios, credenciales y datos personales."""
import math

def exigir(condicion, motivo):
    if not condicion:
        raise ValueError(motivo)

def entero(n, minimo=1, maximo=2147483647):
    return type(n) is int and minimo <= n <= maximo

def numero(n, minimo, maximo):
    return type(n) in (float, int) and minimo <= n <= maximo and math.isfinite(n)

def texto(s, maximo, obligatorio=False):
    return (isinstance(s, str) and len(s) <= maximo and "\x00" not in s
            and (not obligatorio or bool(s.strip())))

def filas(obj, nombre, claves, minimo=0, tope=6000):
    datos = obj.get(nombre)
    exigir(isinstance(datos, list) and minimo <= len(datos) <= tope, "Lista inválida: " + nombre)
    ids = set()
    for registro in datos:
        exigir(isinstance(registro, dict) and set(registro) == set(claves.split()),
               "Campos inválidos: " + nombre)
        ident = registro["id"]
        exigir(entero(ident) and ident not in ids, "ID inválido o repetido: " + nombre)
        ids.add(ident)
    return ids

def validar_cajica(obj):
    exigir(isinstance(obj, dict) and set(obj) ==
           {"lugares","servicios","nodos","conexiones","modelos"}, "Catálogo incompleto")
    base = "id nombre categoria descripcion indicacion horario "
    lugares = filas(obj,"lugares",base+"latitud longitud",1)
    filas(obj,"servicios",base+"lugar_id piso")
    nodos = filas(obj,"nodos","id nombre latitud longitud lugar_id",2)
    filas(obj,"conexiones","id nodo_a nodo_b",1,16000)
    filas(obj,"modelos","id tipo nombre latitud longitud rotacion ancho largo alto")
    for item in obj["lugares"] + obj["servicios"]:
        for clave, limite in (("nombre",120),("categoria",50),("descripcion",500),
                              ("indicacion",300),("horario",120)):
            obligatorio = clave == "nombre" or (clave == "categoria" and "piso" not in item)
            exigir(texto(item[clave], limite, obligatorio), "Texto inválido: " + clave)
    for item in obj["servicios"]:
        exigir(entero(item["lugar_id"]) and item["lugar_id"] in lugares
               and texto(item["piso"],20), "Servicio sin lugar o piso inválido")
    for item in obj["lugares"] + obj["nodos"] + obj["modelos"]:
        exigir(numero(item["latitud"],-90,90) and numero(item["longitud"],-180,180),
               "Coordenadas inválidas")
    for n in obj["nodos"]:
        exigir(texto(n["nombre"],80) and entero(n["lugar_id"],0) and
               (not n["lugar_id"] or n["lugar_id"] in lugares), "Nodo inválido")
    pares = set()
    for tramo in obj["conexiones"]:
        a, b = tramo["nodo_a"], tramo["nodo_b"]
        exigir(entero(a) and entero(b) and a in nodos and b in nodos and a < b
               and (a,b) not in pares, "Tramo inválido o duplicado")
        pares.add((a,b))
    for m in obj["modelos"]:
        exigir(texto(m["nombre"],120) and m["tipo"] in ("cubo","rectangulo","cilindro")
               and numero(m["rotacion"],0,360) and numero(m["ancho"],1,300)
               and numero(m["largo"],1,300) and numero(m["alto"],1,200), "Modelo inválido")


def validar_path(obj):
    import re
    from pathlib import Path
    import json
    exigir(isinstance(obj, dict) and set(obj) ==
           {"version","calle","eventos","agregados","cerrados"} and
           entero(obj["version"], 1, 1), "Formato de UMNG Path")
    for nombre, maximo in (("calle",500),("eventos",2000),("cerrados",2145),("agregados",2145)):
        exigir(isinstance(obj[nombre],list) and len(obj[nombre]) <= maximo, "Lista inválida")
    plano = Path(__file__).resolve().parents[1]/"campus/Assets/Resources/Sedes/RedCalle100.json"
    red = json.loads(plano.read_text(encoding="utf-8-sig"))
    nodos = {v["id"]:i for i,v in enumerate(red["nodos"])}
    n = len(nodos)
    ids = set()
    for x in obj["calle"]:
        exigir(isinstance(x, dict) and set(x) <= {"nombre","categoria","id","nodo","horario","pisos","descripcion"}
               and re.fullmatch(r"b-[A-Za-z0-9_-]{1,62}", x["id"]) and x["id"] not in ids
               and entero(x["nodo"],0,n-1) and texto(x["nombre"],90,True)
               and texto(x["categoria"],50,True), "Lugar inválido")
        for campo, tope in (("horario",100),("descripcion",500),("pisos",1200)):
            exigir(x.get(campo) is None or texto(x[campo],tope), "Información de lugar inválida")
        ids.add(x["id"])
    eventos = set()
    for e in obj["eventos"]:
        exigir(isinstance(e, dict) and set(e) <= {"id","lugar","titulo","detalle","categoria","inicio","fin"}
               and re.fullmatch(r"[a-zA-Z0-9_-]{1,64}",e["id"]) and e["id"] not in eventos|ids
               and texto(e["titulo"],90,True) and texto(e.get("detalle",""),750)
               and texto(e.get("categoria",""),40) and entero(e["inicio"],0,253402282000)
               and entero(e["fin"],e["inicio"]+1,253402282000)
               and (e["lugar"] in ids or re.fullmatch(r"c-[1-9][0-9]{0,9}", e["lugar"])), "Evento inválido")
        eventos.add(e["id"])
    pares = {tuple(sorted((nodos[t["a"]],nodos[t["b"]]))) for t in red["enlaces"]}
    vistos = set()
    for grupo in ("cerrados","agregados"):
        for s in obj[grupo]:
            a,b = map(int, s.split("/"))
            exigir(0 <= a < b < n and s == f"{a}/{b}" and s not in vistos, "Tramo inválido")
            vistos.add(s)
            if grupo == "cerrados":
                exigir((a,b) in pares, "Tramo inexistente")
                pares.remove((a,b))
            else:
                exigir((a,b) not in pares, "Tramo repetido")
                pares.add((a,b))
    alcanzados = {0}
    while True:
        antes = len(alcanzados)
        for a,b in pares:
            if a in alcanzados or b in alcanzados:
                alcanzados.update((a,b))
        if len(alcanzados) == antes:
            break
    exigir(len(alcanzados) == n, "Red desconectada")


def referencias(cajica, agenda):
    if agenda:
        sitios = {"c-"+str(l["id"]) for l in cajica["lugares"]} if cajica else set()
        exigir(all(not e["lugar"].startswith("c-") or e["lugar"] in sitios
                   for e in agenda["eventos"]), "Evento sin lugar de Cajicá")

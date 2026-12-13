import { collection, doc, getDoc, getDocs } from 'firebase/firestore'
import { db } from '../firebase'
import { autoEdges } from './autoedges'

// ---------------------------------------------------------------
// CONEXIONES EXTRA (temporal, hasta tener el panel de administrador).
// Cada línea es un camino caminable entre dos lugares.
// from / to: el id del lugar tal como está en Firestore. distance_m: metros.
// ---------------------------------------------------------------
// Conexión automática de atajos:
//  - DISTANCIA_MAXIMA_M: solo se consideran atajos de hasta esta distancia (0 = desactivar)
//  - FACTOR_RODEO: se crea el atajo si el camino actual es más largo que
//    (línea recta × este factor). 1.1 = si el rodeo supera un 10 %.
const DISTANCIA_MAXIMA_M = 70
const FACTOR_RODEO = 1.1

// Lugares a los que se puede IR, pero que no se usan como paso intermedio
// (por ejemplo una cancha o una zona verde que la gente no cruza).
// Agrega aquí los ids que quieras, por ejemplo: 'canchas', 'el-bosque'.
const NO_PASAR_POR = ['canchas']

// Pares que NO deben unirse aunque estén cerca (una pared, una reja, un desnivel...).
// Ejemplo: ['bloque-a', 'bloque-b'],
const NO_CONECTAR = [
  // ['id-lugar-1', 'id-lugar-2'],
]

const CONEXIONES_EXTRA = [
  { from: 'bloque-c', to: 'bloque-e', distance_m: 32.9 },
  { from: 'bloque-d', to: 'bloque-e', distance_m: 34.4 },
  { from: 'bloque-b', to: 'bloque-c', distance_m: 26.7 },
]

// ---------------------------------------------------------------
// ADAPTADORES: aquí se traduce lo que hay en Firestore al formato
// que usa la app. Si tus campos se llaman distinto, solo se ajusta
// este archivo.
// ---------------------------------------------------------------

/** Aplica la transformación afín GPS → píxeles (campusConfig/main). */
function gpsToPixel(lat, lng, cfg) {
  const t = cfg?.affine ?? cfg?.transform ?? cfg
  if (!t) return null
  // Formato de tu campusConfig/main: x = a*lat + b*lng + c ; y = d*lat + e*lng + f
  if (t.a !== undefined && t.f !== undefined) {
    return { x: t.a * lat + t.b * lng + t.c, y: t.d * lat + t.e * lng + t.f }
  }
  // Formato B: matriz [[a,b,c],[d,e,f]] o arreglo plano de 6 números
  const m = Array.isArray(t) ? (Array.isArray(t[0]) ? t.flat() : t) : null
  if (m && m.length >= 6) {
    return { x: m[0] * lat + m[1] * lng + m[2], y: m[3] * lat + m[4] * lng + m[5] }
  }
  return null
}

function normalizePlace(id, d, cfg) {
  const lat = d.lat ?? d.latitude ?? d.location?.latitude
  const lng = d.lng ?? d.lon ?? d.longitude ?? d.location?.longitude
  let x = d.x ?? d.px
  let y = d.y ?? d.py
  if ((x === undefined || y === undefined) && lat !== undefined && lng !== undefined) {
    const p = gpsToPixel(lat, lng, cfg)
    if (p) ({ x, y } = p)
  }
  const own = Array.isArray(d.categories) ? d.categories : [d.category ?? d.categoria ?? '']
  const categories = [...new Set(own.filter(Boolean))]
  const floors = (Array.isArray(d.floors) ? d.floors : []).map((f) => ({
    ...f,
    area: f.area === true,
    name: f.name ?? '',
    image: f.image ?? '',
    tags: Array.isArray(f.tags) ? f.tags.filter(Boolean) : [],
  }))
  // "tags": etiquetas del bloque y de sus pisos "normales" (salones, oficinas...). Se usan para filtrar y buscar bloques.
  // Las áreas independientes (tienda, enfermería...) NO cuentan aquí: se buscan solas como "área dentro del bloque".
  const tags = [...new Set([...categories, ...floors.filter((f) => !f.area).flatMap((f) => f.tags)])]
  // "allTags": además incluye las etiquetas de las áreas; sirve para resaltar el bloque en el mapa.
  const allTags = [...new Set([...tags, ...floors.flatMap((f) => f.tags)])]
  return {
    id,
    kind: d.kind === 'waypoint' ? 'waypoint' : 'block',
    image: d.image ?? '',
    principal: d.principal === true,
    allTags,
    name: d.name ?? d.nombre ?? id,
    category: categories[0] ?? '',
    categories,
    tags,
    description: d.description ?? d.descripcion ?? '',
    floors,
    lat,
    lng,
    x,
    y,
  }
}

function normalizeGraph(raw, places, cfg, links = []) {
  const nodes = {}
  for (const p of places) if (p.x !== undefined) nodes[p.id] = { x: p.x, y: p.y }

  // Respaldo: si el grafo trae sus propios nodos con lat/lng, se usan los que falten
  const rawNodes = raw?.nodes ?? raw?.nodos ?? {}
  for (const [id, n] of Object.entries(rawNodes)) {
    if (nodes[id] || n?.lat === undefined) continue
    const p = gpsToPixel(n.lat, n.lng, cfg)
    if (p) nodes[id] = p
  }

  // Conexiones creadas o quitadas desde el panel de administrador (colección "links")
  const pairKey = (a, b) => [a, b].sort().join('|')
  const blocked = new Set(links.filter((l) => l.blocked).map((l) => pairKey(l.a, l.b)))
  const custom = links.filter((l) => !l.blocked && l.a && l.b && l.dist > 0).map((l) => ({ a: l.a, b: l.b, dist: l.dist }))

  const rawEdges = [...(raw?.edges ?? raw?.aristas ?? []), ...CONEXIONES_EXTRA, ...custom]
  const edges = rawEdges
    .map((e) => ({
      a: e.from ?? e.a ?? e.source ?? e.origen,
      b: e.to ?? e.b ?? e.target ?? e.destino,
      dist: e.distance_m ?? e.distance ?? e.dist ?? e.weight ?? e.distancia ?? e.meters,
    }))
    .filter((e) => e.a && e.b && e.dist > 0 && !blocked.has(pairKey(e.a, e.b)))

  // Cuando ya hay una red de puntos auxiliares (rutas trazadas), las líneas rectas directas entre bloques
  // (las viejas del grafo, las extra y las automáticas) se ignoran: la ruta debe seguir los caminos trazados.
  // Las conexiones que el admin agrega a mano entre bloques (colección "links") sí se respetan.
  const isWp = (id) => places.find((p) => p.id === id)?.kind === 'waypoint'
  const rutasTrazadas = places.filter((p) => p.kind === 'waypoint').length >= 20
  if (rutasTrazadas) {
    const customKeys = new Set(custom.map((c) => pairKey(c.a, c.b)))
    for (let i = edges.length - 1; i >= 0; i--) {
      const e = edges[i]
      if (!isWp(e.a) && !isWp(e.b) && !customKeys.has(pairKey(e.a, e.b))) edges.splice(i, 1)
    }
  }

  // Los atajos automáticos se pueden apagar desde el panel (campusConfig/main.autoShortcuts = false)
  const maxDist = cfg?.autoShortcuts === false || rutasTrazadas ? 0 : DISTANCIA_MAXIMA_M
  const noConectar = [...NO_CONECTAR, ...links.filter((l) => l.blocked).map((l) => [l.a, l.b])]
  edges.push(...autoEdges(places, edges, { maxDist, factorRodeo: FACTOR_RODEO, noConectar, noPasar: NO_PASAR_POR }))

  // Aviso de diagnóstico: conexiones que apuntan a un lugar que no existe
  for (const e of edges) {
    if (!nodes[e.a]) console.warn('[UMNG Path] conexión con lugar desconocido:', e.a)
    if (!nodes[e.b]) console.warn('[UMNG Path] conexión con lugar desconocido:', e.b)
  }
  console.info(`[UMNG Path] ${Object.keys(nodes).length} nodos, ${edges.length} conexiones`)

  return { nodes, edges, noPasar: NO_PASAR_POR }
}

export async function loadCampus() {
  const [cfgSnap, graphSnap, placesSnap, linksSnap] = await Promise.all([
    getDoc(doc(db, 'campusConfig', 'main')),
    getDoc(doc(db, 'pathGraph', 'main')),
    getDocs(collection(db, 'places')),
    getDocs(collection(db, 'links')).catch(() => null),
  ])
  const cfg = cfgSnap.exists() ? cfgSnap.data() : {}
  const all = placesSnap.docs
    .map((d) => normalizePlace(d.id, d.data(), cfg))
    .filter((p) => p.x !== undefined && p.y !== undefined)
  // Los puntos auxiliares (kind: 'waypoint') solo sirven para trazar rutas: no se muestran como lugares
  const places = all.filter((p) => p.kind !== 'waypoint')
  const waypoints = all.filter((p) => p.kind === 'waypoint')
  const links = linksSnap ? linksSnap.docs.map((d) => ({ id: d.id, ...d.data() })) : []
  const graph = normalizeGraph(graphSnap.exists() ? graphSnap.data() : {}, all, cfg, links)
  const imageSize =
    cfg.image_width && cfg.image_height ? { w: cfg.image_width, h: cfg.image_height } : null
  return { places, waypoints, links, graph, config: cfg, imageSize }
}

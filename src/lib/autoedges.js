// Conexiones automáticas inteligentes.
//
// Idea: se revisan los pares de lugares de menor a mayor distancia, y se crea la
// conexión directa SOLO si el camino que ya existe entre ellos da un rodeo
// notable (más largo que `factorRodeo` veces la línea recta). Así:
//   - se crean los atajos que de verdad ahorran camino (Entrada → Restaurantes),
//   - no se crean conexiones inútiles cuando ya hay un camino casi recto.

const R = 6371000
const rad = (d) => (d * Math.PI) / 180

export function haversine(lat1, lng1, lat2, lng2) {
  const dLat = rad(lat2 - lat1)
  const dLng = rad(lng2 - lng1)
  const h = Math.sin(dLat / 2) ** 2 + Math.cos(rad(lat1)) * Math.cos(rad(lat2)) * Math.sin(dLng / 2) ** 2
  return 2 * R * Math.asin(Math.sqrt(h))
}

const key = (a, b) => [a, b].sort().join('|')

/** Distancia del camino más corto entre dos nodos con las aristas actuales (Dijkstra simple). */
function shortest(ids, edges, from, to, noPasar = new Set()) {
  const adj = Object.fromEntries(ids.map((id) => [id, []]))
  for (const e of edges) {
    if (adj[e.a] && adj[e.b]) {
      adj[e.a].push([e.b, e.dist])
      adj[e.b].push([e.a, e.dist])
    }
  }
  const dist = Object.fromEntries(ids.map((id) => [id, Infinity]))
  dist[from] = 0
  const todo = new Set(ids)
  while (todo.size) {
    let u = null
    for (const id of todo) if (u === null || dist[id] < dist[u]) u = id
    if (dist[u] === Infinity || u === to) break
    todo.delete(u)
    for (const [v, w] of adj[u]) {
      if (noPasar.has(v) && v !== to) continue
      if (dist[u] + w < dist[v]) dist[v] = dist[u] + w
    }
  }
  return dist[to]
}

export function autoEdges(places, existing, { maxDist = 70, factorRodeo = 1.1, noConectar = [], noPasar = [] } = {}) {
  if (!maxDist) return []
  const noPasarSet = new Set(noPasar)
  const ids = places.map((p) => p.id)
  const blocked = new Set(noConectar.map(([a, b]) => key(a, b)))
  const edges = [...existing]
  const have = new Set(edges.map((e) => key(e.a, e.b)))

  const pairs = []
  for (let i = 0; i < places.length; i++) {
    for (let j = i + 1; j < places.length; j++) {
      const p = places[i]
      const q = places[j]
      if (p.lat === undefined || q.lat === undefined) continue
      const d = haversine(p.lat, p.lng, q.lat, q.lng)
      if (d <= maxDist) pairs.push({ a: p.id, b: q.id, dist: Math.round(d * 10) / 10 })
    }
  }
  pairs.sort((x, y) => x.dist - y.dist)

  const added = []
  for (const pair of pairs) {
    const k = key(pair.a, pair.b)
    if (have.has(k) || blocked.has(k)) continue
    if (shortest(ids, edges, pair.a, pair.b, noPasarSet) > pair.dist * factorRodeo) {
      edges.push(pair)
      added.push(pair)
      have.add(k)
    }
  }
  return added
}

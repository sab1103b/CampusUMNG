// A* sobre el grafo del campus.
// graph = { nodes: { id: {x, y} }, edges: [{ a, b, dist }] }   (dist en metros)

/** Metros por píxel, calculado desde las aristas reales (el menor ratio => heurística admisible). */
export function metersPerPixel(graph) {
  let min = Infinity
  for (const e of graph.edges) {
    const A = graph.nodes[e.a]
    const B = graph.nodes[e.b]
    if (!A || !B) continue
    const px = Math.hypot(A.x - B.x, A.y - B.y)
    if (px > 0 && e.dist > 0) min = Math.min(min, e.dist / px)
  }
  return Number.isFinite(min) ? min : 0
}

export function buildAdjacency(graph) {
  const adj = {}
  for (const id of Object.keys(graph.nodes)) adj[id] = []
  for (const e of graph.edges) {
    if (!adj[e.a] || !adj[e.b]) continue
    adj[e.a].push({ to: e.b, w: e.dist })
    adj[e.b].push({ to: e.a, w: e.dist })
  }
  return adj
}

/**
 * Devuelve { path: [ids], distance } o null si no hay camino.
 * f(n) = g(n) + h(n), con h = distancia en línea recta (px) * metros/px.
 */
export function aStar(graph, start, goal) {
  if (!graph.nodes[start] || !graph.nodes[goal]) return null
  const adj = buildAdjacency(graph)
  const scale = metersPerPixel(graph)
  // Lugares que se pueden visitar como destino, pero no usar como paso intermedio
  const noPasar = new Set(graph.noPasar ?? [])
  const h = (id) => {
    const a = graph.nodes[id]
    const b = graph.nodes[goal]
    return Math.hypot(a.x - b.x, a.y - b.y) * scale
  }

  const g = { [start]: 0 }
  const f = { [start]: h(start) }
  const cameFrom = {}
  const open = new Set([start])
  const closed = new Set()

  while (open.size) {
    let current = null
    for (const id of open) if (current === null || f[id] < f[current]) current = id

    if (current === goal) {
      const path = [current]
      while (cameFrom[path[0]] !== undefined) path.unshift(cameFrom[path[0]])
      return { path, distance: g[goal] }
    }

    open.delete(current)
    closed.add(current)

    for (const { to, w } of adj[current]) {
      if (closed.has(to)) continue
      if (noPasar.has(to) && to !== goal) continue
      const tentative = g[current] + w
      if (g[to] === undefined || tentative < g[to]) {
        cameFrom[to] = current
        g[to] = tentative
        f[to] = tentative + h(to)
        open.add(to)
      }
    }
  }
  return null
}

/** Distancia caminando (m) desde `start` hasta cada lugar alcanzable. Respeta graph.noPasar. */
export function distancesFrom(graph, start) {
  if (!graph.nodes[start]) return {}
  const adj = buildAdjacency(graph)
  const noPasar = new Set(graph.noPasar ?? [])
  const dist = { [start]: 0 }
  const todo = new Set([start])
  const done = new Set()
  while (todo.size) {
    let u = null
    for (const id of todo) if (u === null || dist[id] < dist[u]) u = id
    todo.delete(u)
    done.add(u)
    if (noPasar.has(u) && u !== start) continue // se puede llegar, pero no pasar a través
    for (const { to, w } of adj[u]) {
      if (done.has(to)) continue
      if (dist[to] === undefined || dist[u] + w < dist[to]) {
        dist[to] = dist[u] + w
        todo.add(to)
      }
    }
  }
  return dist
}

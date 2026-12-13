import { useState } from 'react'

/**
 * Dibuja tu imagen del campus y, encima, la ruta y los puntos.
 * Todo está en coordenadas de píxeles de la imagen (viewBox = tamaño real).
 * `liveIds`: ids de lugares con un evento en curso (anillo ámbar que pulsa).
 */
export default function MapView({ places, route, originId, destId, onPick, imageSize, liveIds, eventIds, visibleIds, onBackground, bare, nodes }) {
  const [naturalSize, setSize] = useState(null)
  const size = imageSize ?? naturalSize
  const byId = Object.fromEntries(places.map((p) => [p.id, p]))
  // La línea de la ruta incluye los puntos auxiliares (nodes), que no se dibujan como lugares
  const pts = (route?.path ?? []).map((id) => nodes?.[id] ?? byId[id]).filter(Boolean)
  const points = pts.map((p) => `${p.x},${p.y}`).join(' ')
  const unit = size ? size.w / 100 : 10

  // Etiquetas con nombre: siempre en el origen, destino y eventos en curso; además las lugares "principales"
  // (o todos, si ninguno está marcado como principal), sin taparse entre sí ni cubrir otros puntos.
  const labels = {}
  if (size) {
    const anyFlag = places.some((p) => p.principal)
    const boxes = places.map((p) => ({ x1: p.x - unit * 1.4, x2: p.x + unit * 1.4, y1: p.y - unit * 1.4, y2: p.y + unit * 1.4 }))
    const hits = (b) => boxes.some((o) => b.x1 < o.x2 && b.x2 > o.x1 && b.y1 < o.y2 && b.y2 > o.y1)
    const roleOf = (p) => (p.id === originId ? 'origin' : p.id === destId ? 'dest' : 'idle')
    const rank = (p) => (roleOf(p) !== 'idle' || liveIds?.has(p.id) || eventIds?.has(p.id) ? 3 : p.principal ? 2 : 1)
    const order = [...places].sort((a, b) => rank(b) - rank(a))
    for (const p of order) {
      const strong = rank(p) === 3
      if (!strong && anyFlag && !p.principal) continue
      if (visibleIds && !strong && !visibleIds.has(p.id)) continue
      const fs = unit * (strong ? 2.3 : 2.0)
      const w = p.name.length * fs * 0.56 + unit
      const anchor = p.x < w / 2 + unit ? 'start' : p.x > size.w - w / 2 - unit ? 'end' : 'middle'
      const x = anchor === 'start' ? Math.max(p.x - unit * 1.2, unit) : anchor === 'end' ? Math.min(p.x + unit * 1.2, size.w - unit) : p.x
      const x1 = anchor === 'start' ? x : anchor === 'end' ? x - w : x - w / 2
      const spots = [p.y - unit * 2.6, p.y + unit * 4.2, p.y - unit * 5.4, p.y + unit * 7]
      const first = p.y < size.h * 0.1 ? [spots[1], spots[0]] : [spots[0], spots[1]]
      const tries = strong ? [...first, spots[2], spots[3]] : [...first]
      for (const y of tries) {
        const box = { x1, x2: x1 + w, y1: y - fs, y2: y + fs * 0.25 }
        if (strong || !hits(box)) {
          labels[p.id] = { x, y, anchor, fs, strong }
          boxes.push(box)
          break
        }
      }
    }
  }

  return (
    <div className={`map${bare ? ' bare' : ''}${onBackground ? ' clickable' : ''}`} onClick={onBackground}>
      <img
        src="/mapa.png"
        alt="Mapa del campus"
        className="map-img"
        onLoad={(e) => setSize({ w: e.target.naturalWidth, h: e.target.naturalHeight })}
      />
      {size && (
        <svg className="map-svg" viewBox={`0 0 ${size.w} ${size.h}`}>
          {pts.length > 1 && (
            <g key={route.path.join('>')}>
              <polyline points={points} className="route-casing" strokeWidth={unit * 1.5} />
              <polyline points={points} className="route" pathLength="1" strokeWidth={unit * 0.8} />
            </g>
          )}
          {places.map((p) => {
            const role = p.id === originId ? 'origin' : p.id === destId ? 'dest' : 'idle'
            const live = liveIds?.has(p.id)
            const soon = !live && eventIds?.has(p.id)
            if (visibleIds && role === 'idle' && !visibleIds.has(p.id) && !live && !soon) return null
            return (
              <g
                key={p.id}
                onClick={(e) => { e.stopPropagation(); onPick?.(p.id) }}
                className={`pin ${role}`}
                role="button"
                tabIndex={0}
                aria-label={`${p.name}${live ? ', evento en curso' : soon ? ', evento próximo' : ''}`}
                onKeyDown={(e) => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); e.stopPropagation(); onPick?.(p.id) } }}
              >
                {live && <circle cx={p.x} cy={p.y} r={unit * 2.6} className="live-ring" strokeWidth={unit * 0.6} />}
                <circle cx={p.x} cy={p.y} r={unit * 3} className="hit" />
                <circle cx={p.x} cy={p.y} r={unit * (role === 'idle' ? 0.95 : 1.6)} className="dot" strokeWidth={unit * 0.45} />
                {soon && (
                  <g className="ev-badge" pointerEvents="none">
                    <circle cx={p.x + unit * 1.9} cy={p.y - unit * 1.9} r={unit * 1.7} />
                    <text x={p.x + unit * 1.9} y={p.y - unit * 1.2} fontSize={unit * 1.9} textAnchor="middle">🎉</text>
                  </g>
                )}
                {labels[p.id] && (
                  <text x={labels[p.id].x} y={labels[p.id].y} fontSize={labels[p.id].fs} textAnchor={labels[p.id].anchor} strokeWidth={unit * (labels[p.id].strong ? 0.9 : 0.8)} className={labels[p.id].strong ? 'lbl strong' : 'lbl'}>
                    {p.name}
                  </text>
                )}
              </g>
            )
          })}
        </svg>
      )}
    </div>
  )
}

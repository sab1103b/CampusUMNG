import { useRef, useState } from 'react'

// Mapa para el administrador: muestra nodos y conexiones, y avisa dónde se hizo clic (en píxeles de la imagen).
export default function MapCanvas({ size: fixed, nodes, labels = {}, wpIds = new Set(), edges = [], selected, marker, onPoint, onNode }) {
  const [nat, setNat] = useState(null)
  const ref = useRef(null)
  const size = fixed ?? nat
  const unit = size ? size.w / 100 : 10

  const click = (e) => {
    if (!size || !onPoint) return
    const r = ref.current.getBoundingClientRect()
    onPoint(Math.round(((e.clientX - r.left) / r.width) * size.w), Math.round(((e.clientY - r.top) / r.height) * size.h))
  }

  return (
    <div className="mapedit" ref={ref}>
      <img src="/mapa.png" alt="Mapa del campus" onLoad={(e) => setNat({ w: e.target.naturalWidth, h: e.target.naturalHeight })} />
      {size && (
        <svg viewBox={`0 0 ${size.w} ${size.h}`} onClick={click}>
          {edges.map((e, i) => {
            const A = nodes[e.a]; const B = nodes[e.b]
            if (!A || !B) return null
            return <line key={i} x1={A.x} y1={A.y} x2={B.x} y2={B.y} className={e.custom ? 'ed custom' : 'ed'} strokeWidth={unit * (e.custom ? 0.7 : 0.45)} />
          })}
          {Object.entries(nodes).map(([id, n]) => {
            const wp = wpIds.has(id)
            return (
              <g key={id} className={`nd${wp ? ' wp' : ''}${selected === id ? ' sel' : ''}`} onClick={(e) => { e.stopPropagation(); onNode?.(id) }}>
                <circle cx={n.x} cy={n.y} r={unit * 2.4} className="hit" />
                {wp
                  ? <rect x={n.x - unit * 0.9} y={n.y - unit * 0.9} width={unit * 1.8} height={unit * 1.8} transform={`rotate(45 ${n.x} ${n.y})`} className="dot" strokeWidth={unit * 0.3} />
                  : <circle cx={n.x} cy={n.y} r={unit * 1.3} className="dot" strokeWidth={unit * 0.4} />}
                {!wp && labels[id] && <text x={n.x} y={n.y - unit * 2.2} fontSize={unit * 1.9} textAnchor="middle" strokeWidth={unit * 0.7}>{labels[id]}</text>}
              </g>
            )
          })}
          {marker && (
            <g className="mk">
              <circle cx={marker.x} cy={marker.y} r={unit * 3} className="halo" />
              <circle cx={marker.x} cy={marker.y} r={unit * 1.5} className="dot" strokeWidth={unit * 0.5} />
            </g>
          )}
        </svg>
      )}
    </div>
  )
}

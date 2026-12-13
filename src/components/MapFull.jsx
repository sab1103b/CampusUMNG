import { useEffect, useMemo, useRef, useState } from 'react'
import { norm } from '../lib/text'
import { catInfo, tagsLabel } from '../lib/categories'
import MapView from './MapView'
import Icon from './Icon'

const ZOOMS = [1, 1.6, 2.4, 3.2]

export default function MapFull({ campus, route, originId, destId, liveIds, eventIds, summary, sheetOpen, onClose, onOpenPlace }) {
  const [q, setQ] = useState('')
  const [cat, setCat] = useState('')
  const [zi, setZi] = useState(0)
  const closeRef = useRef(null)

  // Al abrir: foco en "Cerrar" y sin scroll de fondo
  useEffect(() => {
    closeRef.current?.focus()
    const prev = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    return () => { document.body.style.overflow = prev }
  }, [])

  useEffect(() => {
    const onKey = (e) => { if (e.key === 'Escape' && !sheetOpen) onClose() }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose, sheetOpen])

  const categories = useMemo(() => [...new Set(campus.places.flatMap((p) => p.allTags))].sort(), [campus])
  const visibleIds = cat ? new Set(campus.places.filter((p) => p.allTags.includes(cat)).map((p) => p.id)) : null

  // Sugerencias: bloques y también áreas independientes (tienda, enfermería...) con su ubicación
  const suggestions = useMemo(() => {
    const nq = norm(q.trim())
    if (!nq) return []
    const out = []
    for (const p of campus.places) {
      if (norm([p.name, tagsLabel(p), p.description, ...p.floors.filter((f) => !f.area).map((f) => `${f.floor} ${f.info}`)].join(' ')).includes(nq)) {
        out.push({ key: p.id, id: p.id, area: null, name: p.name, sub: p.category ? catInfo(p.category).label : 'Lugar del campus' })
      }
      p.floors.forEach((f, i) => {
        const title = f.name || f.info
        if (f.area && title && norm([title, f.info, f.floor, p.name, f.tags.map((t) => catInfo(t).label).join(' ')].join(' ')).includes(nq)) {
          out.push({ key: `${p.id}-a${i}`, id: p.id, area: i, name: title, sub: `${p.name}${f.floor ? ` · Piso ${f.floor}` : ''}` })
        }
      })
    }
    return out.sort((a, b) => a.name.localeCompare(b.name)).slice(0, 6)
  }, [campus, q])

  return (
    <div className="full" role="dialog" aria-modal="true" aria-label="Mapa a pantalla completa">
      <div className="full-top">
        <div className="full-bar">
          <button ref={closeRef} className="icon-btn" onClick={onClose} aria-label="Cerrar el mapa a pantalla completa">
            <Icon name="close" size={20} />
          </button>
          <div className="full-search">
            <label className="searchbox">
              <Icon name="search" size={20} />
              <input type="search" value={q} onChange={(e) => setQ(e.target.value)} placeholder="Buscar edificio, laboratorio…" aria-label="Buscar edificio o laboratorio" />
            </label>
            {suggestions.length > 0 && (
              <ul className="suggest">
                {suggestions.map((p) => (
                  <li key={p.key}>
                    <button onClick={() => { setQ(''); onOpenPlace(p.id, p.area) }}>
                      <strong>{p.name}</strong>
                      <small>{p.sub}</small>
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </div>
        <div className="chips scroll" role="group" aria-label="Filtrar por categoría">
          <button className={!cat ? 'chip on' : 'chip'} onClick={() => setCat('')}>🗺️ Todos</button>
          {categories.map((c) => (
            <button key={c} className={cat === c ? 'chip on' : 'chip'} onClick={() => setCat(cat === c ? '' : c)}>
              {catInfo(c).emoji} {catInfo(c).label}
            </button>
          ))}
        </div>
      </div>

      <div className="full-scroll">
        <div className="full-canvas" style={{ width: `${ZOOMS[zi] * 100}%` }}>
          <MapView
            bare
            imageSize={campus.imageSize}
            places={campus.places}
            nodes={campus.graph.nodes}
            route={route}
            originId={originId}
            destId={destId}
            liveIds={liveIds}
            eventIds={eventIds}
            visibleIds={visibleIds}
            onPick={onOpenPlace}
          />
        </div>
      </div>

      {summary && <p className="full-route">{summary}</p>}

      <div className="zoom-btns" role="group" aria-label="Zoom del mapa">
        <button className="icon-btn" onClick={() => setZi((z) => Math.min(ZOOMS.length - 1, z + 1))} disabled={zi === ZOOMS.length - 1} aria-label="Acercar">
          <Icon name="plus" size={20} />
        </button>
        <button className="icon-btn" onClick={() => setZi((z) => Math.max(0, z - 1))} disabled={zi === 0} aria-label="Alejar">
          <Icon name="minus" size={20} />
        </button>
      </div>
    </div>
  )
}

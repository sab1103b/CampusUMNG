import { useMemo, useRef, useState } from 'react'
import { aStar, distancesFrom } from '../lib/astar'
import { fmtTime } from '../lib/events'

const sameDay = (a, b) => a.toDateString() === b.toDateString()
const whenLabel = (d) => `${sameDay(d, new Date()) ? 'Hoy' : 'Mañana'} · ${fmtTime(d)}`
import { CAT, catInfo, catStyle } from '../lib/categories'
import MapView from '../components/MapView'
import MapFull from '../components/MapFull'
import Icon from '../components/Icon'

const METROS_POR_MINUTO = 80

export default function MapTab({ campus, originId, destId, setOriginId, setDestId, liveEvents, soonEvents = [], userName, sheetOpen, onOpenPlace }) {
  const [cat, setCat] = useState('')
  const [full, setFull] = useState(false)
  const originRef = useRef(null)
  const destRef = useRef(null)

  const route = useMemo(() => {
    if (!originId || !destId || originId === destId) return null
    return aStar(campus.graph, originId, destId)
  }, [campus, originId, destId])

  const names = Object.fromEntries(campus.places.map((p) => [p.id, p.name]))
  const sorted = [...campus.places].sort((a, b) => a.name.localeCompare(b.name))
  const liveIds = new Set(liveEvents.map((e) => e.placeId))
  const eventIds = new Set(soonEvents.map((e) => e.placeId))
  const asked = originId && destId && originId !== destId
  const needOrigin = Boolean(destId) && !originId
  const needDest = Boolean(originId) && !destId
  const same = Boolean(originId) && originId === destId

  const categories = useMemo(() => [...new Set(campus.places.flatMap((p) => p.allTags))].sort(), [campus])
  const visibleIds = cat ? new Set(campus.places.filter((p) => p.allTags.includes(cat)).map((p) => p.id)) : null

  // "Cerca de ti": los lugares más próximos al punto de partida, por distancia caminando
  const nearby = useMemo(() => {
    if (!originId) return []
    const d = distancesFrom(campus.graph, originId)
    return campus.places
      .filter((p) => p.id !== originId && d[p.id] !== undefined && (!cat || p.allTags.includes(cat)))
      .map((p) => ({ ...p, m: Math.round(d[p.id]) }))
      .sort((a, b) => a.m - b.m)
      .slice(0, 5)
  }, [campus, originId, cat])

  const summary = route ? `${Math.max(1, Math.round(route.distance / METROS_POR_MINUTO))} min · ${Math.round(route.distance)} m — ${names[originId]} → ${names[destId]}` : ''

  return (
    <div className="map-layout">
      <header className="head">
        <p className="eyebrow">{userName ? `Hola, ${userName} 👋` : 'Hola 👋'}</p>
        <h1>¿A dónde vamos hoy?</h1>
      </header>

      <section className="trip" aria-label="Tu recorrido">
        <div className="trip-line" aria-hidden="true">
          <span className="stop o" />
          <span className="dashes" />
          <span className="stop d" />
        </div>
        <div className="trip-fields">
          <label className={needOrigin ? 'needs' : undefined}>
            <span className="sr">Estoy en</span>
            <select ref={originRef} value={originId} onChange={(e) => setOriginId(e.target.value)}>
              <option value="">¿Dónde estás?</option>
              {sorted.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>
          </label>
          <label className={needDest ? 'needs' : undefined}>
            <span className="sr">Quiero ir a</span>
            <select ref={destRef} value={destId} onChange={(e) => setDestId(e.target.value)}>
              <option value="">¿A dónde vas?</option>
              {sorted.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>
          </label>
        </div>
        <button className="swap" onClick={() => { setOriginId(destId); setDestId(originId) }} aria-label="Invertir origen y destino">
          <Icon name="swap" size={20} />
        </button>
      </section>

      <div className="map-area">
        <div className="map-stage">
          <MapView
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
            onBackground={() => setFull(true)}
          />
          <button className="expand-btn" onClick={() => setFull(true)} aria-label="Ver el mapa a pantalla completa">
            <Icon name="expand" size={20} />
          </button>
          <p className="here-chip">
            <span aria-hidden="true">📍</span>
            {originId ? `Estás en ${names[originId]}` : 'Elige tu punto de partida'}
          </p>
        </div>
        <p className="hint">Toca un punto para ver su información, o el mapa para ampliarlo.</p>
      </div>

      {needOrigin && (
        <section className="guide" role="status" aria-live="polite">
          <span className="guide-ico" aria-hidden="true">📍</span>
          <div>
            <strong>Falta tu punto de partida</strong>
            <p>Quieres ir a <b>{names[destId]}</b>. Dinos dónde estás para calcular la ruta.</p>
          </div>
          <button className="btn primary small" onClick={() => { originRef.current?.focus(); originRef.current?.showPicker?.() }}>Elegir punto de partida</button>
        </section>
      )}
      {needDest && (
        <section className="guide" role="status" aria-live="polite">
          <span className="guide-ico" aria-hidden="true">🎯</span>
          <div>
            <strong>¿A dónde quieres ir?</strong>
            <p>Estás en <b>{names[originId]}</b>. Elige tu destino para ver el camino.</p>
          </div>
          <button className="btn primary small" onClick={() => { destRef.current?.focus(); destRef.current?.showPicker?.() }}>Elegir destino</button>
        </section>
      )}
      {same && (
        <section className="guide" role="status" aria-live="polite">
          <span className="guide-ico" aria-hidden="true">🙂</span>
          <div>
            <strong>¡Ya estás ahí!</strong>
            <p>El origen y el destino son el mismo lugar. Cambia uno para ver una ruta.</p>
          </div>
        </section>
      )}

      {asked && (
        <section className={route ? 'result' : 'result empty'} aria-live="polite">
          {route ? (
            <>
              <div className="result-main">
                <strong className="mins">{Math.max(1, Math.round(route.distance / METROS_POR_MINUTO))}<small> min</small></strong>
                <span>{Math.round(route.distance)} m a pie</span>
              </div>
              <ol className="steps">
                {route.path.filter((id) => names[id]).map((id) => <li key={id}>{names[id]}</li>)}
              </ol>
            </>
          ) : (
            <p>No hay un camino conectado entre estos dos puntos.</p>
          )}
        </section>
      )}

      <section className="near">
        <div className="chips scroll" role="group" aria-label="Filtrar por categoría">
          <button className={!cat ? 'chip navy on' : 'chip navy'} onClick={() => setCat('')}>🗺️ Todos</button>
          {categories.map((c) => (
            <button key={c} className={cat === c ? 'chip navy on' : 'chip navy'} onClick={() => setCat(cat === c ? '' : c)}>
              {catInfo(c).emoji} {catInfo(c).label}
            </button>
          ))}
        </div>

        <h2 className="label">Cerca de ti</h2>
        {!originId && <p className="muted">Elige dónde estás para ver lo más cercano.</p>}
        {originId && nearby.length === 0 && <p className="muted">No hay lugares de esta categoría cerca.</p>}
        <ul className="cards">
          {nearby.map((p) => (
            <li key={p.id}>
              <button className="row-card" onClick={() => onOpenPlace(p.id)}>
                <span className="dotc" style={catStyle(p.category)} aria-hidden="true" />
                <span className="row-text">
                  <strong>{p.name}</strong>
                  <small>{p.category ? catInfo(p.category).label : 'Lugar del campus'}</small>
                </span>
                <span className="dist">{p.m} m</span>
              </button>
            </li>
          ))}
        </ul>
      </section>

      {liveEvents.length > 0 && (
        <section className="live">
          <h2 className="label">Ahora en el campus</h2>
          {liveEvents.map((e) => (
            <button key={e.id} className="live-item" onClick={() => onOpenPlace(e.placeId)}>
              <span className="pulse" aria-hidden="true" />
              <span>
                <strong>{e.title}</strong>
                <small>{names[e.placeId] ?? e.placeId} · hasta las {fmtTime(e.end)}</small>
              </span>
            </button>
          ))}
        </section>
      )}
    
      {soonEvents.length > 0 && (
        <section className="live soon">
          <h2 className="label">Próximos eventos</h2>
          {soonEvents.map((e) => (
            <button key={e.id} className="live-item soon-item" onClick={() => onOpenPlace(e.placeId)}>
              <span className="soon-ico" aria-hidden="true">🎉</span>
              <span>
                <strong>{e.title}</strong>
                <small>{names[e.placeId] ?? e.placeId} · {whenLabel(e.start)}</small>
              </span>
            </button>
          ))}
        </section>
      )}

      {full && (
        <MapFull
          campus={campus}
          route={route}
          originId={originId}
          destId={destId}
          liveIds={liveIds}
          eventIds={eventIds}
          summary={summary}
          sheetOpen={sheetOpen}
          onClose={() => setFull(false)}
          onOpenPlace={onOpenPlace}
        />
      )}
    </div>
  )
}

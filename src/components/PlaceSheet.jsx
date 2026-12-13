import { useEffect } from 'react'
import { fmtDate, isLive } from '../lib/events'
import { catInfo } from '../lib/categories'
import Icon from './Icon'

export default function PlaceSheet({ place, area, events, now, walk, isSaved, onToggleSaved, onClose, onOrigin, onDest, onShowBlock, onShowArea }) {
  useEffect(() => {
    const onKey = (e) => e.key === 'Escape' && onClose()
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  // Si es un área independiente (Enfermería, Tienda...) tiene ficha propia y dice a qué bloque y piso pertenece
  const areaTitle = area ? area.name || area.info : ''
  const cat = catInfo(area ? area.tags[0] ?? place.category : place.category)
  const photo = area ? area.image || place.image : place.image

  return (
    <div className="backdrop" onClick={onClose}>
      <section className="sheet" role="dialog" aria-modal="true" aria-label={place.name} onClick={(e) => e.stopPropagation()}>
        <div className="grab" aria-hidden="true" />
        {photo && <img className="sheet-img" src={photo} alt={`Foto de ${area ? areaTitle : place.name}`} />}
        <header className="sheet-head">
          <span className="tile" style={{ '--cat-bg': cat.bg }} aria-hidden="true">{cat.emoji}</span>
          <div className="sheet-title">
            <h2>{area ? areaTitle : place.name}</h2>
            <p className="muted">{area ? (area.tags.length ? area.tags.map((t) => catInfo(t).label).join(' · ') : 'Área del campus') : place.tags.length ? place.tags.map((t) => catInfo(t).label).join(' · ') : 'Lugar del campus'}</p>
          </div>
          <button className={isSaved ? 'icon-btn on' : 'icon-btn'} onClick={onToggleSaved} aria-pressed={isSaved} aria-label={isSaved ? 'Quitar de guardados' : 'Guardar lugar'}>
            <Icon name="star" size={20} />
          </button>
        </header>

        {area && (
          <div className="belongs">
            <span className="belongs-ico" aria-hidden="true">🏢</span>
            <div>
              <small>Pertenece a</small>
              <strong>{place.name}</strong>
            </div>
            <div className="belongs-floor">
              <small>Ubicación</small>
              <strong>{area.floor ? `Piso ${area.floor}` : 'En el bloque'}</strong>
            </div>
          </div>
        )}

        {area
          ? (area.name && area.info ? <p className="lead">{area.info}</p> : null)
          : place.description ? <p className="lead">{place.description}</p> : <p className="muted">Este lugar aún no tiene descripción.</p>}

        {walk && (
          <p className="walk">
            <span>🚶 <b>{walk.min} min</b></span>
            <span>📏 <b>{walk.m} m</b></span>
          </p>
        )}

        {!area && place.floors.length > 0 && (
          <>
            <h3 className="label">Qué hay en cada piso</h3>
            <ul className="floors">
              {place.floors.map((f, i) => (
                <li key={i} className={f.area ? 'is-area' : undefined}>
                  <span className="floor-badge">{f.floor || (f.area ? 'Área' : '—')}</span>
                  <span>{f.area && (f.name || f.info) ? <b>{f.name || f.info}{f.name && f.info ? ' · ' : ''}</b> : null}{f.area ? (f.name ? f.info : '') : f.info}{f.tags.length > 0 && <small className="muted"> · {f.tags.map((t) => catInfo(t).label).join(', ')}</small>}</span>
                  {f.area && onShowArea && <button className="mini" onClick={() => onShowArea(i)}>Ver ficha</button>}
                </li>
              ))}
            </ul>
          </>
        )}

        {area && onShowBlock && (
          <button className="btn soft" onClick={onShowBlock}>Ver {place.name} completo</button>
        )}

        {events.length > 0 && (
          <>
            <h3 className="label">Eventos aquí</h3>
            <ul className="floors">
              {events.map((e) => (
                <li key={e.id} className={isLive(e, now) ? 'is-live' : ''}>
                  <span className="floor-badge">{isLive(e, now) ? 'Ahora' : fmtDate(e.start)}</span>
                  <span>{e.title}</span>
                </li>
              ))}
            </ul>
          </>
        )}

        <div className="sheet-actions three">
          <button className="btn soft" onClick={onClose}>Cerrar</button>
          <button className="btn" onClick={onOrigin}>Estoy aquí</button>
          <button className="btn primary" onClick={onDest}>Cómo llegar</button>
        </div>
      </section>
    </div>
  )
}

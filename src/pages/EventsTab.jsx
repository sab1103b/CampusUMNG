import { useState } from 'react'
import { fmtDay, fmtMonth, fmtTime, isLive } from '../lib/events'

const sameDay = (a, b) => a.toDateString() === b.toDateString()
const addDays = (d, n) => new Date(d.getFullYear(), d.getMonth(), d.getDate() + n)

export default function EventsTab({ events, now, placeName, reminderIds, onToggleReminder, onGo, onOpenPlace }) {
  const [zoom, setZoom] = useState(null)
  // Destacados: lo que está en curso, es hoy o es mañana (máximo 2, como en el deck)
  const isFeatured = (e) => isLive(e, now) || sameDay(e.start, now) || sameDay(e.start, addDays(now, 1))
  const featured = events.filter(isFeatured).slice(0, 2)
  const rest = events.filter((e) => !featured.includes(e))

  const pill = (e) => {
    if (isLive(e, now)) return 'En curso'
    return `${sameDay(e.start, now) ? 'Hoy' : 'Mañana'} · ${fmtTime(e.start)}`
  }

  return (
    <div className="col">
      <header className="head">
        <p className="eyebrow">No te pierdas</p>
        <h1>Eventos del campus</h1>
      </header>

      {featured.map((e, i) => {
        const has = reminderIds.includes(e.id)
        return (
          <article key={e.id} className={`${i === 0 ? 'feat navy' : 'feat gold'}${e.image ? ' has-img' : ''}`} style={e.image ? { '--flyer': `url("${e.image}")` } : undefined}>
            <p className="pill">{isLive(e, now) && <span className="pulse" aria-hidden="true" />}{pill(e)}</p>
            <div className="feat-body">
              <h2>{e.title}</h2>
              <p><button className="link-light" onClick={() => onOpenPlace(e.placeId)}>{placeName(e.placeId)}</button></p>
              {e.description && <p className="feat-desc">{e.description}</p>}
            </div>
            <div className="row">
              {!isLive(e, now) && (
                <button className="chip-btn" onClick={() => onToggleReminder(e)} aria-pressed={has}>
                  {has ? 'Recordatorio activo ✓' : 'Recordarme'}
                </button>
              )}
              {e.image && <button className="chip-btn" onClick={() => setZoom(e)}>Ver flyer</button>}
              <button className="chip-btn solid" onClick={() => onGo(e.placeId)}>Cómo llegar</button>
            </div>
          </article>
        )
      })}

      {rest.length > 0 && <h2 className="label">Próximos</h2>}
      <ul className="cards">
        {rest.map((e) => {
          const has = reminderIds.includes(e.id)
          return (
            <li key={e.id} className="upcoming">
              <div className="date" aria-hidden="true">
                <b>{fmtDay(e.start)}</b>
                <span>{fmtMonth(e.start)}</span>
              </div>
              <div className="upcoming-body">
                <strong>{e.title}</strong>
                <small>
                  <button className="link" onClick={() => onOpenPlace(e.placeId)}>{placeName(e.placeId)}</button> · {fmtTime(e.start)}
                </small>
              </div>
              {e.image && (
                <button className="thumb" onClick={() => setZoom(e)} aria-label={`Ver flyer de ${e.title}`}>
                  <img src={e.image} alt="" />
                </button>
              )}
              <button className={has ? 'mini on' : 'mini'} onClick={() => onToggleReminder(e)} aria-pressed={has} aria-label={`Recordatorio de ${e.title}`}>
                {has ? '🔔 Activo' : '🔔'}
              </button>
            </li>
          )
        })}
        {events.length === 0 && <li className="muted">No hay eventos próximos por ahora.</li>}
      </ul>

      {zoom && (
        <div className="lightbox" role="dialog" aria-modal="true" aria-label={`Flyer de ${zoom.title}`} onClick={() => setZoom(null)}>
          <img src={zoom.image} alt={`Flyer de ${zoom.title}`} />
          <button className="btn primary" onClick={() => setZoom(null)}>Cerrar</button>
        </div>
      )}
    </div>
  )
}

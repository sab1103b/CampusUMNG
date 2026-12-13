import { useRef, useState } from 'react'
import { resizePhoto } from '../lib/profile'
import { fmtDate } from '../lib/events'
import { catInfo } from '../lib/categories'

const initial = (name) => name.trim()[0]?.toUpperCase() || '👤'

export default function ProfileTab({ profile, onSave, onClear, reminderEvents, savedPlaces, visitedCount, placeName, onToggleReminder, onToggleSaved, onOpenPlace }) {
  const [draft, setDraft] = useState(profile)
  const [status, setStatus] = useState('')
  const fileRef = useRef(null)

  const set = (patch) => {
    setDraft((d) => ({ ...d, ...patch }))
    setStatus('')
  }

  const pickPhoto = async (e) => {
    const file = e.target.files?.[0]
    e.target.value = ''
    if (!file) return
    try {
      set({ photo: await resizePhoto(file) })
    } catch (err) {
      setStatus(err.message)
    }
  }

  const save = (e) => {
    e.preventDefault()
    setStatus(onSave(draft) ? 'Guardado en este dispositivo ✓' : 'No se pudo guardar en este dispositivo.')
  }

  const clear = () => {
    if (!window.confirm('¿Borrar tu perfil de este dispositivo?')) return
    onClear()
    setDraft({ name: '', program: '', semester: '', code: '', photo: '' })
    setStatus('Perfil borrado.')
  }

  const subtitle = [draft.program, draft.semester && `${draft.semester}.º semestre`].filter(Boolean).join(' · ')

  return (
    <div className="col">
      <section className="profile-hero">
        <div className="avatar">
          {draft.photo ? <img src={draft.photo} alt="Tu foto de perfil" /> : <span aria-hidden="true">{initial(draft.name)}</span>}
        </div>
        <h1>{draft.name.trim() || 'Tu perfil'}</h1>
        <p className="muted">{subtitle || 'Opcional: agrega tus datos si quieres.'}</p>
        {draft.code && <p className="muted">Código {draft.code}</p>}
      </section>

      <div className="stats">
        <div><b>{visitedCount}</b><span>Lugares</span></div>
        <div><b>{reminderEvents.length}</b><span>Eventos</span></div>
        <div><b>{savedPlaces.length}</b><span>Guardados</span></div>
      </div>

      <h2 className="label">Tus datos</h2>
      <form className="editor card-form" onSubmit={save}>
        <p className="privacy">Lo que escribas se guarda solo en este celular. No se sube a ningún servidor.</p>
        <div className="row">
          <input ref={fileRef} type="file" accept="image/*" onChange={pickPhoto} hidden />
          <button type="button" className="btn" onClick={() => fileRef.current?.click()}>
            {draft.photo ? 'Cambiar foto' : 'Agregar foto'}
          </button>
          {draft.photo && <button type="button" className="btn" onClick={() => set({ photo: '' })}>Quitar foto</button>}
        </div>

        <label>
          Nombre
          <input value={draft.name} onChange={(e) => set({ name: e.target.value })} autoComplete="off" />
        </label>
        <label>
          Programa o curso
          <input value={draft.program} onChange={(e) => set({ program: e.target.value })} autoComplete="off" />
        </label>
        <div className="two">
          <label>
            Semestre
            <select value={draft.semester} onChange={(e) => set({ semester: e.target.value })}>
              <option value="">Sin indicar</option>
              {Array.from({ length: 12 }, (_, i) => String(i + 1)).map((n) => <option key={n} value={n}>{n}</option>)}
            </select>
          </label>
          <label>
            Código estudiantil
            <input value={draft.code} onChange={(e) => set({ code: e.target.value })} inputMode="numeric" autoComplete="off" />
          </label>
        </div>

        <div className="row">
          <button className="btn primary">Guardar</button>
          <button type="button" className="btn" onClick={clear}>Borrar mis datos</button>
          {status && <span className={/^No se/.test(status) ? 'msg error' : 'msg'}>{status}</span>}
        </div>
      </form>

      <h2 className="label">Lugares guardados</h2>
      {savedPlaces.length === 0 && <p className="muted">Toca la estrella en la ficha de un lugar para guardarlo aquí.</p>}
      <ul className="cards">
        {savedPlaces.map((p) => (
          <li key={p.id} className="upcoming">
            <button className="upcoming-body open" onClick={() => onOpenPlace(p.id)}>
              <strong>{p.name}</strong>
              <small>{p.category ? catInfo(p.category).label : 'Lugar del campus'}</small>
            </button>
            <button className="mini on" onClick={() => onToggleSaved(p.id)}>Quitar</button>
          </li>
        ))}
      </ul>

      <h2 className="label">Mis recordatorios</h2>
      {reminderEvents.length === 0 && <p className="muted">Cuando pulses «Recordarme» en un evento, aparecerá aquí.</p>}
      <ul className="cards">
        {reminderEvents.map((ev) => (
          <li key={ev.id} className="upcoming">
            <div className="upcoming-body">
              <strong>{ev.title}</strong>
              <small>
                <button className="link" onClick={() => onOpenPlace(ev.placeId)}>{placeName(ev.placeId)}</button> · {fmtDate(ev.start)}
              </small>
            </div>
            <button className="mini on" onClick={() => onToggleReminder(ev)}>Quitar</button>
          </li>
        ))}
      </ul>
    </div>
  )
}

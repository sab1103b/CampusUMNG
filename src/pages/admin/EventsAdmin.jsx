import { useEffect, useState } from 'react'
import { addDoc, collection, deleteDoc, doc, getDocs, Timestamp, updateDoc } from 'firebase/firestore'
import { db } from '../../firebase'
import { CATEGORIAS } from '../../lib/constants'
import ImageField from './ImageField'

const pad = (n) => String(n).padStart(2, '0')
// Date → "2026-10-24T15:30" (hora local, formato del campo datetime-local)
const toInput = (ts) => {
  if (!ts) return ''
  const d = ts.toDate()
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
}
const fmt = (ts) => (ts ? ts.toDate().toLocaleString('es-CO', { dateStyle: 'medium', timeStyle: 'short' }) : '')

const EMPTY = { title: '', description: '', placeId: '', category: 'Eventos', startsAt: '', endsAt: '', image: '' }

export default function EventsAdmin() {
  const [events, setEvents] = useState(null)
  const [places, setPlaces] = useState([])
  const [editId, setEditId] = useState(null) // null = evento nuevo
  const [form, setForm] = useState(EMPTY)
  const [status, setStatus] = useState('')

  const load = async () => {
    const [ev, pl] = await Promise.all([getDocs(collection(db, 'events')), getDocs(collection(db, 'places'))])
    const list = ev.docs.map((d) => ({ id: d.id, ...d.data() }))
    list.sort((a, b) => (a.startsAt?.seconds ?? 0) - (b.startsAt?.seconds ?? 0))
    setEvents(list)
    const pls = pl.docs.map((d) => ({ id: d.id, name: d.data().name ?? d.data().nombre ?? d.id }))
    pls.sort((a, b) => a.name.localeCompare(b.name))
    setPlaces(pls)
  }

  useEffect(() => {
    load().catch((e) => setStatus(`Error al cargar: ${e.message}`))
  }, [])

  const placeName = (id) => places.find((p) => p.id === id)?.name ?? id

  const edit = (ev) => {
    setEditId(ev.id)
    setStatus('')
    setForm({
      title: ev.title ?? '',
      description: ev.description ?? '',
      placeId: ev.placeId ?? '',
      category: ev.category ?? 'Eventos',
      startsAt: toInput(ev.startsAt),
      endsAt: toInput(ev.endsAt),
      image: ev.image ?? '',
    })
  }

  const reset = () => {
    setEditId(null)
    setForm(EMPTY)
  }

  const save = async (e) => {
    e.preventDefault()
    if (!form.title.trim() || !form.placeId || !form.startsAt) {
      setStatus('Faltan datos: título, lugar y fecha de inicio son obligatorios.')
      return
    }
    if (form.endsAt && new Date(form.endsAt) <= new Date(form.startsAt)) {
      setStatus('La hora de fin debe ser después del inicio. Revisa si falta cambiar a. m. por p. m.')
      return
    }
    const data = {
      title: form.title.trim(),
      description: form.description.trim(),
      placeId: form.placeId,
      category: form.category,
      startsAt: Timestamp.fromDate(new Date(form.startsAt)),
      endsAt: form.endsAt ? Timestamp.fromDate(new Date(form.endsAt)) : null,
      image: form.image,
    }
    setStatus('Guardando…')
    try {
      if (editId) await updateDoc(doc(db, 'events', editId), data)
      else await addDoc(collection(db, 'events'), data)
      await load()
      reset()
      setStatus('Guardado ✓')
    } catch (err) {
      setStatus(`No se pudo guardar: ${err.message}`)
    }
  }

  const remove = async (ev) => {
    if (!window.confirm(`¿Borrar el evento «${ev.title}»?`)) return
    try {
      await deleteDoc(doc(db, 'events', ev.id))
      await load()
      if (editId === ev.id) reset()
    } catch (err) {
      setStatus(`No se pudo borrar: ${err.message}`)
    }
  }

  if (!events) return <p className="state">{status || 'Cargando eventos…'}</p>

  return (
    <section className="admin-grid">
      <aside className="list">
        <button className="btn primary" onClick={reset}>+ Nuevo evento</button>
        {events.length === 0 && <p className="muted">Todavía no hay eventos.</p>}
        {events.map((ev) => (
          <div key={ev.id} className={ev.id === editId ? 'item active' : 'item'}>
            <button className="item-main" onClick={() => edit(ev)}>
              <strong>{ev.title}</strong>
              <span>{placeName(ev.placeId)} · {fmt(ev.startsAt)}</span>
            </button>
            <button className="btn small" onClick={() => remove(ev)} aria-label={`Borrar ${ev.title}`}>🗑</button>
          </div>
        ))}
      </aside>

      <form className="editor" onSubmit={save}>
        <h2>{editId ? 'Editar evento' : 'Nuevo evento'}</h2>

        <label>
          Título
          <input value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} placeholder="Ej. Torneo de fútbol" required />
        </label>

        <label>
          Lugar donde se hace
          <select value={form.placeId} onChange={(e) => setForm({ ...form, placeId: e.target.value })} required>
            <option value="">Selecciona un lugar</option>
            {places.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select>
        </label>

        <label>
          Categoría
          <select value={form.category} onChange={(e) => setForm({ ...form, category: e.target.value })}>
            {[...new Set([...CATEGORIAS, form.category])].map((c) => <option key={c} value={c}>{c}</option>)}
          </select>
        </label>

        <div className="two">
          <label>
            Empieza
            <input type="datetime-local" value={form.startsAt} onChange={(e) => setForm({ ...form, startsAt: e.target.value })} required />
          </label>
          <label>
            Termina (opcional)
            <input type="datetime-local" value={form.endsAt} onChange={(e) => setForm({ ...form, endsAt: e.target.value })} />
          </label>
        </div>

        <label>
          Descripción
          <textarea rows="4" value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} />
        </label>

        <ImageField label="Flyer del evento (opcional)" hint="Sube el flyer: se verá en la tarjeta del evento y se puede ampliar." max={1100} value={form.image} onChange={(image) => setForm({ ...form, image })} />

        <div className="row">
          <button className="btn primary">{editId ? 'Guardar cambios' : 'Crear evento'}</button>
          {editId && <button type="button" className="btn" onClick={reset}>Cancelar</button>}
          {status && <span className={/^(No se pudo|Faltan|Error)/.test(status) ? 'msg error' : 'msg'}>{status}</span>}
        </div>
      </form>
    </section>
  )
}

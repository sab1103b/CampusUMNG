import { useEffect, useState } from 'react'
import { addDoc, collection, deleteDoc, doc, setDoc, updateDoc } from 'firebase/firestore'
import { db } from '../../firebase'
import { CATEGORIAS } from '../../lib/constants'
import { loadCampus } from '../../lib/data'
import { metersPerPixel } from '../../lib/astar'
import { norm } from '../../lib/text'
import ImageField from './ImageField'
import MapCanvas from './MapCanvas'

const NEW = '__nuevo__'
const slug = (s) => norm(s).replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '') || 'lugar'
const emptyForm = () => ({ name: '', principal: false, categories: [], description: '', floors: [], image: '', x: null, y: null, moved: false, connectTo: '' })

export default function PlacesAdmin() {
  const [data, setData] = useState(null)
  const [selId, setSelId] = useState('')
  const [form, setForm] = useState(null)
  const [status, setStatus] = useState('')

  const load = () => loadCampus().then((d) => { d.places.sort((a, b) => a.name.localeCompare(b.name)); setData(d); return d })
  useEffect(() => { load().catch((e) => setStatus(`Error al cargar: ${e.message}`)) }, [])

  const nearest = (d, x, y) => {
    let best = ''; let min = Infinity
    for (const [id, n] of Object.entries(d.graph.nodes)) {
      const m = Math.hypot(n.x - x, n.y - y)
      if (m < min) { min = m; best = id }
    }
    return best
  }

  const select = (id) => {
    setSelId(id)
    setStatus('')
    if (id === NEW) { setForm(emptyForm()); return }
    const p = data.places.find((x) => x.id === id)
    setForm(p && {
      name: p.name,
      principal: p.principal,
      categories: [...p.categories],
      description: p.description,
      floors: p.floors.map((f) => ({ floor: f.floor ?? '', info: f.info ?? '', area: f.area, name: f.name, image: f.image ?? '', tags: [...f.tags] })),
      image: p.image,
      x: p.x, y: p.y, moved: false, connectTo: '',
    })
  }

  const toggle = (list, t) => (list.includes(t) ? list.filter((x) => x !== t) : [...list, t])
  const setFloor = (i, patch) => setForm((f) => ({ ...f, floors: f.floors.map((x, j) => (j === i ? { ...x, ...patch } : x)) }))

  const pickPoint = (x, y) => {
    setForm((f) => ({ ...f, x, y, moved: true, connectTo: selId === NEW && !f.connectTo ? nearest(data, x, y) : f.connectTo }))
  }

  const save = async () => {
    if (!form.name.trim()) { setStatus('Falta el nombre del lugar.'); return }
    if (selId === NEW && form.x === null) { setStatus('Toca el mapa para ubicar el lugar.'); return }
    setStatus('Guardando…')
    const floors = form.floors
      .filter((f) => f.floor.trim() || f.info.trim() || f.name.trim())
      .map((f) => ({ floor: f.floor.trim(), info: f.info.trim(), area: f.area === true, name: f.name.trim(), image: f.area ? (f.image ?? '') : '', tags: f.tags }))
    const base = {
      name: form.name.trim(),
      principal: form.principal === true,
      category: form.categories[0] ?? '',
      categories: form.categories,
      description: form.description,
      floors,
      image: form.image,
    }
    try {
      if (selId === NEW) {
        let id = slug(form.name)
        const taken = new Set([...data.places, ...data.waypoints].map((p) => p.id))
        for (let n = 2; taken.has(id); n++) id = `${slug(form.name)}-${n}`
        await setDoc(doc(db, 'places', id), { ...base, kind: 'block', x: form.x, y: form.y })
        if (form.connectTo && data.graph.nodes[form.connectTo]) {
          const t = data.graph.nodes[form.connectTo]
          const scale = metersPerPixel(data.graph) || 0.3
          await addDoc(collection(db, 'links'), { a: id, b: form.connectTo, dist: Math.max(1, Math.round(Math.hypot(t.x - form.x, t.y - form.y) * scale * 10) / 10) })
        }
        await load()
        setSelId(id)
        setForm((f) => ({ ...f, moved: false }))
        setStatus('Lugar creado ✓ Ajusta sus conexiones en la pestaña «Rutas».')
      } else {
        await updateDoc(doc(db, 'places', selId), form.moved ? { ...base, x: form.x, y: form.y } : base)
        await load()
        setForm((f) => ({ ...f, moved: false }))
        setStatus(form.moved ? 'Guardado ✓ Si lo moviste, revisa sus conexiones en «Rutas».' : 'Guardado ✓')
      }
    } catch (e) {
      setStatus(`No se pudo guardar: ${e.message}`)
    }
  }

  const remove = async () => {
    if (!window.confirm(`¿Borrar «${form.name}» y sus conexiones? Esto no se puede deshacer.`)) return
    try {
      for (const l of data.links.filter((x) => x.a === selId || x.b === selId)) await deleteDoc(doc(db, 'links', l.id))
      await deleteDoc(doc(db, 'places', selId))
      await load()
      setSelId(''); setForm(null)
      setStatus('Lugar borrado ✓')
    } catch (e) {
      setStatus(`No se pudo borrar: ${e.message}`)
    }
  }

  if (!data) return <p className="state">{status || 'Cargando lugares…'}</p>
  const isNew = selId === NEW
  const labels = Object.fromEntries(data.places.map((p) => [p.id, p.name]))
  const wpIds = new Set(data.waypoints.map((w) => w.id))
  const connectable = Object.keys(data.graph.nodes).sort((a, b) => (labels[a] ?? 'zz').localeCompare(labels[b] ?? 'zz'))

  return (
    <section className="admin-grid">
      <aside className="list">
        <button className="btn primary" onClick={() => select(NEW)}>+ Nuevo lugar</button>
        {data.places.map((p) => (
          <button key={p.id} className={p.id === selId ? 'item active' : 'item'} onClick={() => select(p.id)}>
            {p.name}
          </button>
        ))}
      </aside>

      <div className="editor">
        {!form ? (
          <p className="muted">Elige un lugar para editarlo, o crea uno nuevo con «+ Nuevo lugar».</p>
        ) : (
          <>
            <h2>{isNew ? 'Nuevo lugar' : form.name}</h2>

            <label>
              Nombre
              <input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} placeholder="Ej. Biblioteca" />
            </label>

            <label className="check">
              <input type="checkbox" checked={form.principal} onChange={(e) => setForm({ ...form, principal: e.target.checked })} />
              <span>Lugar principal: mostrar su nombre siempre en el mapa<br /><small className="muted">Si no marcas ninguno, se muestran los nombres de todos los que quepan sin taparse.</small></span>
            </label>

            <fieldset>
              <legend>Ubicación en el mapa</legend>
              <p className="muted">{form.x === null ? 'Toca el mapa para marcar dónde está.' : 'Toca otro punto del mapa para moverlo.'}</p>
              <MapCanvas
                size={data.imageSize}
                nodes={Object.fromEntries(Object.entries(data.graph.nodes).filter(([id]) => id !== selId))}
                labels={labels}
                wpIds={wpIds}
                marker={form.x === null ? null : { x: form.x, y: form.y }}
                onPoint={pickPoint}
              />
              {isNew && (
                <label>
                  Conectar con (camino más cercano)
                  <select value={form.connectTo} onChange={(e) => setForm({ ...form, connectTo: e.target.value })}>
                    <option value="">Sin conexión por ahora</option>
                    {connectable.map((id) => <option key={id} value={id}>{labels[id] ?? 'Punto auxiliar'}{wpIds.has(id) ? ' ◆' : ''}</option>)}
                  </select>
                </label>
              )}
            </fieldset>

            <fieldset>
              <legend>Etiquetas del bloque</legend>
              <div className="tag-picker">
                {CATEGORIAS.map((c) => (
                  <button key={c} type="button" className={form.categories.includes(c) ? 'tag on' : 'tag'} aria-pressed={form.categories.includes(c)}
                    onClick={() => setForm({ ...form, categories: toggle(form.categories, c) })}>
                    {c}
                  </button>
                ))}
              </div>
              <p className="muted">Puedes marcar varias. La primera que marques es la principal (define el color del punto en el mapa).</p>
            </fieldset>

            <label>
              Descripción
              <textarea rows="3" value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} />
            </label>

            <ImageField label="Imagen de referencia" hint="Una foto del lugar ayuda a reconocerlo al llegar." value={form.image} onChange={(image) => setForm({ ...form, image })} />

            <fieldset>
              <legend>Pisos y áreas</legend>
              {form.floors.length === 0 && <p className="muted">Aún no hay pisos. Ejemplo: «Sótano — Zona de descanso».</p>}
              {form.floors.map((f, i) => (
                <div className="floor-block" key={i}>
                  <div className="floor-row">
                    <input placeholder="Piso (ej. Sótano, 1, 2)" value={f.floor} onChange={(e) => setFloor(i, { floor: e.target.value })} />
                    <input placeholder={f.area ? 'Descripción del área' : 'Qué hay ahí (ej. aulas de música)'} value={f.info} onChange={(e) => setFloor(i, { info: e.target.value })} />
                    <button className="btn small" onClick={() => setForm({ ...form, floors: form.floors.filter((_, j) => j !== i) })} aria-label="Quitar piso">✕</button>
                  </div>
                  <label className="check">
                    <input type="checkbox" checked={f.area} onChange={(e) => setFloor(i, { area: e.target.checked })} />
                    <span>Es un área independiente (tienda, enfermería, cafetería…)<br /><small className="muted">Se busca sola y aparece como «área en el bloque, piso X». Si solo son salones u oficinas, déjalo sin marcar.</small></span>
                  </label>
                  {f.area && (
                    <>
                      <input placeholder="Nombre del área (ej. Enfermería)" value={f.name} onChange={(e) => setFloor(i, { name: e.target.value })} />
                      <ImageField label="Foto del área (opcional)" hint="Se muestra en la ficha propia del área." max={700} limit={250000} value={f.image ?? ''} onChange={(image) => setFloor(i, { image })} />
                    </>
                  )}
                  <div className="tag-picker small">
                    <span className="muted">Etiquetas de {f.area ? 'esta área' : 'este piso'}:</span>
                    {CATEGORIAS.map((c) => (
                      <button key={c} type="button" className={f.tags.includes(c) ? 'tag on' : 'tag'} aria-pressed={f.tags.includes(c)}
                        onClick={() => setFloor(i, { tags: toggle(f.tags, c) })}>
                        {c}
                      </button>
                    ))}
                  </div>
                </div>
              ))}
              <button className="btn small" onClick={() => setForm({ ...form, floors: [...form.floors, { floor: '', info: '', area: false, name: '', image: '', tags: [] }] })}>
                + Agregar piso o área
              </button>
            </fieldset>

            <div className="row">
              <button className="btn primary" onClick={save}>{isNew ? 'Crear lugar' : 'Guardar cambios'}</button>
              {!isNew && <button className="btn" onClick={remove}>🗑 Borrar lugar</button>}
              {status && <span className={/^(No se pudo|Falta|Toca|Error)/.test(status) ? 'msg error' : 'msg'}>{status}</span>}
            </div>
          </>
        )}
      </div>
    </section>
  )
}

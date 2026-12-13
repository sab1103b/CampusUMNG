import { useMemo, useState } from 'react'
import { norm } from '../lib/text'
import { CAT, catInfo, tagsLabel } from '../lib/categories'
import Icon from '../components/Icon'

const ORDEN = ['Salud', 'Académico', 'Eventos', 'Deporte', 'Comida', 'Parqueo', 'Baños', 'Otro']

// Si el filtro coincide por un piso normal (ej. aulas de música en el sótano), se muestra dónde queda
const matchNote = (p, cat) => {
  if (!cat) return ''
  const hits = p.floors.filter((f) => !f.area && f.tags.includes(cat))
  return hits.length ? hits.map((f) => `${f.floor}: ${f.info}`).join(' · ') : ''
}

export default function SearchTab({ places, onOpenPlace }) {
  const [q, setQ] = useState('')
  const [cat, setCat] = useState('')

  const results = useMemo(() => {
    const nq = norm(q.trim())
    return places
      .filter((p) => !cat || p.tags.includes(cat))
      .filter((p) => {
        if (!nq) return true
        // Las áreas independientes no hacen que aparezca el bloque: se muestran aparte
        const haystack = norm([p.name, tagsLabel(p), p.description, ...p.floors.filter((f) => !f.area).map((f) => `${f.floor} ${f.info}`)].join(' '))
        return haystack.includes(nq)
      })
      .sort((a, b) => a.name.localeCompare(b.name))
  }, [places, q, cat])

  // Áreas independientes (tienda, enfermería...) que coinciden con la búsqueda o el filtro
  const areas = useMemo(() => {
    const nq = norm(q.trim())
    if (!nq && !cat) return []
    const out = []
    for (const p of places) {
      p.floors.forEach((f, i) => {
        const title = f.name || f.info
        if (!f.area || !title) return
        if (cat && !f.tags.includes(cat)) return
        const hay = norm([title, f.info, f.floor, p.name, f.tags.map((t) => catInfo(t).label).join(' ')].join(' '))
        if (nq && !hay.includes(nq)) return
        out.push({ key: `${p.id}-${i}`, place: p, floor: f, index: i, title })
      })
    }
    return out.sort((a, b) => a.title.localeCompare(b.title))
  }, [places, q, cat])

  return (
    <div className="col">
      <header className="head">
        <p className="eyebrow">Encuentra tu ruta</p>
        <h1>Buscar en el campus</h1>
      </header>

      <label className="searchbox">
        <Icon name="search" size={20} />
        <input type="search" value={q} onChange={(e) => setQ(e.target.value)} placeholder="Tienda, laboratorio, bloque, enfermería…" aria-label="Buscar un lugar" />
      </label>

      <h2 className="label">Categorías</h2>
      <div className="cat-grid" role="group" aria-label="Categorías">
        {ORDEN.map((c) => (
          <button key={c} className={cat === c ? 'cat-tile on' : 'cat-tile'} style={{ '--cat-bg': CAT[c].bg }} onClick={() => setCat(cat === c ? '' : c)} aria-pressed={cat === c}>
            <span className="tile" aria-hidden="true">{CAT[c].emoji}</span>
            {CAT[c].label}
          </button>
        ))}
      </div>

      {areas.length > 0 && (
        <>
          <h2 className="label">Áreas</h2>
          <ul className="cards">
            {areas.map((a) => {
              const c = catInfo(a.floor.tags[0] ?? a.place.category)
              return (
                <li key={a.key}>
                  <button className="row-card area-card" onClick={() => onOpenPlace(a.place.id, a.index)}>
                    <span className="tile" style={{ '--cat-bg': c.bg }} aria-hidden="true">{c.emoji}</span>
                    <span className="row-text">
                      <strong>{a.title}</strong>
                      <small>{a.place.name}{a.floor.floor ? ` · Piso ${a.floor.floor}` : ''}{a.floor.name && a.floor.info ? ` · ${a.floor.info}` : ''}</small>
                    </span>
                    <span className="area-pill">Área</span>
                  </button>
                </li>
              )
            })}
          </ul>
          <h2 className="label">Bloques</h2>
        </>
      )}
      {areas.length === 0 && <h2 className="label">Resultados</h2>}
      <ul className="cards">
        {results.map((p) => (
          <li key={p.id}>
            <button className="row-card plain" onClick={() => onOpenPlace(p.id)}>
              {p.image && <img className="row-thumb" src={p.image} alt="" />}
              <span className="row-text">
                <strong>{p.name}</strong>
                <small>{matchNote(p, cat) || [p.tags.map((t) => catInfo(t).label).join(', '), p.floors.length ? `${p.floors.length} ${p.floors.length === 1 ? 'piso con información' : 'pisos con información'}` : ''].filter(Boolean).join(' · ') || 'Lugar del campus'}</small>
              </span>
              <Icon name="chevron" size={18} />
            </button>
          </li>
        ))}
        {results.length === 0 && areas.length === 0 && <li className="muted">No encontramos nada con esa búsqueda. Prueba con otra palabra o quita el filtro.</li>}
      </ul>
    </div>
  )
}

import { useEffect, useMemo, useState } from 'react'
import { addDoc, collection, deleteDoc, doc, setDoc, writeBatch } from 'firebase/firestore'
import { db } from '../../firebase'
import { loadCampus } from '../../lib/data'
import { aStar, metersPerPixel } from '../../lib/astar'
import RUTAS from '../../lib/rutasDibujadas.json'
import { norm } from '../../lib/text'
import MapCanvas from './MapCanvas'

const key = (a, b) => [a, b].sort().join('|')

export default function RoutesAdmin() {
  const [data, setData] = useState(null)
  const [tool, setTool] = useState('connect') // connect | waypoint
  const [sel, setSel] = useState('')
  const [status, setStatus] = useState('')
  const [limpiar, setLimpiar] = useState(true)

  const reload = () => loadCampus().then(setData).catch((e) => setStatus(`Error al cargar: ${e.message}`))
  useEffect(() => { reload() }, [])

  const info = useMemo(() => {
    if (!data) return null
    const labels = Object.fromEntries(data.places.map((p) => [p.id, p.name]))
    const wpIds = new Set(data.waypoints.map((w) => w.id))
    const customKeys = new Set(data.links.filter((l) => !l.blocked).map((l) => key(l.a, l.b)))
    const edges = data.graph.edges.map((e) => ({ ...e, custom: customKeys.has(key(e.a, e.b)) }))
    return { labels, wpIds, edges, scale: metersPerPixel(data.graph) || 0.3 }
  }, [data])

  if (!data || !info) return <p className="state">{status || 'Cargando mapa y rutas…'}</p>
  const { nodes } = data.graph
  const nameOf = (id) => info.labels[id] ?? (info.wpIds.has(id) ? 'Punto auxiliar' : id)
  const dist = (a, b) => Math.round(Math.hypot(nodes[a].x - nodes[b].x, nodes[a].y - nodes[b].y) * info.scale * 10) / 10
  const run = async (fn, ok) => {
    setStatus('Guardando…')
    try { await fn(); await reload(); setStatus(ok) } catch (e) { setStatus(`No se pudo guardar: ${e.message}`) }
  }

  const connect = (a, b) => {
    if (info.edges.some((e) => key(e.a, e.b) === key(a, b))) { setStatus('Esos dos puntos ya están conectados.'); return }
    const blocked = data.links.find((l) => l.blocked && key(l.a, l.b) === key(a, b))
    return run(async () => {
      if (blocked) await deleteDoc(doc(db, 'links', blocked.id))
      else await addDoc(collection(db, 'links'), { a, b, dist: dist(a, b) })
    }, `Conectados: ${nameOf(a)} ↔ ${nameOf(b)} (${dist(a, b)} m) ✓`)
  }

  const onNode = (id) => {
    if (tool === 'connect' && sel && sel !== id) { connect(sel, id); setSel(''); return }
    setSel(sel === id ? '' : id)
  }

  const onPoint = async (x, y) => {
    if (tool !== 'waypoint') { setSel(''); return }
    const id = `aux-${Date.now().toString(36)}`
    const from = sel
    setStatus('Guardando…')
    try {
      await setDoc(doc(db, 'places', id), { name: 'Punto auxiliar', kind: 'waypoint', x, y })
      if (from && nodes[from]) {
        const d = Math.round(Math.hypot(nodes[from].x - x, nodes[from].y - y) * info.scale * 10) / 10
        await addDoc(collection(db, 'links'), { a: from, b: id, dist: d })
      }
      await reload()
      setSel(id) // el nuevo punto queda seleccionado: el siguiente clic continúa el camino
      setStatus(from ? 'Punto agregado y conectado ✓ Sigue haciendo clic para continuar el camino.' : 'Punto agregado ✓')
    } catch (e) { setStatus(`No se pudo guardar: ${e.message}`) }
  }

  const removeEdge = (a, b) => {
    const custom = data.links.find((l) => !l.blocked && key(l.a, l.b) === key(a, b))
    return run(async () => {
      if (custom) await deleteDoc(doc(db, 'links', custom.id))
      else await addDoc(collection(db, 'links'), { a, b, blocked: true })
    }, 'Conexión quitada ✓')
  }

  const restore = (l) => run(() => deleteDoc(doc(db, 'links', l.id)), 'Conexión restaurada ✓')

  const deleteWp = (id) => {
    if (!window.confirm('¿Borrar este punto auxiliar y sus conexiones?')) return
    return run(async () => {
      for (const l of data.links.filter((x) => x.a === id || x.b === id)) await deleteDoc(doc(db, 'links', l.id))
      await deleteDoc(doc(db, 'places', id))
      setSel('')
    }, 'Punto borrado ✓')
  }

  // Importa las rutas dibujadas sobre el mapa (puntos auxiliares + caminos) y conecta cada bloque al camino más cercano
  const importar = async () => {
    if (!window.confirm('Se agregarán los puntos y caminos que dibujaste, y la Biblioteca si no existe. Si ya los importaste antes, se reemplazan. ¿Continuar?')) return
    setStatus('Importando rutas…')
    try {
      const sz = data.imageSize
      const fx = sz ? sz.w / RUTAS.imagen[0] : 1
      const fy = sz ? sz.h / RUTAS.imagen[1] : 1
      const ops = []
      const del = (ref) => ops.push((b) => b.delete(ref))
      const set = (ref, d) => ops.push((b) => b.set(ref, d))

      // 1) limpiar una importación anterior
      const old = new Set(data.waypoints.filter((w) => w.id.startsWith('ruta-')).map((w) => w.id))
      for (const l of data.links) if (old.has(l.a) || old.has(l.b)) del(doc(db, 'links', l.id))
      for (const id of old) del(doc(db, 'places', id))

      // 2) puntos y caminos dibujados
      const pts = Object.fromEntries(RUTAS.nodos.map((n) => [n.id, { x: Math.round(n.x * fx), y: Math.round(n.y * fy) }]))
      for (const [id, p] of Object.entries(pts)) set(doc(db, 'places', id), { name: 'Punto auxiliar', kind: 'waypoint', x: p.x, y: p.y })
      const d = (A, B) => Math.max(1, Math.round(Math.hypot(A.x - B.x, A.y - B.y) * info.scale * 10) / 10)
      for (const [a, b] of RUTAS.enlaces) set(doc(collection(db, 'links')), { a, b, dist: d(pts[a], pts[b]) })

      // 3) Biblioteca como bloque independiente (si no existe)
      const blocks = data.places.map((p) => ({ id: p.id, x: p.x, y: p.y }))
      const hasLib = data.places.some((p) => /biblioteca/.test(norm(p.name)))
      if (!hasLib) {
        const lib = { x: Math.round(RUTAS.biblioteca.x * fx), y: Math.round(RUTAS.biblioteca.y * fy) }
        set(doc(db, 'places', 'biblioteca'), { name: 'Biblioteca', kind: 'block', x: lib.x, y: lib.y, category: 'Académico', categories: ['Académico'], description: '', floors: [], image: '' })
        blocks.push({ id: 'biblioteca', ...lib })
      }

      // 4) cada bloque se une a los 2 puntos de camino más cercanos
      const have = new Set(data.links.filter((l) => !l.blocked && !old.has(l.a) && !old.has(l.b)).map((l) => key(l.a, l.b)))
      for (const bl of blocks) {
        const near = Object.entries(pts).map(([id, p]) => ({ id, m: Math.hypot(p.x - bl.x, p.y - bl.y), p })).sort((a, b) => a.m - b.m)
        const take = near.filter((n, i) => i === 0 || (i === 1 && n.m < near[0].m * 1.6 + 10))
        for (const n of take) if (!have.has(key(bl.id, n.id))) set(doc(collection(db, 'links')), { a: bl.id, b: n.id, dist: d(bl, n.p) })
      }

      // 5) quitar las líneas rectas entre bloques y apagar los atajos automáticos
      if (limpiar) {
        const ids = new Set(blocks.map((b) => b.id))
        const already = new Set(data.links.filter((l) => l.blocked).map((l) => key(l.a, l.b)))
        for (const e of data.graph.edges) {
          if (ids.has(e.a) && ids.has(e.b) && !already.has(key(e.a, e.b))) set(doc(collection(db, 'links')), { a: e.a, b: e.b, blocked: true })
        }
        ops.push((b) => b.set(doc(db, 'campusConfig', 'main'), { autoShortcuts: false }, { merge: true })) // merge: no borra el resto de la configuración
      }

      for (let i = 0; i < ops.length; i += 400) {
        const batch = writeBatch(db)
        ops.slice(i, i + 400).forEach((op) => op(batch))
        await batch.commit()
      }
      const fresh = await loadCampus()
      setData(fresh)
      const first = fresh.places[0]?.id
      const lost = fresh.places.filter((p) => p.id !== first && !aStar(fresh.graph, first, p.id)).map((p) => p.name)
      setStatus(lost.length ? `Importado ✓ Pero estos lugares no tienen camino: ${lost.join(', ')}. Conéctalos con la herramienta «Conectar».` : `Importado ✓ ${RUTAS.nodos.length} puntos y ${RUTAS.enlaces.length} caminos. Todos los lugares tienen ruta.`)
    } catch (e) { setStatus(`No se pudo guardar: ${e.message}`) }
  }

  const toggleAuto = (on) => run(() => setDoc(doc(db, 'campusConfig', 'main'), { autoShortcuts: on }, { merge: true }), on ? 'Atajos automáticos activados ✓' : 'Atajos automáticos apagados ✓')

  const mine = sel ? info.edges.filter((e) => e.a === sel || e.b === sel) : []
  const blockedList = data.links.filter((l) => l.blocked)
  const autoOn = data.config.autoShortcuts !== false

  return (
    <section className="routes-admin">
      <div className="routes-map">
        <MapCanvas size={data.imageSize} nodes={nodes} labels={info.labels} wpIds={info.wpIds} edges={info.edges} selected={sel} onPoint={onPoint} onNode={onNode} />
        <p className="legend"><i className="lg a" /> Bloque · <i className="lg w" /> Punto auxiliar · <i className="lg l" /> Conexión · <i className="lg c" /> Conexión que agregaste</p>
      </div>

      <div className="routes-panel editor">
        <h2>Rutas y puntos auxiliares</h2>
        <p className="muted">Los puntos auxiliares son esquinas o pasillos intermedios: hacen que la ruta siga los caminos reales en vez de atravesar las paredes.</p>

        <fieldset className="import-card">
          <legend>Rutas dibujadas</legend>
          <p className="muted">Trae al mapa los caminos que dibujaste en rojo y la Biblioteca (punto verde). Cada bloque se conecta al camino más cercano.</p>
          <label className="check">
            <input type="checkbox" checked={limpiar} onChange={(e) => setLimpiar(e.target.checked)} />
            <span>Quitar las líneas rectas entre bloques y apagar los atajos automáticos</span>
          </label>
          <button className="btn primary" onClick={importar}>Importar rutas dibujadas</button>
        </fieldset>

        <div className="tabs" role="group" aria-label="Herramienta">
          <button aria-selected={tool === 'connect'} onClick={() => { setTool('connect'); setSel('') }}>🔗 Conectar</button>
          <button aria-selected={tool === 'waypoint'} onClick={() => { setTool('waypoint'); setSel('') }}>◆ Punto auxiliar</button>
        </div>

        <p className="tip">
          {tool === 'connect'
            ? 'Toca un punto y luego otro para unirlos con un camino. Toca uno ya seleccionado para soltarlo.'
            : 'Toca un punto existente (opcional) y luego toca el mapa donde está la esquina: se crea y se conecta. Sigue tocando para trazar el camino paso a paso.'}
        </p>

        {sel ? (
          <fieldset>
            <legend>{nameOf(sel)}</legend>
            {mine.length === 0 && <p className="muted">Sin conexiones todavía.</p>}
            {mine.map((e) => {
              const other = e.a === sel ? e.b : e.a
              return (
                <div className="conn" key={`${e.a}-${e.b}`}>
                  <span>{nameOf(other)} · {Math.round(e.dist)} m{e.custom ? ' ★' : ''}</span>
                  <button className="btn small" onClick={() => removeEdge(e.a, e.b)} aria-label={`Quitar conexión con ${nameOf(other)}`}>Quitar</button>
                </div>
              )
            })}
            {info.wpIds.has(sel) && <button className="btn small" onClick={() => deleteWp(sel)}>🗑 Borrar este punto</button>}
          </fieldset>
        ) : (
          <p className="muted">Selecciona un punto del mapa para ver y editar sus conexiones.</p>
        )}

        <label className="check">
          <input type="checkbox" checked={autoOn} onChange={(e) => toggleAuto(e.target.checked)} />
          <span>Atajos automáticos entre bloques cercanos<br /><small className="muted">Apágalos cuando ya hayas trazado los caminos con puntos auxiliares, para que no se creen líneas rectas.</small></span>
        </label>

        {blockedList.length > 0 && (
          <fieldset>
            <legend>Conexiones quitadas</legend>
            {blockedList.map((l) => (
              <div className="conn" key={l.id}>
                <span>{nameOf(l.a)} ↔ {nameOf(l.b)}</span>
                <button className="btn small" onClick={() => restore(l)}>Restaurar</button>
              </div>
            ))}
          </fieldset>
        )}

        {status && <p className={/^(No se pudo|Error)/.test(status) ? 'msg error' : 'msg'} role="status">{status}</p>}
      </div>
    </section>
  )
}

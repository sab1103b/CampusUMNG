import { useEffect, useMemo, useState } from 'react'
import { loadCampus } from '../lib/data'
import { aStar } from '../lib/astar'
import MapView from '../components/MapView'

const METROS_POR_MINUTO = 80 // caminata normal

export default function Home() {
  const [campus, setCampus] = useState(null)
  const [error, setError] = useState('')
  const [originId, setOriginId] = useState('')
  const [destId, setDestId] = useState('')

  useEffect(() => {
    loadCampus().then(setCampus).catch((e) => setError(e.message))
  }, [])

  const route = useMemo(() => {
    if (!campus || !originId || !destId || originId === destId) return null
    return aStar(campus.graph, originId, destId)
  }, [campus, originId, destId])

  if (error) return <p className="state error">No se pudieron cargar los datos: {error}</p>
  if (!campus) return <p className="state">Cargando el campus…</p>

  const names = Object.fromEntries(campus.places.map((p) => [p.id, p.name]))
  const sorted = [...campus.places].sort((a, b) => a.name.localeCompare(b.name))

  // Un toque en el mapa llena primero el origen y luego el destino
  const pick = (id) => (!originId || (originId && destId) ? (setOriginId(id), setDestId('')) : setDestId(id))

  return (
    <main className="app">
      <header>
        <h1>UMNG Path</h1>
        <p>Elige dónde estás y a dónde quieres llegar.</p>
      </header>

      <section className="picker">
        <label>
          Estoy en
          <select value={originId} onChange={(e) => setOriginId(e.target.value)}>
            <option value="">Selecciona un lugar</option>
            {sorted.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select>
        </label>
        <button
          className="swap"
          onClick={() => { setOriginId(destId); setDestId(originId) }}
          aria-label="Invertir origen y destino"
        >⇅</button>
        <label>
          Quiero ir a
          <select value={destId} onChange={(e) => setDestId(e.target.value)}>
            <option value="">Selecciona un lugar</option>
            {sorted.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select>
        </label>
      </section>

      <MapView imageSize={campus.imageSize} places={campus.places} nodes={campus.graph.nodes} route={route} originId={originId} destId={destId} onPick={pick} />

      {originId && destId && originId !== destId && (
        <section className="result">
          {route ? (
            <>
              <strong>{Math.round(route.distance)} m · ~{Math.max(1, Math.round(route.distance / METROS_POR_MINUTO))} min a pie</strong>
              <p>{route.path.map((id) => names[id]).join(' → ')}</p>
            </>
          ) : (
            <p>No hay un camino conectado entre estos dos puntos. Revisa las conexiones en el panel de administrador.</p>
          )}
        </section>
      )}
    </main>
  )
}

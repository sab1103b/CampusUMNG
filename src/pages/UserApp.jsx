import { useEffect, useMemo, useState } from 'react'
import { loadCampus } from '../lib/data'
import { aStar } from '../lib/astar'
import { isLive, notFinished, subscribeEvents } from '../lib/events'
import { useReminders } from '../lib/reminders'
import { useProfile } from '../lib/profile'
import { useSaved } from '../lib/saved'
import MapTab from './MapTab'
import SearchTab from './SearchTab'
import EventsTab from './EventsTab'
import ProfileTab from './ProfileTab'
import PlaceSheet from '../components/PlaceSheet'
import Icon from '../components/Icon'
import Patroclo from '../components/Patroclo'
import Splash from '../components/Splash'

const ICONOS = { mapa: 'map', buscar: 'search', eventos: 'calendar', perfil: 'user' }
const METROS_POR_MINUTO = 80

export default function UserApp() {
  const [campus, setCampus] = useState(null)
  const [events, setEvents] = useState([])
  const [error, setError] = useState('')
  const [tab, setTab] = useState('mapa')
  const [originId, setOriginId] = useState('')
  const [destId, setDestId] = useState('')
  // Ficha abierta: un bloque (area = null) o un área dentro de un bloque (area = posición del piso)
  const [sheet, setSheet] = useState(null)
  const sheetId = sheet?.id ?? null
  const setSheetId = (id) => setSheet(id ? { id, area: null } : null)
  const openPlace = (id, area = null) => setSheet({ id, area })
  const [now, setNow] = useState(() => new Date())

  useEffect(() => {
    loadCampus().then(setCampus).catch((e) => setError(e.message))
    // Eventos en tiempo real: lo que se cambie en el admin aparece solo. Sin eventos la app sigue funcionando.
    return subscribeEvents(setEvents, () => setEvents([]))
  }, [])

  // Refresca "en curso" cada 30 s
  useEffect(() => {
    const t = setInterval(() => setNow(new Date()), 30000)
    return () => clearInterval(t)
  }, [])

  const placeName = (id) => campus?.places.find((p) => p.id === id)?.name ?? id
  const reminders = useReminders(events, placeName)
  const { profile, save: saveProfile, clear: clearProfile } = useProfile()
  const { saved, toggleSaved, visited, markVisited } = useSaved()

  useEffect(() => {
    if (sheetId) markVisited(sheetId)
  }, [sheetId, markVisited])

  const current = useMemo(() => events.filter((e) => notFinished(e, now)), [events, now])
  const liveEvents = useMemo(() => current.filter((e) => isLive(e, now)), [current, now])
  // Eventos de hoy y mañana que todavía no empiezan: también se marcan en el mapa
  const soonEvents = useMemo(() => {
    const limit = new Date(now.getFullYear(), now.getMonth(), now.getDate() + 2)
    return current.filter((e) => !isLive(e, now) && e.start < limit)
  }, [current, now])

  // Tiempo y distancia desde el punto de partida hasta el lugar de la ficha abierta
  const walk = useMemo(() => {
    if (!campus || !sheetId || !originId || originId === sheetId) return null
    const r = aStar(campus.graph, originId, sheetId)
    return r && { m: Math.round(r.distance), min: Math.max(1, Math.round(r.distance / METROS_POR_MINUTO)) }
  }, [campus, sheetId, originId])

  if (error) return <p className="state error">No se pudieron cargar los datos: {error}</p>
  if (!campus) return <Splash ready={false} />

  const sheetPlace = campus.places.find((p) => p.id === sheetId)
  const goTo = (id) => {
    setDestId(id)
    setSheetId(null)
    setTab('mapa')
  }

  return (
    <>
      <Splash ready />
      {reminders.toast && (
        <div className="toast" role="status">
          <span>{reminders.toast.text}</span>
          <button className="btn small" onClick={reminders.dismiss}>Entendido</button>
        </div>
      )}

      <main className="app with-nav" key={tab}>
        {tab === 'mapa' && (
          <MapTab
            campus={campus}
            originId={originId}
            destId={destId}
            setOriginId={setOriginId}
            setDestId={setDestId}
            liveEvents={liveEvents}
            soonEvents={soonEvents}
            userName={profile.name.trim().split(/\s+/)[0]}
            sheetOpen={sheetId !== null}
            onOpenPlace={openPlace}
          />
        )}
        {tab === 'buscar' && <SearchTab places={campus.places} onOpenPlace={openPlace} />}
        {tab === 'eventos' && (
          <EventsTab
            events={current}
            now={now}
            placeName={placeName}
            reminderIds={reminders.ids}
            onToggleReminder={reminders.toggle}
            onGo={goTo}
            onOpenPlace={setSheetId}
          />
        )}
        {tab === 'perfil' && (
          <ProfileTab
            profile={profile}
            onSave={saveProfile}
            onClear={clearProfile}
            reminderEvents={events.filter((e) => reminders.ids.includes(e.id) && notFinished(e, now))}
            savedPlaces={campus.places.filter((p) => saved.includes(p.id))}
            visitedCount={visited.filter((id) => campus.places.some((p) => p.id === id)).length}
            placeName={placeName}
            onToggleReminder={reminders.toggle}
            onToggleSaved={toggleSaved}
            onOpenPlace={setSheetId}
          />
        )}
      </main>

      <nav className="bottom-nav" aria-label="Secciones">
        <div>
          {[['mapa', 'Mapa'], ['buscar', 'Buscar'], ['eventos', 'Eventos'], ['perfil', 'Perfil']].map(([id, label]) => (
            <button key={id} aria-current={tab === id ? 'page' : undefined} onClick={() => setTab(id)}>
              <Icon name={ICONOS[id]} />
              <span>{label}</span>
            </button>
          ))}
        </div>
      </nav>

      <Patroclo
        ctx={{ places: campus.places, graph: campus.graph, events: current, now, originId, userName: profile.name.trim().split(/\s+/)[0] }}
        onOpenPlace={setSheetId}
        onShowRoute={(o, d) => { setOriginId(o); setDestId(d); setTab('mapa') }}
        onDest={goTo}
        onGoTab={setTab}
      />

      {sheetPlace && (
        <PlaceSheet
          place={sheetPlace}
          area={sheet.area !== null ? sheetPlace.floors[sheet.area] ?? null : null}
          onShowBlock={() => openPlace(sheetPlace.id)}
          onShowArea={(i) => openPlace(sheetPlace.id, i)}
          events={current.filter((e) => e.placeId === sheetPlace.id)}
          now={now}
          walk={walk}
          isSaved={saved.includes(sheetPlace.id)}
          onToggleSaved={() => toggleSaved(sheetPlace.id)}
          onClose={() => setSheetId(null)}
          onOrigin={() => { setOriginId(sheetPlace.id); setSheetId(null); setTab('mapa') }}
          onDest={() => goTo(sheetPlace.id)}
        />
      )}
    </>
  )
}

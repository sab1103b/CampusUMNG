import { collection, getDocs, onSnapshot } from 'firebase/firestore'
import { db } from '../firebase'

const DURACION_POR_DEFECTO_MS = 2 * 60 * 60 * 1000 // si el evento no tiene hora de fin

const toEvents = (snap) =>
  snap.docs
    .map((d) => {
      const x = d.data()
      const start = x.startsAt?.toDate?.()
      const rawEnd = x.endsAt?.toDate?.()
      // Si la hora de fin falta o quedó antes del inicio, se usa la duración por defecto
      const end = rawEnd && start && rawEnd > start ? rawEnd : start ? new Date(start.getTime() + DURACION_POR_DEFECTO_MS) : null
      return {
        id: d.id,
        title: x.title ?? '',
        description: x.description ?? '',
        placeId: x.placeId ?? '',
        category: x.category ?? 'Eventos',
        image: x.image ?? '',
        start,
        end,
      }
    })
    .filter((e) => e.start)
    .sort((a, b) => a.start - b.start)

export async function loadEvents() {
  return toEvents(await getDocs(collection(db, 'events')))
}

// Escucha los eventos en tiempo real: cualquier cambio en el admin aparece solo, sin recargar la app.
// Devuelve la función para dejar de escuchar.
export function subscribeEvents(onChange, onError) {
  return onSnapshot(
    collection(db, 'events'),
    (snap) => onChange(toEvents(snap)),
    (err) => {
      console.error('[UMNG Path] no se pudieron leer los eventos:', err)
      onError?.(err)
    },
  )
}

export const isLive = (e, now) => e.start <= now && now <= e.end
export const notFinished = (e, now) => e.end >= now

export const fmtDate = (d) => d.toLocaleString('es-CO', { weekday: 'short', day: 'numeric', month: 'short', hour: 'numeric', minute: '2-digit' })

export const fmtDay = (d) => d.getDate()
export const fmtMonth = (d) => d.toLocaleString('es-CO', { month: 'short' }).replace('.', '')
export const fmtTime = (d) => d.toLocaleTimeString('es-CO', { hour: 'numeric', minute: '2-digit' })

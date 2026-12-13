import { useCallback, useEffect, useRef, useState } from 'react'

// Recordatorios locales: se guardan en el dispositivo (sin servidor).
// Mientras la app esté abierta avisan con un banner y, si el usuario dio permiso, con una notificación.
// En el APK (Capacitor) este archivo es el único que cambia para usar notificaciones nativas.

const KEY = 'umng-reminders'
const FIRED = 'umng-reminders-fired'
export const MINUTOS_ANTES = 15

const read = (k, def) => {
  try {
    return JSON.parse(localStorage.getItem(k)) ?? def
  } catch {
    return def
  }
}
const write = (k, v) => {
  try {
    localStorage.setItem(k, JSON.stringify(v))
  } catch {
    /* almacenamiento no disponible: se ignora */
  }
}

export function useReminders(events, placeName) {
  const [ids, setIds] = useState(() => read(KEY, []))
  const [toast, setToast] = useState(null)
  const nameRef = useRef(placeName)
  nameRef.current = placeName

  const toggle = useCallback(async (ev) => {
    setIds((cur) => {
      const next = cur.includes(ev.id) ? cur.filter((i) => i !== ev.id) : [...cur, ev.id]
      write(KEY, next)
      return next
    })
    if ('Notification' in window && Notification.permission === 'default') {
      try {
        await Notification.requestPermission()
      } catch {
        /* el usuario cerró el aviso */
      }
    }
  }, [])

  useEffect(() => {
    const check = () => {
      const fired = read(FIRED, [])
      const now = Date.now()
      for (const ev of events) {
        if (!ids.includes(ev.id) || fired.includes(ev.id)) continue
        const at = ev.start.getTime() - MINUTOS_ANTES * 60000
        if (now >= at && now < ev.end.getTime()) {
          write(FIRED, [...fired, ev.id])
          const mins = Math.max(0, Math.round((ev.start.getTime() - now) / 60000))
          const text = `${ev.title} · ${nameRef.current(ev.placeId)} · ${mins <= 0 ? 'empieza ahora' : `en ${mins} min`}`
          setToast({ id: ev.id, text })
          if ('Notification' in window && Notification.permission === 'granted') {
            try {
              new Notification('UMNG Path', { body: text })
            } catch {
              /* algunos navegadores móviles no permiten new Notification */
            }
          }
          break
        }
      }
    }
    check()
    const t = setInterval(check, 20000)
    return () => clearInterval(t)
  }, [events, ids])

  return { ids, toggle, toast, dismiss: () => setToast(null) }
}

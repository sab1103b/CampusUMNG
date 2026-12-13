import { useCallback, useState } from 'react'

// Lugares guardados y lugares consultados: solo en este dispositivo.
const read = (k) => {
  try {
    const v = JSON.parse(localStorage.getItem(k))
    return Array.isArray(v) ? v : []
  } catch {
    return []
  }
}
const write = (k, v) => {
  try {
    localStorage.setItem(k, JSON.stringify(v))
  } catch {
    /* almacenamiento no disponible */
  }
}

export function useSaved() {
  const [saved, setSaved] = useState(() => read('umng-saved'))
  const [visited, setVisited] = useState(() => read('umng-visited'))

  const toggleSaved = useCallback((id) => {
    setSaved((cur) => {
      const next = cur.includes(id) ? cur.filter((x) => x !== id) : [...cur, id]
      write('umng-saved', next)
      return next
    })
  }, [])

  const markVisited = useCallback((id) => {
    setVisited((cur) => {
      if (cur.includes(id)) return cur
      const next = [...cur, id]
      write('umng-visited', next)
      return next
    })
  }, [])

  return { saved, toggleSaved, visited, markVisited }
}

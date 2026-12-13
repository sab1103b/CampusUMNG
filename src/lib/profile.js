import { useState } from 'react'

// El perfil vive solo en el dispositivo (localStorage). Nada se envía a Firebase.
const KEY = 'umng-profile'
export const EMPTY_PROFILE = { name: '', program: '', semester: '', code: '', photo: '' }

function read() {
  try {
    return { ...EMPTY_PROFILE, ...JSON.parse(localStorage.getItem(KEY)) }
  } catch {
    return { ...EMPTY_PROFILE }
  }
}

export function useProfile() {
  const [profile, setProfile] = useState(read)

  /** Devuelve true si se pudo guardar en el dispositivo. */
  const save = (next) => {
    try {
      localStorage.setItem(KEY, JSON.stringify(next))
      setProfile(next)
      return true
    } catch {
      return false
    }
  }

  const clear = () => {
    try {
      localStorage.removeItem(KEY)
    } catch {
      /* nada que borrar */
    }
    setProfile({ ...EMPTY_PROFILE })
  }

  return { profile, save, clear }
}

/** Recorta la foto al centro en un cuadrado y la reduce, para que ocupe poco espacio. */
export function resizePhoto(file, size = 256) {
  return new Promise((resolve, reject) => {
    const url = URL.createObjectURL(file)
    const img = new Image()
    img.onload = () => {
      const s = Math.min(img.width, img.height)
      const canvas = document.createElement('canvas')
      canvas.width = canvas.height = size
      canvas.getContext('2d').drawImage(img, (img.width - s) / 2, (img.height - s) / 2, s, s, 0, 0, size, size)
      URL.revokeObjectURL(url)
      resolve(canvas.toDataURL('image/jpeg', 0.82))
    }
    img.onerror = () => {
      URL.revokeObjectURL(url)
      reject(new Error('No se pudo leer esa imagen. Prueba con una foto JPG o PNG.'))
    }
    img.src = url
  })
}

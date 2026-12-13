// Reduce una imagen y la devuelve como texto (data URL JPEG) para guardarla en Firestore sin necesitar Storage.
export function fileToDataUrl(file, max = 900, limit = 380000) {
  return new Promise((resolve, reject) => {
    const url = URL.createObjectURL(file)
    const img = new Image()
    img.onload = () => {
      const k = Math.min(1, max / Math.max(img.width, img.height))
      const c = document.createElement('canvas')
      c.width = Math.max(1, Math.round(img.width * k))
      c.height = Math.max(1, Math.round(img.height * k))
      const ctx = c.getContext('2d')
      ctx.fillStyle = '#fff'
      ctx.fillRect(0, 0, c.width, c.height)
      ctx.drawImage(img, 0, 0, c.width, c.height)
      URL.revokeObjectURL(url)
      for (const q of [0.8, 0.65, 0.5, 0.4]) {
        const out = c.toDataURL('image/jpeg', q)
        if (out.length < limit) return resolve(out) // Firestore admite ~1 MB por documento
      }
      reject(new Error('La imagen es demasiado pesada. Prueba con una más pequeña.'))
    }
    img.onerror = () => { URL.revokeObjectURL(url); reject(new Error('No se pudo leer la imagen.')) }
    img.src = url
  })
}

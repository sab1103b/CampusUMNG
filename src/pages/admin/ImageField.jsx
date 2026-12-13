import { useState } from 'react'
import { fileToDataUrl } from '../../lib/image'

export default function ImageField({ label, hint, value, onChange, max = 900, limit }) {
  const [err, setErr] = useState('')
  const pick = async (e) => {
    const f = e.target.files?.[0]
    e.target.value = ''
    if (!f) return
    setErr('')
    try { onChange(await fileToDataUrl(f, max, limit)) } catch (x) { setErr(x.message) }
  }
  return (
    <fieldset className="imgfield">
      <legend>{label}</legend>
      {value ? (
        <div className="imgfield-prev">
          <img src={value} alt="Vista previa" />
          <button type="button" className="btn small" onClick={() => onChange('')}>Quitar imagen</button>
        </div>
      ) : (
        <p className="muted">{hint || 'Aún no hay imagen.'}</p>
      )}
      <label className="btn small filebtn">
        {value ? 'Cambiar imagen' : 'Subir imagen'}
        <input type="file" accept="image/*" onChange={pick} className="sr" />
      </label>
      {err && <p className="msg error">{err}</p>}
    </fieldset>
  )
}

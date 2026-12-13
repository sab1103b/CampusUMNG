import { useEffect, useState } from 'react'

// Pantalla de bienvenida animada. Se muestra una vez por visita (~2 s) y se puede tocar para saltarla.
export default function Splash({ ready }) {
  const [phase, setPhase] = useState('in') // in -> out -> gone
  useEffect(() => {
    if (!ready) return
    const t1 = setTimeout(() => setPhase('out'), 1900)
    const t2 = setTimeout(() => setPhase('gone'), 2500)
    return () => { clearTimeout(t1); clearTimeout(t2) }
  }, [ready])
  if (phase === 'gone') return null
  return (
    <div className={`splash ${phase}`} onClick={() => ready && setPhase('out')} role="presentation">
      <div className="splash-glow" />
      <svg className="splash-route" viewBox="0 0 300 160" aria-hidden="true">
        <path className="sr-casing" d="M30 120 C 80 120, 90 50, 150 60 S 230 120, 270 40" />
        <path className="sr-line" d="M30 120 C 80 120, 90 50, 150 60 S 230 120, 270 40" />
        <circle className="sr-a" cx="30" cy="120" r="9" />
        <circle className="sr-b" cx="270" cy="40" r="9" />
      </svg>
      <div className="splash-mark">
        <svg viewBox="0 0 32 32" width="44" height="44" aria-hidden="true">
          <path d="M16 26s7-6 7-11a7 7 0 1 0-14 0c0 5 7 11 7 11z" fill="none" stroke="currentColor" strokeWidth="2.2" />
          <circle cx="16" cy="15" r="2.6" fill="currentColor" />
        </svg>
      </div>
      <h1 className="splash-title">UMNG <span>Path</span></h1>
      <p className="splash-sub">Encuentra tu camino en el campus</p>
      <div className="splash-bar"><i /></div>
    </div>
  )
}

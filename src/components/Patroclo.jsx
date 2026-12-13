import { useEffect, useRef, useState } from 'react'
import { answer, SUGERENCIAS } from '../lib/patroclo'
import Icon from './Icon'

// Si pones la imagen de Patroclo en public/patroclo.png, se usa sola; si no, queda el patito.
function Avatar({ size = 56 }) {
  const [broken, setBroken] = useState(false)
  return (
    <span className="pat-avatar" style={{ width: size, height: size, fontSize: size * 0.52 }} aria-hidden="true">
      {broken ? '🦆' : <img src="/patroclo.png" alt="" onError={() => setBroken(true)} />}
    </span>
  )
}

export default function Patroclo({ ctx, onOpenPlace, onShowRoute, onDest, onGoTab }) {
  const [open, setOpen] = useState(false)
  const [text, setText] = useState('')
  const [msgs, setMsgs] = useState([
    { from: 'bot', text: '¡Hola! Soy Patroclo, tu guía del campus. Pregúntame por un lugar, por los eventos o cómo llegar de un sitio a otro.', actions: [] },
  ])
  const logRef = useRef(null)
  const inputRef = useRef(null)

  useEffect(() => {
    if (open) {
      inputRef.current?.focus()
      const onKey = (e) => e.key === 'Escape' && setOpen(false)
      window.addEventListener('keydown', onKey)
      return () => window.removeEventListener('keydown', onKey)
    }
  }, [open])

  useEffect(() => {
    logRef.current?.scrollTo({ top: logRef.current.scrollHeight })
  }, [msgs, open])

  const send = (q) => {
    const question = q.trim()
    if (!question) return
    const r = answer(question, ctx)
    setMsgs((m) => [...m, { from: 'me', text: question }, { from: 'bot', ...r }])
    setText('')
  }

  const run = (a) => {
    setOpen(false)
    if (a.type === 'place') onOpenPlace(a.id)
    else if (a.type === 'route') onShowRoute(a.origin, a.dest)
    else if (a.type === 'dest') onDest(a.id)
    else if (a.type === 'tab') onGoTab(a.tab)
  }

  return (
    <>
      <button className="pat-fab" onClick={() => setOpen(true)} aria-label="Hablar con Patroclo, el asistente del campus">
        <Avatar size={56} />
      </button>

      {open && (
        <div className="backdrop" onClick={() => setOpen(false)}>
          <section className="sheet chat" role="dialog" aria-modal="true" aria-label="Chat con Patroclo" onClick={(e) => e.stopPropagation()}>
            <header className="chat-head">
              <Avatar size={44} />
              <div>
                <h2>Patroclo</h2>
                <p className="muted">Tu guía del campus</p>
              </div>
              <button className="icon-btn" onClick={() => setOpen(false)} aria-label="Cerrar el chat"><Icon name="close" size={20} /></button>
            </header>

            <div className="chat-log" ref={logRef} role="log" aria-live="polite">
              {msgs.map((m, i) => (
                <div key={i} className={m.from === 'me' ? 'bubble me' : 'bubble bot'}>
                  <p>{m.text}</p>
                  {m.actions?.length > 0 && (
                    <div className="acts">
                      {m.actions.map((a, j) => <button key={j} className="act" onClick={() => run(a)}>{a.label}</button>)}
                    </div>
                  )}
                </div>
              ))}
            </div>

            <div className="chips scroll" role="group" aria-label="Preguntas sugeridas">
              {SUGERENCIAS.map((s) => <button key={s} className="chip" onClick={() => send(s)}>{s}</button>)}
            </div>

            <form className="chat-input" onSubmit={(e) => { e.preventDefault(); send(text) }}>
              <input ref={inputRef} value={text} onChange={(e) => setText(e.target.value)} placeholder="Pregúntale a Patroclo…" aria-label="Escribe tu pregunta" />
              <button className="btn primary">Enviar</button>
            </form>
          </section>
        </div>
      )}
    </>
  )
}

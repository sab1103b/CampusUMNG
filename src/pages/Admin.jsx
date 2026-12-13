import { useEffect, useState } from 'react'
import { onAuthStateChanged, signInWithEmailAndPassword, signOut } from 'firebase/auth'
import { auth } from '../firebase'
import Icon from '../components/Icon'
import PlacesAdmin from './admin/PlacesAdmin'
import EventsAdmin from './admin/EventsAdmin'
import RoutesAdmin from './admin/RoutesAdmin'

function Login() {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const submit = async (e) => {
    e.preventDefault()
    setBusy(true)
    setError('')
    try {
      await signInWithEmailAndPassword(auth, email.trim(), password)
    } catch (err) {
      const wrong = ['auth/invalid-credential', 'auth/wrong-password', 'auth/user-not-found', 'auth/invalid-email']
      setError(wrong.includes(err.code) ? 'Correo o contraseña incorrectos.' : `No se pudo iniciar sesión (${err.code}).`)
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="app narrow">
      <div className="brand"><span className="brand-mark"><Icon name="pin" size={18} /></span>UMNG Path</div>
      <h1>Administrador</h1>
      <p className="muted">Inicia sesión para editar lugares y eventos.</p>
      <form className="form" onSubmit={submit}>
        <label>
          Correo
          <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} autoComplete="username" required />
        </label>
        <label>
          Contraseña
          <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} autoComplete="current-password" required />
        </label>
        {error && <p className="msg error">{error}</p>}
        <button className="btn primary" disabled={busy}>{busy ? 'Entrando…' : 'Entrar'}</button>
      </form>
      <p><a href="#/">Volver al mapa</a></p>
    </main>
  )
}

export default function Admin() {
  const [user, setUser] = useState(undefined) // undefined = cargando, null = sin sesión
  const [tab, setTab] = useState('lugares')

  useEffect(() => onAuthStateChanged(auth, setUser), [])

  if (user === undefined) return <p className="state">Cargando…</p>
  if (user === null) return <Login />

  return (
    <main className="app wide">
      <header className="admin-head">
        <div>
          <div className="brand"><span className="brand-mark"><Icon name="pin" size={18} /></span>UMNG Path</div>
          <h1>Panel de administrador</h1>
          <p className="muted">{user.email}</p>
        </div>
        <div className="row">
          <a className="btn" href="#/">Ver app</a>
          <button className="btn" onClick={() => signOut(auth)}>Cerrar sesión</button>
        </div>
      </header>

      <nav className="tabs" role="tablist">
        <button role="tab" aria-selected={tab === 'lugares'} onClick={() => setTab('lugares')}>Lugares</button>
        <button role="tab" aria-selected={tab === 'rutas'} onClick={() => setTab('rutas')}>Rutas</button>
        <button role="tab" aria-selected={tab === 'eventos'} onClick={() => setTab('eventos')}>Eventos</button>
      </nav>

      {tab === 'lugares' ? <PlacesAdmin /> : tab === 'rutas' ? <RoutesAdmin /> : <EventsAdmin />}
    </main>
  )
}

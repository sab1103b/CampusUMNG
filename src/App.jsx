import { useEffect, useState } from 'react'
import UserApp from './pages/UserApp'
import Admin from './pages/Admin'

export default function App() {
  const [hash, setHash] = useState(window.location.hash)
  useEffect(() => {
    const onHash = () => setHash(window.location.hash)
    window.addEventListener('hashchange', onHash)
    return () => window.removeEventListener('hashchange', onHash)
  }, [])
  return hash.startsWith('#/admin') ? <Admin /> : <UserApp />
}

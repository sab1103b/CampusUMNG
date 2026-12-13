// Patroclo: asistente por reglas (sin IA ni servidor). Responde con los datos que ya carga la app:
// lugares, pisos, eventos y rutas. Siempre devuelve { text, actions }.
import { norm } from './text.js'
import { aStar, distancesFrom } from './astar.js'

const METROS_POR_MINUTO = 80

const STOP = new Set(('de del la el los las un una unos unas donde queda quedan esta estan hay que en para como llego llegar ir voy quiero necesito busco ' +
  'cual cuales es se puedo encontrar al y a mi me por favor hola estoy con lo le ruta camino cerca algun alguna hacia desde quien cuando tengo tiene ' +
  'sobre info informacion dime dame muestrame mostrar saber nos hay hoy').split(' '))

const CATEGORY_WORDS = [
  ['Baños', /\b(bano|banos|sanitario|sanitarios|wc)\b/],
  ['Comida', /\b(comer|comida|almuerzo|almorzar|desayuno|restaurante|restaurantes|cafeteria|cafe)\b/],
  ['Parqueo', /\b(parqueadero|parqueo|estacionamiento|parquear|carro|moto)\b/],
  ['Salud', /\b(enfermeria|salud|medico|doctor|primeros auxilios)\b/],
  ['Deporte', /\b(deporte|deportes|cancha|canchas|gimnasio|gym)\b/],
]

const clean = (s) => norm(s).replace(/[^a-z0-9\s]/g, ' ').replace(/\s+/g, ' ').trim()
const mins = (m) => Math.max(1, Math.round(m / METROS_POR_MINUTO))
const sameDay = (a, b) => a.toDateString() === b.toDateString()
const time = (d) => d.toLocaleTimeString('es-CO', { hour: 'numeric', minute: '2-digit' })

/** Lugares nombrados en la pregunta, en el orden en que aparecen. */
function mentioned(places, nq) {
  const found = []
  for (const p of places) {
    const full = clean(p.name)
    const short = full.replace(/^(el|la|los|las)\s+/, '')
    for (const n of new Set([full, short])) {
      if (!n) continue
      const m = new RegExp(`(^|\\s)${n}(?=\\s|$)`).exec(nq)
      if (m) {
        found.push({ place: p, index: m.index + m[1].length, len: n.length })
        break
      }
    }
  }
  found.sort((a, b) => b.len - a.len)
  const kept = []
  for (const f of found) if (!kept.some((k) => f.index >= k.index && f.index < k.index + k.len)) kept.push(f)
  return kept.sort((a, b) => a.index - b.index)
}

const placeAction = (p, extra = '') => ({ type: 'place', id: p.id, label: extra ? `${p.name} · ${extra}` : p.name })

function routeAnswer(ctx, from, to) {
  const r = aStar(ctx.graph, from.id, to.id)
  if (!r) return { text: `No encuentro un camino conectado entre ${from.name} y ${to.name}. Avísale al administrador para que revise las conexiones.`, actions: [] }
  const names = Object.fromEntries(ctx.places.map((p) => [p.id, p.name]))
  return {
    text: `De ${from.name} a ${to.name} son ${mins(r.distance)} min caminando (${Math.round(r.distance)} m).\nVas por: ${r.path.filter((id) => names[id]).map((id) => names[id]).join(' → ')}.`,
    actions: [{ type: 'route', origin: from.id, dest: to.id, label: 'Ver en el mapa' }],
  }
}

function eventsAnswer(ctx, only) {
  const names = Object.fromEntries(ctx.places.map((p) => [p.id, p.name]))
  const list = ctx.events.filter((e) => e.end >= ctx.now && (!only || e.placeId === only.id)).sort((a, b) => a.start - b.start)
  if (list.length === 0) return { text: only ? `No hay eventos programados en ${only.name} por ahora.` : 'No hay eventos programados por ahora.', actions: [] }
  const when = (e) => {
    if (e.start <= ctx.now) return 'Ahora'
    if (sameDay(e.start, ctx.now)) return `Hoy ${time(e.start)}`
    const t = new Date(ctx.now.getFullYear(), ctx.now.getMonth(), ctx.now.getDate() + 1)
    if (sameDay(e.start, t)) return `Mañana ${time(e.start)}`
    return `${e.start.toLocaleDateString('es-CO', { day: 'numeric', month: 'short' })} ${time(e.start)}`
  }
  const top = list.slice(0, 4)
  return {
    text: top.map((e) => `${when(e)} — ${e.title} (${names[e.placeId] ?? e.placeId})`).join('\n'),
    actions: [{ type: 'tab', tab: 'eventos', label: 'Ver todos los eventos' }],
  }
}

function placeInfoAnswer(ctx, p) {
  const lines = [`${p.name}: ${p.description || 'todavía no tiene descripción.'}`]
  for (const f of p.floors) lines.push(`${f.floor}: ${f.info}`)
  const here = ctx.events.filter((e) => e.placeId === p.id && e.end >= ctx.now)
  if (here.length) lines.push(`Evento: ${here[0].title}`)
  const actions = [{ type: 'place', id: p.id, label: 'Ver la ficha' }]
  if (ctx.originId && ctx.originId !== p.id) {
    const from = ctx.places.find((x) => x.id === ctx.originId)
    if (from) actions.push({ type: 'route', origin: from.id, dest: p.id, label: `Cómo llegar desde ${from.name}` })
  } else {
    actions.push({ type: 'dest', id: p.id, label: 'Marcar como destino' })
  }
  return { text: lines.join('\n'), actions }
}

function categoryAnswer(ctx, cat) {
  let list = ctx.places.filter((p) => p.allTags.includes(cat))
  if (list.length === 0) return { text: `Todavía no hay lugares de ${cat} cargados.`, actions: [] }
  let dist = null
  if (ctx.originId) dist = distancesFrom(ctx.graph, ctx.originId)
  list = list
    .map((p) => ({ p, m: dist?.[p.id] }))
    .sort((a, b) => (a.m ?? 1e9) - (b.m ?? 1e9) || a.p.name.localeCompare(b.p.name))
    .slice(0, 4)
  return {
    text: dist ? `Lo más cercano en ${cat}, contando desde donde estás:` : `Estos son los lugares de ${cat}:`,
    actions: list.map(({ p, m }) => placeAction(p, m !== undefined ? `${Math.round(m)} m` : '')),
  }
}

function searchAnswer(ctx, nq) {
  const tokens = nq.split(' ').filter((t) => t.length >= 3 && !STOP.has(t))
  if (tokens.length === 0) return null
  const scored = ctx.places
    .map((p) => {
      const hay = clean([p.name, p.tags.join(' '), p.description, ...p.floors.map((f) => `${f.floor} ${f.info}`)].join(' '))
      const score = tokens.filter((t) => hay.includes(t) || (t.length > 4 && hay.includes(t.replace(/(es|s)$/, '')))).length
      return { p, score }
    })
    .filter((x) => x.score > 0)
    .sort((a, b) => b.score - a.score || a.p.name.localeCompare(b.p.name))
  if (scored.length === 0) return null
  const best = scored[0].score
  scored.splice(0, scored.length, ...scored.filter((x) => x.score === best).slice(0, 3))
  return { text: 'Encontré esto:', actions: scored.map(({ p }) => placeAction(p)) }
}

export const SUGERENCIAS = ['¿Qué eventos hay hoy?', '¿Dónde hay baños?', '¿Dónde puedo comer?', '¿Dónde queda el parqueadero?']

export function answer(question, ctx) {
  const q = question.trim()
  const nq = clean(q)
  if (!nq) return { text: 'Escríbeme tu pregunta o elige una de las sugerencias.', actions: [] }

  if (/^(hola|holi|buenas|buenos dias|buenas tardes|buenas noches|hey|ey)\b/.test(nq) && nq.split(' ').length <= 3)
    return { text: `¡Hola${ctx.userName ? `, ${ctx.userName}` : ''}! Soy Patroclo. Pregúntame por un lugar, por los eventos o cómo llegar de un sitio a otro.`, actions: [] }
  if (/\b(gracias|grax|listo gracias)\b/.test(nq)) return { text: '¡Con gusto! Aquí estoy si necesitas algo más.', actions: [] }

  const places = mentioned(ctx.places, nq)

  if (/\b(evento|eventos|actividad|actividades|agenda|programacion|pasando)\b/.test(nq) || /\bque pasa\b/.test(nq))
    return eventsAnswer(ctx, places[0]?.place)

  const wantsRoute = /\b(llego|llegar|ir|voy|vamos|ruta|camino|caminar|llevame|desde)\b/.test(nq)

  if (places.length >= 2) {
    let [a, b] = [places[0], places[1]]
    const d = nq.indexOf('desde')
    if (d !== -1) {
      const after = places.find((x) => x.index > d)
      const other = places.find((x) => x !== after)
      if (after && other) [a, b] = [after, other]
    }
    return routeAnswer(ctx, a.place, b.place)
  }

  if (places.length === 1) {
    const p = places[0].place
    if (wantsRoute) {
      const from = ctx.places.find((x) => x.id === ctx.originId)
      if (from && from.id !== p.id) return routeAnswer(ctx, from, p)
      return {
        text: `Para guiarte a ${p.name} necesito saber dónde estás. Elige tu punto de partida en el mapa, o pregúntame «cómo llego de … a ${p.name}».`,
        actions: [{ type: 'dest', id: p.id, label: `Ir al mapa con ${p.name} de destino` }],
      }
    }
    return placeInfoAnswer(ctx, p)
  }

  for (const [cat, re] of CATEGORY_WORDS) if (re.test(nq)) return categoryAnswer(ctx, cat)

  const found = searchAnswer(ctx, nq)
  if (found) return found

  return { text: 'No encontré eso todavía. Prueba preguntándome por un lugar (por ejemplo «¿qué hay en el Bloque E?»), por los eventos de hoy o cómo llegar de un sitio a otro.', actions: [] }
}

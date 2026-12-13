import { aStar } from './astar.js'

// Cuadrícula pequeña con dos caminos de A a D: por B (corto) y por C (largo)
const graph = {
  nodes: { A: { x: 0, y: 0 }, B: { x: 100, y: 0 }, C: { x: 0, y: 100 }, D: { x: 100, y: 100 } },
  edges: [
    { a: 'A', b: 'B', dist: 50 },
    { a: 'B', b: 'D', dist: 50 },
    { a: 'A', b: 'C', dist: 80 },
    { a: 'C', b: 'D', dist: 80 },
  ],
}

const r = aStar(graph, 'A', 'D')
console.assert(r && r.path.join('') === 'ABD', 'debería elegir A-B-D')
console.assert(r.distance === 100, 'distancia 100 m')

const noPath = aStar({ nodes: { X: { x: 0, y: 0 }, Y: { x: 5, y: 5 } }, edges: [] }, 'X', 'Y')
console.assert(noPath === null, 'sin camino => null')

console.log('A* OK ->', r.path.join(' → '), r.distance + ' m')

// "noPasar": B se puede visitar pero no usar como paso intermedio
const g2 = { ...graph, noPasar: ['B'] }
const r2 = aStar(g2, 'A', 'D')
console.assert(r2 && r2.path.join('') === 'ACD', 'con B bloqueado debería ir A-C-D')
console.assert(aStar(g2, 'A', 'B').path.join('') === 'AB', 'B sigue siendo destino válido')
console.log('noPasar OK ->', r2.path.join(' → '))

import { distancesFrom } from './astar.js'
const d = distancesFrom(graph, 'A')
console.assert(d.D === 100 && d.B === 50 && d.C === 80, 'distancias desde A')
const d2 = distancesFrom({ ...graph, noPasar: ['B'] }, 'A')
console.assert(d2.B === 50 && d2.D === 160, 'B alcanzable pero no atravesable')
console.log('distancesFrom OK')

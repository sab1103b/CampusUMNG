// Categorías del deck: emoji y tono pastel. "Otro" se muestra como "Más".
export const CAT = {
  Salud: { emoji: '🏥', bg: '#FCE4E6', dot: '#C0392B', label: 'Salud' },
  'Académico': { emoji: '📖', bg: '#E1F0F5', dot: '#2E8FA3', label: 'Académico' },
  Eventos: { emoji: '🎉', bg: '#FBEBD3', dot: '#D9A52B', label: 'Eventos' },
  Deporte: { emoji: '⚽', bg: '#E6EFE0', dot: '#5E8F4B', label: 'Deporte' },
  Comida: { emoji: '🍽️', bg: '#ECEAF8', dot: '#7C6FD0', label: 'Comida' },
  Parqueo: { emoji: '🅿️', bg: '#E4EEF9', dot: '#3E7CC0', label: 'Parqueo' },
  'Baños': { emoji: '🚻', bg: '#F8E6EF', dot: '#C0508A', label: 'Baños' },
  Otro: { emoji: '➕', bg: '#ECECEF', dot: '#8A8FA0', label: 'Más' },
}

export const catInfo = (cat) => CAT[cat] ?? CAT.Otro
export const catStyle = (cat) => ({ '--cat-bg': catInfo(cat).bg, '--cat-dot': catInfo(cat).dot })

// Texto de las etiquetas de un lugar, para buscar (ej. "Salud Baños")
export const tagsLabel = (p) => (p.tags ?? []).map((t) => catInfo(t).label).join(' ')

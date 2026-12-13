/** Minúsculas y sin tildes, para que "quimica" encuentre "Química". */
export const norm = (s) =>
  String(s ?? '')
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')

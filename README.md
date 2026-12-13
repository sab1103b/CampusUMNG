# UMNG Path

App web/Android del campus Villa Académica con rutas calculadas por A*.

## Primeros pasos
1. Instala Node.js (LTS) si no lo tienes.
2. En esta carpeta: `npm install`
3. Copia `.env.example` a `.env` y llena los datos de Firebase (proyecto `umng-path`).
4. Pon la imagen de tu mapa en `public/mapa.png`.
5. `npm run dev` y abre la dirección que aparece (también sirve desde el celular en la misma red Wi-Fi).

## Probar el algoritmo solo
`npm test`

## Reglas de Firestore
El archivo `firestore.rules` tiene lectura pública y escritura solo con login. Publícalas desde Firebase Console → Firestore → Reglas.

## Pendiente
- Panel de administrador (`/#/admin`): login, lugares, eventos y conexiones.
- Pantallas de Eventos y Buscar.
- Empaquetar como APK con Capacitor.

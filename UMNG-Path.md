# Campus Conecta · Integración de UMNG Path

Actualización para `sab1103b/CampusUMNG`, rama `Fabian-experimental`, a partir de `7dae84b`. Proyecto Unity 6000.3.12f1.

## Instalación con GitHub Desktop

1. Cierra Unity. Abre el repositorio en GitHub Desktop, elige `Fabian-experimental` y guarda cualquier edición propia que hayas hecho desde la última subida.
2. Descomprime el ZIP en una carpeta temporal. Copia su contenido a la raíz del repositorio, donde ya existe `campus`. Combina carpetas y reemplaza los archivos de esta actualización. Comprueba que tienes `campus/Assets` y `campus/Packages` al mismo nivel. Evita crear una carpeta `campus/campus`.
3. Abre el proyecto `campus` con Unity Hub y deja que Package Manager descargue Unity Mobile Notifications 2.5.0. Necesita conexión para la primera descarga. Si actualizaste otras dependencias desde el commit de referencia, conserva las versiones que agregaste al combinar los dos JSON de Packages.
4. Abre `Assets/Scenes/Cambios-Fabian.unity` para trabajar en tu escena. `Copia-Santiago.unity` sigue habilitada para compilación. Ambas utilizan la interfaz compartida. Esta entrega deja intactas las escenas y la base SQLite.
5. Con la compilación terminada, selecciona **Campus → Verificar UMNG Path**. La prueba usa datos temporales en memoria. Comprueba el mensaje final de la consola. Luego ejecuta Play.
6. Revisa los cambios en GitHub Desktop, haz **Commit to Fabian-experimental** y **Push origin**. El ZIP sólo contiene la actualización, no hace falta incluirlo en el repositorio.

## Qué probar

| Acción | Resultado esperado |
|---|---|
| Seleccionar sede y perspectiva | Un toque por selector. La ruta permanece al alternar 3D y simplificada. |
| Calle 100 → Mi ubicación | Con señal válida dentro del predio aparece el punto ajustado a un camino. Fuera del predio se ofrece selección manual. |
| Calle 100 → Origen → Destino | Se muestran distancia y tiempo estimados. Se puede invertir el viaje o reiniciarlo. |
| Lugares → Categorías → ficha | Información de la sede, ubicación, guardados, servicios y próximos eventos vinculados. También se puede elegir un origen manual en Cajicá. |
| Lugares → Cerca de ti | Hasta ocho opciones ordenadas por recorrido. Si Cajicá usa el punto de entrada, se indica como referencia. |
| Patroclo | Prueba «¿Qué eventos hay hoy?», «¿Dónde puedo comer?» en Cajicá o «¿Cómo llego de biblioteca a canchas?» en Calle 100. Funciona con reglas y datos del proyecto. |
| Mi perfil | Edita nombre, programa, semestre y código opcional. Elige una foto desde el selector de Android o el Editor. Cierra y vuelve a abrir para verificar la persistencia. |
| Administración → Gestión de lugares → Mapas y eventos | Cambia la sede, crea un evento de prueba vinculado a un lugar y edítalo. Prueba agregar o editar un lugar en Calle 100 y elegir la entrada sobre el plano. |
| Eventos → aviso | Prueba un evento que empiece en 17 minutos. Activa el recordatorio, acepta el permiso en Android y comprueba la notificación unos dos minutos después. Prueba también cancelar, reprogramar y denegar el permiso. |
| Administración → Calle 100 → conexiones | Toca dos puntos para añadir o cerrar un tramo. Los cambios que aíslan un punto se rechazan. Restablecer devuelve las conexiones originales. |

La agenda usa la hora de Bogotá. Los avisos del sistema dependen del permiso y de la programación de Android. Sin permiso, la app informa mientras está abierta. El indicador de Eventos cuenta las actividades de hoy que aún no han terminado. Las etiquetas verdes de Calle 100 señalan lugares con actividad hoy.

## Datos y límites

- Calle 100 arranca con Biblioteca, Canchas, Parqueadero y Edificio principal. Los nombres de oficinas, pisos y horarios adicionales se completan desde administración. No se asignaron aulas ni horarios sin datos. Se mantuvo la base local de Cajicá.
- La ubicación de Calle 100 se ajusta a la red existente de 66 puntos. Usa el contorno del predio de OpenStreetMap y la calibración aproximada del plano. El GPS requiere una lectura válida, precisión declarada de hasta 35 m y distancia máxima de 28 m al camino. El punto gráfico indica el ajuste a la red. No permite identificar el piso de una persona. Verifica las rutas en el predio antes de usarlas como guía definitiva.
- En el Editor puedes probar la simulación del componente UbicacionController cerca de 4.68306, -74.04194. La simulación se limita al Editor. Los tiempos se estiman a velocidad peatonal.
- El historial registra fichas abiertas o rutas elegidas. No almacena un historial de coordenadas. El perfil, la foto reducida, los favoritos y los avisos permanecen en el archivo local de la aplicación. La opción de borrado del perfil conserva el catálogo administrativo.
- El menú de administración utiliza la sesión del proyecto. La agenda arranca vacía. La versión local guarda los cambios en el dispositivo donde se realizan. Al desinstalar la app pueden perderse los datos locales.
- Se reutilizan las funciones de UMNG Path en Unity. El cliente web, el inicio de sesión web y la base Firestore externa quedan separados. No se necesita un token de GitHub para ejecutar la aplicación.

## Publicación y sincronización

El servidor anterior de archivos se integró con FastAPI. El comando de la carpeta `Herramientas/Agenda` ahora inicia el mismo servicio. Sigue los [pasos de conexión y pruebas del README](README.md#5-compartir-los-datos-sin-dominio). Para configurar la dirección en un teléfono abre **Administración → Gestión de lugares → Mapas y eventos → Sincronización y estadísticas → Configurar conexión**.

Los lugares, servicios, caminos, nodos y modelos de Cajicá se publican juntos. La otra publicación agrupa el catálogo de Calle 100, sus cambios de caminos y los eventos de ambas sedes. Los permisos de administrador de la aplicación siguen siendo locales. El servidor exige una clave aparte para publicar o consultar el ranking. El catálogo compartido es público.

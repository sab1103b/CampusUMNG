# Campus Conecta

Campus Conecta ayuda a estudiantes, docentes y visitantes de la Universidad Militar Nueva Granada a encontrar edificios y servicios y a planear recorridos a pie en **Cajicá y Calle 100**. Desde el mapa se puede cambiar de sede o alternar entre la vista 3D y el plano simplificado con un toque por selector.

**Para probar el mapa en un PC**, abre la carpeta `campus` en Unity **6000.3.12f1**, carga `Assets/Scenes/Cambios-Fabian.unity` y pulsa **Play**. El modo usuario funciona sin iniciar sesión. Para esta prueba puedes dejar apagado el servidor. Algunos recursos de mapas y la primera descarga de paquetes requieren internet.

[Funciones](#funciones-implementadas) · [Instalación](#1-preparar-el-proyecto-en-windows) · [Unity](#2-ejecutar-en-unity) · [Eventos](#3-probar-eventos-sin-servidor) · [Android](#4-ejecutar-en-android) · [Sincronización sin dominio](#5-compartir-los-datos-sin-dominio) · [Pruebas](#estado-de-las-pruebas) · [Ayuda](#solución-de-problemas)

## Funciones implementadas

La rama `Fabian-experimental` reúne el mapa multisede, las herramientas de UMNG Path y la sincronización opcional. Para explorar el campus basta con el modo usuario. Las ediciones requieren una cuenta de administrador en el dispositivo. Publicar cambios o leer estadísticas centrales requiere además la clave del servidor.

[Mapa y rutas](#mapa-y-rutas) · [Lugares y Patroclo](#lugares-y-patroclo) · [Agenda y perfil](#agenda-y-perfil) · [Administración](#administración) · [Datos compartidos](#datos-compartidos) · [Código fuente](#código-fuente)

### Mapa y rutas

| Función | Cómo usarla | Cómo funciona |
| --- | --- | --- |
| Cambio de sede | Pulsa **Cajicá** o **Calle 100**. | Cambia los caminos, los lugares y la agenda disponibles. Cada sede conserva su propio recorrido. |
| Vista 3D y plano | Pulsa **3D** o **Simplificada**. | La vista cambia sin borrar la ruta. Cambiar de sede y de vista requiere como máximo dos toques. |
| Edificios y vías | Abre **3D** en la sede elegida. | El mapa utiliza las capas de edificios y vías de Mapbox. En Calle 100 también se genera una malla local a partir de geometría de OpenStreetMap mientras faltan edificios 3D en línea. Las alturas son aproximadas. |
| Controles del mapa | Arrastra con un dedo y pellizca con dos. En el PC, arrastra con el botón izquierdo y usa la rueda. | **Encuadrar** permite recuperar la vista general o ajustar el plano al recorrido. |
| GPS en Cajicá | Activa la ubicación y pulsa **Mi ubicación**. | El marcador usa la lectura del teléfono. Si la app usa la entrada principal por falta de señal, permisos o por estar fuera del campus, la identifica como origen aproximado. |
| GPS en Calle 100 | Dentro de la sede, pulsa **Mi ubicación**. | Comprueba que la lectura sea reciente, esté dentro del predio y tenga una precisión declarada de 35 m o mejor. Ajusta el punto a un camino situado a 28 m o menos. Si falla una condición, ofrece elegir el origen manualmente. |
| Ruta desde otro lugar | En una ficha, pulsa **Usar como origen** y elige el destino. En Calle 100 también puedes tocar puntos del plano. | Permite preparar un recorrido sin estar en la sede. En Calle 100, **Invertir ruta** intercambia los extremos y **Reiniciar** limpia la selección. |
| Cálculo del recorrido | Selecciona un destino y pulsa **Cómo llegar**. | Cajicá usa Dijkstra y Calle 100 usa A* para elegir caminos según su longitud. Con GPS activo, la ruta se actualiza al cambiar la posición. Si Cajicá muestra una línea directa por falta de conexión entre caminos, esa línea no garantiza un paso transitable. |
| Clima de Cajicá | Consulta el indicador del encabezado. | Obtiene la temperatura y la descripción de OpenWeatherMap para las coordenadas configuradas de Cajicá. Si la consulta falla, muestra `--°C` y vuelve a intentarlo. |

### Lugares y Patroclo

| Función | Cómo usarla | Cómo funciona |
| --- | --- | --- |
| Directorio y buscador | Abre **Lugares**, escribe un nombre, servicio o piso y pulsa **Buscar**. | Compara la consulta con el catálogo de la sede. Ignora diferencias de mayúsculas y tildes y reconoce sinónimos. En **Categorías** puedes reducir la lista. |
| Fichas de lugares | Toca un resultado o una etiqueta de Calle 100. | Muestra la información disponible sobre horarios, pisos, servicios y eventos. En Cajicá puedes elegir un servicio interior y obtener una ruta hasta el edificio. El GPS no distingue pisos. |
| Recomendaciones | Entra en **Lugares → Cerca de ti**. | Ordena hasta ocho destinos por distancia caminando desde el origen indicado. En Calle 100 solicita un origen si falta el GPS. Los tiempos son estimaciones. |
| Patroclo | Pulsa **Patroclo**, escribe una pregunta o elige una sugerencia. | Reconoce palabras clave, nombres y expresiones de origen y destino. Consulta los datos locales y ofrece acciones como **Mostrar ruta** o **Ver agenda completa**. Conserva las seis preguntas más recientes de la sesión. |

**Prueba rápida en Calle 100.** Pregunta a Patroclo «¿Cómo llego de biblioteca a canchas?», pulsa **Mostrar ruta** y cambia a **3D**. El trayecto debe seguir visible. En Cajicá, prueba «¿Dónde puedo comer?». En ambas sedes puedes preguntar «¿Qué eventos hay hoy?».

### Agenda y perfil

| Función | Cómo usarla | Cómo funciona |
| --- | --- | --- |
| Agenda por sede | Abre **Eventos** y elige **Todos**, **Hoy**, **En curso** o **Mis avisos**. | Filtra actividades vigentes en hora de Bogotá. El contador indica cuántas actividades de hoy siguen pendientes o en curso. La agenda inicial está vacía. |
| Ruta a un evento | Abre una actividad y pulsa **Ver lugar** o **Cómo llegar**. | La actividad está vinculada a un lugar del directorio. La app selecciona la sede correspondiente y abre la ficha o inicia el recorrido. |
| Recordatorios | En un evento futuro, pulsa **Avisarme 15 minutos antes**. Para cancelarlo, pulsa **Quitar recordatorio**. | Con permiso, Android programa la notificación. Sin permiso, la app puede mostrar el aviso mientras está abierta. Si el evento cambia, el aviso se actualiza cuando el dispositivo recibe la modificación. |
| Perfil local | En **Mi perfil → Editar perfil**, agrega nombre, programa, semestre, código opcional y foto. | Guarda los datos en ese dispositivo. Puedes usar el selector de fotos de Android o elegir una imagen desde el Editor. El perfil es opcional para navegar. |
| Favoritos e historial | Pulsa **Guardar lugar** en una ficha. Consulta **Guardados** y **Lugares consultados** en **Mi perfil**. | Permite volver a fichas y destinos de ambas sedes. El historial guarda lugares consultados, sin registrar trayectorias GPS. Puedes borrar el historial o eliminar los datos personales y avisos. |

### Administración

Entra en **Modo administrador** con tu usuario y llave. Las ediciones se guardan primero en el dispositivo. Para compartirlas, sigue los [pasos de sincronización](#5-compartir-los-datos-sin-dominio).

| Función | Dónde se usa | Qué permite hacer |
| --- | --- | --- |
| Cuentas locales | **Modo administrador → Registro** | Crear una cuenta con un código de registro disponible. La cuenta pertenece a esa instalación. |
| Lugares y servicios de Cajicá | **Gestión de lugares** | Crear, editar y eliminar lugares y sus espacios interiores. Cada servicio se asocia a un edificio y puede incluir piso, horario e indicaciones. |
| Caminos y modelos de Cajicá | **Mapas y eventos → Cajicá → Editar mapa y caminos de Cajicá** | Mover nodos, conectarlos, asociar una puerta a un lugar y editar edificaciones con formas, dimensiones y rotación. |
| Directorio de Calle 100 | **Mapas y eventos → Calle 100 → Lugares, pisos y servicios** | Editar las fichas, escribir pisos y servicios y tocar el punto del plano que servirá de entrada. |
| Conexiones de Calle 100 | **Calle 100 → Editar conexiones peatonales** | Elegir dos puntos para crear o cerrar un tramo. Se rechazan cambios que dejen puntos aislados. Es posible restaurar la red original. |
| Gestión de eventos | **Mapas y eventos → sede → Crear evento** | Definir lugar, título, categoría, descripción, inicio y fin. Para editar o eliminar una actividad, ábrela desde la lista de esa sede. |
| Reporte PDF local | **Reportes → Descargar reporte PDF** | Generar el ranking de búsquedas de Cajicá registradas en esa instalación. El reporte indica el periodo y puede incluir el mes anterior. En Android se guarda en `Descargas/CampusConecta` o en la carpeta de la app. |
| Ranking central | **Sincronización y estadísticas → Consultar ranking del mes** | Consultar con la clave del servidor los recuentos recibidos de ambas sedes. Una apertura de ficha o selección de destino no acredita una visita física. |

### Datos compartidos

| Datos | Cuándo se envían | Qué ocurre al perder la conexión |
| --- | --- | --- |
| Lugares, servicios, nodos, conexiones y modelos de Cajicá | Cuando el administrador pulsa **Publicar** en **Cajicá**. | Se conserva la copia local. Las ediciones pendientes se publican manualmente al recuperar la conexión. |
| Eventos de ambas sedes, directorio y caminos de Calle 100 | Cuando el administrador publica **Agenda y Calle 100**. | La última agenda descargada sigue disponible. Los cambios remotos se reciben al volver a consultar el servidor. |
| Recuentos diarios por lugar | Solo con **Conectar catálogo y estadísticas**. | Los lotes pendientes se reintentan al reconectar. El servidor reconoce los ya confirmados para evitar duplicados. |
| Perfil, foto, favoritos, historial personal, recordatorios y cuentas locales | Permanecen en el dispositivo. | Siguen disponibles localmente. Reinstalar la aplicación puede eliminarlos. |

Cada publicación tiene una versión. Si dos administradores parten de la misma versión, el servidor acepta la primera publicación y rechaza la segunda para evitar sobrescribir los cambios. Antes de descargar la versión nueva, conserva una copia de tus ediciones pendientes.

### Código fuente

| Módulo | Archivos principales |
| --- | --- |
| Selección de sede, vistas y red peatonal | [InterfazCampus.Sedes.cs](campus/Assets/Scripts/UI/InterfazCampus.Sedes.cs), [RedCaminos.cs](campus/Assets/Scripts/RedCaminos.cs), [RedPlano.cs](campus/Assets/Scripts/Mapa/RedPlano.cs) |
| GPS y generación del mapa | [UbicacionController.cs](campus/Assets/Scripts/UbicacionController.cs), [MapaCalle100.cs](campus/Assets/Scripts/Mapa/MapaCalle100.cs), [GeometriaCalle100.cs](campus/Assets/Scripts/Mapa/GeometriaCalle100.cs) |
| Lugares, recomendaciones, perfil y asistente | [LugaresPath](campus/Assets/Scripts/UI/InterfazCampus.LugaresPath.cs), [Patroclo](campus/Assets/Scripts/UI/InterfazCampus.Patroclo.cs), [DatosPath](campus/Assets/Scripts/Path/DatosPath.cs) |
| Eventos y administración | [AgendaPath](campus/Assets/Scripts/UI/InterfazCampus.AgendaPath.cs), [AlertasPath](campus/Assets/Scripts/Path/AlertasPath.cs), [GestionPath](campus/Assets/Scripts/UI/InterfazCampus.GestionPath.cs) |
| Sincronización y estadísticas | [Cliente Unity](campus/Assets/Scripts/UI/InterfazCampus.RedPath.cs), [Cola de consultas](campus/Assets/Scripts/Path/UsoPath.cs), [API](backend/sincronizacion.py), [Almacenamiento](backend/datos_multisede.py) |

## 1. Preparar el proyecto en Windows

1. En GitHub Desktop, clona [CampusUMNG](https://github.com/sab1103b/CampusUMNG) o abre tu copia y selecciona la rama **Fabian-experimental**. Guarda tus cambios pendientes antes de usar **Fetch origin** y **Pull origin**.
2. En **Repository → Show in Explorer**, comprueba que `campus` y `backend` estén al mismo nivel. Esa carpeta es la raíz del repositorio. El proyecto de Unity se encuentra dentro de `campus`.
3. La rama ya incluye las fases 1 y 2. Si faltan `Iniciar-Campus.cmd` o `campus/Assets/Scripts/Path/VerificacionPath.cs`, comprueba la rama y descarga sus últimos cambios.
4. Para probar en un único dispositivo conserva la configuración inicial de `campus/Assets/Resources/Sedes/AgendaPath.json`.

```json
{"url":"","estadisticas":false}
```

Si ya configuraste el servidor desde el panel de administración, la preferencia guardada en el equipo tiene prioridad. Para volver al modo local consulta el paso 5.

## 2. Ejecutar en Unity

1. Instala **Unity 6000.3.12f1** desde Unity Hub. Para compilar en Android, incluye **Android Build Support**, **Android SDK & NDK Tools** y **OpenJDK**.
2. En Unity Hub, agrega un proyecto desde disco y selecciona **CampusUMNG/campus**, la carpeta que contiene `Assets`, `Packages` y `ProjectSettings`.
3. Abre el proyecto con conexión a internet para que termine de importar los paquetes. La integración usa **Mobile Notifications 2.5.0**. Conserva la conexión para los recursos de mapa que se descargan en línea.
4. En la ventana **Project**, abre **Assets → Scenes → Cambios-Fabian.unity**. Con UMNG Path instalado, ejecuta **Campus → Verificar UMNG Path** y revisa la consola.
5. Pulsa **Play** y entra como usuario. Selecciona Calle 100, marca un origen y un destino y alterna entre la vista 3D y la simplificada. Comprueba que se mantenga el recorrido. Prueba también el selector de Cajicá.

### Simular la ubicación en el PC

En el Inspector del componente `UbicacionController`, activa **Usar Simulacion En Editor** antes de pulsar Play. Para Calle 100 con UMNG Path, prueba `4.68306` en **Lat Simulada** y `-74.04194` en **Lon Simulada**. Para Cajicá puedes probar `4.9431` y `-74.0156`. Selecciona la sede correspondiente. La simulación sirve para revisar el flujo. La precisión de Calle 100 aún requiere validación en el predio.

## 3. Probar eventos sin servidor

_Si solo estás probando el mapa, puedes pasar a la sección de Android._

La agenda comienza vacía. En modo local, cada instalación conserva sus propios datos. Un evento creado en el Editor se queda en el PC.

**Primer acceso de administrador.** Unity usa SQLite para las cuentas y los lugares de Cajicá. Para el modo local puedes dejar apagados PostgreSQL y la API de la carpeta `backend`. Si aún no tienes una cuenta en este dispositivo, entra en **Modo administrador → Registro** y usa un código de registro disponible del proyecto, tu nombre de usuario y tu llave. La clave del servidor del paso 5 se pide por separado al publicar cambios o consultar el ranking central. Puedes explorar el mapa en modo usuario sin registrarte.

1. En el dispositivo donde harás la prueba, entra con la cuenta de administración del proyecto y abre **Gestión de lugares → Mapas y eventos**.
2. Crea un evento en la sede elegida, vincúlalo a un lugar y programa su inicio para dentro de 17 minutos, en hora de Bogotá.
3. Vuelve al modo usuario, abre **Eventos** en esa misma sede y activa el recordatorio. En Android, acepta el permiso de notificaciones.
4. El aviso se programa 15 minutos antes del inicio. Para esta prueba debería aparecer en unos dos minutos, sujeto a la programación de Android. Si deniegas el permiso, mantén la app abierta para ver el aviso interno.

## 4. Ejecutar en Android

1. Conecta el teléfono por USB, habilita la depuración USB y acepta la autorización del PC.
2. En Unity, abre **File → Build Profiles**. Selecciona el perfil Android o créalo con **Add Build Profile → Android**. Actívalo con **Switch Profile** si corresponde.
3. Revisa **Scene List**. La configuración original arranca en `Copia-Santiago.unity`. Para probar la misma escena del Editor, agrega `Cambios-Fabian.unity` y colócala como primera escena habilitada en el perfil de prueba. Abrir una escena en el Editor por sí solo no cambia la escena de inicio del APK.
4. Para instalar un APK directamente, deja desactivados **Export Project** y **Build App Bundle**. Elige el teléfono en **Run Device** y pulsa **Build And Run**.
5. En el teléfono, activa la ubicación y concede el permiso de ubicación precisa. En la sede, prueba **Mi ubicación**. Si estás fuera del predio o la señal es insuficiente, elige el origen manualmente.

**Aquí termina la instalación para una demostración en un solo dispositivo.**

## 5. Compartir los datos sin dominio

Para compartir datos con la fase 2 necesitas el PC encendido, conexión a internet, Python 3.10 o posterior con el comando `py` y una cuenta local de administrador para configurar cada equipo. Si tu equipo de pruebas ya tiene la URL dentro del APK, los usuarios pueden consultar sin registrarse.

### Iniciar el servidor en Windows

1. Cierra cualquier servidor anterior que esté usando el puerto 8731. Abre **Iniciar-Campus.cmd** con doble clic desde la raíz. La primera vez instala dependencias en `%LOCALAPPDATA%\CampusConecta\entorno`. No usa la carpeta antigua `backend/venv`.
2. Cuando se solicite una clave, presiona Enter para generar una temporal o introduce una clave de publicación de 24 a 256 caracteres ASCII. No uses una contraseña personal. Si generas una temporal, guárdala para la prueba y evita mostrar la consola durante la demostración. Esta clave permite publicar cambios y leer estadísticas.
3. Deja la consola abierta y visita [el estado local](http://127.0.0.1:8731/estado). En una instalación nueva se espera `"publicacion":true`, Cajicá en versión 1 y el catálogo de agenda en 0.
4. La primera ejecución lee en modo de solo lectura las tablas públicas de `campus/Assets/StreamingAssets/campus.db`. Los datos compartidos quedan en `%USERPROFILE%\CampusConecta\central.sqlite` entre reinicios. Si la central ya tiene una versión, el arranque no la reemplaza. **No ejecutes schema.sql para iniciar el piloto**. El archivo antiguo contiene instrucciones que eliminan tablas.

### Abrir el túnel de prueba

El catálogo puede ser leído por cualquiera que tenga la URL. Usa datos ficticios durante las pruebas. El servidor recibe estadísticas anónimas si habilitas su envío. No compartas la clave de publicación con los usuarios.

Descarga [cloudflared para Windows](https://developers.cloudflare.com/cloudflare-one/networks/connectors/cloudflare-tunnel/downloads/), guarda el ejecutable como `cloudflared.exe` y abre PowerShell en su carpeta. Ejecuta el siguiente comando en una segunda ventana.

```powershell
.\cloudflared.exe tunnel --url http://127.0.0.1:8731
```

Copia la URL temporal que termina en `.trycloudflare.com` y añade `/catalogo` una sola vez. Un ejemplo de la forma que debe tener es `https://nombre-temporal.trycloudflare.com/catalogo`. Usa el nombre de tu terminal. Deja abiertas ambas ventanas.

### Conectar la aplicación

1. Entra en **Administración → Gestión de lugares → Mapas y eventos → Sincronización y estadísticas → Configurar conexión**.
2. Introduce la URL completa terminada en `/catalogo`. Elige **Conectar solo el catálogo** o **Conectar catálogo y estadísticas**. Hazlo en cada dispositivo de prueba. La clave del servidor se introduce únicamente al publicar o consultar el ranking.
3. En un equipo nuevo sin ediciones locales, descarga **Cajicá** antes de editar. Si ya hay agenda publicada, descarga también **Agenda y Calle 100**. La descarga manual reemplaza las ediciones locales de esa sección tras confirmar. Si ya tienes cambios propios, respáldalos y compáralos antes de confirmar.
4. Si la agenda está en versión 0, elige el dispositivo que contiene la agenda a compartir y pulsa **Publicar** en **Agenda y Calle 100**. Puedes publicar el catálogo inicial aunque aún no haya eventos. Al crear un evento sobre un lugar nuevo de Cajicá, publica primero Cajicá. Para eliminar un lugar con eventos asociados, primero mueve o elimina esos eventos y publica la agenda.
5. En un segundo teléfono entra en el mapa como usuario. Deja la aplicación en primer plano sin fichas abiertas. La app consulta el servidor cada 45 segundos aproximadamente. Los cambios de Cajicá esperan a que termine una ruta activa. El Editor protege su base maestra y exige descarga manual si el contenido difiere.
6. Si el túnel cambia de URL, vuelve a **Configurar conexión** en cada equipo. No necesitas recompilar. Si prefieres distribuir una dirección predeterminada, actualiza el JSON antes de compilar. Guarda fuera del APK las credenciales y la clave del servidor.
7. Para terminar, selecciona **Usar solo datos locales** en cada equipo y pulsa Ctrl+C en la ventana del túnel y después en el servidor. Se conserva la última copia descargada.

### Prueba de aceptación con dos equipos

| Prueba | Resultado esperado |
| --- | --- |
| Cambiar el horario de un lugar en Cajicá y publicar | Otro teléfono recibe el horario. Las cuentas y las búsquedas de los lugares conservados se mantienen. |
| Cambiar un lugar de Calle 100 y crear un evento | La otra instalación muestra ambos después de actualizarse. |
| Desconectar la red y consultar el directorio | La copia local sigue disponible. La descarga de mapas externos puede fallar. |
| Editar en dos equipos partiendo de la misma versión | Tras publicar en el primero, el segundo recibe un aviso de conflicto. Sus cambios locales se conservan. No hay fusión automática. |
| Habilitar estadísticas y abrir fichas en ambas sedes | Vuelve al mapa. Al completarse los envíos, introduce la clave y pulsa **Consultar ranking del mes**. Permite varios ciclos si hay datos pendientes. |
| Reinstalar en un equipo de prueba limpio | Se puede volver a descargar el catálogo. Los perfiles, fotos, cuentas, favoritos y recordatorios permanecen locales y no se recuperan desde el servidor. |

El ranking central cuenta consultas de fichas y destinos. Agrupa por día de Bogotá y lugar, y omite repeticiones inmediatas dentro de cinco segundos. No mide presencia física. El PDF original sigue usando las búsquedas locales. La cola guarda lotes para reintentar después de una interrupción. Al desactivar el envío se detiene la transmisión. Si se vuelve a activar, se enviarán los lotes pendientes. Los totales del piloto proceden de clientes sin autenticación y no deben usarse como cifras auditadas.

## Estado de las pruebas

| Comprobación | Resultado en la entrega de las fases 1 y 2 |
| --- | --- |
| Rutas peatonales de Calle 100 | 4.290 recorridos entre los 66 nodos contrastados con un cálculo de referencia. |
| Almacenamiento del servidor | 8 pruebas superadas con SQLite y las mismas 8 con PostgreSQL. |
| Cliente C# y servidor local | Se probaron la descarga, la publicación, el rechazo de cambios desactualizados y el reintento de estadísticas en un entorno con componentes de Unity simulados. |
| Unity y Android | Queda por verificar la compilación completa, la instalación del APK y los permisos, el GPS y los avisos en equipos físicos. |

La red de Calle 100 comienza con cuatro lugares de referencia. Los tiempos son estimaciones. Hay que contrastar las entradas y los recorridos en el predio antes de usarlos como guía definitiva. El menú **Campus → Verificar UMNG Path** permite repetir la comprobación de rutas en el Editor. La [guía de UMNG Path](UMNG-Path.md) incluye pruebas manuales para el resto de los módulos.

## 6. Operación técnica

- **SQLite** es la opción inicial del servidor y la base local de la aplicación. Para respaldar el piloto, detén el servidor y copia el archivo `central.sqlite` a una ubicación privada.
- **PostgreSQL** se activa definiendo `UMNG_DB` en el entorno del proceso con la URI de una base dedicada. Se crean las tablas `cc_publicaciones`, `cc_lotes` y `cc_totales`. No se ejecuta el SQL antiguo. Cambiar de motor crea otro almacén. No migra automáticamente las estadísticas guardadas en SQLite.
- **Agenda anterior**. Si utilizaste el servidor de JSON, define `UMNG_CATALOGO` con la ruta absoluta de ese archivo antes del primer arranque. Solo se importa si todavía no hay agenda central. Conserva el archivo original y comprueba las referencias de los eventos. Después quita la variable.
- **Servicio**. Puedes proporcionar `UMNG_PUBLICAR` mediante una variable de entorno privada y cambiar `PORT` si actualizas también el puerto del túnel. La API para la aplicación está en `backend/sincronizacion.py`. El lanzador publica solo los recursos del piloto. La aplicación heredada `backend/main.py` monta también estas rutas y conserva sus operaciones anteriores en tablas independientes. No mezcles ediciones del mapa desde la API antigua con las publicaciones del piloto.
- **Versiones**. GET de `/catalogo` y `/cajica` devuelve la versión en ETag. PUT requiere autorización Bearer y la cabecera If-Match. Una revisión antigua produce HTTP 412. GET con `?revision=1` y la clave permite consultar una copia histórica. El ranking admite `/ranking?desde=2026-12-01&hasta=2026-12-31` con autorización. Las revisiones históricas y los lotes confirmados se conservan en la central.
- **Producción**. Antes de abrir el servicio al público configura HTTPS estable, control de acceso por administrador, límites de solicitudes y tamaño en el proxy, copias de seguridad y una política de retención. Las cuentas de administración de Unity todavía son locales. La clave compartida es para el piloto.

Para iniciar manualmente desde PowerShell si el doble clic falla, ejecuta desde la raíz, con el proyecto completo y Python instalado.

```powershell
$entorno = Join-Path $env:LOCALAPPDATA 'CampusConecta\entorno'
py -3 -m venv $entorno
$python = Join-Path $entorno 'Scripts\python.exe'
& $python -m pip install -r .\backend\requirements-pruebas.txt
& $python -B .\Herramientas\Agenda\test_servidor.py
& $python -B .\backend\arrancar.py
```

Las pruebas utilizan SQLite temporal. Para repetirlas en PostgreSQL, configura `UMNG_PRUEBA_PG` con una URI de pruebas y permisos para crear y borrar un esquema temporal. No uses una base de producción.

## Solución de problemas

| Síntoma | Qué revisar |
| --- | --- |
| Unity Hub no reconoce el proyecto | Selecciona `campus`, donde están `Assets` y `Packages`. |
| Falta el menú de verificación | Revisa `campus/Assets/Scripts/Path/VerificacionPath.cs`, los paquetes y el primer error rojo de la consola. |
| El APK arranca en otra escena | Comprueba la primera escena habilitada del perfil Android activo. |
| La agenda parece vacía | Comprueba la sede, la hora de Bogotá, el filtro y si ya se publicó la primera versión. |
| El teléfono no conecta | En Android, localhost es el propio teléfono. Revisa la dirección HTTPS del túnel y ambas terminales. |
| La publicación da conflicto | Se conservan tus cambios. Compáralos antes de descargar la versión nueva y reaplicarlos. |
| La publicación se rechaza por datos inválidos | Verifica las referencias de los eventos y que los cambios de caminos conserven la conectividad de Calle 100. |

Consulta [la guía de Android de Unity](https://docs.unity3d.com/6000.3/Documentation/Manual/android-BuildProcess.html) y [los túneles de prueba de Cloudflare](https://developers.cloudflare.com/tunnel/get-started/quick-tunnels/).

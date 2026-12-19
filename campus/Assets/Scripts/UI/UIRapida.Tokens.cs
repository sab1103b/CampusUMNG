using UnityEngine;

/// <summary>
/// UIRapida (tokens): paleta, escala tipográfica, radios, espaciado y medidas fijas de componentes.
/// Las fábricas (Panel, Boton, Campo…) están en UIRapida.cs; la tipografía en UIRapida.Tipografia.cs;
/// los sprites e íconos en UIRapida.Iconos.cs.
/// </summary>
public static partial class UIRapida
{
    // Paleta UMNG (contraste WCAG calculado entre paréntesis). Todos los colores en Hex: un solo formato para toda la app.
    // Colores de la universidad: Azul #043074 (principal), Blanco #ffffff, Amarillo #fdc20a (acento: se usa poco) y
    // Oscuro #02183a (apoyo: texto y fondos profundos). El resto son tintes del Azul y del Oscuro.
    // El Amarillo NUNCA va como texto sobre blanco (1,6:1): solo como relleno con texto Azul encima (7,7:1) o sobre Azul.
    public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
    /// <summary>El mismo color con otra opacidad (selecciones, halos).</summary>
    public static Color ConAlfa(Color c, float alfa) { c.a = alfa; return c; }

    public static readonly Color Azul = Hex("#043074");         // azul de la marca (blanco encima: 12,5:1)
    /// <summary>Acento de la marca. Relleno de la acción destacada y de la selección del editor; texto encima: Oscuro (10,8:1).</summary>
    public static readonly Color Amarillo = Hex("#fdc20a");
    // Acción principal (botones sólidos): Amarillo con texto Azul (7,7:1, como umng.edu.co). El blanco manda en las pantallas; el Azul va en
    // títulos, íconos, contornos y la ruta, no en grandes superficies.
    public static readonly Color Primario = Amarillo;
    public static readonly Color SobrePrimario = Azul;   // como umng.edu.co: botón amarillo con texto azul (7,7:1)
    /// <summary>Texto e íconos SOBRE colores sólidos (Azul 12,5:1, Oscuro 17,6:1, Rojo 5,6:1). No es fondo: para fondos, SuperficieOpaca.</summary>
    public static readonly Color SobreColor = Hex("#ffffff");
    public static readonly Color Oscuro = Hex("#02183a");       // color de apoyo: texto principal (17,6:1 sobre blanco)
    public static readonly Color AzulClaro = Hex("#b4c6e7");    // azul claro de la marca (botones secundarios, etiquetas)
    // Texto/íconos SOBRE AzulClaro: 7,2:1 en reposo y 6,4:1 presionado (AzulClaro × PresionadoClaro)
    public static readonly Color SobreAzulClaro = Hex("#043074");
    public static readonly Color Gris = Hex("#566480");         // SOLO texto secundario (5,9:1 sobre blanco); nunca fondo de botón
    public static readonly Color Rojo = Hex("#b83d2e");         // errores y acciones destructivas (5,6:1 sobre blanco)
    public static readonly Color RojoSobreAzulClaro = Hex("#7a1f15");   // rojo para íconos/texto sobre AzulClaro (6,0:1; 5,3:1 presionado)
    public static readonly Color FondoCampo = Hex("#eef3fb");   // campos de texto, filas y botón de cerrar sobre fondo claro
    /// <summary>
    /// Contorno de los campos de texto en reposo (4,9:1 sobre blanco y 3,9:1 sobre el campo presionado, WCAG 1.4.11).
    /// Con foco el contorno pasa a Azul y <see cref="GrosorFocoCampo"/>; con error, a Rojo. Ver <see cref="BordeDe"/> e <see cref="IndicadorFoco"/>.
    /// </summary>
    public static readonly Color BordeCampo = Hex("#62718c");
    public const float GrosorBordeCampo = 2f;   // grosor del contorno de los campos (unidades de canvas)
    public const float GrosorFocoCampo = 3f;    // grosor del contorno con foco o con error (se nota sin depender solo del color)
    public static readonly Color Superficie = Hex("#fffffff5"); // hojas/tarjetas blancas flotando sobre el mapa (96 %)
    public static readonly Color SuperficieOpaca = Hex("#ffffff");  // hojas que tapan el mapa por completo (ficha, perfil, formularios)
    public static readonly Color Transparente = Hex("#ffffff00");
    /// <summary>Naranja de las PUERTAS en el editor del mapa (nodos que son puerta de un lugar). Símbolo, no texto (4,2:1 sobre blanco).</summary>
    public static readonly Color Acento = Hex("#b36b00");
    public static readonly Color Seleccion = Amarillo;          // elemento seleccionado en el editor (no es texto)
    public static readonly Color Presionado = Hex("#d9d9d9");   // tinte al presionar botones de color sólido
    /// <summary>
    /// Tinte al presionar botones/chips claros (blanco, FondoCampo, AzulClaro). Con #ebeff7 el texto sigue legible al presionar:
    /// Gris sobre FondoCampo 4,7:1, Gris sobre blanco 5,2:1, SobreAzulClaro sobre AzulClaro 6,4:1, Oscuro 9,0:1.
    /// </summary>
    public static readonly Color PresionadoClaro = Hex("#ebeff7");
    /// <summary>
    /// Tinte de respaldo (ColorBlock.disabledColor) de botones desactivados SIN <see cref="EstadoDeshabilitado"/>:
    /// opaco y distinto de <see cref="Presionado"/>. Para desactivar un botón usa EstadoDeshabilitado, que además
    /// cambia el fondo a <see cref="FondoDeshabilitado"/> y el texto a <see cref="TextoDeshabilitado"/> (≥4,5:1).
    /// </summary>
    public static readonly Color Deshabilitado = Hex("#cdd5e3");
    /// <summary>Fondo plano de un botón desactivado (gris azulado claro, se distingue de AzulClaro y de Presionado).</summary>
    public static readonly Color FondoDeshabilitado = Hex("#d9dfeb");
    /// <summary>Texto/ícono de un botón desactivado: Oscuro sobre FondoDeshabilitado (13,2:1).</summary>
    public static readonly Color TextoDeshabilitado = Oscuro;
    /// <summary>Fondo del aviso flotante (toast): Oscuro al 92 % (texto blanco encima: 17,6:1 sobre el tono pleno).</summary>
    public static readonly Color FondoAviso = ConAlfa(Oscuro, 0.92f);
    public static readonly Color Separador = Hex("#e1e6f0");    // líneas divisorias
    public static readonly Color Sombra = Hex("#00000029");     // sombra de tarjetas y botones flotantes (16 %)
    public static readonly Color Velo = Hex("#0000004d");       // fondo oscuro detrás de modales (30 %)
    /// <summary>RutaColor = la ruta (línea y barra de ruta) y tu posición (halo). Azul de la marca: se lee bien sobre el mapa claro.</summary>
    public static readonly Color RutaColor = Azul;
    /// <summary>DestinoColor = el pin del destino (Azul con borde blanco: es un "lugar del campus", no la ruta).</summary>
    public static readonly Color DestinoColor = Azul;
    /// <summary>Color de la selección de texto en todos los campos (Azul al 25 %).</summary>
    public static readonly Color SeleccionTexto = ConAlfa(Azul, 0.25f);
    public const float DuracionFundido = 0.08f;                 // fadeDuration de los botones
    /// <summary>Aparición de modales (<see cref="Aparecer"/>): escala 0,96→1 y alfa 0→1.</summary>
    public const float DuracionAparicion = 0.18f;
    /// <summary>Cierre de modales (<see cref="Desaparecer"/>): más corto que la aparición (salir se siente rápido).</summary>
    public const float DuracionDesaparicion = 0.12f;

    // Selección (UN solo estilo para chips de categoría, pestañas de tipo del formulario y opciones de lista):
    // elegido = Azul con texto blanco (12,5:1); no elegido = AzulClaro con texto SobreAzulClaro (7,2:1). Se eligió AzulClaro
    // (y no Superficie) porque se distingue tanto sobre el mapa como sobre hojas blancas. Aplícalo con UIRapida.MarcarSeleccion.
    public static readonly Color SeleccionadoFondo = Azul;
    public static readonly Color SeleccionadoTexto = SobreColor;
    public static readonly Color NoSeleccionadoFondo = AzulClaro;
    public static readonly Color NoSeleccionadoTexto = SobreAzulClaro;

    // Microcopia: TODOS los botones e ítems de menú van en tipo oración ("Guardar", "Agregar lugar", "Cerrar sesión").
    // La acción principal se distingue por color (Azul) y peso (Bold), no por mayúsculas.

    /// <summary>Tamaño mínimo de un área táctil (≈ 48 dp a la resolución de referencia 1080×1920).</summary>
    public const float ToqueMinimo = 96f;

    // Escala tipográfica (unidades de canvas, referencia 1080×1920). Nada de contenido por debajo de TamMinimo.
    // Pasos: 64 · 54 · 48 · 40 · 34 · 28 · 24 (subida ~12 % a pedido del dueño: los textos se veían pequeños en el celular).
    // TamTituloPantalla es el título grande de cada pantalla ("Campus Conecta", "Iniciar sesión", "Panel de administración").
    /// <summary>
    /// TamNombreFicha NO es un paso propio de la escala: es el MÍNIMO del autoajuste del nombre en la ficha
    /// (el nombre se muestra en TamTitulo y solo baja hasta TamNombreFicha si no cabe).
    /// </summary>
    public const float TamNombreFicha = 48f;
    public const float TamTituloPantalla = 64f;   // título principal de cada pantalla
    public const float TamTitulo = 54f;      // títulos de barra / encabezados
    public const float TamSubtitulo = 40f;   // subtítulos, nombre de lugar, encabezados de tarjeta, títulos de modal
    public const float TamCuerpo = 34f;      // texto de contenido y campos
    public const float TamSecundario = 28f;  // textos de apoyo, botones secundarios, etiquetas en mayúsculas, chips
    public const float TamMinimo = 24f;      // mínimo del autoajuste

    // Radios de esquina
    /// <summary>
    /// Radio de píldora para un alto de <see cref="ToqueMinimo"/>. Para que un botón sea píldora con CUALQUIER alto
    /// (p. ej. AltoBotonPrincipal) usa <see cref="RedondearPildora"/>, que toma la mitad del alto real.
    /// </summary>
    public const float RadioPildora = 48f;   // botones principales
    public const float RadioTarjeta = 36f;   // tarjetas, hojas, modales
    public const float RadioControl = 24f;   // campos, botones secundarios, listas
    public const float RadioEtiqueta = 14f;  // chips y etiquetas
    public const float RadioMinimo = 6f;     // barras finas y asas

    // Espaciado e íconos
    // Escala de espaciado: Esp1..Esp4 = 8 / 16 / 24 / 32 (pasos de 8).
    public const float Esp1 = 8f, Esp2 = 16f, Esp3 = 24f, Esp4 = 32f;
    /// <summary>Margen = 36: excepción a la escala de 8, solo para el borde exterior de tarjetas y pantallas.</summary>
    public const float Margen = 36f;
    public const float AltoBarraSuperior = 150f;
    // Escala de íconos: 44 (chico) · 56 (botón/acción) · 64 (grande).
    public const float TamIconoChico = 44f;      // íconos en selectores y filas secundarias
    public const float TamIconoBoton = 56f;      // ícono dentro de un botón y acciones de fila (editar/eliminar)
    public const float TamIconoGrande = 64f;     // íconos destacados (encabezados, barra de ruta)
    public const float TamAvatar = 92f;          // círculo de avatar / ícono de encabezado de tarjeta
    public const float AltoEncabezadoTarjeta = 116f;
    public const float AltoBotonPrincipal = 112f;
    public const float SombraY = 8f, SombraExtra = 12f;   // desplazamiento y crecimiento de las sombras de tarjeta
    public const float EspaciadoMayusculas = 4f;           // characterSpacing solo para etiquetas en MAYÚSCULAS
    public const float TamBotonMapa = 130f;                // botones redondos sobre el mapa (zoom, ubicación, 2D/3D)
    public const float MargenControlesMapa = Esp4;         // separación de los controles del mapa al borde derecho

    // Medidas fijas de componentes (antes eran literales sueltos)
    public const float AnchoModal = 880f;          // ancho de los modales centrados (confirmar, formularios de admin)
    /// <summary>Alto de los modales de lista (UIRapida.ModalLista) como fracción del alto de la pantalla.</summary>
    public const float AltoRelModalLista = 0.6f;
    public const float AltoSeparador = 2f;         // grosor de las líneas divisorias
    public const float TamPinMapa = 110f;          // pin arrastrable / marcador de lugar sobre el mapa
    public const float AltoFilaMenu = ToqueMinimo; // filas de menú y listas táctiles
    public const float AnchoAsa = 90f, AltoAsa = 10f;   // asa de arrastre de las hojas inferiores
    public const float AltoCampoMultilinea = 150f; // campo de texto de varias líneas
    public const float AltoEtiquetaCampo = 40f;    // etiqueta encima de un campo
    public const float AltoTituloModal = 90f;      // franja del título de un modal (hasta dos líneas: título + detalle)
    // Compartidas entre la ejecución (InterfazCampus) y el integrador del Editor (IntegradorInterfaz)
    public const float AltoMaxFicha = 820f;        // alto máximo de la ficha de lugar
    public const float AltoAviso = 120f;           // alto del aviso flotante (toast)
    public const float AnchoBotonTerminar = 2f * ToqueMinimo + Margen;   // "Terminar" de la barra de ruta (TamCuerpo con aire)
    public const float AltoBarraRuta = 190f;       // barra de ruta sobre el mapa (indicación + "Terminar"), en ejecución y en el integrador
    public const float AltoMaxResultados = 900f;   // alto máximo de la lista de resultados de búsqueda
}

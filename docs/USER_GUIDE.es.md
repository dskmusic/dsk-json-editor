# DSK JSON Editor — Manual de uso

Editor y visor de archivos JSON para Windows. Un solo `.exe`, sin instalación. Made with ♥ by DSK.

## 1. Abrir archivos

- Arrastra uno o varios `.json` sobre el icono del `.exe`, sobre la ventana o sobre la barra de pestañas.
- Archivo → Abrir (Ctrl+O), o Archivo → Archivos recientes (se guardan los últimos 12).
- Si la app ya está abierta y lanzas otro archivo (doble clic, «Abrir con», arrastrar al icono), se abre como pestaña nueva en la misma ventana.
- Si abres un archivo grande en una sola línea (minificado), la app te ofrece formatearlo.
- Se detecta la codificación (UTF-8, UTF-8 con BOM, UTF-16) y el salto de línea (CRLF/LF) y se conservan al guardar.

## 2. Pestañas

- Cada archivo vive en su pestaña. Un punto de color indica cambios sin guardar.
- Clic central o la X cierran la pestaña. Clic derecho: cerrar otras, cerrar todas, copiar ruta, abrir carpeta.
- Ctrl+Tab y Ctrl+Mayús+Tab cambian de pestaña. El botón + crea un documento nuevo.
- Al cerrar con cambios pendientes la app pregunta si guardar.

## 3. El editor

- Resaltado de sintaxis: claves, cadenas, números, true/false/null, signos y comentarios.
- Números de línea (Ver → Números de línea). La línea con el error de sintaxis se marca en rojo.
- Autoindentado al pulsar Enter; entre `{}` o `[]` crea la línea intermedia indentada.
- Tab inserta la sangría; con varias líneas seleccionadas las sangra. Mayús+Tab las desindenta.
- Pegar siempre pega texto plano (sin formato).
- Ajuste de línea: Ver → Ajuste de línea.
- Líneas: Ctrl+D duplica, Ctrl+Mayús+K elimina, Alt+↑ y Alt+↓ mueven.
- Ctrl+G: ir a una línea.

## 4. Validación

- La app analiza el documento unos instantes después de dejar de escribir.
- Barra de estado, a la izquierda: «JSON válido» o el error con línea y columna. Haz clic en el mensaje para saltar al error.
- F5 (Herramientas → Validar) fuerza la validación y muestra estadísticas.
- El parser es estricto: no admite comas finales, comentarios ni comillas simples. Para arreglarlos usa Formato → Quitar comentarios y comas finales.

## 5. Formato

- Formatear (Ctrl+Mayús+F): embellece con la sangría elegida.
- Minificar (Ctrl+Mayús+M): quita todo el espacio sobrante.
- Ordenar claves (Ctrl+Mayús+O): ordena las claves A→Z en todos los niveles y formatea.
- Formato → Sangría: 2 espacios, 4 espacios o tabulación.
- Formato → Arrays simples en una línea: `[1, 2, 3]` en vez de un elemento por línea.
- Los números y cadenas se copian tal cual estaban: no se pierde precisión ni se alteran los escapes.
- Aviso: al formatear se reescribe todo el texto, por lo que se pierden las marcas de color.

## 6. Panel de árbol

- A la derecha (F4 lo muestra u oculta). Muestra la estructura con el número de elementos de cada objeto o array.
- Al seleccionar un nodo, el editor salta a esa posición.
- Enter o doble clic en un nodo llevan el foco al editor.
- Cuadro de búsqueda: busca en claves y valores. Enter = siguiente, Mayús+Enter = anterior.
- Botones +, – y ▼: expandir, contraer y buscar siguiente.
- Clic derecho: copiar ruta, clave, valor o valor formateado; expandir o contraer el nodo.
- Los nodos se cargan al expandirse. Una lista de más de 5000 elementos muestra los primeros 5000 y el resto se ve en el editor.

## 7. Ruta JSON y barra de estado

- Ruta del cursor: por ejemplo `$.usuarios[1].nombre`. Clic para copiarla.
- Línea y columna, tamaño, codificación y tipo de salto de línea. Clic en CRLF/LF para alternarlo.

## 8. Buscar y reemplazar

- Ctrl+F abre la barra inferior; Ctrl+H apunta al campo de reemplazo.
- Botones: ▲ anterior, ▼ siguiente, Aa distingue mayúsculas, .* usa expresiones regulares.
- Con regex, el reemplazo admite grupos como `$1`.
- Enter busca el siguiente; Esc cierra la barra. Se muestra el número de resultados.
- «Todos» reemplaza todo de una vez y se puede deshacer con Ctrl+Z.

## 9. Marcas de color

- Edición → Marcar selección / línea (o clic derecho → Marcar): 6 colores.
- Sin selección, marca la línea entera.
- Quitar marca de la selección, o Quitar todas las marcas.
- Las marcas son visuales: no se guardan en el archivo.

## 10. Herramientas

- Escapar selección: convierte el texto seleccionado en una cadena JSON válida con sus comillas.
- Desescapar selección: la operación inversa.
- Base64 en ambos sentidos, y URL-encode/decode.
- Copiar JSON minificado al portapapeles.
- Estadísticas: objetos, arrays, cadenas, números, booleanos, nulos, profundidad y tamaño.

## 11. Ajustes y apariencia

- Herramientas → Ajustes (Ctrl+,): fuente del editor, tamaño de letra del editor, tamaño de menús y barras, tema, idioma y activar o desactivar los iconos.
- Tema: claro, oscuro o igual que Windows. También en Ver → Tema y con el botón Claro/Oscuro.
- Idioma: Automático (sigue al sistema: español si Windows está en español, inglés en cualquier otro caso), Español o English. El cambio es inmediato.
- Zoom del editor: Ctrl+rueda, Ctrl+Más, Ctrl+Menos, Ctrl+0 para el tamaño original.
- Ver → Siempre visible mantiene la ventana por encima de las demás.
- Todo se recuerda entre sesiones (ver sección 13).

## 12. Integración con Windows

- Archivo → Asociar .json con esta aplicación: la añade a «Abrir con» y crea la entrada «Editar con DSK JSON Editor» en el menú contextual del Explorador. Solo toca tu usuario (HKCU), no requiere administrador.
- Windows no permite fijarla como predeterminada por programa: la app abre Configuración → Aplicaciones predeterminadas para que la elijas tú.
- Archivo → Quitar asociación y menú contextual lo deshace.
- Si mueves el `.exe` de carpeta, vuelve a asociarlo.

## 13. Dónde se guardan los datos

- Archivo de ajustes: `%APPDATA%\DSKJsonEditor\settings.ini` (texto plano, una línea `clave=valor`).
- Contiene el tema, la fuente, los tamaños, los iconos, la sangría, los archivos recientes y la posición de la ventana.
- Para volver a los valores de fábrica, cierra la app y borra ese archivo.

## 14. Ayuda

- F1: tabla de atajos de teclado. Mayús+F1: este manual (en el idioma elegido). Ayuda → Acerca de: versión y enlace a la web de DSK.

## 15. Límites conocidos

- El resaltado se desactiva en documentos de más de 8 millones de caracteres.
- Los archivos de muchos MB en una sola línea sin formatear van lentos en el editor: formatéalos primero.
- Al reemplazar el texto completo (formatear, reemplazar todo con regex) se pierden las marcas de color.

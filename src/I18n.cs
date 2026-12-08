using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace DskJson
{
    // Idioma de la interfaz. El código fuente está en español; en inglés se traduce en tiempo de ejecución
    // con esta tabla de frases (se aplica la más larga primero). Para añadir un idioma: otra tabla y otro modo.
    static class L
    {
        public static bool En;
        static Dictionary<string, string> exact = new Dictionary<string, string>();
        static List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();

        // mode: 0 = automático (sistema), 1 = español, 2 = inglés
        public static void Init(int mode)
        {
            En = mode == 2 || (mode == 0 && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "es");
            if (exact.Count > 0) return;
            for (int i = 0; i + 1 < P.Length; i += 2) { exact[P[i]] = P[i + 1]; list.Add(new KeyValuePair<string, string>(P[i], P[i + 1])); }
            list.Sort(delegate (KeyValuePair<string, string> a, KeyValuePair<string, string> b) { return b.Key.Length.CompareTo(a.Key.Length); });
        }

        static bool W(char c) { return char.IsLetterOrDigit(c) || c == '.' || c == '\\' || c == '_'; }

        static string Rep(string s, string k, string v)
        {
            int i = s.IndexOf(k, StringComparison.Ordinal); if (i < 0) return s;
            var sb = new StringBuilder(); int p = 0;
            while (i >= 0)
            {
                int e = i + k.Length;
                bool ok = i >= p && !(W(k[0]) && i > 0 && W(s[i - 1])) && !(W(k[k.Length - 1]) && e < s.Length && W(s[e]));
                if (ok) { sb.Append(s, p, i - p).Append(v); p = e; }
                i = s.IndexOf(k, i + 1, StringComparison.Ordinal);
            }
            return sb.Append(s, p, s.Length - p).ToString();
        }

        public static string T(string s)
        {
            if (!En || string.IsNullOrEmpty(s)) return s;
            string e; if (exact.TryGetValue(s, out e)) return e;
            string r = s.IndexOf('&') >= 0 ? Regex.Replace(s, "&(?=\\w)", "") : s;
            foreach (var kv in list) r = Rep(r, kv.Key, kv.Value);
            return r;
        }

        public static string Keys(string s) { return En ? T(s) : s; }

        // Traduce los textos de un formulario recién construido (los diálogos se crean en español)
        public static void Form(Control c)
        {
            if (!En) return;
            if (c is Label || c is Button || c is CheckBox || c is System.Windows.Forms.Form) c.Text = T(c.Text);
            foreach (Control k in c.Controls) Form(k);
        }

        static readonly string[] P = {
            // --- menús superiores (con atajo de teclado) ---
            "&Archivo", "&File", "&Edición", "&Edit", "For&mato", "For&mat", "&Ver", "&View", "&Herramientas", "&Tools", "A&yuda", "Hel&p",
            // --- Archivo ---
            "Nuevo (Ctrl+N)", "New (Ctrl+N)", "Abrir (Ctrl+O)", "Open (Ctrl+O)", "Guardar (Ctrl+S)", "Save (Ctrl+S)",
            "Nuevo", "New", "Abrir carpeta contenedora", "Open containing folder", "Abrir carpeta", "Open folder", "Abrir…", "Open…", "Abrir", "Open",
            "Archivos recientes", "Recent files", "Guardar como…", "Save as…", "Guardar como", "Save as", "Guardar todo", "Save all", "Guardar", "Save",
            "Recargar desde disco", "Reload from disk", "Recargar", "Reload", "Cerrar pestaña", "Close tab", "Cerrar otras", "Close others", "Cerrar todas", "Close all", "Cerrar", "Close",
            "Copiar ruta del archivo", "Copy file path", "Copiar ruta JSON del cursor", "Copy JSON path of cursor", "Copiar ruta JSON", "Copy JSON path", "Copiar ruta", "Copy path",
            "Asociar .json con esta aplicación…", "Associate .json with this app…", "Asociar .json", "Associate .json",
            "Quitar asociación y menú contextual", "Remove association and context menu", "Salir", "Exit",
            "(vacío)", "(empty)", "Borrar lista", "Clear list", "Sin título", "Untitled",
            // --- Edición ---
            "Marcar selección / línea", "Mark selection / line", "Marcar", "Mark", "Quitar marca de la selección", "Remove mark from selection", "Quitar marca", "Remove mark",
            "Quitar todas las marcas", "Remove all marks", "Deshacer / Rehacer", "Undo / Redo", "Deshacer", "Undo", "Rehacer", "Redo",
            "Cortar / Copiar / Pegar", "Cut / Copy / Paste", "Cortar", "Cut", "Copiar clave", "Copy key", "Copiar valor formateado", "Copy formatted value", "Copiar valor", "Copy value",
            "Copiar JSON minificado", "Copy minified JSON", "Copiar", "Copy", "Pegar (texto)", "Paste (text)", "Pegar", "Paste", "Seleccionar todo", "Select all",
            "Buscar y reemplazar (Ctrl+F)", "Find and replace (Ctrl+F)", "Buscar siguiente", "Find next", "Buscar anterior", "Find previous", "Buscar…", "Find…", "Buscar:", "Find:", "Buscar", "Find",
            "Reemplazar…", "Replace…", "Reemplazar:", "Replace:", "Reemplazar", "Replace", "Todos", "All",
            "Ir a la línea…", "Go to line…", "Ir a la línea", "Go to line", "Duplicar línea", "Duplicate line", "Eliminar línea", "Delete line",
            "Mover línea arriba", "Move line up", "Mover línea abajo", "Move line down",
            "Amarillo", "Yellow", "Verde", "Green", "Rojo", "Red", "Azul", "Blue", "Violeta", "Purple", "Naranja", "Orange",
            // --- Formato ---
            "Formatear (embellecer)", "Format (beautify)", "Formatear (Ctrl+Mayús+F)", "Format (Ctrl+Shift+F)", "Formatear", "Format",
            "Minificar (Ctrl+Mayús+M)", "Minify (Ctrl+Shift+M)", "Minificar", "Minify", "Ordenar claves A→Z y formatear", "Sort keys A→Z and format", "Ordenar claves A→Z", "Sort keys A→Z", "Ordenar claves", "Sort keys",
            "Sangría", "Indentation", "2 espacios", "2 spaces", "4 espacios", "4 spaces", "Tabulación", "Tab",
            "Arrays simples en una línea", "Simple arrays on one line", "Quitar comentarios y comas finales", "Remove comments and trailing commas",
            // --- Ver ---
            "Igual que Windows", "Same as Windows", "Automático (sistema)", "Automatic (system)", "Claro/Oscuro", "Light/Dark", "Alternar tema claro/oscuro", "Toggle light/dark theme", "Claro", "Light", "Oscuro", "Dark",
            "Tema:", "Theme:", "Tema", "Theme", "Idioma:", "Language:", "Ajuste de línea", "Word wrap", "Ajuste", "Wrap", "Números de línea", "Line numbers",
            "Mostrar/ocultar árbol (F4)", "Show/hide tree (F4)", "Panel de árbol", "Tree panel", "Siempre visible", "Always on top",
            "Acercar", "Zoom in", "Alejar", "Zoom out", "Tamaño original", "Original size", "Fuente…", "Font…",
            "Expandir todo el árbol", "Expand whole tree", "Contraer todo el árbol", "Collapse whole tree", "Expandir este nodo", "Expand this node", "Contraer este nodo", "Collapse this node",
            "Siguiente pestaña", "Next tab", "Pestaña anterior", "Previous tab", "Árbol", "Tree", "Ir al editor", "Go to editor",
            // --- Herramientas / ayuda ---
            "Validar (F5)", "Validate (F5)", "Validar", "Validate", "Estadísticas del documento…", "Document statistics…", "Estadísticas", "Statistics",
            "Ajustes (Ctrl+,)", "Settings (Ctrl+,)", "Ajustes…", "Settings…", "Ajustes", "Settings",
            "Escapar selección → cadena JSON", "Escape selection → JSON string", "Desescapar selección", "Unescape selection", "Selección → Base64", "Selection → Base64",
            "Base64 → texto", "Base64 → text", "Selección → URL-encode / decode", "Selection → URL encode / decode",
            "Atajos de teclado", "Keyboard shortcuts", "Manual de uso — DSK JSON Editor", "User manual — DSK JSON Editor", "Manual de uso", "User manual",
            "Sitio web de DSK", "DSK website", "Acerca de DSK JSON Editor", "About DSK JSON Editor", "Acerca de…", "About…", "Acerca de", "About",
            // --- barra de estado / tooltips ---
            "Ruta JSON del cursor (clic para copiar)", "JSON path at cursor (click to copy)", "Clic para alternar CRLF / LF", "Click to toggle CRLF / LF",
            "Archivo", "File",
            // --- mensajes ---
            "¿Guardar los cambios de \"", "Save changes to \"", " más (usa el editor)", " more (use the editor)", " reemplazos", " replacements", " resultados", " results", " resultado", " result",
            "sin resultados", "no results", "regex inválida", "invalid regex", ")  — clic para ir", ")  — click to jump", ", columna ", ", column ", "Línea ", "Line ",
            "El documento no es JSON válido.", "The document is not valid JSON.", "JSON no válido: ", "Invalid JSON: ", "JSON válido", "Valid JSON",
            "Sugerencia: Formato → Quitar comentarios y comas finales.", "Tip: Format → Remove comments and trailing commas.", "Error de sintaxis", "Syntax error",
            "Documento muy grande: se expandieron 3 niveles.", "Large document: 3 levels were expanded.", "No existe el archivo:\n", "File not found:\n",
            "No se pudo leer el archivo:\n", "Could not read the file:\n", "No se pudo guardar:\n", "Could not save:\n", "Guardado: ", "Saved: ",
            "El archivo está en una sola línea (minificado). ¿Formatearlo para editarlo cómodamente?", "The file is on a single line (minified). Format it to edit it comfortably?",
            "Se perderán los cambios sin guardar. ¿Recargar?", "Unsaved changes will be lost. Reload?", "Claves ordenadas y formateado", "Keys sorted and formatted", "Formateado", "Formatted", "Minificado", "Minified",
            "Ya estaba así.", "It was already like that.", "No había comentarios ni comas finales.", "There were no comments or trailing commas.", "Comentarios y comas finales eliminados", "Comments and trailing commas removed",
            "JSON minificado copiado al portapapeles", "Minified JSON copied to the clipboard", "Selecciona texto primero.", "Select some text first.", "Operación no válida: ", "Invalid operation: ",
            "No se encontró \"", "Not found: \"", "\" en el árbol", "\" in the tree", "Número de línea (1 – ", "Line number (1 – ",
            "Nodos totales", "Total nodes", "Profundidad máx.", "Max depth", "Líneas: ", "Lines: ", "Tamaño: ", "Size: ", "Objetos: ", "Objects: ", "Cadenas: ", "Strings: ", "Números: ", "Numbers: ", "Booleanos: ", "Booleans: ", "Nulos: ", "Nulls: ",
            "Hecho: la app aparece ahora en «Abrir con» y en el menú contextual de los .json.\n\nWindows no permite fijar la app predeterminada por programa. ¿Abrir Configuración → Aplicaciones predeterminadas para elegir DSK JSON Editor para .json?",
            "Done: the app now appears in \"Open with\" and in the context menu of .json files.\n\nWindows does not let apps set themselves as default. Open Settings → Default apps to choose DSK JSON Editor for .json?",
            "Asociación y menú contextual eliminados.", "Association and context menu removed.", "Registro de Windows", "Windows registry", "Manual no disponible.", "Manual not available.",
            "Editar con DSK JSON Editor", "Edit with DSK JSON Editor",
            "JSON y similares", "JSON and similar", "JSON con comentarios", "JSON with comments", "Todos los archivos", "All files",
            // --- errores del analizador ---
            "Contenido inesperado después del valor raíz", "Unexpected content after the root value", "Se esperaba un valor", "A value was expected", "Anidamiento demasiado profundo", "Nesting is too deep",
            "Objeto sin cerrar", "Unclosed object", "Se esperaba una clave entre comillas dobles", "A key in double quotes was expected", "Se esperaba ':' después de la clave", "':' expected after the key",
            "Se esperaba ',' o '}'", "',' or '}' expected", "Se esperaba ',' o ']'", "',' or ']' expected", "Coma final no permitida", "Trailing comma not allowed", "Array sin cerrar", "Unclosed array",
            "Valor no válido", "Invalid value", "Cadena sin cerrar", "Unterminated string", "Secuencia \\u inválida", "Invalid \\u sequence", "Escape inválido", "Invalid escape",
            "Carácter de control en cadena (usa \\n, \\t…)", "Control character in string (use \\n, \\t…)",
            // --- diálogos ---
            "Aceptar", "OK", "Cancelar", "Cancel", "Fuente del editor:", "Editor font:", "Tamaño de letra del editor:", "Editor font size:", "Tamaño de menús y barras:", "Menu and toolbar size:",
            "Mostrar iconos en menús, submenús y barras", "Show icons in menus, submenus and toolbars",
            "Versión ", "Version ", "Editor y visor de archivos JSON para Windows", "JSON file editor and viewer for Windows",
            "Pestañas, arrastrar y soltar (también sobre el icono)", "Tabs, drag and drop (also onto the icon)", "Resaltado de sintaxis, números de línea, tema claro/oscuro", "Syntax highlighting, line numbers, light/dark theme",
            "Árbol navegable con búsqueda y rutas JSON", "Navigable tree with search and JSON paths", "Validación con línea y columna del error", "Validation with error line and column",
            "Formatear, minificar, ordenar claves, reparar JSONC", "Format, minify, sort keys, repair JSONC", "Buscar/reemplazar con regex y marcas de color", "Find/replace with regex and color marks",
            "Escapar, Base64, URL y estadísticas", "Escape, Base64, URL and statistics", "Fuentes, tamaños e iconos configurables", "Configurable fonts, sizes and icons",
            "Asociación con .json y menú contextual del Explorador", "Association with .json and Explorer context menu",
            // --- tabla de atajos ---
            "Árbol y general", "Tree & general", "Formato y herramientas", "Format & tools", "Edición", "Edit", "Vista", "View",
            "Pestaña siguiente / anterior", "Next / previous tab", "Siguiente / anterior resultado", "Next / previous result", "Mover línea arriba / abajo", "Move line up / down",
            "Sangrar / quitar sangría", "Indent / unindent", "Expandir / contraer árbol", "Expand / collapse tree", "Acercar / alejar letra", "Increase / decrease font",
            "Zoom con la rueda", "Zoom with the wheel", "Ir al editor desde el árbol", "Go to editor from the tree", "Siguiente / anterior en el buscador del árbol", "Next / previous in the tree search",
            "Ctrl+Más / Ctrl+Menos", "Ctrl+Plus / Ctrl+Minus", "Ctrl+Rueda", "Ctrl+Wheel", "Mayús", "Shift"
        };
    }

    // Todos los MessageBox del programa pasan por aquí para traducirse
    static class MessageBox
    {
        public static DialogResult Show(IWin32Window o, string text, string caption, MessageBoxButtons b, MessageBoxIcon i)
        {
            return System.Windows.Forms.MessageBox.Show(o, L.T(text), L.T(caption), b, i);
        }
    }
}

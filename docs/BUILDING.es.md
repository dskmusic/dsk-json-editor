# DSK JSON Editor — Manual de compilación

Cómo regenerar `DSKJsonEditor.exe` desde el código fuente, sin instalar nada.

## 1. Requisitos

- Windows 10 u 11.
- Nada más. Se usa el compilador de C# que Windows ya trae con .NET Framework 4:
  `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`
- No hace falta Visual Studio ni el SDK de .NET.
- Importante: ese compilador solo entiende **C# 5**. No uses `$"..."`, `?.`, `nameof`, `=>` en miembros, `out var` ni propiedades autoinicializadas.

## 2. Estructura

```
dsk-json-editor/
  DSKJsonEditor.exe        resultado de la compilación (no se versiona; va en las Releases)
  README.md / README.es.md
  LICENSE
  .github/workflows/build.yml   compila en GitHub y publica la Release al subir una etiqueta v*
  docs/
    USER_GUIDE.es.md       manual de uso en español (incrustado en el exe)
    USER_GUIDE.en.md       manual de uso en inglés (incrustado en el exe)
    BUILDING.es.md         este archivo
    screenshots/           capturas del README
  examples/example.json    JSON de prueba
  src/
    Json.cs                parser, formateador, tokenizador, ruta JSON
    Ui.cs                  controles propios: editor, gutter, pestañas, temas, ajustes
    I18n.cs                idiomas (tabla de traducción ES→EN) y MessageBox traducido
    Main.cs                ventana principal, menús, árbol, buscar, diálogos
    app.ico                icono (varios tamaños, PNG dentro)
    app.manifest           DPI y estilos visuales
    build.bat              script de compilación
```

## 3. Compilar

Abre una terminal en la carpeta `src` y ejecuta:

```
build.bat
```

Si no hay mensajes de error, aparece `..\DSKJsonEditor.exe` actualizado. Cierra antes la app si está abierta: Windows no deja sobrescribir un `.exe` en uso.

Contenido de `build.bat`:

```
csc /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:app.ico /win32manifest:app.manifest /resource:app.ico,app.ico /resource:..\docs\USER_GUIDE.es.md,manual.md /resource:..\docs\USER_GUIDE.en.md,manual_en.md /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /out:..\DSKJsonEditor.exe Json.cs Ui.cs I18n.cs Main.cs
```

Qué hace cada opción:

- `/target:winexe`: aplicación de ventanas, sin consola.
- `/codepage:65001`: lee los `.cs` como UTF-8. Si se omite, las tildes y los símbolos salen rotos.
- `/win32icon:app.ico`: icono del archivo `.exe` en el Explorador.
- `/win32manifest:app.manifest`: DPI y estilos visuales de Windows.
- `/resource:app.ico,app.ico`: incrusta el icono para la ventana y el «Acerca de».
- `/resource:..\docs\USER_GUIDE.es.md,manual.md` y `...en.md,manual_en.md`: incrustan los manuales de uso (español e inglés); se abren con Mayús+F1 según el idioma.
- `/r:`: ensamblados de .NET que se usan.

## 4. Cambios habituales

- **Web del «Acerca de»**: en `Main.cs`, la constante `WebUrl` al inicio de la clase `MainForm`.
- **Versión**: la constante `Ver` junto a `WebUrl`.
- **Colores del tema**: `Th.Light` y `Th.DarkT` en `Ui.cs`.
- **Iconos del menú**: el diccionario `IconMap` en `Main.cs` asocia el texto de cada opción con un código de la fuente «Segoe Fluent Icons» (o «Segoe MDL2 Assets» en Windows 10). Si cambias el texto de una opción, cámbialo también ahí.
- **Atajos**: se definen en `BuildUI()` con `M("texto", Keys..., acción)`. La tabla de F1 está en `Shortcuts()` y hay que mantenerla a mano.
- **Idiomas**: el código está escrito en español. `I18n.cs` contiene la tabla `P` de pares español→inglés; en inglés, todo texto visible (menús, mensajes, diálogos) pasa por `L.T()`, que sustituye frases (la más larga primero). Si añades un texto nuevo en español, añade su par en `P`; si no, saldrá en español también en inglés. Los `MessageBox` ya se traducen solos. El modo se guarda como `lang=0/1/2` (auto/es/en) en settings.ini.
- **Manual de uso**: edita `docs/USER_GUIDE.es.md` (y `docs/USER_GUIDE.en.md`) y recompila. El visor entiende `#`, `##`, `###`, listas con `-`, bloques de código y `**negrita**`; no tablas.
- **Icono**: reemplaza `src\app.ico` (ico con tamaños 16, 24, 32, 48, 64, 128 y 256) y recompila.

## 5. Regenerar el icono

Se dibuja por código con PowerShell y `System.Drawing`: un cuadrado redondeado con degradado índigo→azul, el texto `{ }` en blanco y tres puntos de color. Escribe un `.ico` con entradas PNG. Para cambiarlo es más cómodo usar cualquier editor de iconos y guardar un `.ico` multitamaño en `src\app.ico`.

## 6. Problemas típicos

- **No se pudo sobrescribir el exe**: la app sigue abierta. Ciérrala o ejecuta `taskkill /f /im DSKJsonEditor.exe`.
- **Error CS1056 / caracteres raros**: falta `/codepage:65001` o el archivo no se guardó como UTF-8.
- **Error por sintaxis moderna** (`$"..."`, `?.`): reescríbelo en C# 5.
- **Los iconos salen como cuadrados**: el sistema no tiene la fuente de iconos. En Windows 10/11 siempre existe; si falla, desactiva los iconos en Ajustes.
- **Windows Defender/SmartScreen avisa al ejecutar**: es normal en un `.exe` sin firmar digitalmente. Elige «Más información → Ejecutar de todas formas».

## 7. Detalles internos útiles

- Editor: `RichTextBox` (RichEdit 5). El resaltado solo colorea la parte visible, usando mensajes de Windows, y suspende el historial de deshacer mediante la interfaz COM `ITextDocument` para que el resaltado no contamine Ctrl+Z.
- Marcas de color: color de fondo de los caracteres; el valor «auto» las borra.
- Instancia única: un `Mutex` con nombre y una tubería con nombre (`DSKJsonEditorPipe`) por la que la segunda ejecución envía las rutas a la primera.
- Ajustes: `%APPDATA%\DSKJsonEditor\settings.ini`.
- Asociación de archivos: claves en `HKCU\Software\Classes` (ProgID `DSKJsonEditor.json` y entradas `SystemFileAssociations\.json\shell`).
- Pruebas: no hay proyecto de pruebas. Para comprobar parser y formateador, compila `Json.cs` junto a un `Main` mínimo que llame a `JP.Parse`, `JP.Emit` y `JP.Repair` y compare resultados.

## 8. Publicar una versión (GitHub Actions)

- El workflow `.github/workflows/build.yml` compila en cada push y pull request, y guarda el exe como artefacto.
- Para publicar una Release: cambia `Ver` en `src/Main.cs` si procede, haz commit y sube una etiqueta: `git tag v1.1.0 && git push origin v1.1.0`.
- El workflow compila y crea la Release con `DSKJsonEditor.exe`, su SHA-256 y el ejemplo.

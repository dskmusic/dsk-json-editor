<div align="center">

<img src="docs/screenshots/icon.png" width="96" alt="Icono de DSK JSON Editor">

# DSK JSON Editor

**Visor y editor de JSON rápido y portable para Windows.** Un único `.exe` pequeño, sin instalador ni dependencias.

[![Build](https://github.com/dskmusic/dsk-json-editor/actions/workflows/build.yml/badge.svg)](https://github.com/dskmusic/dsk-json-editor/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/dskmusic/dsk-json-editor)](https://github.com/dskmusic/dsk-json-editor/releases/latest)
[![Licencia: MIT](https://img.shields.io/badge/licencia-MIT-blue.svg)](LICENSE)
![Plataforma](https://img.shields.io/badge/plataforma-Windows%2010%2F11-0078d4)

[English](README.md) · **Español**

<img src="docs/screenshots/main-dark.es.png" alt="DSK JSON Editor — tema oscuro">

</div>

## Descarga

Descarga **`DSKJsonEditor.exe`** de la [última release](https://github.com/dskmusic/dsk-json-editor/releases/latest) y ejecútalo. Nada más.

> El ejecutable no está firmado digitalmente, así que SmartScreen de Windows puede avisar la primera vez: *Más información → Ejecutar de todas formas*. Cada release incluye el checksum SHA-256.

## Características

- **Pestañas** y **arrastrar y soltar**: suelta `.json` sobre la ventana, la barra de pestañas o el icono del `.exe`. Abrir otro archivo reutiliza la ventana ya abierta.
- **Resaltado de sintaxis**, números de línea, autoindentado, ajuste de línea y zoom (Ctrl+rueda).
- **Tema claro y oscuro** (o el de Windows), con barra de título oscura.
- **Árbol navegable** con búsqueda, rutas JSON (`$.usuarios[1].nombre`) y copiar clave/valor/ruta.
- **Validación** con línea y columna exactas del error, marcado en el margen.
- **Formatear, minificar, ordenar claves**, 2/4 espacios o tabulaciones, y reparar JSONC (quitar comentarios y comas finales).
- **Buscar y reemplazar** con expresiones regulares, ir a línea, duplicar/eliminar/mover líneas.
- **Marcas de color** para resaltar líneas o selecciones.
- **Herramientas**: escapar/desescapar cadenas, Base64, URL encode/decode, copia minificada, estadísticas del documento.
- **Interfaz configurable**: fuente y tamaño del editor, tamaño de menús y barras, iconos opcionales, **español / inglés** (automático o manual).
- **Integración con Windows**: «Abrir con» y entrada en el menú contextual del Explorador (por usuario, sin administrador).
- Conserva la **codificación** (UTF-8, BOM, UTF-16) y los **saltos de línea** (CRLF/LF).
- Todo se recuerda entre sesiones en `%APPDATA%\DSKJsonEditor\settings.ini`.

## Capturas

| Tema claro | Ajustes |
|---|---|
| <img src="docs/screenshots/main-light.png"> | <img src="docs/screenshots/settings-dark.png"> |

| Atajos de teclado | Acerca de |
|---|---|
| <img src="docs/screenshots/shortcuts-dark.png"> | <img src="docs/screenshots/about-dark.png"> |

*(Las capturas de ventana están en inglés; la aplicación se muestra en español si Windows está en español o lo eliges en Ajustes.)*

## Inicio rápido

1. Ejecuta `DSKJsonEditor.exe`, o arrastra un `.json` sobre él.
2. *Archivo → Asociar .json con esta aplicación…* para tener «Abrir con» y la entrada del menú contextual.
3. Pulsa **F1** para la tabla de atajos y **Mayús+F1** para el manual integrado.

Pruébalo con [`examples/example.json`](examples/example.json).

### Atajos útiles

| Acción | Atajo |
|---|---|
| Formatear / Minificar / Ordenar claves | `Ctrl+Mayús+F` / `Ctrl+Mayús+M` / `Ctrl+Mayús+O` |
| Validar | `F5` |
| Buscar / Reemplazar / Ir a línea | `Ctrl+F` / `Ctrl+H` / `Ctrl+G` |
| Mostrar/ocultar árbol | `F4` |
| Ajustes | `Ctrl+,` |
| Duplicar / eliminar / mover línea | `Ctrl+D` / `Ctrl+Mayús+K` / `Alt+↑↓` |

## Compilar desde el código

No hace falta Visual Studio ni SDK: usa el compilador de C# que trae Windows (.NET Framework 4, **C# 5**).

```bat
cd src
build.bat
```

Genera `DSKJsonEditor.exe` en la raíz del repositorio. Más detalles: [docs/BUILDING.es.md](docs/BUILDING.es.md).

Un workflow de GitHub Actions compila cada push y, al subir una etiqueta como `v1.1.0`, publica una release con el ejecutable y su checksum.

## Documentación

- [Guía de uso (español)](docs/USER_GUIDE.es.md) · [User guide (English)](docs/USER_GUIDE.en.md) — también integrada en la app (*Ayuda → Manual de uso*).

## Licencia

[MIT](LICENSE) © 2026 DSK

<div align="center">

Made with ♥ by [DSK](https://www.dskmusic.com/dsk_dev_redirect.php)

</div>
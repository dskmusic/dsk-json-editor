# DSK JSON Editor — User manual

JSON file editor and viewer for Windows. A single `.exe`, no installation. Made with ♥ by DSK.

## 1. Opening files

- Drag one or more `.json` files onto the `.exe` icon, onto the window or onto the tab bar.
- File → Open (Ctrl+O), or File → Recent files (the last 12 are kept).
- If the app is already running and you launch another file (double click, "Open with", drag onto the icon), it opens as a new tab in the same window.
- If you open a large file on a single line (minified), the app offers to format it.
- The encoding (UTF-8, UTF-8 with BOM, UTF-16) and the line ending (CRLF/LF) are detected and preserved when saving.

## 2. Tabs

- Each file lives in its own tab. A colored dot means unsaved changes.
- Middle click or the X closes the tab. Right click: close others, close all, copy path, open folder.
- Ctrl+Tab and Ctrl+Shift+Tab switch tabs. The + button creates a new document.
- Closing with pending changes asks whether to save.

## 3. The editor

- Syntax highlighting: keys, strings, numbers, true/false/null, punctuation and comments.
- Line numbers (View → Line numbers). The line with the syntax error is marked in red.
- Auto-indent on Enter; between `{}` or `[]` it creates the indented middle line.
- Tab inserts the indentation; with several lines selected it indents them. Shift+Tab unindents.
- Paste always pastes plain text (no formatting).
- Word wrap: View → Word wrap.
- Lines: Ctrl+D duplicates, Ctrl+Shift+K deletes, Alt+↑ and Alt+↓ move.
- Ctrl+G: go to a line.

## 4. Validation

- The app analyzes the document a moment after you stop typing.
- Status bar, on the left: "Valid JSON" or the error with line and column. Click the message to jump to the error.
- F5 (Tools → Validate) forces validation and shows statistics.
- The parser is strict: no trailing commas, comments or single quotes. To fix them use Format → Remove comments and trailing commas.

## 5. Formatting

- Format (Ctrl+Shift+F): beautifies with the chosen indentation.
- Minify (Ctrl+Shift+M): removes all extra whitespace.
- Sort keys (Ctrl+Shift+O): sorts keys A→Z at every level and formats.
- Format → Indentation: 2 spaces, 4 spaces or tab.
- Format → Simple arrays on one line: `[1, 2, 3]` instead of one element per line.
- Numbers and strings are copied exactly as they were: no precision is lost and escapes are not altered.
- Note: formatting rewrites the whole text, so color marks are lost.

## 6. Tree panel

- On the right (F4 shows or hides it). Shows the structure with the number of items of each object or array.
- Selecting a node makes the editor jump to that position.
- Enter or double click on a node moves focus to the editor.
- Search box: searches keys and values. Enter = next, Shift+Enter = previous.
- Buttons +, – and ▼: expand, collapse and find next.
- Right click: copy path, key, value or formatted value; expand or collapse the node.
- Nodes load when expanded. A list of more than 5000 items shows the first 5000; the rest can be seen in the editor.

## 7. JSON path and status bar

- Path at the cursor: for example `$.users[1].name`. Click to copy it.
- Line and column, size, encoding and line ending type. Click CRLF/LF to toggle it.

## 8. Find and replace

- Ctrl+F opens the bottom bar; Ctrl+H focuses the replace field.
- Buttons: ▲ previous, ▼ next, Aa match case, .* use regular expressions.
- With regex, the replacement accepts groups such as `$1`.
- Enter finds the next one; Esc closes the bar. The number of results is shown.
- "All" replaces everything at once and can be undone with Ctrl+Z.

## 9. Color marks

- Edit → Mark selection / line (or right click → Mark): 6 colors.
- With no selection, it marks the whole line.
- Remove mark from selection, or Remove all marks.
- Marks are visual only: they are not saved in the file.

## 10. Tools

- Escape selection: turns the selected text into a valid JSON string, with its quotes.
- Unescape selection: the inverse operation.
- Base64 in both directions, and URL encode/decode.
- Copy minified JSON to the clipboard.
- Statistics: objects, arrays, strings, numbers, booleans, nulls, depth and size.

## 11. Settings and appearance

- Tools → Settings (Ctrl+,): editor font, editor font size, menu and toolbar size, theme, language and show or hide icons.
- Theme: light, dark or same as Windows. Also in View → Theme and with the Light/Dark button.
- Language: Automatic (follows the system: Spanish if Windows is in Spanish, English otherwise), Español or English. The change is immediate.
- Editor zoom: Ctrl+wheel, Ctrl+Plus, Ctrl+Minus, Ctrl+0 for the original size.
- View → Always on top keeps the window above the others.
- Everything is remembered between sessions (see section 13).

## 12. Windows integration

- File → Associate .json with this app: adds it to "Open with" and creates the "Edit with DSK JSON Editor" entry in the Explorer context menu. It only touches your user (HKCU) and does not need administrator rights.
- Windows does not let apps set themselves as default: the app opens Settings → Default apps so you can choose it yourself.
- File → Remove association and context menu undoes it.
- If you move the `.exe` to another folder, associate it again.

## 13. Where data is stored

- Settings file: `%APPDATA%\DSKJsonEditor\settings.ini` (plain text, one `key=value` line each).
- It holds the theme, language, font, sizes, icons, indentation, recent files and window position.
- To restore factory values, close the app and delete that file.

## 14. Help

- F1: keyboard shortcuts table. Shift+F1: this manual. Help → About: version and link to DSK's website.

## 15. Known limits

- Highlighting is disabled in documents of more than 8 million characters.
- Files of many MB on a single unformatted line are slow in the editor: format them first.
- Replacing the whole text (format, replace all with regex) loses color marks.

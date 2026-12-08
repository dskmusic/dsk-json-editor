using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace DskJson
{
    enum K { Obj, Arr, Str, Num, Bool, Null }

    class JN
    {
        public K Kind; public string Key;
        public int KS, KE, S, E, Idx, Id;
        public JN P; public List<JN> C = new List<JN>();
        public int Start { get { return P != null && P.Kind == K.Obj ? KS : S; } }
    }

    class JErr : Exception { public int Pos; public JErr(string m, int p) : base(m) { Pos = p; } }

    class JP
    {
        string t; int i; List<JN> flat;
        static readonly Regex NumRe = new Regex(@"\G-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?", RegexOptions.CultureInvariant);

        public static JN Parse(string s, List<JN> flat)
        {
            var p = new JP(); p.t = s; p.flat = flat; p.Ws();
            JN n = p.Val(null, 0, 0); p.Ws();
            if (p.i < s.Length) throw new JErr("Contenido inesperado después del valor raíz", p.i);
            return n;
        }

        void Ws() { while (i < t.Length && (t[i] == ' ' || t[i] == '\t' || t[i] == '\n' || t[i] == '\r')) i++; }

        JN Val(JN parent, int idx, int d)
        {
            if (i >= t.Length) throw new JErr("Se esperaba un valor", i);
            if (d > 500) throw new JErr("Anidamiento demasiado profundo", i);
            var n = new JN(); n.P = parent; n.Idx = idx; n.S = i; n.KS = i; n.Id = flat.Count; flat.Add(n);
            char c = t[i];
            if (c == '{')
            {
                n.Kind = K.Obj; i++; Ws();
                if (i < t.Length && t[i] == '}') i++;
                else for (int k = 0; ; k++)
                    {
                        Ws();
                        if (i >= t.Length) throw new JErr("Objeto sin cerrar", n.S);
                        if (t[i] != '"') throw new JErr("Se esperaba una clave entre comillas dobles", i);
                        int ks = i; string raw = Str(); int ke = i; Ws();
                        if (i >= t.Length || t[i] != ':') throw new JErr("Se esperaba ':' después de la clave", i);
                        i++; Ws();
                        var ch = Val(n, k, d + 1); ch.Key = Unq(raw); ch.KS = ks; ch.KE = ke; n.C.Add(ch); Ws();
                        if (i >= t.Length) throw new JErr("Objeto sin cerrar", n.S);
                        if (t[i] == ',') { int cp = i; i++; Ws(); if (i < t.Length && t[i] == '}') throw new JErr("Coma final no permitida", cp); continue; }
                        if (t[i] == '}') { i++; break; }
                        throw new JErr("Se esperaba ',' o '}'", i);
                    }
            }
            else if (c == '[')
            {
                n.Kind = K.Arr; i++; Ws();
                if (i < t.Length && t[i] == ']') i++;
                else for (int k = 0; ; k++)
                    {
                        Ws();
                        if (i >= t.Length) throw new JErr("Array sin cerrar", n.S);
                        n.C.Add(Val(n, k, d + 1)); Ws();
                        if (i >= t.Length) throw new JErr("Array sin cerrar", n.S);
                        if (t[i] == ',') { int cp = i; i++; Ws(); if (i < t.Length && t[i] == ']') throw new JErr("Coma final no permitida", cp); continue; }
                        if (t[i] == ']') { i++; break; }
                        throw new JErr("Se esperaba ',' o ']'", i);
                    }
            }
            else if (c == '"') { n.Kind = K.Str; Str(); }
            else if (string.CompareOrdinal(t, i, "true", 0, 4) == 0) { n.Kind = K.Bool; i += 4; }
            else if (string.CompareOrdinal(t, i, "false", 0, 5) == 0) { n.Kind = K.Bool; i += 5; }
            else if (string.CompareOrdinal(t, i, "null", 0, 4) == 0) { n.Kind = K.Null; i += 4; }
            else
            {
                var m = NumRe.Match(t, i);
                if (!m.Success) throw new JErr("Valor no válido", i);
                n.Kind = K.Num; i += m.Length;
            }
            n.E = i;
            return n;
        }

        string Str()
        {
            int s = i; i++;
            for (; ; )
            {
                if (i >= t.Length) throw new JErr("Cadena sin cerrar", s);
                char c = t[i];
                if (c == '"') { i++; break; }
                if (c == '\\')
                {
                    if (i + 1 >= t.Length) throw new JErr("Cadena sin cerrar", s);
                    char e = t[i + 1];
                    if ("\"\\/bfnrt".IndexOf(e) >= 0) i += 2;
                    else if (e == 'u')
                    {
                        if (i + 6 > t.Length || !Regex.IsMatch(t.Substring(i + 2, 4), "^[0-9a-fA-F]{4}$")) throw new JErr("Secuencia \\u inválida", i);
                        i += 6;
                    }
                    else throw new JErr("Escape inválido '\\" + e + "'", i);
                }
                else if (c < ' ') throw new JErr("Carácter de control en cadena (usa \\n, \\t…)", i);
                else i++;
            }
            return t.Substring(s, i - s);
        }

        public static string Unq(string raw)
        {
            if (raw.IndexOf('\\') < 0) return raw.Substring(1, raw.Length - 2);
            var sb = new StringBuilder();
            for (int i = 1; i < raw.Length - 1; i++)
            {
                char c = raw[i];
                if (c != '\\') { sb.Append(c); continue; }
                char e = raw[++i];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(raw.Substring(i + 1, 4), 16)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            return sb.ToString();
        }

        public static string Esc(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default: if (c < ' ') sb.Append("\\u" + ((int)c).ToString("x4")); else sb.Append(c); break;
                }
            }
            return sb.Append('"').ToString();
        }

        public static string Emit(JN root, string src, string ind, bool compactArr, bool sort, bool mini)
        {
            var sb = new StringBuilder(src.Length);
            Emit(root, src, sb, ind, 0, compactArr, sort, mini);
            return sb.ToString();
        }

        static void Emit(JN n, string src, StringBuilder sb, string ind, int lvl, bool cmp, bool sort, bool mini)
        {
            if (n.Kind != K.Obj && n.Kind != K.Arr) { sb.Append(src, n.S, n.E - n.S); return; }
            bool obj = n.Kind == K.Obj;
            char o = obj ? '{' : '[', c = obj ? '}' : ']';
            if (n.C.Count == 0) { sb.Append(o).Append(c); return; }
            IList<JN> ch = n.C;
            if (sort && obj) ch = n.C.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Key, StringComparer.Ordinal).ToList();
            bool inl = !mini && cmp && !obj && ch.All(x => x.Kind != K.Obj && x.Kind != K.Arr);
            bool nl = !mini && !inl;
            sb.Append(o);
            if (nl) sb.Append('\n');
            for (int k = 0; k < ch.Count; k++)
            {
                var x = ch[k];
                if (nl) for (int q = 0; q <= lvl; q++) sb.Append(ind);
                else if (inl && k > 0) sb.Append(' ');
                if (obj) sb.Append(src, x.KS, x.KE - x.KS).Append(mini ? ":" : ": ");
                Emit(x, src, sb, ind, lvl + 1, cmp, sort, mini);
                if (k < ch.Count - 1) sb.Append(',');
                if (nl) sb.Append('\n');
            }
            if (nl) for (int q = 0; q < lvl; q++) sb.Append(ind);
            sb.Append(c);
        }

        public static string PathOf(JN j)
        {
            var parts = new List<string>();
            for (var x = j; x.P != null; x = x.P)
                parts.Add(x.P.Kind == K.Arr ? "[" + x.Idx + "]" :
                    Regex.IsMatch(x.Key, @"^[A-Za-z_$][A-Za-z0-9_$]*$") ? "." + x.Key : "[\"" + x.Key.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"]");
            parts.Reverse();
            return "$" + string.Concat(parts.ToArray());
        }

        // Nodo más profundo que contiene la posición
        public static JN Deepest(JN root, int pos)
        {
            var n = root;
            for (; ; )
            {
                var c = n.C; int lo = 0, hi = c.Count - 1, f = -1;
                while (lo <= hi) { int m = (lo + hi) / 2; if (c[m].Start <= pos) { f = m; lo = m + 1; } else hi = m - 1; }
                if (f < 0 || pos > c[f].E) return n;
                n = c[f];
            }
        }

        public static void LineCol(string t, int pos, out int ln, out int col)
        {
            ln = 1; int ls = 0; if (pos > t.Length) pos = t.Length;
            for (int k = 0; k < pos; k++) if (t[k] == '\n') { ln++; ls = k + 1; }
            col = pos - ls + 1;
        }

        // Tokenizador tolerante para colorear: [inicio, largo, tipo] (0 clave,1 cadena,2 número,3 literal,4 puntuación,5 comentario)
        public static List<int> Tokens(string t)
        {
            var r = new List<int>(); int i = 0, n = t.Length;
            while (i < n)
            {
                char c = t[i];
                if (c == '"')
                {
                    int s = i++;
                    while (i < n) { char d = t[i]; if (d == '\\') i += 2; else if (d == '"') { i++; break; } else if (d == '\n') break; else i++; }
                    if (i > n) i = n;
                    int j = i; while (j < n && (t[j] == ' ' || t[j] == '\t' || t[j] == '\r' || t[j] == '\n')) j++;
                    r.Add(s); r.Add(i - s); r.Add(j < n && t[j] == ':' ? 0 : 1);
                }
                else if (c == '/' && i + 1 < n && (t[i + 1] == '/' || t[i + 1] == '*'))
                {
                    int s = i;
                    if (t[i + 1] == '/') { while (i < n && t[i] != '\n') i++; }
                    else { int e = t.IndexOf("*/", i + 2, StringComparison.Ordinal); i = e < 0 ? n : e + 2; }
                    r.Add(s); r.Add(i - s); r.Add(5);
                }
                else if (c == '-' || (c >= '0' && c <= '9'))
                {
                    int s = i++; while (i < n && (char.IsLetterOrDigit(t[i]) || t[i] == '.' || t[i] == '+' || t[i] == '-')) i++;
                    r.Add(s); r.Add(i - s); r.Add(2);
                }
                else if (char.IsLetter(c))
                {
                    int s = i++; while (i < n && char.IsLetter(t[i])) i++;
                    r.Add(s); r.Add(i - s); r.Add(3);
                }
                else if (c == '{' || c == '}' || c == '[' || c == ']' || c == ',' || c == ':') { r.Add(i); r.Add(1); r.Add(4); i++; }
                else i++;
            }
            return r;
        }

        // Quita comentarios y comas finales (JSONC → JSON)
        public static string Repair(string t)
        {
            var sb = new StringBuilder(); int i = 0, n = t.Length;
            while (i < n)
            {
                char c = t[i];
                if (c == '"') { int s = i++; while (i < n) { if (t[i] == '\\') i += 2; else if (t[i++] == '"') break; } if (i > n) i = n; sb.Append(t, s, i - s); }
                else if (c == '/' && i + 1 < n && t[i + 1] == '/') { while (i < n && t[i] != '\n') i++; }
                else if (c == '/' && i + 1 < n && t[i + 1] == '*') { int e = t.IndexOf("*/", i + 2, StringComparison.Ordinal); i = e < 0 ? n : e + 2; }
                else sb.Append(t[i++]);
            }
            t = sb.ToString(); sb.Length = 0; i = 0; n = t.Length;
            while (i < n)
            {
                char c = t[i];
                if (c == '"') { int s = i++; while (i < n) { if (t[i] == '\\') i += 2; else if (t[i++] == '"') break; } if (i > n) i = n; sb.Append(t, s, i - s); }
                else if (c == ',')
                {
                    int j = i + 1; while (j < n && char.IsWhiteSpace(t[j])) j++;
                    if (j < n && (t[j] == '}' || t[j] == ']')) i++; else sb.Append(t[i++]);
                }
                else sb.Append(t[i++]);
            }
            return sb.ToString();
        }
    }
}

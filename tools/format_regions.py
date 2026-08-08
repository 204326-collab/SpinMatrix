"""
Reorganiza los archivos .cs del proyecto al formato de presentacion:

  - Elimina los comentarios (de linea, de bloque y XML ///), respetando el
    contenido de las cadenas de texto (p. ej. "http://localhost:8000").
  - Agrupa los miembros de cada clase en secciones delimitadas por banners de
    asteriscos, con #region para poder colapsarlas en Visual Studio.

No reordena miembros: solo marca los limites de las secciones que ya existen,
de modo que el codigo compilado sigue siendo exactamente el mismo.

Uso:  python tools/format_regions.py [--check]
"""

import os
import re
import sys

WIDTH = 66
ORDER_LABELS = {
    "campo": "Atributos",
    "constructor": "Constructores",
    "propiedad": "Propiedades",
    "indexador": "Indexadores",
    "evento": "Eventos",
    "metodo": "Metodos",
    "tipo": "Tipos anidados",
}


# ----------------------------------------------------------------------------
# 1. Eliminacion de comentarios respetando cadenas
# ----------------------------------------------------------------------------

def strip_comments(src: str) -> str:
    out = []
    i = 0
    n = len(src)
    while i < n:
        c = src[i]
        nxt = src[i + 1] if i + 1 < n else ""

        # cadena verbatim @"..."  ("" escapa la comilla)
        if c == "@" and nxt == '"':
            out.append(src[i:i + 2])
            i += 2
            while i < n:
                if src[i] == '"':
                    if i + 1 < n and src[i + 1] == '"':
                        out.append('""')
                        i += 2
                        continue
                    out.append('"')
                    i += 1
                    break
                out.append(src[i])
                i += 1
            continue

        # cadena normal (incluye interpoladas $"...")
        if c == '"':
            out.append(c)
            i += 1
            while i < n:
                if src[i] == "\\":
                    out.append(src[i:i + 2])
                    i += 2
                    continue
                out.append(src[i])
                if src[i] == '"':
                    i += 1
                    break
                i += 1
            continue

        # literal de caracter
        if c == "'":
            out.append(c)
            i += 1
            while i < n:
                if src[i] == "\\":
                    out.append(src[i:i + 2])
                    i += 2
                    continue
                out.append(src[i])
                if src[i] == "'":
                    i += 1
                    break
                i += 1
            continue

        # comentario de linea
        if c == "/" and nxt == "/":
            while i < n and src[i] != "\n":
                i += 1
            continue

        # comentario de bloque
        if c == "/" and nxt == "*":
            i += 2
            while i + 1 < n and not (src[i] == "*" and src[i + 1] == "/"):
                i += 1
            i += 2
            continue

        out.append(c)
        i += 1

    # limpiar lineas que quedaron vacias tras quitar el comentario
    lines = "".join(out).split("\n")
    kept = [ln for ln in lines if ln.strip() != "" or True]
    cleaned = []
    for ln in kept:
        cleaned.append("" if ln.strip() == "" else ln.rstrip())
    # colapsar multiples lineas en blanco consecutivas
    result = []
    blank = False
    for ln in cleaned:
        if ln == "":
            if blank:
                continue
            blank = True
        else:
            blank = False
        result.append(ln)
    return "\n".join(result)


# ----------------------------------------------------------------------------
# 2. Analisis de miembros y construccion de secciones
# ----------------------------------------------------------------------------

def rule(indent: str) -> str:
    return f"{indent}//" + "*" * WIDTH


def star_line(text: str, indent: str) -> str:
    return f"{indent}//" + f" {text} ".center(WIDTH, "*")


def open_region(label: str, indent: str) -> list:
    return [
        f"{indent}#region {label}",
        rule(indent),
        star_line("begin region", indent),
        star_line(label, indent),
        rule(indent),
        "",
    ]


def close_region(indent: str) -> list:
    return [
        "",
        rule(indent),
        star_line("end region", indent),
        rule(indent),
        f"{indent}#endregion",
    ]


DECL_ATTR = re.compile(r"^\s*\[")
KEYWORDS_TYPE = re.compile(r"\b(class|record|struct|interface|enum)\b")


def classify(decl: str, type_name: str, chunk: list | None = None) -> str:
    """
    Clasifica un miembro. La regla decisiva es donde termina la firma:
    si lo que precede a '=>' o a '{' cierra un parentesis, es un metodo;
    si no, es una propiedad (o un campo cuando solo hay una asignacion).
    """
    s = decl.strip()
    whole = " ".join(l.strip() for l in chunk) if chunk else s

    # solo la firma (antes del cuerpo), para no confundirse con el contenido
    firma = whole.split("{")[0] if "{" in whole else whole

    if re.search(r"\bthis\s*\[", s):
        return "indexador"
    if KEYWORDS_TYPE.search(firma):
        return "tipo"
    if re.search(r"\bevent\b", s):
        return "evento"
    if re.match(rf"^[\w\s]*\b{re.escape(type_name)}\s*\(", s):
        return "constructor"

    if "=>" in whole:
        head = whole.split("=>")[0].rstrip()
        if head.endswith(")"):
            return "metodo"
        return "campo" if "=" in head else "propiedad"

    if "{" in whole:
        sig = whole.split("{")[0].rstrip()
        if sig.endswith(")"):
            return "metodo"
        # '=' antes de la llave: es un inicializador de coleccion, no un accesor
        if sig.endswith("="):
            return "campo"
        return "propiedad"

    return "campo"


def split_members(body_lines: list, type_name: str) -> list:
    """Devuelve [(categoria, [lineas])] para el cuerpo de un tipo."""
    members = []
    current = []
    pending_attrs = []
    depth = 0
    attr_depth = 0
    decl_line = None

    for ln in body_lines:
        stripped = ln.strip()

        if not current and not pending_attrs and stripped == "":
            members.append(("blank", [ln]))
            continue

        # atributos: pueden ocupar varias lineas, se consumen hasta cerrar el corchete
        if not current and depth == 0 and (attr_depth > 0 or DECL_ATTR.match(ln)):
            pending_attrs.append(ln)
            attr_depth += ln.count("[") - ln.count("]")
            if attr_depth < 0:
                attr_depth = 0
            continue

        if not current:
            current = pending_attrs + [ln]
            pending_attrs = []
            decl_line = stripped
        else:
            current.append(ln)

        depth += ln.count("{") - ln.count("}")

        ends = False
        if depth <= 0:
            if "{" in "".join(current):
                ends = stripped.endswith("}") or stripped.endswith("};")
            else:
                ends = stripped.endswith(";")
        if ends:
            members.append((classify(decl_line or "", type_name, current), current))
            current = []
            depth = 0
            decl_line = None

    if pending_attrs:
        members.append(("blank", pending_attrs))
    if current:
        members.append((classify(decl_line or "", type_name, current), current))
    return members


TYPE_DECL = re.compile(
    r"^(?P<indent>\s*)(?P<mods>(public|internal|sealed|static|abstract|partial|private|protected|\s)*)"
    r"(?P<kind>class|record|struct|interface)\s+(?P<name>\w+)")


def process(src: str) -> str:
    src = strip_comments(src)
    # quitar regiones previas para que volver a ejecutar el script no las duplique
    src = "\n".join(l for l in src.split("\n")
                    if not re.match(r"^\s*#(region|endregion)\b", l))
    lines = src.split("\n")
    out = []
    i = 0
    n = len(lines)

    while i < n:
        ln = lines[i]
        m = TYPE_DECL.match(ln)
        # solo tipos con cuerpo en llaves (no records de una linea)
        if m and not ln.rstrip().endswith(";"):
            indent = m.group("indent")
            name = m.group("name")
            # localizar la llave de apertura
            j = i
            while j < n and "{" not in lines[j]:
                if lines[j].rstrip().endswith(";"):
                    break
                j += 1
            if j >= n or "{" not in lines[j]:
                out.append(ln)
                i += 1
                continue

            out.extend(lines[i:j + 1])
            # cuerpo del tipo
            depth = 1
            k = j + 1
            body = []
            while k < n and depth > 0:
                depth += lines[k].count("{") - lines[k].count("}")
                if depth == 0:
                    break
                body.append(lines[k])
                k += 1

            member_indent = indent + "    "
            out.extend(build_body(body, name, member_indent))
            out.append(lines[k] if k < n else "}")
            i = k + 1
            continue

        out.append(ln)
        i += 1

    text = "\n".join(out)
    text = re.sub(r"\n{3,}", "\n\n", text)
    return text.rstrip() + "\n"


def build_body(body: list, type_name: str, indent: str) -> list:
    members = split_members(body, type_name)
    result = []
    current_cat = None

    for cat, chunk in members:
        if cat == "blank":
            continue
        if cat != current_cat:
            if current_cat is not None:
                result.extend(close_region(indent))
                result.append("")
            result.extend(open_region(ORDER_LABELS.get(cat, "Miembros"), indent))
            current_cat = cat
        else:
            result.append("")
        result.extend(chunk)

    if current_cat is not None:
        result.extend(close_region(indent))
    return result


def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    targets = []
    for proj in ("ImageLabApp.Core", "ImageLabApp.CvOps", "ImageLabApp.Capture",
                 "ImageLabApp.Mqtt", "ImageLabApp.Inference", "ImageLabApp.UI"):
        for dirpath, dirnames, filenames in os.walk(os.path.join(root, proj)):
            dirnames[:] = [d for d in dirnames if d not in ("bin", "obj")]
            for f in filenames:
                if f.endswith(".cs") and not f.endswith(".g.cs"):
                    targets.append(os.path.join(dirpath, f))

    only = sys.argv[1:] or None
    for path in targets:
        if only and not any(o in path for o in only):
            continue
        with open(path, "r", encoding="utf-8") as fh:
            src = fh.read()
        new = process(src)
        with open(path, "w", encoding="utf-8") as fh:
            fh.write(new)
        print("formateado:", os.path.relpath(path, root))


if __name__ == "__main__":
    main()

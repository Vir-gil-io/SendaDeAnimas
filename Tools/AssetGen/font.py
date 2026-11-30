# -*- coding: utf-8 -*-
"""Fuente pixel "Senda Pixel" dibujada desde cero (5 px de ancho, 7 de alto en mayúsculas)
y exportada como TTF con fontTools. También sirve para pintar texto en sprites."""
import os

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen

from px import ASSETS

# Rejilla por glifo: 11 filas. 0-1 acentos, 2-8 altura de mayúsculas, 9-10 descendentes.
# Las minúsculas ocupan filas 4-8 (altura x = 5).
U = {
    "A": ["01110", "10001", "10001", "11111", "10001", "10001", "10001"],
    "B": ["11110", "10001", "10001", "11110", "10001", "10001", "11110"],
    "C": ["01110", "10001", "10000", "10000", "10000", "10001", "01110"],
    "D": ["11110", "10001", "10001", "10001", "10001", "10001", "11110"],
    "E": ["11111", "10000", "10000", "11110", "10000", "10000", "11111"],
    "F": ["11111", "10000", "10000", "11110", "10000", "10000", "10000"],
    "G": ["01110", "10001", "10000", "10111", "10001", "10001", "01111"],
    "H": ["10001", "10001", "10001", "11111", "10001", "10001", "10001"],
    "I": ["111", "010", "010", "010", "010", "010", "111"],
    "J": ["00111", "00010", "00010", "00010", "00010", "10010", "01100"],
    "K": ["10001", "10010", "10100", "11000", "10100", "10010", "10001"],
    "L": ["10000", "10000", "10000", "10000", "10000", "10000", "11111"],
    "M": ["10001", "11011", "10101", "10101", "10001", "10001", "10001"],
    "N": ["10001", "11001", "10101", "10011", "10001", "10001", "10001"],
    "O": ["01110", "10001", "10001", "10001", "10001", "10001", "01110"],
    "P": ["11110", "10001", "10001", "11110", "10000", "10000", "10000"],
    "Q": ["01110", "10001", "10001", "10001", "10101", "10010", "01101"],
    "R": ["11110", "10001", "10001", "11110", "10100", "10010", "10001"],
    "S": ["01111", "10000", "10000", "01110", "00001", "00001", "11110"],
    "T": ["11111", "00100", "00100", "00100", "00100", "00100", "00100"],
    "U": ["10001", "10001", "10001", "10001", "10001", "10001", "01110"],
    "V": ["10001", "10001", "10001", "10001", "10001", "01010", "00100"],
    "W": ["10001", "10001", "10001", "10101", "10101", "10101", "01010"],
    "X": ["10001", "10001", "01010", "00100", "01010", "10001", "10001"],
    "Y": ["10001", "10001", "01010", "00100", "00100", "00100", "00100"],
    "Z": ["11111", "00001", "00010", "00100", "01000", "10000", "11111"],
    "0": ["01110", "10001", "10011", "10101", "11001", "10001", "01110"],
    "1": ["010", "110", "010", "010", "010", "010", "111"],
    "2": ["01110", "10001", "00001", "00010", "00100", "01000", "11111"],
    "3": ["11110", "00001", "00001", "01110", "00001", "00001", "11110"],
    "4": ["00010", "00110", "01010", "10010", "11111", "00010", "00010"],
    "5": ["11111", "10000", "11110", "00001", "00001", "10001", "01110"],
    "6": ["00110", "01000", "10000", "11110", "10001", "10001", "01110"],
    "7": ["11111", "00001", "00010", "00100", "01000", "01000", "01000"],
    "8": ["01110", "10001", "10001", "01110", "10001", "10001", "01110"],
    "9": ["01110", "10001", "10001", "01111", "00001", "00010", "01100"],
}
# minúsculas: 7 filas superiores (2-8) + 2 de descendente (9-10)
L = {
    "a": ["", "", "0110", "0001", "0111", "1001", "0111", "", ""],
    "b": ["1000", "1000", "1110", "1001", "1001", "1001", "1110", "", ""],
    "c": ["", "", "0111", "1000", "1000", "1000", "0111", "", ""],
    "d": ["0001", "0001", "0111", "1001", "1001", "1001", "0111", "", ""],
    "e": ["", "", "0110", "1001", "1111", "1000", "0111", "", ""],
    "f": ["0011", "0100", "1110", "0100", "0100", "0100", "0100", "", ""],
    "g": ["", "", "0111", "1001", "1001", "1001", "0111", "0001", "0110"],
    "h": ["1000", "1000", "1110", "1001", "1001", "1001", "1001", "", ""],
    "i": ["1", "", "1", "1", "1", "1", "1", "", ""],
    "j": ["01", "", "01", "01", "01", "01", "01", "01", "10"],
    "k": ["1000", "1000", "1001", "1010", "1100", "1010", "1001", "", ""],
    "l": ["10", "10", "10", "10", "10", "10", "01", "", ""],
    "m": ["", "", "11010", "10101", "10101", "10101", "10101", "", ""],
    "n": ["", "", "1110", "1001", "1001", "1001", "1001", "", ""],
    "o": ["", "", "0110", "1001", "1001", "1001", "0110", "", ""],
    "p": ["", "", "1110", "1001", "1001", "1001", "1110", "1000", "1000"],
    "q": ["", "", "0111", "1001", "1001", "1001", "0111", "0001", "0001"],
    "r": ["", "", "1011", "1100", "1000", "1000", "1000", "", ""],
    "s": ["", "", "0111", "1000", "0110", "0001", "1110", "", ""],
    "t": ["0100", "0100", "1110", "0100", "0100", "0100", "0011", "", ""],
    "u": ["", "", "1001", "1001", "1001", "1001", "0111", "", ""],
    "v": ["", "", "10001", "10001", "10001", "01010", "00100", "", ""],
    "w": ["", "", "10001", "10101", "10101", "10101", "01010", "", ""],
    "x": ["", "", "1001", "1001", "0110", "1001", "1001", "", ""],
    "y": ["", "", "1001", "1001", "1001", "1001", "0111", "0001", "0110"],
    "z": ["", "", "1111", "0001", "0110", "1000", "1111", "", ""],
}
PUNCT = {
    " ": ["000"] * 7,
    ".": ["0", "0", "0", "0", "0", "0", "1"], ",": ["00", "00", "00", "00", "00", "01", "01", "10"],
    ":": ["0", "0", "1", "0", "0", "1", "0"], ";": ["00", "00", "01", "00", "00", "01", "10"],
    "!": ["1", "1", "1", "1", "1", "0", "1"], "?": ["01110", "10001", "00001", "00110", "00100", "00000", "00100"],
    "¡": ["1", "0", "1", "1", "1", "1", "1"], "¿": ["00100", "00000", "00100", "01100", "10000", "10001", "01110"],
    "-": ["000", "000", "000", "111", "000", "000", "000"], "_": ["00000"] * 6 + ["11111"],
    "'": ["1", "1", "0", "0", "0", "0", "0"], '"': ["101", "101", "000", "000", "000", "000", "000"],
    "(": ["01", "10", "10", "10", "10", "10", "01"], ")": ["10", "01", "01", "01", "01", "01", "10"],
    "/": ["00001", "00010", "00010", "00100", "01000", "01000", "10000"],
    "+": ["000", "000", "010", "111", "010", "000", "000"], "=": ["000", "000", "111", "000", "111", "000", "000"],
    "%": ["11001", "11010", "00010", "00100", "01000", "01011", "10011"], "#": ["01010", "11111", "01010", "01010", "11111", "01010", "00000"],
    "*": ["000", "101", "010", "101", "000", "000", "000"], "<": ["001", "010", "100", "010", "001", "000", "000"],
    ">": ["100", "010", "001", "010", "100", "000", "000"], "·": ["0", "0", "0", "1", "0", "0", "0"],
    "—": ["000000", "000000", "000000", "111111", "000000", "000000", "000000"],
    "«": ["00000", "01001", "10010", "01001", "00000", "00000", "00000"], "»": ["00000", "10010", "01001", "10010", "00000", "00000", "00000"],
    "×": ["000", "000", "101", "010", "101", "000", "000"], "&": ["01100", "10010", "10100", "01000", "10101", "10010", "01101"],
}
ACC = {"acute": ["001", "010"], "tilde": ["0101", "1010"], "diaer": ["101", "000"]}
COMPOSED = {
    "Á": ("A", "acute"), "É": ("E", "acute"), "Í": ("I", "acute"), "Ó": ("O", "acute"), "Ú": ("U", "acute"),
    "Ñ": ("N", "tilde"), "Ü": ("U", "diaer"),
    "á": ("a", "acute"), "é": ("e", "acute"), "í": ("i", "acute"), "ó": ("o", "acute"), "ú": ("u", "acute"),
    "ñ": ("n", "tilde"), "ü": ("u", "diaer"),
}


def glyph_rows(ch):
    """Devuelve 11 filas de igual ancho (strings de 0/1)."""
    if ch in U or ch in PUNCT:
        rows = U.get(ch) or PUNCT[ch]
        body = (rows + [""] * 4)[:9] if len(rows) > 7 else rows + ["", ""]
        rows = ["", ""] + body
    elif ch in L:
        rows = ["", ""] + L[ch]
    elif ch in COMPOSED:
        base, acc = COMPOSED[ch]
        rows = glyph_rows(base)
        w = len(rows[2]) if rows[2] else max(len(r) for r in rows)
        mark = ACC[acc]
        if base.islower():
            # en minúsculas el acento va en filas 2-3 (sobre la altura x)
            top = 1
            rows = list(rows)
            if base == "i":
                rows[2] = "0"
            for k, m in enumerate(mark):
                r = rows[top + k] if top + k < len(rows) else ""
                rows[top + k] = _center(m, w)
        else:
            rows = list(rows)
            for k, m in enumerate(mark):
                rows[k] = _center(m, w)
        return _norm(rows)
    else:
        return None
    return _norm(rows)


def _center(m, w):
    pad = max(0, (w - len(m)) // 2)
    return ("0" * pad + m + "0" * w)[:max(w, len(m))]


def _norm(rows):
    w = max(len(r) for r in rows) if rows else 0
    rows = [(r + "0" * w)[:w] for r in rows]
    return (rows + ["0" * w] * 11)[:11]


CHARS = [c for c in (list(U) + list(L) + list(PUNCT) + list(COMPOSED))]


def render_text(canvas, x, y, text, color, scale=1, shadow=None, spacing=1):
    """Pinta texto en un Canvas. y = fila superior de la rejilla (incluye el espacio de acentos)."""
    cx = x
    for ch in text:
        rows = glyph_rows(ch) or glyph_rows("?")
        w = len(rows[0])
        for ry, row in enumerate(rows):
            for rx, b in enumerate(row):
                if b == "1":
                    for sy in range(scale):
                        for sx in range(scale):
                            if shadow:
                                canvas.px(cx + rx * scale + sx + scale, y + ry * scale + sy + scale, shadow)
                            canvas.px(cx + rx * scale + sx, y + ry * scale + sy, color)
        cx += (w + spacing) * scale
    return cx - x


def text_width(text, scale=1, spacing=1):
    return sum((len((glyph_rows(ch) or glyph_rows("?"))[0]) + spacing) * scale for ch in text)


def build_ttf(path):
    UPM = 1100
    PXU = 100  # unidades por píxel
    ascent, descent = 9 * PXU, 2 * PXU
    names = [".notdef", "space"]
    cmap = {32: "space"}
    glyphs, metrics = {}, {}

    def make(rows):
        pen = TTGlyphPen(None)
        for ry, row in enumerate(rows):
            x = 0
            while x < len(row):
                if row[x] == "1":
                    x0 = x
                    while x < len(row) and row[x] == "1":
                        x += 1
                    top = ascent - ry * PXU
                    pen.moveTo((x0 * PXU, top)); pen.lineTo((x * PXU, top))
                    pen.lineTo((x * PXU, top - PXU)); pen.lineTo((x0 * PXU, top - PXU)); pen.closePath()
                else:
                    x += 1
        return pen.glyph()

    empty = TTGlyphPen(None).glyph()
    glyphs[".notdef"] = make(_norm(["11111", "10001", "10001", "10001", "10001", "10001", "11111"]))
    metrics[".notdef"] = (6 * PXU, 0)
    glyphs["space"] = empty
    metrics["space"] = (4 * PXU, 0)
    for ch in CHARS:
        if ch == " ":
            continue
        rows = glyph_rows(ch)
        gname = f"uni{ord(ch):04X}"
        names.append(gname)
        cmap[ord(ch)] = gname
        glyphs[gname] = make(rows)
        metrics[gname] = ((len(rows[0]) + 1) * PXU, 0)
    fb = FontBuilder(UPM, isTTF=True)
    fb.setupGlyphOrder(names)
    fb.setupCharacterMap(cmap)
    fb.setupGlyf(glyphs)
    fb.setupHorizontalMetrics(metrics)
    fb.setupHorizontalHeader(ascent=ascent, descent=-descent)
    fb.setupNameTable({"familyName": "Senda Pixel", "styleName": "Regular",
                       "copyright": "Creada para Senda de Ánimas", "uniqueFontIdentifier": "SendaPixel-Regular"})
    fb.setupOS2(sTypoAscender=ascent, sTypoDescender=-descent, usWinAscent=ascent, usWinDescent=descent)
    fb.setupPost()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    fb.save(path)


def build():
    build_ttf(os.path.join(ASSETS, "Fonts", "SendaPixel.ttf"))


if __name__ == "__main__":
    build()
    print(len(CHARS), "glifos")

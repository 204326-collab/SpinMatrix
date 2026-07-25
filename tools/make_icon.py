"""Genera el isotipo SpinMatrix: grilla 3x3 con giro en espiral, estelas y degradado cian->violeta."""
import math
import os
from PIL import Image, ImageDraw, ImageFilter

S = 1024                      # lienzo de trabajo
BG = (0x0B, 0x0F, 0x19, 255)  # Azul Noche
CYAN = (0x00, 0xE5, 0xFF)     # Cian Hielo (centro)
VIOLET = (0x8C, 0x52, 0xFF)   # Violeta Neon (exterior)

CELL = int(S * 0.158)         # lado de cada pixel de la matriz
PITCH = int(S * 0.194)        # separacion entre centros
CORNER = int(CELL * 0.26)     # redondeo de cada pixel
MAX_SPIN = 42.0               # grados de giro del anillo exterior
GHOSTS = 5                    # copias de la estela
GHOST_STEP = 7.0              # grados entre copias de la estela


def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def squircle(size, radius_pow=4.2):
    """Mascara de squircle (superelipse) para el fondo."""
    m = Image.new("L", (size, size), 0)
    d = ImageDraw.Draw(m)
    c = size / 2.0
    a = size / 2.0
    pts = []
    steps = 720
    for i in range(steps):
        th = 2 * math.pi * i / steps
        ct, st = math.cos(th), math.sin(th)
        x = a * math.copysign(abs(ct) ** (2.0 / radius_pow), ct)
        y = a * math.copysign(abs(st) ** (2.0 / radius_pow), st)
        pts.append((c + x, c + y))
    d.polygon(pts, fill=255)
    return m


def cell_sprite(color, alpha, spin_deg):
    """Un pixel de la matriz: cuadrado redondeado, coloreado y rotado."""
    pad = CELL          # margen para que la rotacion no recorte
    box = CELL + pad * 2
    img = Image.new("RGBA", (box, box), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle(
        [pad, pad, pad + CELL, pad + CELL],
        radius=CORNER,
        fill=color + (alpha,),
    )
    return img.rotate(spin_deg, resample=Image.BICUBIC, center=(box / 2, box / 2))


def build():
    base = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    c = S / 2.0
    max_d = math.sqrt(2) * PITCH

    for gy in (-1, 0, 1):
        for gx in (-1, 0, 1):
            # posicion nominal en la grilla
            px, py = gx * PITCH, gy * PITCH
            dist = math.hypot(px, py)
            t = dist / max_d if max_d else 0.0     # 0 centro -> 1 esquinas
            color = lerp(CYAN, VIOLET, t)
            spin = MAX_SPIN * t                    # el centro queda alineado

            # el propio anillo gira en espiral: desplaza el angulo de la posicion
            ang = math.atan2(py, px)
            swirl = math.radians(MAX_SPIN * 0.20 * t)
            rx = dist * math.cos(ang + swirl)
            ry = dist * math.sin(ang + swirl)

            # estela: copias previas girando hacia atras, cada vez mas tenues
            for k in range(GHOSTS, 0, -1):
                if t == 0:
                    break                          # el centro no deja estela
                back = math.radians(GHOST_STEP * k * t)
                gxp = dist * math.cos(ang + swirl - back)
                gyp = dist * math.sin(ang + swirl - back)
                a = int(120 * (1 - k / (GHOSTS + 1)) ** 1.7 * t)
                sp = cell_sprite(color, a, spin - GHOST_STEP * k * t)
                base.alpha_composite(sp, (int(c + gxp - sp.width / 2),
                                          int(c + gyp - sp.height / 2)))

            sp = cell_sprite(color, 255, spin)
            pos = (int(c + rx - sp.width / 2), int(c + ry - sp.height / 2))
            base.alpha_composite(sp, pos)
            glow.alpha_composite(cell_sprite(color, 190, spin), pos)

    # resplandor neon detras de la matriz
    glow = glow.filter(ImageFilter.GaussianBlur(S * 0.035))
    art = Image.alpha_composite(glow, base)

    bg = Image.new("RGBA", (S, S), BG)
    out = Image.alpha_composite(bg, art)
    out.putalpha(squircle(S))                      # recorte squircle
    return out, art


def main():
    # tools/ está junto a ImageLabApp.UI/ en la raíz del repositorio
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    assets = os.path.join(root, "ImageLabApp.UI", "Assets")
    os.makedirs(assets, exist_ok=True)

    icon, art_only = build()

    # PNG grande para el splash (isotipo sobre fondo squircle)
    icon.resize((512, 512), Image.LANCZOS).save(os.path.join(assets, "isotype.png"))

    # Isotipo sin fondo, para superponer sobre el degradado del splash
    trans = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    trans.alpha_composite(art_only)
    trans.resize((512, 512), Image.LANCZOS).save(os.path.join(assets, "isotype_flat.png"))

    # .ico multi-resolucion (Pillow reduce desde la fuente: debe ser >= 256)
    sizes = [16, 24, 32, 48, 64, 128, 256]
    icon.resize((256, 256), Image.LANCZOS).save(
        os.path.join(assets, "appicon.ico"),
        format="ICO",
        sizes=[(s, s) for s in sizes])
    print("generado en:", assets)
    for f in sorted(os.listdir(assets)):
        print("  ", f, os.path.getsize(os.path.join(assets, f)), "bytes")


if __name__ == "__main__":
    main()

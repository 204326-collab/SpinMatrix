"""
Arma los collages del README a partir de las salidas reales del programa
tools/SpinMatrix.Demo (no modifica los resultados de los algoritmos: solo los
escala, los rotula y los coloca en una grilla).

    dotnet run --project tools/SpinMatrix.Demo -c Release -- docs/assets/inputs docs/assets/_build
    python tools/make_readme_assets.py

Requiere Pillow y matplotlib.
"""

import json
from pathlib import Path

import matplotlib
from PIL import Image, ImageDraw, ImageFont

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
BUILD = ROOT / "docs" / "assets" / "_build"
OUT = ROOT / "docs" / "assets"

# Paleta SpinMatrix
BG = (11, 15, 25)          # #0B0F19
CARD = (20, 28, 46)        # #141C2E
CYAN = (0, 229, 255)       # #00E5FF
VIOLET = (140, 82, 255)    # #8C52FF
MUTED = (148, 163, 184)    # #94A3B8
WHITE = (230, 236, 245)

FONT_DIR = Path(matplotlib.get_data_path()) / "fonts" / "ttf"
F_TITLE = ImageFont.truetype(str(FONT_DIR / "DejaVuSans-Bold.ttf"), 17)
F_SUB = ImageFont.truetype(str(FONT_DIR / "DejaVuSans.ttf"), 14)
F_HEAD = ImageFont.truetype(str(FONT_DIR / "DejaVuSans-Bold.ttf"), 22)

CELL = 300
PAD = 14
LABEL_H = 50


def load(name: str) -> Image.Image:
    return Image.open(BUILD / f"{name}.png").convert("RGB")


def fit(img: Image.Image, size: int) -> Image.Image:
    """Escala manteniendo proporción dentro de un cuadrado size×size.
    NEAREST al reducir conservaría el aliasing; se usa LANCZOS salvo en
    imágenes de bloques (submuestreo/cuantización), que piden NEAREST."""
    im = img.copy()
    im.thumbnail((size, size), Image.LANCZOS)
    return im


def fit_nearest(img: Image.Image, size: int) -> Image.Image:
    w, h = img.size
    s = min(size / w, size / h)
    return img.resize((max(1, round(w * s)), max(1, round(h * s))), Image.NEAREST)


def grid(panels, cols, title=None, out=None, cell=CELL):
    """panels: lista de (imagen, titulo, subtitulo, borde_resaltado)."""
    rows = (len(panels) + cols - 1) // cols
    head = 44 if title else 0
    W = PAD + cols * (cell + PAD)
    H = head + PAD + rows * (cell + LABEL_H + PAD)
    canvas = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(canvas)
    if title:
        d.text((PAD, 12), title, font=F_HEAD, fill=CYAN)
    for i, (img, t, sub, hl) in enumerate(panels):
        r, c = divmod(i, cols)
        x = PAD + c * (cell + PAD)
        y = head + PAD + r * (cell + LABEL_H + PAD)
        d.rounded_rectangle([x, y, x + cell, y + cell + LABEL_H], 10, fill=CARD,
                            outline=VIOLET if hl else None, width=2 if hl else 1)
        ox = x + (cell - img.width) // 2
        oy = y + (cell - img.height) // 2
        canvas.paste(img, (ox, oy))
        d.text((x + 10, y + cell + 6), t, font=F_TITLE, fill=WHITE)
        if sub:
            d.text((x + 10, y + cell + 28), sub, font=F_SUB, fill=MUTED)
    canvas.save(OUT / out, optimize=True)
    print(f"  {out}  {canvas.size[0]}x{canvas.size[1]}  {(OUT / out).stat().st_size // 1024} KB")


def P(name, title, sub="", hl=False, nearest=False, cell=CELL):
    img = load(name)
    return (fit_nearest(img, cell) if nearest else fit(img, cell), title, sub, hl)


def histogram_panel(meta, key, title, img_name):
    """Imagen + histograma (256 barras calculadas por ImageLabApp.Core.Histogram)."""
    h = meta["histogramas"][key]
    st = h["stats"]
    fig, axes = plt.subplots(1, 2, figsize=(8.2, 3.0), dpi=110,
                             gridspec_kw={"width_ratios": [1, 1.5]})
    fig.patch.set_facecolor("#0B0F19")
    axes[0].imshow(Image.open(BUILD / f"{img_name}.png"), cmap="gray", vmin=0, vmax=255)
    axes[0].set_axis_off()
    ax = axes[1]
    ax.set_facecolor("#141C2E")
    ax.bar(range(256), h["bins"], width=1.0, color="#00E5FF")
    ax.set_xlim(0, 255)
    ax.tick_params(colors="#94A3B8", labelsize=8)
    for s in ax.spines.values():
        s.set_color("#94A3B8")
    ax.set_title(f"{title}\nmedia={st['Mean']:.1f}  σ={st['StdDev']:.1f}  "
                 f"P5={st['P5']:.0f}  P95={st['P95']:.0f}",
                 color="#E6ECF5", fontsize=10, loc="left")
    fig.tight_layout()
    return fig


def main():
    meta = json.loads((BUILD / "resultados.json").read_text(encoding="utf-8"))
    print("Generando collages en", OUT)

    # ------------------------------------------------------------- Unidad 1
    grid([
        P("u1_color", "Entrada (color BGR)", "coffee.png"),
        P("u1_gris_manual", "Gris manual", "0.299R + 0.587G + 0.114B", hl=True),
        P("inf_preprocesada", "Pipeline de inferencia", "gris → CLAHE → 640×640 (sin letterbox)", hl=True),
    ], cols=3, out="u1_escala_grises.png")

    grid([
        P("camera", "Original", "512×512, 8 bits", nearest=True),
        P("u1_submuestreo_n4", "Submuestreo N=4", "1 de cada 4 píxeles", True, nearest=True),
        P("u1_submuestreo_n8", "Submuestreo N=8", "1 de cada 8 píxeles", True, nearest=True),
        P("u1_submuestreo_n16", "Submuestreo N=16", "1 de cada 16 píxeles", True, nearest=True),
        P("camera", "Original", "256 niveles", nearest=True),
        P("u1_cuantizacion_4bits", "Cuantización 4 bits", "16 niveles", True, nearest=True),
        P("u1_cuantizacion_2bits", "Cuantización 2 bits", "4 niveles", True, nearest=True),
        P("u1_cuantizacion_1bits", "Cuantización 1 bit", "2 niveles", True, nearest=True),
    ], cols=4, out="u1_muestreo_cuantizacion.png")

    # ------------------------------------------------------------- Unidad 2
    auto = meta["auto"]
    desc = auto["oscura"]["Description"]
    media_oscura = float(desc.split("media=")[1].split(",")[0])
    sigma_bc = meta["histogramas"]["bajo_contraste"]["stats"]["StdDev"]
    grid([
        P("u2_in_oscura", "Entrada oscura", f"media={media_oscura:.0f} → diag.: {auto['oscura']['diagnostico']}"),
        P("u2_auto_oscura", "Ajuste automático", auto["oscura"]["ajuste"], True),
        P("u2_gamma_0.5_oscura", "Gamma γ = 0.5", "manual: aclara sombras", True),
        P("u2_in_bajo_contraste", "Entrada bajo contraste", f"σ={sigma_bc:.0f} → diag.: {auto['bajo_contraste']['diagnostico']}"),
        P("u2_auto_bajo_contraste", "Ajuste automático", "estiramiento min-max (imadjust)", True),
        P("u2_ecualizada", "Ecualización", "histeq (LUT de la CDF)", True),
    ], cols=3, out="u2_ajuste_intensidad.png")

    for key, title, img, out in [
        ("bajo_contraste", "Histograma: bajo contraste", "u2_in_bajo_contraste", "_h1.png"),
        ("ecualizada", "Histograma: ecualizada", "u2_ecualizada", "_h2.png"),
    ]:
        fig = histogram_panel(meta, key, title, img)
        fig.savefig(BUILD / out, facecolor=fig.get_facecolor())
        plt.close(fig)
    h1, h2 = Image.open(BUILD / "_h1.png"), Image.open(BUILD / "_h2.png")
    hh = Image.new("RGB", (h1.width, h1.height + h2.height + PAD), BG)
    hh.paste(h1, (0, 0))
    hh.paste(h2, (0, h1.height + PAD))
    hh.save(OUT / "u2_histogramas.png", optimize=True)
    print(f"  u2_histogramas.png  {hh.size[0]}x{hh.size[1]}")

    grid([
        P("camera", "Original", "camera.png"),
        P("u2_correlacion", "Correlación", "kernel [-1 0 1], offset +128", True),
        P("u2_convolucion", "Convolución", "kernel rotado 180° → signo opuesto", True),
    ], cols=3, out="u2_correlacion_convolucion.png")

    grid([
        P("camera", "Original", ""),
        P("u2_promedio_7", "Promedio 7×7", "suavizado", True),
        P("u2_gaussiano_7", "Gaussiano 7×7", "σ = 2.0", True),
        P("u2_realce", "Realce (sharpen)", "[0 -1 0; -1 5 -1; 0 -1 0]", True),
        P("u2_sobel", "Sobel", "magnitud del gradiente", True),
        P("u2_prewitt", "Prewitt", "magnitud del gradiente", True),
        P("u2_laplaciano", "Laplaciano", "offset +128", True),
        P("u2_bilateral", "Bilateral 7×7", "σs = 3, σr = 30 (no lineal)", True),
    ], cols=4, out="u2_filtros_lineales.png")

    grid([
        P("u2_in_ruido_sp", "Entrada con ruido", "sal y pimienta 6 %"),
        P("u2_promedio_ruido_3", "Promedio 3×3", "lineal: difumina el ruido", True),
        P("u2_mediana_3", "Mediana 3×3", "no lineal: lo elimina", True),
        P("u2_maximo_5", "Máximo 5×5", "dilatación en gris", True),
        P("u2_minimo_5", "Mínimo 5×5", "erosión en gris", True),
        P("u2_rango_3", "Rango 3×3", "máx − mín (bordes)", True),
    ], cols=3, out="u2_filtros_no_lineales.png")

    # ------------------------------------------------------------- Unidad 3
    grid([
        P("camera", "Original", ""),
        P("u3_espectro", "Espectro |F(u,v)|", "log(1+|F|), centrado", True),
        P("u3_gauss_pb_d0_10", "Gaussiano PB D0=10", "", True),
        P("u3_gauss_pb_d0_30", "Gaussiano PB D0=30", "", True),
    ], cols=4, out="u3_espectro_d0.png")

    panels = []
    for fam, nombre in [("ideal", "Ideal"), ("gaussiano", "Gaussiano"), ("butterworth", "Butterworth n=2")]:
        panels += [
            P(f"u3_mascara_{fam}_pb", f"{nombre}", "máscara pasa-bajas", cell=220),
            P(f"u3_filtrada_{fam}_pb", "Resultado PB", "D0 = 30", True, cell=220),
            P(f"u3_mascara_{fam}_pa", f"{nombre}", "máscara pasa-altas", cell=220),
            P(f"u3_filtrada_{fam}_pa", "Resultado PA", "D0 = 30", True, cell=220),
        ]
    grid(panels, cols=4, out="u3_filtros_frecuencia.png", cell=220)

    # ------------------------------------------------------------- Unidad 4
    seg = meta["segmentacion"]
    grid([
        P("coins", "1 · Original", "coins.png"),
        P("u4_otsu", "Otsu (referencia)", f"T = {seg['umbral_otsu']:.0f}: falla por iluminación"),
        P("u4_adaptativo", "2 · Umbral adaptativo", "gaussiano 5×5 + bloque 51, C=−10", True),
        P("u4_cierre", "3 · Cierre", "elemento elíptico 5×5", True),
        P("u4_relleno", "4 · Relleno + área mín.", "imfill + bwareaopen(300)", True),
        P("u4_componentes", "5 · Componentes (8-con.)", f"{len(seg['objetos'])} objetos medidos", True),
    ], cols=3, out="u4_segmentacion_pipeline.png")

    grid([
        P("coins", "Original", ""),
        P("u4_componentes", "Componentes conectados", "caja, centroide y etiqueta", True),
        P("u4_watershed", "Watershed", f"{seg['regiones_watershed']} regiones", True),
    ], cols=3, out="u4_componentes_watershed.png")

    # ------------------------------------------------------------- Portada
    grid([
        P("u2_sobel", "Sobel", "convolución propia", cell=240),
        P("u3_filtrada_butterworth_pb", "Butterworth PB", "dominio de frecuencia", cell=240),
        P("u2_mediana_3", "Mediana", "filtro no lineal", cell=240),
        P("u4_componentes", "Segmentación", "24 monedas medidas", cell=240),
    ], cols=4, out="galeria.png", cell=240)

    for tmp in ("_h1.png", "_h2.png"):
        (BUILD / tmp).unlink(missing_ok=True)


if __name__ == "__main__":
    main()

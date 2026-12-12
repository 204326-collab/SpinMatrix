"""Monta el video promocional de SpinMatrix (30 s, 1920x1080, H.264 + AAC) y un GIF corto para el README.

Entradas:
  docs/assets/_build/video/rec.mkv   toma real de la ventana (ffmpeg gdigrab)
  docs/assets/app/*.jpg              capturas de la app
  docs/assets/*.png                  collages generados por make_readme_assets.py
  ImageLabApp.UI/Assets/isotype.png  isotipo de la marca

Salidas:
  docs/assets/_build/video/spinmatrix_promo.mp4
  docs/assets/spinmatrix_demo.gif

La musica se sintetiza aqui mismo (numpy): 120 BPM, sin muestras externas.
Uso: python tools/make_promo_video.py
"""
from __future__ import annotations

import math
import subprocess
import wave
from pathlib import Path

import imageio_ffmpeg
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "docs" / "assets"
BUILD = ASSETS / "_build" / "video"
REC = BUILD / "rec.mkv"
FFMPEG = imageio_ffmpeg.get_ffmpeg_exe()

W, H, FPS, DUR = 1920, 1080, 30, 30.0
NFRAMES = int(DUR * FPS)
BPM = 120
BEAT = 60 / BPM

BG = (11, 15, 25)
PANEL = (20, 28, 46)
CYAN = (0, 229, 255)
VIOLET = (140, 82, 255)
SLATE = (148, 163, 184)
WHITE = (255, 255, 255)

FONTS = Path("C:/Windows/Fonts")


def font(name: str, size: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(str(FONTS / name), size)


F_SPIN = "seguili.ttf"
F_MATRIX = "consolab.ttf"
F_BODY = "seguisb.ttf"
F_LIGHT = "segoeuil.ttf"

BOX_W, BOX_H = 1664, 940
BOX_X, BOX_Y = (W - BOX_W) // 2, 28


def ease(t: float) -> float:
    t = min(max(t, 0.0), 1.0)
    return 1 - (1 - t) ** 3


def ease_io(t: float) -> float:
    t = min(max(t, 0.0), 1.0)
    return 3 * t * t - 2 * t * t * t


# ---------------------------------------------------------------- musica

SR = 44100


def synth_music(path: Path) -> None:
    n = int(SR * DUR)
    t = np.arange(n) / SR
    left = np.zeros(n)
    right = np.zeros(n)
    rng = np.random.default_rng(7)

    def add(sig: np.ndarray, start: float, gain: float = 1.0, pan: float = 0.0) -> None:
        i = int(start * SR)
        if i >= n:
            return
        sig = sig[: n - i] * gain
        left[i : i + len(sig)] += sig * (1 - max(pan, 0))
        right[i : i + len(sig)] += sig * (1 + min(pan, 0))

    def env(length: float, attack: float, decay: float) -> np.ndarray:
        k = np.arange(int(length * SR)) / SR
        return np.minimum(k / max(attack, 1e-4), 1.0) * np.exp(-k / decay)

    def kick() -> np.ndarray:
        k = np.arange(int(0.45 * SR)) / SR
        freq = 45 + 110 * np.exp(-k / 0.04)
        phase = 2 * np.pi * np.cumsum(freq) / SR
        return np.sin(phase) * np.exp(-k / 0.16) + 0.3 * np.sin(phase) * np.exp(-k / 0.01)

    def hat(open_: bool = False) -> np.ndarray:
        length = 0.18 if open_ else 0.05
        noise = rng.standard_normal(int(length * SR))
        hp = noise - np.convolve(noise, np.ones(6) / 6, mode="same")
        return hp * env(length, 0.001, 0.06 if open_ else 0.015)

    def clap() -> np.ndarray:
        noise = rng.standard_normal(int(0.25 * SR))
        bp = np.convolve(noise, np.ones(3) / 3, mode="same") - np.convolve(noise, np.ones(24) / 24, mode="same")
        e = env(0.25, 0.001, 0.07)
        burst = 0.4 * env(0.25, 0.001, 0.01)
        for d in (0.0, 0.012, 0.024):
            i0 = int(d * SR)
            e[i0:] += burst[: len(e) - i0]
        return bp * e

    def note_freq(midi: float) -> float:
        return 440.0 * 2 ** ((midi - 69) / 12)

    def saw(freq: float, length: float, voices: int = 3, detune: float = 0.12) -> np.ndarray:
        k = np.arange(int(length * SR)) / SR
        out = np.zeros_like(k)
        for v in range(voices):
            f = freq * 2 ** ((v - (voices - 1) / 2) * detune / 12)
            out += 2 * ((k * f + v * 0.31) % 1.0) - 1
        return out / voices

    def lowpass(x: np.ndarray, cutoff: float) -> np.ndarray:
        a = math.exp(-2 * math.pi * cutoff / SR)
        y = np.empty_like(x)
        acc = 0.0
        for i, v in enumerate(x):
            acc = (1 - a) * v + a * acc
            y[i] = acc
        return y

    # Progresion Am - F - C - G (un acorde por compas de 2 s)
    chords = [(57, 60, 64), (53, 57, 60), (48, 52, 55), (55, 59, 62)]
    roots = [33, 29, 36, 31]
    drums_on, drums_off = 3.0, 28.0

    # pad con ataque lento en todo el tema
    for bar in range(15):
        c = chords[bar % 4]
        start = bar * 2.0
        pad = sum(saw(note_freq(m), 2.2, voices=4, detune=0.18) for m in c) / 3
        pad = lowpass(pad, 900 if start < drums_on else 1400)
        add(pad * env(2.2, 0.5, 3.0), start, 0.16, pan=0.0)

    # riser de la intro (0-3 s)
    k = np.arange(int(3.0 * SR)) / SR
    riser = rng.standard_normal(len(k))
    riser = lowpass(riser, 3000) * (k / 3.0) ** 2
    add(riser, 0.0, 0.18)
    sweep = np.sin(2 * np.pi * np.cumsum(200 + 900 * (k / 3.0) ** 2) / SR) * (k / 3.0) ** 3
    add(sweep, 0.0, 0.05)

    beats = np.arange(0, DUR, BEAT)
    for b in beats:
        if drums_on <= b < drums_off:
            add(kick(), b, 0.9)
            idx = int(round(b / BEAT))
            if idx % 2 == 1 and b >= 5.0:
                add(clap(), b, 0.35, pan=0.05)
            add(hat(open_=(idx % 4 == 3)), b + BEAT / 2, 0.22, pan=0.25)
            if b >= 8.0:
                add(hat(), b + BEAT / 4, 0.10, pan=-0.25)
                add(hat(), b + 3 * BEAT / 4, 0.10, pan=-0.25)

    # bajo a corcheas
    for i, b in enumerate(np.arange(drums_on, drums_off, BEAT / 2)):
        bar = int(b // 2.0)
        midi = roots[bar % 4] + (12 if i % 4 == 3 else 0)
        s = saw(note_freq(midi), 0.24, voices=2, detune=0.08)
        s = lowpass(s, 520) * env(0.24, 0.004, 0.12)
        add(s, b, 0.55)

    # arpegio a semicorcheas desde el segundo 5
    for i, b in enumerate(np.arange(5.0, drums_off, BEAT / 4)):
        bar = int(b // 2.0)
        c = chords[bar % 4]
        pattern = [c[0] + 12, c[1] + 12, c[2] + 12, c[1] + 24, c[2] + 12, c[0] + 24]
        f = note_freq(pattern[i % len(pattern)])
        kk = np.arange(int(0.16 * SR)) / SR
        tone = np.sign(np.sin(2 * np.pi * f * kk)) * 0.5 + np.sin(2 * np.pi * f * kk) * 0.5
        tone = lowpass(tone, 2600) * env(0.16, 0.002, 0.05)
        pan = 0.35 if i % 2 else -0.35
        add(tone, b, 0.11, pan=pan)
        add(tone, b + 0.1875, 0.04, pan=-pan)

    # golpe final + cola
    add(kick(), drums_off, 0.9)
    k = np.arange(int(2.0 * SR)) / SR
    shimmer = sum(np.sin(2 * np.pi * note_freq(m + 12) * k) for m in chords[0]) / 3
    add(shimmer * np.exp(-k / 0.8), drums_off, 0.12)

    # ducking (sidechain) en cada kick
    duck = np.ones(n)
    for b in beats:
        if drums_on <= b < drums_off:
            i = int(b * SR)
            d = 1 - 0.45 * np.exp(-np.arange(int(0.3 * SR)) / SR / 0.08)
            duck[i : i + len(d)] = np.minimum(duck[i : i + len(d)], d[: n - i])
    left *= duck
    right *= duck

    fade = np.ones(n)
    fi = int(1.6 * SR)
    fade[-fi:] = np.linspace(1, 0, fi) ** 1.5
    fade[: int(0.05 * SR)] = np.linspace(0, 1, int(0.05 * SR))
    stereo = np.stack([left * fade, right * fade], axis=1)
    stereo = np.tanh(stereo * 1.2)
    stereo /= np.max(np.abs(stereo)) / 0.89
    pcm = (stereo * 32767).astype(np.int16)
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())


# ---------------------------------------------------------------- recursos visuales


def make_background() -> Image.Image:
    img = Image.new("RGB", (W, H), BG)
    glow = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(glow)
    d.ellipse((W * 0.55, -H * 0.4, W * 1.35, H * 0.6), fill=(40, 26, 80))
    d.ellipse((-W * 0.35, H * 0.45, W * 0.45, H * 1.45), fill=(0, 60, 75))
    glow = glow.filter(ImageFilter.GaussianBlur(220))
    img = Image.blend(img, glow, 0.55)
    d = ImageDraw.Draw(img)
    for x in range(0, W, 64):
        d.line([(x, 0), (x, H)], fill=(18, 24, 38), width=1)
    for y in range(0, H, 64):
        d.line([(0, y), (W, y)], fill=(18, 24, 38), width=1)
    return img


def rounded_mask(size: tuple[int, int], radius: int) -> Image.Image:
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, size[0] - 1, size[1] - 1), radius, fill=255)
    return m


def framed(canvas: Image.Image, content: Image.Image, cx: int, cy: int, glow_alpha: float = 1.0) -> None:
    w, h = content.size
    x, y = cx - w // 2, cy - h // 2
    if glow_alpha > 0:
        g = Image.new("RGBA", (w + 120, h + 120), (0, 0, 0, 0))
        ImageDraw.Draw(g).rounded_rectangle((60, 60, w + 60, h + 60), 18, outline=CYAN + (int(150 * glow_alpha),), width=10)
        g = g.filter(ImageFilter.GaussianBlur(22))
        canvas.paste(g, (x - 60, y - 60), g)
    canvas.paste(content, (x, y), rounded_mask((w, h), 14))
    ImageDraw.Draw(canvas).rounded_rectangle((x - 1, y - 1, x + w, y + h), 14, outline=CYAN, width=2)


def fit(img: Image.Image, max_w: int, max_h: int) -> Image.Image:
    s = min(max_w / img.width, max_h / img.height)
    return img.resize((round(img.width * s), round(img.height * s)), Image.LANCZOS)


def draw_wordmark(canvas: Image.Image, cx: int, cy: int, size: int, alpha: float = 1.0) -> None:
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    f1, f2 = font(F_SPIN, size), font(F_MATRIX, size)
    w1 = d.textlength("Spin ", font=f1)
    w2 = d.textlength("Matrix", font=f2)
    x = cx - (w1 + w2) / 2
    a = int(255 * alpha)
    d.text((x, cy), "Spin ", font=f1, fill=WHITE + (a,), anchor="lm")
    d.text((x + w1, cy), "Matrix", font=f2, fill=WHITE + (a,), anchor="lm")
    canvas.alpha_composite(layer) if canvas.mode == "RGBA" else canvas.paste(layer, (0, 0), layer)


def draw_text(canvas: Image.Image, xy, text: str, fnt, fill, alpha: float = 1.0, anchor: str = "mm", spacing: int = 0) -> None:
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    if spacing:
        total = sum(d.textlength(ch, font=fnt) for ch in text) + spacing * (len(text) - 1)
        x = xy[0] - total / 2 if anchor[0] == "m" else xy[0]
        for ch in text:
            d.text((x, xy[1]), ch, font=fnt, fill=fill + (int(255 * alpha),), anchor="l" + anchor[1])
            x += d.textlength(ch, font=fnt) + spacing
    else:
        d.text(xy, text, font=fnt, fill=fill + (int(255 * alpha),), anchor=anchor)
    canvas.paste(layer, (0, 0), layer)


def isotype_frame(iso: Image.Image, size: int, angle: float, alpha: float) -> Image.Image:
    im = iso.resize((size, size), Image.LANCZOS).rotate(angle, resample=Image.BICUBIC, expand=False)
    if alpha < 1:
        a = im.getchannel("A").point(lambda v: int(v * alpha))
        im.putalpha(a)
    return im


# ---------------------------------------------------------------- tomas de video


def read_segment(src: float, dur_src: float, speed: float, w: int, h: int) -> list[np.ndarray]:
    out_frames = int(round(dur_src / speed * FPS))
    cmd = [
        FFMPEG, "-v", "error", "-ss", f"{src:.3f}", "-t", f"{dur_src:.3f}", "-i", str(REC),
        "-vf", f"setpts=PTS/{speed},fps={FPS},scale={w}:{h}:flags=lanczos",
        "-f", "rawvideo", "-pix_fmt", "rgb24", "-",
    ]
    raw = subprocess.run(cmd, capture_output=True, check=True).stdout
    n = len(raw) // (w * h * 3)
    frames = [np.frombuffer(raw, np.uint8, w * h * 3, i * w * h * 3).reshape(h, w, 3) for i in range(n)]
    while len(frames) < out_frames:
        frames.append(frames[-1])
    return frames[:out_frames]


# ---------------------------------------------------------------- guion

SEGMENTS = [
    # (inicio, fin, tipo, datos, etiqueta, rotulo)
    (5.0, 8.0, "clip", (15.0, 6.0, 2.0), "INPUT", "Live capture: ESP32-CAM · Webcam · Files"),
    (8.0, 12.0, "clip", (44.0, 14.0, 3.5), "U2 · HISTOGRAM", "Live histogram & intensity transforms"),
    (12.0, 16.0, "clip", (64.5, 12.0, 3.0), "U3 · FOURIER", "Frequency-domain filtering (DFT)"),
    (16.0, 21.0, "clip", (148.0, 18.0, 3.6), "U4 · SEGMENTATION", "Adaptive threshold + morphology, live"),
    (21.0, 23.0, "still", "app/app_u4_segmentacion.jpg", "MEASUREMENT", "Segmentation & measurement — 24 objects"),
    (23.0, 25.0, "still", "app/app_inferencia.jpg", "INFERENCE", "AI inference pipeline (FastAPI + YOLO)"),
    (25.0, 28.0, "collage", [
        "u2_filtros_lineales.png", "u2_filtros_no_lineales.png", "u3_filtros_frecuencia.png",
        "u4_segmentacion_pipeline.png", "u1_muestreo_cuantizacion.png", "u2_histogramas.png",
    ], "FROM SCRATCH", "Built from scratch: convolution, filters, morphology"),
]

CAPTION_Y = BOX_Y + BOX_H + 56


def draw_caption(canvas: Image.Image, label: str, text: str, local_t: float, seg_len: float) -> None:
    a_in = ease(local_t / 0.35)
    a_out = 1 - ease((local_t - (seg_len - 0.2)) / 0.2)
    a = max(0.0, min(a_in, a_out))
    dy = int((1 - a_in) * 24)
    f_label = font(F_MATRIX, 26)
    f_text = font(F_BODY, 40)
    d = ImageDraw.Draw(canvas)
    lw = d.textlength(label, font=f_label)
    tw = d.textlength(text, font=f_text)
    total = lw + 28 + tw
    x0 = (W - total) / 2
    y = CAPTION_Y + dy
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    ld.rounded_rectangle((x0 - 14, y - 22, x0 + lw + 14, y + 22), 8, fill=CYAN + (int(40 * a),), outline=CYAN + (int(230 * a),), width=2)
    ld.text((x0, y), label, font=f_label, fill=CYAN + (int(255 * a),), anchor="lm")
    ld.text((x0 + lw + 28 + 6, y), text, font=f_text, fill=WHITE + (int(255 * a),), anchor="lm")
    bar_w = int((tw + lw + 40) * ease(local_t / 0.6))
    ld.rectangle((x0 - 14, y + 34, x0 - 14 + bar_w, y + 37), fill=VIOLET + (int(200 * a),))
    canvas.paste(layer, (0, 0), layer)


def render(video_path: Path) -> None:
    bg = make_background()
    iso = Image.open(ROOT / "ImageLabApp.UI" / "Assets" / "isotype.png").convert("RGBA")

    clips: dict[int, list[np.ndarray]] = {}
    stills: dict[int, Image.Image] = {}
    collages: dict[int, list[Image.Image]] = {}
    for i, (s, e, kind, data, *_rest) in enumerate(SEGMENTS):
        if kind == "clip":
            src, dur_src, speed = data
            clips[i] = read_segment(src, dur_src, speed, BOX_W, BOX_H)
        elif kind == "still":
            stills[i] = fit(Image.open(ASSETS / data).convert("RGB"), BOX_W, BOX_H)
        else:
            collages[i] = [fit(Image.open(ASSETS / p).convert("RGB"), BOX_W - 120, BOX_H - 60) for p in data]

    first_frame = Image.fromarray(clips[0][0])
    blurred_app = first_frame.filter(ImageFilter.GaussianBlur(18))

    writer = imageio_ffmpeg.write_frames(
        str(video_path), (W, H), fps=FPS, codec="libx264", quality=None,
        output_params=["-crf", "18", "-preset", "slow", "-pix_fmt", "yuv420p"], macro_block_size=8,
    )
    writer.send(None)
    cx, cy = W // 2, BOX_Y + BOX_H // 2

    for fi in range(NFRAMES):
        t = fi / FPS
        canvas = bg.copy()

        if t < 3.0:
            p = ease(t / 1.6)
            size = int(180 + 160 * p)
            angle = -360 * ease_io(min(t / 1.8, 1.0)) * 1.0
            pulse = 1 + 0.03 * math.sin(t * math.pi * 4) if t > 1.8 else 1.0
            im = isotype_frame(iso, int(size * pulse), angle, min(1.0, t / 0.5))
            canvas.paste(im, (W // 2 - im.width // 2, H // 2 - 120 - im.height // 2), im)
            wa = ease((t - 1.3) / 0.6)
            if wa > 0:
                draw_wordmark(canvas, W // 2, H // 2 + 130, 120, wa)
                draw_text(canvas, (W // 2, H // 2 + 225), "DIGITAL IMAGE PROCESSING ENGINE", font(F_LIGHT, 28), SLATE, wa, spacing=9)
            if t > 2.75:
                fade = (t - 2.75) / 0.25
                canvas = Image.blend(canvas, bg, fade * 0.6)

        elif t < 5.0:
            lt = t - 3.0
            ghost = Image.blend(bg, blurred_app.resize((W, H)), 0.25)
            canvas = ghost
            iso_small = isotype_frame(iso, 120, 0, 1.0)
            canvas.paste(iso_small, (W // 2 - 60, 250), iso_small)
            a = ease(lt / 0.5)
            dy = int((1 - a) * 40)
            draw_text(canvas, (W // 2, 520 + dy), "Real-time image processing lab", font(F_BODY, 88), WHITE, a)
            a2 = ease((lt - 0.4) / 0.5)
            draw_text(canvas, (W // 2, 630), "Capture  ·  Process  ·  Measure  ·  Infer", font(F_LIGHT, 40), CYAN, a2)
            bw = int(700 * ease((lt - 0.2) / 0.8))
            ImageDraw.Draw(canvas).rectangle((W // 2 - bw // 2, 700, W // 2 + bw // 2, 704), fill=VIOLET)

        elif t < 28.0:
            for i, (s, e, kind, data, label, text) in enumerate(SEGMENTS):
                if s <= t < e:
                    lt = t - s
                    zoom_in = ease(lt / 0.3)
                    if kind == "clip":
                        k = min(int(round(lt * FPS)), len(clips[i]) - 1)
                        frame = Image.fromarray(clips[i][k])
                        if zoom_in < 1:
                            sc = 0.94 + 0.06 * zoom_in
                            frame = frame.resize((int(BOX_W * sc), int(BOX_H * sc)), Image.BILINEAR)
                        framed(canvas, frame, cx, cy)
                    elif kind == "still":
                        img = stills[i]
                        sc = 1.0 + 0.06 * (lt / (e - s))
                        z = img.resize((int(img.width * sc), int(img.height * sc)), Image.BILINEAR)
                        ox = (z.width - img.width) // 2
                        oy = (z.height - img.height) // 2
                        frame = z.crop((ox, oy, ox + img.width, oy + img.height))
                        if zoom_in < 1:
                            s2 = 0.94 + 0.06 * zoom_in
                            frame = frame.resize((int(frame.width * s2), int(frame.height * s2)), Image.BILINEAR)
                        framed(canvas, frame, cx, cy)
                    else:
                        idx = min(int(lt / BEAT), len(collages[i]) - 1)
                        bt = (lt - idx * BEAT) / BEAT
                        img = collages[i][idx]
                        sc = 0.9 + 0.1 * ease(bt / 0.4)
                        frame = img.resize((int(img.width * sc), int(img.height * sc)), Image.BILINEAR)
                        framed(canvas, frame, cx, cy, glow_alpha=1 - 0.6 * bt)
                        if bt < 0.12:
                            canvas = Image.blend(canvas, Image.new("RGB", (W, H), WHITE), 0.18 * (1 - bt / 0.12))
                    draw_caption(canvas, label, text, lt, e - s)
                    if lt < 0.12:
                        canvas = Image.blend(canvas, Image.new("RGB", (W, H), CYAN), 0.12 * (1 - lt / 0.12))
                    break

        else:
            lt = t - 28.0
            a = ease(lt / 0.4)
            im = isotype_frame(iso, 220, -30 * (1 - a), a)
            canvas.paste(im, (W // 2 - 110, 250), im)
            draw_wordmark(canvas, W // 2, 560, 110, a)
            draw_text(canvas, (W // 2, 660), ".NET 8  ·  WPF  ·  OpenCvSharp  ·  MQTTnet  ·  FastAPI", font(F_LIGHT, 38), SLATE, ease((lt - 0.25) / 0.4))
            if lt > 1.6:
                canvas = Image.blend(canvas, Image.new("RGB", (W, H), (0, 0, 0)), (lt - 1.6) / 0.4)

        writer.send(np.asarray(canvas, dtype=np.uint8).tobytes())
        if fi % 60 == 0:
            print(f"frame {fi}/{NFRAMES}", flush=True)
    writer.close()


def mux(video: Path, audio: Path, out: Path) -> None:
    subprocess.run([
        FFMPEG, "-v", "error", "-y", "-i", str(video), "-i", str(audio),
        "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-shortest", "-movflags", "+faststart", str(out),
    ], check=True)


def make_gif(video: Path, gif: Path) -> None:
    # 8-14 s: histograma en vivo + Fourier
    vf = "fps=12,scale=900:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=96:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4"
    subprocess.run([FFMPEG, "-v", "error", "-y", "-ss", "8", "-t", "8", "-i", str(video), "-vf", vf, str(gif)], check=True)


def main() -> None:
    BUILD.mkdir(parents=True, exist_ok=True)
    wav = BUILD / "music.wav"
    silent = BUILD / "promo_silent.mp4"
    out = BUILD / "spinmatrix_promo.mp4"
    print("musica...")
    synth_music(wav)
    print("video...")
    render(silent)
    mux(silent, wav, out)
    make_gif(out, ASSETS / "spinmatrix_demo.gif")
    print("listo:", out)


if __name__ == "__main__":
    main()

<div align="center">

<img src="ImageLabApp.UI/Assets/isotype.png" width="96" alt="SpinMatrix isotype">

# SpinMatrix — Digital Image Processing Engine

**Real-time digital image processing lab**
capture (ESP32-S3-CAM over MQTT, webcam or file) → process (U1–U4) → measure → infer (FastAPI + YOLO)

[Español](README.md) · **English**

![.NET 8](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/UI-WPF%20%2B%20MVVM-0B0F19)
![OpenCvSharp4](https://img.shields.io/badge/OpenCvSharp4-4.10-5C3EE8?logo=opencv&logoColor=white)
![MQTTnet](https://img.shields.io/badge/MQTTnet-4.3-660066)
![FastAPI](https://img.shields.io/badge/FastAPI-ultralytics-009688?logo=fastapi&logoColor=white)
![Windows](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6?logo=windows&logoColor=white)

<img src="docs/assets/spinmatrix_demo.gif" width="860" alt="Demo: live histogram and frequency-domain filtering">

</div>

---

## Contents

- [What it is](#what-it-is)
- [App screenshots](#app-screenshots)
- [Architecture](#architecture)
- [Installation](#installation)
- [Quick start](#quick-start)
- [Gallery: input vs output per function](#gallery-input-vs-output-per-function)
- [Function summary](#function-summary)
- [Regenerating figures and video](#regenerating-figures-and-video)
- [Technical details](#technical-details)
- [Known issues](#known-issues)
- [Test image credits](#test-image-credits)

> The app's user interface and the labels inside the figures are in Spanish. UI elements are quoted below with their English meaning, e.g. «Capturar frame» (*Capture frame*).

## What it is

SpinMatrix is a desktop application (WPF, .NET 8, MVVM) that:

- receives **live** images from an **ESP32-S3-CAM over MQTT**, a **local camera** (USB / built-in) or a **file**;
- freezes a frame on the "lab bench" and applies, in real time, the techniques of the **4 course units** (fundamentals, histogram and spatial filters, Fourier, segmentation and measurement);
- implements the U1–U2 algorithms **from scratch** (no libraries): grayscale, sampling, quantization, histogram, intensity transforms, 2D convolution and non-linear filters;
- sends the preprocessed image to a **Python microservice** running **YOLO (Ultralytics)** models for classification, detection or segmentation.

## App screenshots

| U1 · Fundamentals | U2 · Histogram |
|---|---|
| ![U1](docs/assets/app/app_u1_fundamentos.jpg) | ![U2](docs/assets/app/app_u2_histograma.jpg) |
| **U3 · Fourier** | **U4 · Segmentation and measurement** |
| ![U3](docs/assets/app/app_u3_fourier.jpg) | ![U4](docs/assets/app/app_u4_segmentacion.jpg) |
| **Inference** | |
| ![Inference](docs/assets/app/app_inferencia.jpg) | |

## Architecture

```
ImageLabApp.sln
├── ImageLabApp.UI/          WPF .NET 8, MVVM (CommunityToolkit.Mvvm + DI), MaterialDesignInXaml
├── ImageLabApp.Core/        U1–U2 algorithms implemented from scratch (no libraries)
├── ImageLabApp.CvOps/       U3–U4 + inference preprocessing (OpenCvSharp4)
├── ImageLabApp.Capture/     Local cameras (USB / built-in) via OpenCV + DirectShow
├── ImageLabApp.Mqtt/        MQTT client (MQTTnet v4, automatic reconnection)
├── ImageLabApp.Inference/   HTTP client for the Python microservice
├── PyInferenceService/      FastAPI + ultralytics (standalone Python project)
├── tools/                   Scripts: icon, README figures, promo video
└── docs/assets/             Figures and screenshots used in this README
```

```mermaid
flowchart LR
    ESP[ESP32-S3-CAM] -- JPEG over MQTT --> MQ[ImageLabApp.Mqtt]
    CAM[Webcam / built-in camera] --> CAP[ImageLabApp.Capture]
    FILE[Image file] --> UI
    MQ --> UI[ImageLabApp.UI<br/>lab bench]
    CAP --> UI
    UI --> CORE[ImageLabApp.Core<br/>U1–U2 from scratch]
    UI --> CV[ImageLabApp.CvOps<br/>U3–U4 OpenCV]
    UI --> INF[ImageLabApp.Inference]
    INF -- "HTTP multipart<br/>gray → CLAHE → 640×640" --> PY[PyInferenceService<br/>FastAPI + YOLO]
    PY -- JSON: boxes / masks / class --> INF
```

## Installation

### Requirements

- Windows 10/11 and **.NET SDK 8 or later** (the project targets `net8.0-windows`)
- **Python 3.9+** for the inference microservice (optional)
- A **Mosquitto** broker on the local network (only if you use the ESP32-S3-CAM)

### Build and run the app

```powershell
git clone <repository-url> SpinMatrix
cd SpinMatrix
dotnet build ImageLabApp.sln -c Release
dotnet run --project ImageLabApp.UI -c Release
```

You can also open `ImageLabApp.sln` in Visual Studio 2022 and run `ImageLabApp.UI`.

### Configuration (`ImageLabApp.UI/appsettings.json`)

```json
{
  "Mqtt": {
    "BrokerIp": "192.168.1.100",
    "Port": 1883,
    "Topic": "escuela/esp32cam/img"
  },
  "Inference": {
    "BaseUrl": "http://localhost:8000",
    "TimeoutSeconds": 30
  }
}
```

- The ESP32 must publish **one complete binary JPEG per message**. If images arrive truncated, check `message_size_limit` in `mosquitto.conf`.
- Editing the `appsettings.json` next to the `.exe` does not require rebuilding.

### Inference microservice (optional)

```powershell
cd PyInferenceService
python -m venv .venv
.venv\Scripts\activate
pip install -r requirements.txt
uvicorn main:app --port 8000
```

Put your models in `PyInferenceService/models/` (they are not versioned):

| File | Endpoint | Use |
|---|---|---|
| `classify.pt` | `POST /classify` | classification |
| `detect.pt` | `POST /detect` | detection |
| `segment.pt` | `POST /segment` | segmentation |

You don't need all three: the service starts with whichever exist, and endpoints without a model return **503**. `GET /status` reports which models are loaded; the app queries it with «Consultar estado» (*Check status*) and disables the unavailable modes.

## Quick start

1. **Video source** (left panel): pick the ESP32-S3-CAM over MQTT or a local camera. Cameras show their resolution and FPS controls.
2. «Capturar frame» (*Capture frame*) freezes the image; every tab works on that capture. To try it without a camera, use «Cargar imagen de archivo» (*Load image from file*), for example with the images in [`docs/assets/inputs/`](docs/assets/inputs).
3. Go through the tabs:
   - **U1 · Fundamentals**: inspection (size, channels, type), manual grayscale, downsampling vs quantization, N4/ND/N8 neighborhoods and dE/d4/d8 distances.
   - **U2 · Histogram**: 256-bin histogram with statistics, **Automatic/Manual** adjustment (brightness, contrast, gamma, stretching, equalization), correlation vs convolution, linear and non-linear filters.
   - **U3 · Fourier**: centered log(1+|F|) spectrum and ideal / Gaussian / Butterworth filters, low-pass or high-pass, with D0 and order sliders.
   - **U4 · Segmentation**: Otsu / adaptive thresholding, morphology, hole filling, minimum area, connected components with per-object measurement, and watershed.
   - **Inference**: applies the fixed pipeline, sends the image to the microservice and draws boxes, masks or the label.
   - **Results**: log of operations, measurements and predictions, exportable to CSV.

## Gallery: input vs output per function

Every figure is a **real output** of `ImageLabApp.Core` / `ImageLabApp.CvOps`, generated with [`tools/SpinMatrix.Demo`](tools/SpinMatrix.Demo) on classic test images (the same ones used in MATLAB and scikit-image examples). The violet border marks the output.

![Gallery](docs/assets/galeria.png)

### U1 · Fundamentals

**Manual grayscale**: `Gray = 0.299·R + 0.587·G + 0.114·B`, alongside the inference preprocessing (gray → CLAHE → 640×640).

![Grayscale](docs/assets/u1_escala_grises.png)

**Spatial resolution vs intensity quantization**: keeping 1 of every N pixels (N = 4, 8, 16) versus 4, 2 and 1 bits per pixel.

![Sampling and quantization](docs/assets/u1_muestreo_cuantizacion.png)

### U2 · Histogram and spatial filters

**Intensity adjustment**: the automatic decision table picks the transform from the mean, σ and percentiles. A dark image gets automatic adjustment and gamma 0.5; a low-contrast one gets min-max stretching and equalization.

![Intensity adjustment](docs/assets/u2_ajuste_intensidad.png)

**Histograms**: how the distribution changes with each transform.

![Histograms](docs/assets/u2_histogramas.png)

**Correlation vs convolution**: with an asymmetric kernel the response is mirrored (offset +128: mid-gray = 0).

![Correlation vs convolution](docs/assets/u2_correlacion_convolucion.png)

**Linear filters**: 7×7 mean, Gaussian (7, σ = 2), sharpening, Sobel / Prewitt gradient magnitude and Laplacian.

![Linear filters](docs/assets/u2_filtros_lineales.png)

**Non-linear filters**: salt-and-pepper noise (3 % + 3 %). The 3×3 median removes it, while the mean only blurs it. Also max, min, range and bilateral.

![Non-linear filters](docs/assets/u2_filtros_no_lineales.png)

### U3 · Frequency domain

**Filter families**: ideal, Gaussian and Butterworth (order 2), low-pass and high-pass with D0 = 30. Note the *ringing* of the ideal filter.

![Frequency filters](docs/assets/u3_filtros_frecuencia.png)

**Effect of the cutoff frequency**: Gaussian low-pass with D0 = 10, 30 and 60.

![Spectrum and D0](docs/assets/u3_espectro_d0.png)

### U4 · Segmentation and measurement

**Pipeline**: Otsu (T = 107) fails because of the uneven illumination in `coins`. Adaptive thresholding (block 51, C = −10) + 5×5 elliptical closing + minimum area 300 + hole filling separates every coin.

![Segmentation pipeline](docs/assets/u4_segmentacion_pipeline.png)

**Connected components and watershed**: 24 labeled objects (8-connectivity) with circularity 4πA/P² between 0.83 and 0.94, and 24 watershed regions.

![Components and watershed](docs/assets/u4_componentes_watershed.png)

## Function summary

| Unit | Function | Implementation | Code | Figure |
|---|---|---|---|---|
| U1 | Image inspection (size, channels, type) | own | `ImageLabApp.UI/ViewModels/Unit1ViewModel.cs` | [screenshot](docs/assets/app/app_u1_fundamentos.jpg) |
| U1 | Grayscale 0.299R + 0.587G + 0.114B | own | `ImageLabApp.Core/Grayscale.cs` | [u1_escala_grises](docs/assets/u1_escala_grises.png) |
| U1 | Downsampling (1 of every N) and quantization (2^b levels) | own | `ImageLabApp.Core/Sampling.cs` | [u1_muestreo_cuantizacion](docs/assets/u1_muestreo_cuantizacion.png) |
| U1 | N4/ND/N8 neighborhoods and dE/d4/d8 distances | own | `ImageLabApp.Core/Neighborhood.cs` | — |
| U2 | Histogram and statistics (mean, σ, P5, P95, saturation) | own | `ImageLabApp.Core/Histogram.cs` | [u2_histogramas](docs/assets/u2_histogramas.png) |
| U2 | Brightness, contrast, gamma, stretching, equalization | own | `ImageLabApp.Core/IntensityTransforms.cs` | [u2_ajuste_intensidad](docs/assets/u2_ajuste_intensidad.png) |
| U2 | Automatic adjustment (decision table) | own | `ImageLabApp.Core/AutoAdjust.cs` | [u2_ajuste_intensidad](docs/assets/u2_ajuste_intensidad.png) |
| U2 | 2D correlation and convolution (replicate padding) | own | `ImageLabApp.Core/Convolution.cs` | [u2_correlacion_convolucion](docs/assets/u2_correlacion_convolucion.png) |
| U2 | Kernels: mean, Gaussian, sharpen, Sobel, Prewitt, Laplacian | own | `ImageLabApp.Core/Kernels.cs` | [u2_filtros_lineales](docs/assets/u2_filtros_lineales.png) |
| U2 | Median, max, min, range, bilateral | own | `ImageLabApp.Core/NonLinearFilters.cs` | [u2_filtros_no_lineales](docs/assets/u2_filtros_no_lineales.png) |
| U3 | DFT, centered spectrum, ideal / Gaussian / Butterworth low- and high-pass | OpenCvSharp (`Cv2.Dft`) | `ImageLabApp.CvOps/Fourier.cs` | [u3_filtros_frecuencia](docs/assets/u3_filtros_frecuencia.png) |
| U4 | Otsu, adaptive, morphology, hole filling, minimum area | OpenCvSharp | `ImageLabApp.CvOps/Segmentation.cs` | [u4_segmentacion_pipeline](docs/assets/u4_segmentacion_pipeline.png) |
| U4 | Connected components, per-object measurement, watershed | OpenCvSharp | `ImageLabApp.CvOps/Segmentation.cs` | [u4_componentes_watershed](docs/assets/u4_componentes_watershed.png) |
| Inference | Fixed pipeline gray → CLAHE → 640×640 → BGR → JPEG q95 | OpenCvSharp | `ImageLabApp.CvOps/InferencePreprocess.cs` | [screenshot](docs/assets/app/app_inferencia.jpg) |
| Inference | Classification / detection / segmentation | FastAPI + ultralytics | `PyInferenceService/main.py` | — |

## Regenerating figures and video

The README figures are produced by the app's own code, with no manual steps.

```powershell
dotnet run --project tools/SpinMatrix.Demo -c Release -- docs/assets/inputs docs/assets/_build
```

```powershell
python tools/make_readme_assets.py
```

The first command runs the algorithms on `docs/assets/inputs/` and writes the outputs and `resultados.json` to `docs/assets/_build/` (ignored by git). The second builds the collages in `docs/assets/` (requires Pillow and matplotlib).

The 30 s promo video (1920×1080, music synthesized in code) and the header GIF come from a recording of the app window:

```powershell
python tools/make_promo_video.py
```

It needs `imageio-ffmpeg`, Pillow and numpy, plus the recording `docs/assets/_build/video/rec.mkv`. The MP4 goes to `docs/assets/_build/video/` (not versioned) and the GIF to `docs/assets/spinmatrix_demo.gif`.

## Technical details

### Fixed preprocessing pipeline

Defined in `ImageLabApp.CvOps/InferencePreprocess.cs` and it **never changes**: it must match the one used to train the models.

1. Grayscale conversion
2. CLAHE (clip 2.0, 8×8 tiles)
3. Resize to 640×640 (no letterbox)
4. Back to 3-channel BGR (YOLO expects 3 channels)
5. JPEG quality 95 → HTTP multipart

Normalization to [0, 1] is done internally by `ultralytics`.

### Local cameras

Cameras are listed through **DirectShow enumeration** (`ImageLabApp.Capture/DirectShowDevices.cs`), not WMI. OpenCV opens cameras by index, and that index is the position in the DirectShow enumeration. The WMI order doesn't match it and changes between boots.

- Detection only reads names: it **never opens a device** and doesn't turn on the camera light.
- The ↻ button next to «Fuente de video» (*Video source*) re-scans devices (handy if you plug in a webcam while the app is open).
- Capture runs on its own thread; when switching sources, the app waits for that thread to release the camera before opening the next one.
- **DSHOW** backend: the stable one on Windows for USB webcams (MSMF could only open the built-in camera).

### Design decisions

- **MVVM** with CommunityToolkit.Mvvm (source generators) and `Microsoft.Extensions.DependencyInjection`.
- Heavy computations run on background threads with a **"latest wins"** policy: moving a slider cancels the pending result, so the UI never freezes.
- MQTT reconnection through MQTTnet's managed client (retry every 3 s).
- U2 spatial filters work on the original gray capture; intensity transforms keep their own base image so they can be chained.
- Downsampling replicates each pixel over its N×N block so the pixelation can be compared side by side.
- In Fourier, the mask is built in unshifted coordinates (equivalent to `ifftshift` of the centered mask); the displayed spectrum is centered.

### Visual identity

| Element | Color | HEX |
|---|---|---|
| Main background | Night Blue | `#0B0F19` |
| Card surface | Deep Blue | `#141C2E` |
| Primary / light | Ice Cyan | `#00E5FF` |
| Accent / spin | Neon Violet | `#8C52FF` |
| Secondary text | Muted Gray | `#94A3B8` |

The isotype (a 3×3 pixel matrix spinning in a spiral, with a cyan → violet gradient) is generated with `python tools/make_icon.py`, which writes `appicon.ico`, `isotype.png` and `isotype_flat.png` to `ImageLabApp.UI/Assets/`. The splash screen animates the spin and waits until OpenCV's native runtime is loaded (15 s timeout). **SpinMatrix** is the product name; the assemblies keep the name `ImageLabApp`.

### Assumptions to confirm

- The **actual MQTT topic** in the ESP32 firmware (current placeholder: `escuela/esp32cam/img`).
- The app accepts any JPEG resolution; none is hard-coded.
- The `.pt` files must be **YOLO (Ultralytics)** models compatible with `model.predict()`; other architectures need changes to `PyInferenceService/main.py`.

## Known issues

- **«Rellenar huecos» (*Fill holes*) turns the mask white.** The fill floods from the (0, 0) corner; if that corner is foreground (for example after a closing), everything becomes white. As a workaround, raise the **minimum area** before filling. The demo (`tools/SpinMatrix.Demo`) already uses that order.
- **The first click after dragging a slider doesn't switch tabs.** The slider keeps the mouse capture; a second click works. It also happens after closing the open-file dialog.
- **A ~12 px white strip** below the main window's title bar.

## Test image credits

The images in [`docs/assets/inputs/`](docs/assets/inputs) come from the [scikit-image](https://github.com/scikit-image/scikit-image/tree/v0.25.2/skimage/data) repository (v0.25.2):

| Image | Author / source | License |
|---|---|---|
| `camera.png` | Lav Varshney | CC0 |
| `coins.png` | Brooklyn Museum (Greek Coins collection) | no known copyright restrictions |
| `coffee.png` | Rachel Michetti | CC0 |

The document [`Procesamiento Imagnes OpenCV.pdf`](Procesamiento%20Imagnes%20OpenCV.pdf) is the author's own work on image processing with OpenCV (in Spanish).

<div align="center">

<img src="ImageLabApp.UI/Assets/isotype.png" width="96" alt="Isotipo SpinMatrix">

# SpinMatrix — Digital Image Processing Engine

**Laboratorio de procesamiento digital de imágenes en tiempo real**
captura (ESP32-S3-CAM por MQTT, webcam o archivo) → procesa (U1–U4) → mide → infiere (FastAPI + YOLO)

**Español** · [English](README.en.md)

![.NET 8](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/UI-WPF%20%2B%20MVVM-0B0F19)
![OpenCvSharp4](https://img.shields.io/badge/OpenCvSharp4-4.10-5C3EE8?logo=opencv&logoColor=white)
![MQTTnet](https://img.shields.io/badge/MQTTnet-4.3-660066)
![FastAPI](https://img.shields.io/badge/FastAPI-ultralytics-009688?logo=fastapi&logoColor=white)
![Windows](https://img.shields.io/badge/plataforma-Windows%2010%2F11-0078D6?logo=windows&logoColor=white)

<img src="docs/assets/spinmatrix_demo.gif" width="860" alt="Demo: histograma en vivo y filtrado en frecuencia">

</div>

---

## Contenido

- [Qué es](#qué-es)
- [Capturas de la app](#capturas-de-la-app)
- [Arquitectura](#arquitectura)
- [Instalación](#instalación)
- [Uso rápido](#uso-rápido)
- [Galería: entrada vs salida por función](#galería-entrada-vs-salida-por-función)
- [Resumen de funciones](#resumen-de-funciones)
- [Regenerar figuras y video](#regenerar-figuras-y-video)
- [Detalles técnicos](#detalles-técnicos)
- [Problemas conocidos](#problemas-conocidos)
- [Créditos de las imágenes de prueba](#créditos-de-las-imágenes-de-prueba)

## Qué es

SpinMatrix es una aplicación de escritorio (WPF, .NET 8, MVVM) que:

- recibe imágenes **en vivo** de una cámara **ESP32-S3-CAM vía MQTT**, de una **cámara local** (USB / integrada) o de un **archivo**;
- congela un frame en la «mesa de laboratorio» y aplica en tiempo real las técnicas de las **4 unidades del curso** (fundamentos, histograma y filtros espaciales, Fourier, segmentación y medición);
- implementa **desde cero** (sin librerías) los algoritmos de U1–U2: escala de grises, muestreo, cuantización, histograma, transformaciones de intensidad, convolución 2D y filtros no lineales;
- envía la imagen preprocesada a un **microservicio Python** con modelos **YOLO (Ultralytics)** para clasificación, detección o segmentación.

## Capturas de la app

| U1 · Fundamentos | U2 · Histograma |
|---|---|
| ![U1](docs/assets/app/app_u1_fundamentos.jpg) | ![U2](docs/assets/app/app_u2_histograma.jpg) |
| **U3 · Fourier** | **U4 · Segmentación y medición** |
| ![U3](docs/assets/app/app_u3_fourier.jpg) | ![U4](docs/assets/app/app_u4_segmentacion.jpg) |
| **Inferencia** | |
| ![Inferencia](docs/assets/app/app_inferencia.jpg) | |

## Arquitectura

```
ImageLabApp.sln
├── ImageLabApp.UI/          WPF .NET 8, MVVM (CommunityToolkit.Mvvm + DI), MaterialDesignInXaml
├── ImageLabApp.Core/        Algoritmos U1–U2 implementados desde cero (sin librerías)
├── ImageLabApp.CvOps/       U3–U4 + preprocesamiento de inferencia (OpenCvSharp4)
├── ImageLabApp.Capture/     Cámaras locales (USB / integrada) vía OpenCV + DirectShow
├── ImageLabApp.Mqtt/        Cliente MQTT (MQTTnet v4, reconexión automática)
├── ImageLabApp.Inference/   Cliente HTTP hacia el microservicio Python
├── PyInferenceService/      FastAPI + ultralytics (proyecto Python independiente)
├── tools/                   Scripts: icono, figuras del README, video promocional
└── docs/assets/             Figuras y capturas usadas en este README
```

```mermaid
flowchart LR
    ESP[ESP32-S3-CAM] -- JPEG por MQTT --> MQ[ImageLabApp.Mqtt]
    CAM[Webcam / cámara integrada] --> CAP[ImageLabApp.Capture]
    FILE[Archivo de imagen] --> UI
    MQ --> UI[ImageLabApp.UI<br/>mesa de laboratorio]
    CAP --> UI
    UI --> CORE[ImageLabApp.Core<br/>U1–U2 propios]
    UI --> CV[ImageLabApp.CvOps<br/>U3–U4 OpenCV]
    UI --> INF[ImageLabApp.Inference]
    INF -- "HTTP multipart<br/>gris → CLAHE → 640×640" --> PY[PyInferenceService<br/>FastAPI + YOLO]
    PY -- JSON: cajas / máscaras / clase --> INF
```

## Instalación

### Requisitos

- Windows 10/11 y **.NET SDK 8 o superior** (el proyecto apunta a `net8.0-windows`)
- **Python 3.9+** para el microservicio de inferencia (opcional)
- Un broker **Mosquitto** en la red local (solo si usas el ESP32-S3-CAM)

### Compilar y ejecutar la app

```powershell
git clone <url-del-repositorio> SpinMatrix
cd SpinMatrix
dotnet build ImageLabApp.sln -c Release
dotnet run --project ImageLabApp.UI -c Release
```

También puedes abrir `ImageLabApp.sln` en Visual Studio 2022 y ejecutar `ImageLabApp.UI`.

### Configuración (`ImageLabApp.UI/appsettings.json`)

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

- El ESP32 debe publicar **un JPEG binario completo por mensaje**. Si la imagen llega cortada, revisa `message_size_limit` en `mosquitto.conf`.
- Editar el `appsettings.json` junto al `.exe` no requiere recompilar.

### Microservicio de inferencia (opcional)

```powershell
cd PyInferenceService
python -m venv .venv
.venv\Scripts\activate
pip install -r requirements.txt
uvicorn main:app --port 8000
```

Coloca tus modelos en `PyInferenceService/models/` (no se versionan):

| Archivo | Endpoint | Uso |
|---|---|---|
| `classify.pt` | `POST /classify` | clasificación |
| `detect.pt` | `POST /detect` | detección |
| `segment.pt` | `POST /segment` | segmentación |

No hacen falta los tres: el servicio arranca con los que existan y los endpoints sin modelo devuelven **503**. `GET /status` indica qué modelos están cargados; la app lo consulta con «Consultar estado» y deshabilita los modos no disponibles.

## Uso rápido

1. **Fuente de video** (panel izquierdo): elige el ESP32-S3-CAM por MQTT o una cámara local. Con una cámara aparecen sus controles de resolución y FPS.
2. **Capturar frame** congela la imagen; todas las pestañas trabajan sobre esa captura. Para probar sin cámara usa **Cargar imagen de archivo** (por ejemplo, las de [`docs/assets/inputs/`](docs/assets/inputs)).
3. Recorre las pestañas:
   - **U1 · Fundamentos**: inspección (tamaño, canales, tipo), gris manual, submuestreo vs cuantización, vecindades N4/ND/N8 y distancias dE/d4/d8.
   - **U2 · Histograma**: histograma de 256 barras con estadísticas, ajuste **Automático/Manual** (brillo, contraste, gamma, estiramiento, ecualización), correlación vs convolución, filtros lineales y no lineales.
   - **U3 · Fourier**: espectro log(1+|F|) centrado y filtros ideal / gaussiano / Butterworth, pasa-bajas o pasa-altas, con sliders D0 y orden.
   - **U4 · Segmentación**: Otsu / adaptativo, morfología, relleno de huecos, área mínima, componentes conectados con medición por objeto y watershed.
   - **Inferencia**: aplica la pipeline fija, envía al microservicio y dibuja cajas, máscaras o etiqueta.
   - **Resultados**: registro de operaciones, mediciones y predicciones, exportable a CSV.

## Galería: entrada vs salida por función

Todas las figuras son **salidas reales** de `ImageLabApp.Core` / `ImageLabApp.CvOps`, generadas con [`tools/SpinMatrix.Demo`](tools/SpinMatrix.Demo) sobre imágenes de prueba clásicas (las mismas que se usan en los ejemplos de MATLAB y scikit-image). El borde violeta marca la salida.

![Galería](docs/assets/galeria.png)

### U1 · Fundamentos

**Escala de grises manual** — `Gris = 0.299·R + 0.587·G + 0.114·B`, junto con el preprocesamiento de inferencia (gris → CLAHE → 640×640).

![Escala de grises](docs/assets/u1_escala_grises.png)

**Resolución espacial vs cuantización de intensidad** — submuestreo 1 de cada N (N = 4, 8, 16) frente a 4, 2 y 1 bits por píxel.

![Muestreo y cuantización](docs/assets/u1_muestreo_cuantizacion.png)

### U2 · Histograma y filtros espaciales

**Ajuste de intensidad** — la tabla de decisión automática elige la transformación según media, σ y percentiles: imagen oscura → ajuste automático y gamma 0.5; bajo contraste → estiramiento min-max y ecualización.

![Ajuste de intensidad](docs/assets/u2_ajuste_intensidad.png)

**Histogramas** — cómo cambia la distribución con cada transformación.

![Histogramas](docs/assets/u2_histogramas.png)

**Correlación vs convolución** — con un kernel asimétrico la respuesta se invierte (offset +128: gris medio = 0).

![Correlación vs convolución](docs/assets/u2_correlacion_convolucion.png)

**Filtros lineales** — promedio 7×7, gaussiano (7, σ = 2), realce, magnitud de gradiente Sobel / Prewitt y laplaciano.

![Filtros lineales](docs/assets/u2_filtros_lineales.png)

**Filtros no lineales** — ruido sal y pimienta (3 % + 3 %): la mediana 3×3 lo elimina, el promedio solo lo difumina. Además máximo, mínimo, rango y bilateral.

![Filtros no lineales](docs/assets/u2_filtros_no_lineales.png)

### U3 · Dominio de la frecuencia

**Familias de filtros** — ideal, gaussiano y Butterworth (orden 2), pasa-bajas y pasa-altas con D0 = 30. Se aprecia el *ringing* del ideal.

![Filtros en frecuencia](docs/assets/u3_filtros_frecuencia.png)

**Efecto de la frecuencia de corte** — gaussiano pasa-bajas con D0 = 10, 30 y 60.

![Espectro y D0](docs/assets/u3_espectro_d0.png)

### U4 · Segmentación y medición

**Pipeline** — Otsu (T = 107) falla por la iluminación desigual de `coins`; el umbral adaptativo (bloque 51, C = −10) + cierre elíptico 5×5 + área mínima 300 + relleno de huecos separa cada moneda.

![Pipeline de segmentación](docs/assets/u4_segmentacion_pipeline.png)

**Componentes conectados y watershed** — 24 objetos etiquetados (conectividad 8) con circularidad 4πA/P² entre 0.83 y 0.94, y 24 regiones por watershed.

![Componentes y watershed](docs/assets/u4_componentes_watershed.png)

## Resumen de funciones

| Unidad | Función | Implementación | Código | Figura |
|---|---|---|---|---|
| U1 | Inspección de la imagen (tamaño, canales, tipo) | propia | `ImageLabApp.UI/ViewModels/Unit1ViewModel.cs` | [captura](docs/assets/app/app_u1_fundamentos.jpg) |
| U1 | Escala de grises 0.299R + 0.587G + 0.114B | propia | `ImageLabApp.Core/Grayscale.cs` | [u1_escala_grises](docs/assets/u1_escala_grises.png) |
| U1 | Submuestreo (1 de cada N) y cuantización (2^b niveles) | propia | `ImageLabApp.Core/Sampling.cs` | [u1_muestreo_cuantizacion](docs/assets/u1_muestreo_cuantizacion.png) |
| U1 | Vecindades N4/ND/N8 y distancias dE/d4/d8 | propia | `ImageLabApp.Core/Neighborhood.cs` | — |
| U2 | Histograma y estadísticas (media, σ, P5, P95, saturación) | propia | `ImageLabApp.Core/Histogram.cs` | [u2_histogramas](docs/assets/u2_histogramas.png) |
| U2 | Brillo, contraste, gamma, estiramiento, ecualización | propia | `ImageLabApp.Core/IntensityTransforms.cs` | [u2_ajuste_intensidad](docs/assets/u2_ajuste_intensidad.png) |
| U2 | Ajuste automático (tabla de decisión) | propia | `ImageLabApp.Core/AutoAdjust.cs` | [u2_ajuste_intensidad](docs/assets/u2_ajuste_intensidad.png) |
| U2 | Correlación y convolución 2D (padding replicate) | propia | `ImageLabApp.Core/Convolution.cs` | [u2_correlacion_convolucion](docs/assets/u2_correlacion_convolucion.png) |
| U2 | Kernels: promedio, gaussiano, realce, Sobel, Prewitt, laplaciano | propia | `ImageLabApp.Core/Kernels.cs` | [u2_filtros_lineales](docs/assets/u2_filtros_lineales.png) |
| U2 | Mediana, máximo, mínimo, rango, bilateral | propia | `ImageLabApp.Core/NonLinearFilters.cs` | [u2_filtros_no_lineales](docs/assets/u2_filtros_no_lineales.png) |
| U3 | DFT, espectro centrado, filtros ideal / gaussiano / Butterworth PB y PA | OpenCvSharp (`Cv2.Dft`) | `ImageLabApp.CvOps/Fourier.cs` | [u3_filtros_frecuencia](docs/assets/u3_filtros_frecuencia.png) |
| U4 | Otsu, adaptativo, morfología, relleno, área mínima | OpenCvSharp | `ImageLabApp.CvOps/Segmentation.cs` | [u4_segmentacion_pipeline](docs/assets/u4_segmentacion_pipeline.png) |
| U4 | Componentes conectados, medición por objeto, watershed | OpenCvSharp | `ImageLabApp.CvOps/Segmentation.cs` | [u4_componentes_watershed](docs/assets/u4_componentes_watershed.png) |
| Inferencia | Pipeline fija gris → CLAHE → 640×640 → BGR → JPEG q95 | OpenCvSharp | `ImageLabApp.CvOps/InferencePreprocess.cs` | [captura](docs/assets/app/app_inferencia.jpg) |
| Inferencia | Clasificación / detección / segmentación | FastAPI + ultralytics | `PyInferenceService/main.py` | — |

## Regenerar figuras y video

Las figuras del README se producen con el código real de la app; no hay pasos manuales.

```powershell
dotnet run --project tools/SpinMatrix.Demo -c Release -- docs/assets/inputs docs/assets/_build
```

```powershell
python tools/make_readme_assets.py
```

El primer comando ejecuta los algoritmos sobre `docs/assets/inputs/` y guarda las salidas y `resultados.json` en `docs/assets/_build/` (ignorado por git). El segundo arma los collages en `docs/assets/` (requiere Pillow y matplotlib).

El video promocional de 30 s (1920×1080, música sintetizada por código) y el GIF de la cabecera salen de una grabación de la ventana de la app:

```powershell
python tools/make_promo_video.py
```

Requiere `imageio-ffmpeg`, Pillow y numpy, además de la toma `docs/assets/_build/video/rec.mkv`. El MP4 queda en `docs/assets/_build/video/` (no se versiona) y el GIF en `docs/assets/spinmatrix_demo.gif`.

## Detalles técnicos

### Pipeline fija de preprocesamiento

Definida en `ImageLabApp.CvOps/InferencePreprocess.cs` y **nunca cambia**: debe ser la misma usada al entrenar los modelos.

1. Conversión a escala de grises
2. CLAHE (clip 2.0, tiles 8×8)
3. Resize a 640×640 (sin letterbox)
4. Reconversión a 3 canales BGR (YOLO espera 3 canales)
5. JPEG calidad 95 → HTTP multipart

La normalización a [0, 1] la hace internamente `ultralytics`.

### Cámaras locales

Las cámaras se listan con la **enumeración de DirectShow** (`ImageLabApp.Capture/DirectShowDevices.cs`), no con WMI. OpenCV abre las cámaras por índice, y ese índice es la posición en la enumeración de DirectShow. El orden de WMI no coincide y cambia entre arranques.

- La detección solo lee nombres: **no abre ningún dispositivo** ni enciende la luz de la cámara.
- El botón ↻ junto a «Fuente de video» vuelve a detectar (útil si conectas la webcam con la app abierta).
- La captura corre en su propio hilo; al cambiar de fuente se espera a que el hilo suelte la cámara antes de abrir la siguiente.
- Backend **DSHOW**: el estable en Windows para webcams USB (MSMF solo abría la cámara integrada).

### Decisiones de diseño

- **MVVM** con CommunityToolkit.Mvvm (source generators) y `Microsoft.Extensions.DependencyInjection`.
- Cálculos pesados en hilos de fondo con política **«gana el último»**: al mover un slider se cancela el resultado pendiente, la UI nunca se congela.
- Reconexión MQTT con el cliente administrado de MQTTnet (reintento cada 3 s).
- Los filtros espaciales de U2 operan sobre la captura en gris original; las transformaciones de intensidad mantienen su propia imagen base para poder encadenarlas.
- El submuestreo replica el píxel en el bloque N×N para comparar el pixelado lado a lado.
- En Fourier, la máscara se construye en coordenadas sin desplazar (equivale a `ifftshift` de la máscara centrada); el espectro mostrado sí se centra.

### Identidad visual

| Elemento | Color | HEX |
|---|---|---|
| Fondo principal | Azul Noche | `#0B0F19` |
| Superficie de tarjetas | Azul profundo | `#141C2E` |
| Primario / luz | Cian Hielo | `#00E5FF` |
| Acento / giro | Violeta Neón | `#8C52FF` |
| Texto secundario | Gris Muted | `#94A3B8` |

El isotipo (matriz 3×3 de píxeles que gira en espiral, degradado cian → violeta) se genera con `python tools/make_icon.py`, que produce `appicon.ico`, `isotype.png` e `isotype_flat.png` en `ImageLabApp.UI/Assets/`. El splash anima el giro y espera a que el runtime nativo de OpenCV esté cargado (timeout de 15 s). El nombre comercial es **SpinMatrix**; los ensamblados conservan el nombre `ImageLabApp`.

### Supuestos a confirmar

- **Topic MQTT real** del firmware del ESP32 (placeholder actual: `escuela/esp32cam/img`).
- La app acepta cualquier resolución de JPEG; no está fijada.
- Los `.pt` deben ser **YOLO (Ultralytics)** compatibles con `model.predict()`; otra arquitectura requiere adaptar `PyInferenceService/main.py`.

## Problemas conocidos

- **«Rellenar huecos» deja la máscara en blanco.** El relleno inunda desde la esquina (0, 0); si esa esquina es primer plano (por ejemplo, tras un cierre), todo queda blanco. Mientras tanto, sube el **área mínima** antes de rellenar. La demo (`tools/SpinMatrix.Demo`) ya aplica ese orden.
- **El primer clic tras arrastrar un slider no cambia de pestaña.** El slider sigue reteniendo el ratón; un segundo clic funciona. También ocurre al cerrar el diálogo de abrir archivo.
- **Franja blanca de ~12 px** bajo la barra de título de la ventana principal.

## Créditos de las imágenes de prueba

Las imágenes de [`docs/assets/inputs/`](docs/assets/inputs) provienen del repositorio de [scikit-image](https://github.com/scikit-image/scikit-image/tree/v0.25.2/skimage/data) (v0.25.2):

| Imagen | Autor / fuente | Licencia |
|---|---|---|
| `camera.png` | Lav Varshney | CC0 |
| `coins.png` | Brooklyn Museum (colección Greek Coins) | sin restricciones de copyright conocidas |
| `coffee.png` | Rachel Michetti | CC0 |

El documento [`Procesamiento Imagnes OpenCV.pdf`](Procesamiento%20Imagnes%20OpenCV.pdf) es el trabajo del autor sobre procesamiento de imágenes con OpenCV.

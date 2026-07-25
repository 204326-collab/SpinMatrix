# SpinMatrix — Digital Image Processing Engine

Aplicación de escritorio (WPF, .NET 8, MVVM) que recibe imágenes en vivo de una
cámara **ESP32-S3-CAM** vía **MQTT**, permite aplicar y comparar en tiempo real
los filtros y técnicas de las 4 unidades del curso, y envía imágenes
preprocesadas a un microservicio Python con modelos **.pt** (YOLO/Ultralytics)
para clasificación, detección o segmentación.

## Estructura

```
ImageLabApp.sln
├── ImageLabApp.UI/          WPF .NET 8, MVVM (CommunityToolkit.Mvvm + DI)
├── ImageLabApp.Core/        Algoritmos U1–U2 implementados desde cero (sin librerías)
├── ImageLabApp.CvOps/       U3–U4 + preprocesamiento de inferencia (OpenCvSharp4)
├── ImageLabApp.Capture/     Cámaras locales (USB / integrada) vía OpenCV + DirectShow
├── ImageLabApp.Mqtt/        Cliente MQTT (MQTTnet v4, reconexión automática)
├── ImageLabApp.Inference/   Cliente HTTP hacia el microservicio Python
└── PyInferenceService/      FastAPI + ultralytics (proyecto Python independiente)
```

## Requisitos

- Windows 10/11, **.NET 8 SDK**
- **Python 3.9+** (para el microservicio de inferencia)
- Broker **Mosquitto** corriendo en la red local

## Configuración (`ImageLabApp.UI/appsettings.json`)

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

- **Topic MQTT**: `escuela/esp32cam/img` es un *placeholder*. Verifica el topic
  real en el firmware del ESP32-S3-CAM y cámbialo aquí (no requiere recompilar
  si editas el `appsettings.json` junto al `.exe`).
- El ESP32 debe publicar **un JPEG binario completo por mensaje**.
- Si la imagen no llega completa, revisa `message_size_limit` en
  `mosquitto.conf` (por defecto suele ser ilimitado, pero conviene confirmarlo)
  y reinicia Mosquitto.

## Compilar y ejecutar la app WPF

```powershell
cd "Proyecto Final"
dotnet build ImageLabApp.sln -c Release
dotnet run --project ImageLabApp.UI
```

o abre `ImageLabApp.sln` en Visual Studio 2022 y ejecuta `ImageLabApp.UI`.

## Levantar el microservicio de inferencia

```powershell
cd PyInferenceService
python -m venv .venv
.venv\Scripts\activate
pip install -r requirements.txt
uvicorn main:app --port 8000
```

Coloca tus modelos en `PyInferenceService/models/`:

| Archivo | Endpoint | Uso |
|---|---|---|
| `classify.pt` | `POST /classify` | clasificación |
| `detect.pt` | `POST /detect` | detección |
| `segment.pt` | `POST /segment` | segmentación |

No es necesario tener los tres: el servicio inicia con los que existan y los
endpoints sin modelo devuelven **503**. `GET /status` indica qué modelos están
cargados; la app lo consulta con el botón «Consultar estado» y deshabilita los
modos no disponibles.

## Uso de la app

1. **Vista en vivo** (panel izquierdo): selector de **fuente de video** con el
   ESP32-S3-CAM por MQTT y todas las cámaras locales detectadas (webcam USB,
   cámara integrada, cámaras virtuales tipo OBS). Al elegir una cámara aparecen
   sus controles de **resolución** y **FPS**; cambiar de fuente libera la
   anterior. El indicador de la cabecera refleja la fuente activa, no el broker.
2. **Capturar frame** congela la imagen en la «mesa de laboratorio»; todas las
   pestañas trabajan sobre esa captura sin que el stream interfiera. También
   puedes **cargar una imagen de archivo** para probar sin la cámara.
3. Pestañas:
   - **Unidad 1**: inspección (tamaño/canales/tipo), gris manual
     (0.299R+0.587G+0.114B), submuestreo (1 de cada N) vs cuantización (2^b
     niveles), y demo interactiva de vecindad N4/ND/N8 y distancias dE/d4/d8.
   - **Unidad 2**: histograma (256 barras) + estadísticas; interruptor
     **Automático/Manual** con la tabla de decisión del curso (oscura → +β,
     clara → −β, σ<40 → estiramiento, P95−P5<100 → ecualización, saturación →
     advertencia sin ajustar); sliders de brillo/contraste/gamma; demo
     correlación vs convolución con kernel asimétrico; filtros lineales
     (promedio, gaussiano, realce, Sobel, Prewitt, laplaciano — convolución 2D
     propia con padding replicate) y no lineales (mediana, máx, mín, rango,
     bilateral).
   - **Unidad 3**: DFT con `Cv2.Dft`, espectro log(1+|F|) centrado, máscaras
     ideal/gaussiana/Butterworth pasa-bajas y pasa-altas con sliders D0 y orden.
   - **Unidad 4**: Otsu/adaptativo, morfología (elemento configurable), relleno
     de huecos, área mínima, componentes conectados (conectividad 4/8) con
     medición por objeto (área, perímetro, centroide, circularidad 4πA/P²) y
     watershed.
   - **Inferencia**: aplica la pipeline fija y envía al microservicio; dibuja
     cajas/máscaras/etiqueta sobre la imagen.
   - **Tabla de resultados**: registro de operaciones, mediciones y
     predicciones; exportable a CSV.

## Cámaras locales

Además del ESP32 por MQTT, la app puede tomar el video de cualquier cámara del
equipo. Las cámaras se listan con la **enumeración de DirectShow**
(`ImageLabApp.Capture/DirectShowDevices.cs`), no con WMI, por un motivo
concreto: OpenCV abre las cámaras por índice, y ese índice es la posición en la
enumeración de DirectShow. El orden que devuelve WMI **no** coincide y además
cambia entre arranques, así que emparejar nombres por orden de WMI termina
etiquetando mal los dispositivos.

- La detección solo lee nombres: **no abre ningún dispositivo**, por lo que no
  enciende la luz de la cámara al iniciar la app.
- El botón de recarga (icono ↻ junto a «Fuente de video») vuelve a detectar, útil
  si conectas la webcam con la app ya abierta.
- La captura corre en su propio hilo y entrega frames ya convertidos; al cambiar
  de fuente se espera a que el hilo suelte la cámara antes de abrir la siguiente
  (si no, la reapertura falla con el dispositivo ocupado).
- Backend **DSHOW**: es el estable en Windows para webcams USB. En las pruebas,
  MSMF solo lograba abrir la cámara integrada.

## Pipeline fija de preprocesamiento (Fase 2)

Definida en `ImageLabApp.CvOps/InferencePreprocess.cs` y **nunca cambia**
(debe ser la misma usada al entrenar los modelos):

1. Conversión a escala de grises
2. CLAHE (clip 2.0, tiles 8×8)
3. Resize a 640×640
4. Reconversión a 3 canales BGR (YOLO espera 3 canales)
5. JPEG calidad 95 → HTTP multipart

La normalización a [0,1] la hace internamente `ultralytics`.

## Identidad visual (SpinMatrix)

| Elemento | Color | HEX |
|---|---|---|
| Fondo principal | Azul Noche | `#0B0F19` |
| Superficie de tarjetas | Azul profundo | `#141C2E` |
| Primario / luz | Cian Hielo | `#00E5FF` |
| Acento / giro | Violeta Neón | `#8C52FF` |
| Texto secundario | Gris Muted | `#94A3B8` |

- **Isotipo**: matriz 3×3 de píxeles con giro en espiral desde el centro hacia
  afuera y estelas de movimiento, con degradado cian (centro) → violeta
  (exterior), sobre un squircle en Azul Noche.
- **Assets generados por código**: `tools/make_icon.py` (requiere Pillow)
  produce `ImageLabApp.UI/Assets/`: `appicon.ico` (16→256 px), `isotype.png`
  (con fondo squircle) e `isotype_flat.png` (sin fondo, para superponer).
  Para regenerarlos tras cambiar el diseño:

  ```powershell
  python tools/make_icon.py
  ```

- **Splash screen** (`Views/SplashWindow.xaml`): el isotipo aparece, gira 360°
  dejando su estela y luego entra la marca. La app espera a que la animación
  termine (evento real, no un retardo fijo) y a que el runtime nativo de
  OpenCV esté precargado, con un timeout de seguridad de 15 s.
- El nombre comercial es **SpinMatrix**; los ensamblados y namespaces
  conservan el nombre `ImageLabApp` para no romper las rutas del proyecto.

## Decisiones de diseño (no especificadas, elegidas por simplicidad)

- **MVVM** con CommunityToolkit.Mvvm (source generators) y
  `Microsoft.Extensions.DependencyInjection` para el contenedor.
- Cálculos pesados en hilos de fondo con política **«gana el último»**: al
  mover un slider se cancela el resultado pendiente anterior (la UI nunca se
  congela ni se encola trabajo obsoleto).
- Reconexión MQTT con el **cliente administrado de MQTTnet** (reintento cada
  3 s). El indicador de estado muestra conectado/desconectado y el motivo.
- Los filtros espaciales de la Unidad 2 operan sobre la **captura en gris
  original**; las transformaciones de intensidad mantienen su propia imagen
  base para poder encadenar (auto → manual → estiramiento…) sin perder el
  resultado al cambiar de modo.
- El submuestreo replica el píxel en el bloque N×N (misma resolución de
  lienzo) para que el pixelado sea comparable lado a lado.
- La demo de convolución vs correlación muestra la respuesta con offset +128
  (gris medio = 0) para visualizar el cambio de signo.
- En Fourier, la máscara se construye en coordenadas de frecuencia sin
  desplazar (equivalente a `ifftshift` de la máscara centrada); el espectro
  mostrado sí se centra.
- El guardado de imágenes (PNG/JPG) está en cada pestaña, junto al resultado
  que corresponde.

## Supuestos a confirmar

- **Topic MQTT real** del firmware del ESP32 (placeholder actual:
  `escuela/esp32cam/img`).
- **Resolución de la cámara**: no está hardcodeada; la app acepta cualquier
  tamaño de JPEG.
- Los `.pt` son **YOLO (Ultralytics)** compatibles con `model.predict()`. Si
  son de otra arquitectura, habrá que adaptar `PyInferenceService/main.py`.

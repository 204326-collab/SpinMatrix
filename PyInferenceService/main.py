"""
Microservicio de inferencia (Fase 2).

FastAPI + ultralytics (YOLO). Carga hasta tres modelos independientes al
iniciar (una sola vez, no por request):

    models/classify.pt -> POST /classify
    models/detect.pt   -> POST /detect
    models/segment.pt  -> POST /segment

Si un archivo .pt no existe, el servicio inicia igual y ese endpoint
devuelve 503 con un mensaje claro. GET /status indica qué modelos están
cargados (la app WPF lo usa para habilitar/deshabilitar opciones).

Nota: se asume que los .pt son modelos de la familia YOLO (Ultralytics)
compatibles con model.predict(). Si fueran de otra arquitectura habría
que adaptar este archivo.
"""

import io
from contextlib import asynccontextmanager
from pathlib import Path

from fastapi import FastAPI, File, HTTPException, UploadFile
from PIL import Image

MODELS_DIR = Path(__file__).parent / "models"
MODEL_FILES = {
    "classify": "classify.pt",
    "detect": "detect.pt",
    "segment": "segment.pt",
}

models: dict = {}


@asynccontextmanager
async def lifespan(app: FastAPI):
    # Los modelos se cargan una sola vez al iniciar el servicio.
    from ultralytics import YOLO

    for task, fname in MODEL_FILES.items():
        path = MODELS_DIR / fname
        if not path.exists():
            print(f"[aviso] {path} no existe; el endpoint /{task} devolverá 503.")
            continue
        try:
            models[task] = YOLO(str(path))
            print(f"[ok] Modelo '{task}' cargado desde {path}.")
        except Exception as exc:  # noqa: BLE001
            print(f"[error] No se pudo cargar {path}: {exc}")
    yield
    models.clear()


app = FastAPI(title="ImageLab Inference Service", lifespan=lifespan)


def get_model(task: str):
    model = models.get(task)
    if model is None:
        raise HTTPException(
            status_code=503,
            detail=(
                f"Modelo '{task}' no disponible. Coloque el archivo "
                f"models/{MODEL_FILES[task]} y reinicie el servicio."
            ),
        )
    return model


async def read_image(file: UploadFile) -> Image.Image:
    data = await file.read()
    try:
        return Image.open(io.BytesIO(data)).convert("RGB")
    except Exception as exc:  # noqa: BLE001
        raise HTTPException(status_code=400, detail=f"Imagen inválida: {exc}") from exc


@app.get("/status")
def status():
    return {"models": {task: (task in models) for task in MODEL_FILES}}


@app.post("/classify")
async def classify(file: UploadFile = File(...)):
    model = get_model("classify")
    img = await read_image(file)
    result = model.predict(img, verbose=False)[0]
    if result.probs is None:
        raise HTTPException(
            status_code=500,
            detail="El modelo classify.pt no parece ser de clasificación.",
        )
    top = int(result.probs.top1)
    return {
        "label": result.names[top],
        "confidence": float(result.probs.top1conf),
    }


@app.post("/detect")
async def detect(file: UploadFile = File(...)):
    model = get_model("detect")
    img = await read_image(file)
    result = model.predict(img, verbose=False)[0]
    boxes = []
    if result.boxes is not None:
        for box in result.boxes:
            x1, y1, x2, y2 = (float(v) for v in box.xyxy[0].tolist())
            boxes.append(
                {
                    "x1": x1,
                    "y1": y1,
                    "x2": x2,
                    "y2": y2,
                    "label": result.names[int(box.cls[0])],
                    "confidence": float(box.conf[0]),
                }
            )
    return {"boxes": boxes}


@app.post("/segment")
async def segment(file: UploadFile = File(...)):
    model = get_model("segment")
    img = await read_image(file)
    result = model.predict(img, verbose=False)[0]
    masks = []
    if result.masks is not None and result.boxes is not None:
        for polygon, box in zip(result.masks.xy, result.boxes):
            masks.append(
                {
                    "label": result.names[int(box.cls[0])],
                    "confidence": float(box.conf[0]),
                    "polygon": [[float(x), float(y)] for x, y in polygon],
                }
            )
    return {"masks": masks}

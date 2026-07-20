# Carpeta de modelos

Coloca aquí tus modelos entrenados (familia YOLO / Ultralytics):

- `classify.pt` — clasificación (endpoint `POST /classify`)
- `detect.pt` — detección (endpoint `POST /detect`)
- `segment.pt` — segmentación (endpoint `POST /segment`)

No es necesario tener los tres: el servicio inicia con los que encuentre
y los endpoints sin modelo devuelven **503**.

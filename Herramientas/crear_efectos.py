# Genera el arte de la onda de energía (tipo hadouken) y de los destellos.
# Todo sale en blanco: el juego lo tiñe con el color de cada luchador.
import os, math, random
import numpy as np
from PIL import Image

ARTE = os.path.expanduser("~/mnt/Smash-Like/TorneoMultiverso/Assets/Arte")
NIVELES = [0.0, 0.3, 0.55, 0.8, 1.0]          # alfa escalonado para que se vea pixel art

def escalonar(a):
    out = np.zeros_like(a)
    for i in range(1, len(NIVELES)):
        out[a >= (NIVELES[i - 1] + NIVELES[i]) / 2] = NIVELES[i]
    return out

def guardar(alfa, ruta):
    h, w = alfa.shape
    img = np.zeros((h, w, 4), dtype=np.uint8)
    img[:, :, :3] = 255
    img[:, :, 3] = (np.clip(alfa, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(img).save(ruta)

def cometa(w, h, cx, cy, radio, largo, grosor, fase, ruido):
    # Cabeza redonda a la derecha y cola que se afina hacia la izquierda
    y, x = np.mgrid[0:h, 0:w].astype(float)
    cabeza = 1.0 - np.hypot(x - cx, (y - cy) * 1.15) / radio
    t = np.clip((cx - x) / largo, 0, 1)                         # 0 en la cabeza, 1 al final de la cola
    onda = np.sin(t * 9 + fase) * 2.2 * t                       # la cola ondula
    ancho = grosor * (1 - t) ** 1.3
    cola = 1.0 - np.abs(y - cy - onda) / np.maximum(ancho, 0.01)
    cola[(x > cx) | (t >= 1)] = 0
    a = np.maximum(cabeza, cola * 0.9)
    rnd = np.random.default_rng(int(fase * 100))
    a += (rnd.random((h, w)) - 0.5) * ruido
    return np.clip(a, 0, 1)

os.makedirs(ARTE + "/Efectos", exist_ok=True)
for i in range(4):
    fase = i * math.pi / 2
    halo = cometa(48, 32, 32, 16, 13 + (i % 2), 30, 9, fase, 0.25)
    nucleo = cometa(48, 32, 33, 16, 7.5 + 0.5 * (i % 2), 22, 4, fase, 0.1)
    guardar(escalonar(halo * 1.15), f"{ARTE}/Efectos/onda_halo_{i:02d}.png")
    guardar(escalonar(nucleo * 1.6), f"{ARTE}/Efectos/onda_nucleo_{i:02d}.png")

# Brillo suave redondo (se pone debajo de los destellos para que se noten más)
y, x = np.mgrid[0:64, 0:64].astype(float)
r = np.hypot(x - 31.5, y - 31.5) / 31.5
guardar(escalonar(np.clip(1 - r, 0, 1) ** 1.6 * 1.1), ARTE + "/UI/brillo.png")

# Destello de cuatro puntas
d = np.zeros((64, 64))
for (dx, dy) in [(1, 0), (0, 1)]:
    for k in range(-31, 32):
        largo = 1 - abs(k) / 31.5
        g = 2.2 * largo + 0.3
        for o in range(-3, 4):
            px, py = 32 + k * dx + o * dy, 32 + k * dy + o * dx
            if 0 <= px < 64 and 0 <= py < 64:
                d[py, px] = max(d[py, px], np.clip(largo * (1 - abs(o) / g), 0, 1))
d = np.maximum(d, np.clip(1 - np.hypot(x - 32, y - 32) / 9, 0, 1) * 1.3)
guardar(escalonar(np.clip(d * 1.2, 0, 1)), ARTE + "/UI/destello.png")

# Vista previa con algunos colores
prev = Image.new("RGBA", (6 * 120, 3 * 90), (24, 20, 34, 255))
colores = [(90, 255, 115), (255, 215, 75), (255, 140, 40), (255, 90, 50), (90, 165, 255), (180, 100, 255)]
for k, col in enumerate(colores):
    for i in range(2):
        h = Image.open(f"{ARTE}/Efectos/onda_halo_{i:02d}.png").convert("RGBA")
        n = Image.open(f"{ARTE}/Efectos/onda_nucleo_{i:02d}.png").convert("RGBA")
        ha = np.array(h).astype(float); ha[:, :, :3] *= np.array(col) / 255
        hh = Image.fromarray(ha.astype(np.uint8)).resize((96, 64), Image.NEAREST)
        nn = n.resize((96, 64), Image.NEAREST)
        prev.alpha_composite(hh, (k * 120 + 12, 10 + i * 80)); prev.alpha_composite(nn, (k * 120 + 12, 10 + i * 80))
b = Image.open(ARTE + "/UI/brillo.png").convert("RGBA"); s = Image.open(ARTE + "/UI/destello.png").convert("RGBA")
prev.alpha_composite(b.resize((64, 64), Image.NEAREST), (20, 190)); prev.alpha_composite(s.resize((64, 64), Image.NEAREST), (110, 190))
prev.save(os.path.expanduser("~/mnt/Smash-Like/_doc/efectos_prev.png"))
print("ok")

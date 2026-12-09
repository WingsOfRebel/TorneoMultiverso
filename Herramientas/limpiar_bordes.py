# Quita los pedazos de cuadros vecinos que quedaron pegados en los bordes de algunos cuadros
# (por ejemplo, el hacha o el corte del cuadro siguiente que se ve a un lado del Leñador).
# Borra solo las manchas que tocan el borde izquierdo y están separadas del cuerpo.
import glob, os, sys
import numpy as np
from PIL import Image
from collections import deque

def etiquetar(op):
    # Componentes conectados (8 vecinos) sin scipy
    h, w = op.shape
    et = np.zeros((h, w), dtype=np.int32)
    n = 0
    for y0 in range(h):
        for x0 in range(w):
            if op[y0, x0] and et[y0, x0] == 0:
                n += 1
                et[y0, x0] = n
                q = deque([(y0, x0)])
                while q:
                    y, x = q.popleft()
                    for dy in (-1, 0, 1):
                        for dx in (-1, 0, 1):
                            yy, xx = y + dy, x + dx
                            if 0 <= yy < h and 0 <= xx < w and op[yy, xx] and et[yy, xx] == 0:
                                et[yy, xx] = n
                                q.append((yy, xx))
    return et, n

RAIZ = os.path.expanduser("~/mnt/Smash-Like/TorneoMultiverso/Assets/Arte/Luchadores")
APLICAR = "--aplicar" in sys.argv
total = 0
for f in sorted(glob.glob(RAIZ + "/*/*_[0-9][0-9].png")):
    im = Image.open(f).convert("RGBA")
    a = np.array(im)
    op = a[:, :, 3] > 0
    if not op.any(): continue
    et, n = etiquetar(op)
    if n < 2: continue
    tam = np.bincount(et.ravel())[1:]
    princ = int(np.argmax(tam)) + 1
    ys, xs = np.where(et == princ)
    x0, x1 = xs.min(), xs.max()
    W = op.shape[1]
    borrar = []
    for k in range(1, n + 1):
        if k == princ: continue
        yk, xk = np.where(et == k)
        toca = xk.min() <= 2   # los restos siempre quedan del lado izquierdo; a la derecha hay cortes y chispas legítimos
        sep = xk.max() < x0 - 4 or xk.min() > x1 + 4
        if toca and sep: borrar.append((k, int(xk.min()), int(xk.max()), len(xk)))
    if borrar:
        total += 1
        print(os.path.relpath(f, RAIZ), [(b[1], b[2], b[3]) for b in borrar])
        if APLICAR:
            for b in borrar: a[et == b[0]] = 0
            Image.fromarray(a).save(f)
print("cuadros con restos:", total, "(aplicado)" if APLICAR else "(solo revision)")

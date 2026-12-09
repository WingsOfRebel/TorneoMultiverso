# Prepara el arte de Torneo Multiverso: corta las tiras de sprites en cuadros centrados en el personaje,
# calcula cajas de golpe (hitbox) por ataque y genera retratos, proyectiles y piezas de interfaz.
import os, re, json, glob, shutil
import numpy as np
from PIL import Image, ImageDraw

BASE = os.path.expanduser('~/mnt/Smash-Like')
SRC = os.path.join(BASE, '_fuentes')
DST = os.path.join(BASE, 'TorneoMultiverso', 'Assets')
ARTE = os.path.join(DST, 'Arte')
PPU = 48

CARPETAS = {
    'Lenador':      ('craftpix-net-127655-free-3-character-sprite-sheets-pixel-art/1 Woodcutter', 2),
    'Ladron':       ('craftpix-net-127655-free-3-character-sprite-sheets-pixel-art/2 GraveRobber', 2),
    'Baron':        ('craftpix-net-127655-free-3-character-sprite-sheets-pixel-art/3 SteamMan', 2),
    'Kaito':        ('craftpix-net-453698-free-shinobi-sprites-pixel-art/Fighter', 1),
    'Takeshi':      ('craftpix-net-453698-free-shinobi-sprites-pixel-art/Samurai', 1),
    'Kage':         ('craftpix-net-453698-free-shinobi-sprites-pixel-art/Shinobi', 1),
    'Lucian':       ('craftpix-net-506778-free-vampire-pixel-art-sprite-sheets/Converted_Vampire', 1),
    'Carmilla':     ('craftpix-net-506778-free-vampire-pixel-art-sprite-sheets/Countess_Vampire', 1),
    'Lilith':       ('craftpix-net-506778-free-vampire-pixel-art-sprite-sheets/Vampire_Girl', 1),
    'Vito':         ('gangster-pixel-character-sprite-sheets-pack/Gangsters_1', 1),
    'Bruno':        ('gangster-pixel-character-sprite-sheets-pack/Gangsters_2', 1),
    'Sal':          ('gangster-pixel-character-sprite-sheets-pack/Gangsters_3', 1),
}

def normalizar(nombre):
    n = re.sub(r'^(Woodcutter|GraveRobber|SteamMan)_?', '', nombre).lower().replace('_', '')
    n = {'death': 'dead', 'protect': 'shield', 'attack': 'attack1'}.get(n, n)
    return n

UTILES = {'idle', 'walk', 'run', 'jump', 'hurt', 'dead', 'shield', 'attack1', 'attack2', 'attack3', 'attack4', 'shot', 'recharge'}

def cajas(img, H, n):
    a = np.array(img)[:, :, 3]
    res = []
    for i in range(n):
        ys, xs = np.nonzero(a[:, i*H:(i+1)*H] > 10)
        res.append(None if len(xs) == 0 else (int(xs.min()), int(xs.max()), int(ys.min()), int(ys.max())))
    return res

datos = {'ppu': PPU, 'luchadores': []}
for ident, (carpeta, escala) in CARPETAS.items():
    ruta = os.path.join(SRC, carpeta)
    tiras = {}
    for f in sorted(glob.glob(os.path.join(ruta, '*.png'))):
        nombre = normalizar(os.path.basename(f)[:-4])
        if nombre not in UTILES: continue
        im = Image.open(f).convert('RGBA')
        H = im.height
        if H not in (48, 128) or im.width < H: continue
        n = im.width // H
        if escala != 1:
            im = im.resize((im.width*escala, im.height*escala), Image.NEAREST)
        tiras[nombre] = (im, H*escala, n)
    im0, H, _ = tiras['idle']
    l0, r0, t0, b0 = cajas(im0, H, 1)[0]
    cx = (l0 + r0) // 2
    # ancho del lienzo: lo que más se aleje del centro en cualquier cuadro
    mitad = 0
    for im, h, n in tiras.values():
        for c in cajas(im, h, n):
            if c: mitad = max(mitad, cx - c[0] + 2, c[1] - cx + 2)
    mitad = int(mitad)
    destino = os.path.join(ARTE, 'Luchadores', ident)
    if os.path.isdir(destino):
        for g in glob.glob(os.path.join(destino, '*.png')): os.remove(g) if False else None
    os.makedirs(destino, exist_ok=True)
    cuerpoIzq, cuerpoDer, cuerpoAlto = l0 - cx, r0 - cx, H - t0
    info = {'id': ident, 'escala': escala, 'alto': H, 'ancho': 2*mitad,
            'cuerpoIzq': cuerpoIzq, 'cuerpoDer': cuerpoDer, 'cuerpoAlto': cuerpoAlto, 'tiras': []}
    for nombre, (im, h, n) in tiras.items():
        cs = cajas(im, h, n)
        for i in range(n):
            cuadro = Image.new('RGBA', (2*mitad, h), (0, 0, 0, 0))
            pieza = im.crop((i*h + cx - mitad, 0, i*h + cx + mitad, h))
            cuadro.alpha_composite(pieza)
            cuadro.save(os.path.join(destino, f'{nombre}_{i:02d}.png'))
        # caja de golpe: zona por delante del cuerpo en los cuadros donde el arma llega más lejos
        frentes = [(c[1] - cx) - cuerpoDer if c else -99 for c in cs]
        maxExt = max(frentes)
        if maxExt >= 6:
            umbral = max(3, maxExt * 0.55)
            activos = [i for i, e in enumerate(frentes) if e >= umbral]
        else:
            activos = list(range(n // 3, max(n // 3 + 1, 2 * n // 3)))
        a0, a1 = min(activos), max(activos)
        arriba = max(h - cs[i][2] for i in activos if cs[i]) if any(cs[i] for i in activos) else cuerpoAlto
        info['tiras'].append({'nombre': nombre, 'n': n,
                              'hitIzq': int(cuerpoDer * 0.2), 'hitDer': int(cuerpoDer + max(maxExt, 14)),
                              'hitAbajo': int(cuerpoAlto * 0.12), 'hitArriba': int(min(max(arriba, cuerpoAlto * 0.6), cuerpoAlto * 1.15)),
                              'activoDesde': a0, 'activoHasta': a1, 'alcance': int(maxExt)})
    # retrato: cabeza y hombros del primer cuadro de reposo
    reposo = Image.open(os.path.join(destino, 'idle_00.png'))
    lado = int(max(cuerpoDer - cuerpoIzq + 6, cuerpoAlto * 0.55))
    arriba = t0 - 3
    ret = reposo.crop((mitad - lado//2, arriba, mitad - lado//2 + lado, arriba + lado))
    ret.resize((96, 96), Image.NEAREST).save(os.path.join(destino, 'retrato.png'))
    datos['luchadores'].append(info)
    print(ident, 'escala', escala, 'lienzo', 2*mitad, 'x', H, 'cuerpo', cuerpoIzq, cuerpoDer, cuerpoAlto, 'tiras', len(tiras))

os.makedirs(os.path.join(DST, 'Resources'), exist_ok=True)
json.dump(datos, open(os.path.join(DST, 'Resources', 'luchadores.json'), 'w'), indent=1)

# ---------- Proyectiles y efectos ----------
pro = os.path.join(ARTE, 'Efectos'); os.makedirs(pro, exist_ok=True)
bala = Image.new('RGBA', (14, 6), (0, 0, 0, 0)); d = ImageDraw.Draw(bala)
d.rectangle([0, 0, 13, 5], fill=(40, 30, 20, 255)); d.rectangle([1, 1, 12, 4], fill=(255, 220, 90, 255)); d.rectangle([9, 1, 12, 4], fill=(255, 255, 230, 255))
bala.save(os.path.join(pro, 'bala_00.png'))
vapor = Image.open(os.path.join(SRC, 'craftpix-net-127655-free-3-character-sprite-sheets-pixel-art/4 Effects/SteamMan_steam_14x28.png')).convert('RGBA')
fw = vapor.width // 4
for i in range(4):
    vapor.crop((i*fw, 0, (i+1)*fw, vapor.height)).resize((fw*3, vapor.height*3), Image.NEAREST).save(os.path.join(pro, f'vapor_{i:02d}.png'))
sangre = Image.open(os.path.join(SRC, 'craftpix-net-506778-free-vampire-pixel-art-sprite-sheets/Countess_Vampire/Blood_Charge_1.png')).convert('RGBA')
for i in range(sangre.width // 48):
    sangre.crop((i*48, 0, (i+1)*48, 48)).save(os.path.join(pro, f'sangre_{i:02d}.png'))
polvo = Image.open(os.path.join(SRC, 'craftpix-net-127655-free-3-character-sprite-sheets-pixel-art/4 Effects/Run_dust_8x38.png')).convert('RGBA')
pw = 38
for i in range(polvo.width // pw):
    polvo.crop((i*pw, 0, (i+1)*pw, polvo.height)).resize((pw*2, polvo.height*2), Image.NEAREST).save(os.path.join(pro, f'polvo_{i:02d}.png'))

# ---------- Piezas de interfaz ----------
ui = os.path.join(ARTE, 'UI'); os.makedirs(ui, exist_ok=True)
def circulo(tam, grosor=None, nombre='c'):
    im = Image.new('RGBA', (tam, tam), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    if grosor: 
        d.ellipse([0, 0, tam-1, tam-1], fill=(255, 255, 255, 70), outline=(255, 255, 255, 230), width=grosor)
    else:
        d.ellipse([0, 0, tam-1, tam-1], fill=(255, 255, 255, 255))
    im.save(os.path.join(ui, nombre + '.png'))
circulo(64, 4, 'escudo'); circulo(32, None, 'punto')
Image.new('RGBA', (4, 4), (255, 255, 255, 255)).save(os.path.join(ui, 'blanco.png'))
# chispa de golpe: estrella de 4 puntas
im = Image.new('RGBA', (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.polygon([(16, 0), (19, 13), (32, 16), (19, 19), (16, 32), (13, 19), (0, 16), (13, 13)], fill=(255, 255, 255, 255))
im.save(os.path.join(ui, 'chispa.png'))

# ---------- Escenarios ----------
esc = os.path.join(ARTE, 'Escenarios'); os.makedirs(esc, exist_ok=True)
for i in range(1, 5):
    shutil.copy(os.path.join(SRC, f'Pixel-Art-Battlegrounds/PNG/Battleground{i}/Bright/Battleground{i}.png'), os.path.join(esc, f'fondo_{i}.png'))
tiles_src = os.path.expanduser('~/mnt/2D Juego Plataformas/Plataformas 2D/Assets/Arte/Tiles')
tdst = os.path.join(ARTE, 'Tiles'); os.makedirs(tdst, exist_ok=True)
for f in glob.glob(os.path.join(tiles_src, '*.png')):
    shutil.copy(f, tdst)

# ---------- Narrador ----------
nar = os.path.join(DST, 'Resources', 'Audio', 'Narrador'); os.makedirs(nar, exist_ok=True)
for f in glob.glob(os.path.join(BASE, '*.wav')):
    n = re.sub(r'^\d+\.\s*', '', os.path.basename(f)[:-4]).lower()
    n = re.sub(r'[^a-z0-9]+', '_', n).strip('_')
    shutil.copy(f, os.path.join(nar, n + '.wav'))
print('narrador:', sorted(os.listdir(nar)))

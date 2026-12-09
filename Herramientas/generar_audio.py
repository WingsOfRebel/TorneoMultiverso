# Genera los efectos de sonido y la música de Torneo Multiverso con ondas y ruido (sonido original).
import os, wave, numpy as np
SR = 44100
OUT = os.path.expanduser('~/mnt/Smash-Like/TorneoMultiverso/Assets/Resources/Audio')
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)

def t(d): return np.arange(int(SR * d)) / SR
def onda(f, d, tipo='seno', duty=0.5):
    f = np.broadcast_to(np.asarray(f, dtype=float), (int(SR*d),)) if np.ndim(f) else np.full(int(SR*d), float(f))
    fase = np.cumsum(f) / SR
    if tipo == 'seno': return np.sin(2*np.pi*fase)
    if tipo == 'cuadrada': return np.where((fase % 1) < duty, 1.0, -1.0)
    if tipo == 'triangulo': return 2*np.abs(2*(fase % 1) - 1) - 1
    if tipo == 'sierra': return 2*(fase % 1) - 1
def ruido(d): return rng.uniform(-1, 1, int(SR*d))
def env(n, ataque=0.005, caida=8.0):
    x = np.arange(n) / SR
    a = np.clip(x / max(ataque, 1e-4), 0, 1)
    return a * np.exp(-caida * x)
def pb(x, corte):  # pasa bajos de un polo
    a = np.exp(-2*np.pi*corte/SR); y = np.empty_like(x); acc = 0.0
    for i in range(len(x)):
        acc = (1-a)*x[i] + a*acc; y[i] = acc
    return y
def barrido(f0, f1, d, tipo='seno', vol=0.5, caida=6.0, duty=0.5):
    f = np.geomspace(f0, f1, int(SR*d)); return onda(f, d, tipo, duty) * env(len(f), 0.003, caida) * vol
def mezcla(*ps):
    n = max(len(p) for p in ps); y = np.zeros(n)
    for p in ps: y[:len(p)] += p
    return y
def guardar(nombre, x, vol=0.9):
    x = np.asarray(x, dtype=float); m = np.max(np.abs(x)) or 1
    x = np.clip(x / m * vol, -1, 1)
    with wave.open(os.path.join(OUT, nombre + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype('<i2').tobytes())

# ---------- Efectos ----------
def golpe(cuerpo, ruidoVol, corte, d):
    r = pb(ruido(d), corte) * env(int(SR*d), 0.001, 22) * ruidoVol
    return mezcla(r, barrido(cuerpo, cuerpo*0.4, d, 'seno', 0.9, 18))
guardar('sfx_golpe_debil', golpe(220, 0.8, 2500, 0.12), 0.7)
guardar('sfx_golpe_medio', golpe(160, 1.0, 1800, 0.2), 0.8)
guardar('sfx_golpe_fuerte', mezcla(golpe(110, 1.2, 1400, 0.45), barrido(900, 120, 0.3, 'cuadrada', 0.25, 9)), 0.95)
guardar('sfx_corte', pb(ruido(0.18), 3500) * np.sin(np.linspace(0, np.pi, int(SR*0.18)))**2 * 0.6, 0.5)
guardar('sfx_escudo', mezcla(barrido(1200, 900, 0.15, 'triangulo', 0.5, 20), barrido(1800, 1500, 0.12, 'seno', 0.3, 25)), 0.6)
guardar('sfx_escudo_roto', mezcla(pb(ruido(0.6), 5000) * env(int(SR*0.6), 0.001, 6), barrido(1400, 200, 0.6, 'cuadrada', 0.3, 4)), 0.9)
boom = pb(ruido(1.2), 600) * env(int(SR*1.2), 0.002, 3.5)
guardar('sfx_ko', mezcla(boom, barrido(80, 35, 1.2, 'seno', 0.9, 3), barrido(2000, 300, 0.4, 'sierra', 0.2, 6)), 1.0)
guardar('sfx_salto', barrido(300, 700, 0.12, 'cuadrada', 0.4, 18, 0.25), 0.45)
guardar('sfx_doble_salto', barrido(450, 1000, 0.14, 'cuadrada', 0.4, 16, 0.25), 0.45)
guardar('sfx_aterrizar', pb(ruido(0.08), 900) * env(int(SR*0.08), 0.001, 40), 0.4)
carga = onda(np.linspace(220, 880, int(SR*1.0)), 1.0, 'cuadrada', 0.3) * 0.3 * (0.6 + 0.4*np.sin(2*np.pi*14*t(1.0)))
guardar('sfx_carga', carga, 0.35)
guardar('sfx_disparo', mezcla(pb(ruido(0.25), 4000) * env(int(SR*0.25), 0.001, 18), barrido(600, 90, 0.15, 'cuadrada', 0.5, 25)), 0.8)
guardar('sfx_vapor', pb(ruido(0.5), 6000) * np.sin(np.linspace(0, np.pi, int(SR*0.5))) * 0.6, 0.5)
guardar('sfx_magia', mezcla(barrido(300, 1200, 0.4, 'triangulo', 0.4, 4), barrido(450, 1800, 0.4, 'seno', 0.3, 4)), 0.55)
guardar('sfx_embestida', mezcla(pb(ruido(0.3), 2500) * np.sin(np.linspace(0, np.pi, int(SR*0.3))), barrido(200, 500, 0.3, 'sierra', 0.15, 6)), 0.6)
guardar('sfx_recuperacion', barrido(250, 1600, 0.35, 'cuadrada', 0.4, 5, 0.3), 0.5)
guardar('sfx_reaparecer', mezcla(*[np.concatenate([np.zeros(int(SR*0.07*i)), barrido(f, f, 0.25, 'triangulo', 0.4, 10)]) for i, f in enumerate([523, 659, 784, 1047])]), 0.55)
guardar('sfx_cursor', barrido(900, 900, 0.05, 'cuadrada', 0.4, 40, 0.25), 0.35)
guardar('sfx_confirmar', mezcla(barrido(660, 660, 0.08, 'cuadrada', 0.4, 20), np.concatenate([np.zeros(int(SR*0.07)), barrido(990, 990, 0.14, 'cuadrada', 0.4, 14)])), 0.45)
guardar('sfx_cancelar', barrido(500, 250, 0.15, 'cuadrada', 0.4, 12), 0.4)

# ---------- Música ----------
def nota_hz(m): return 440.0 * 2 ** ((m - 69) / 12)
def cancion(bpm, compases, acordes, melodia, bajoTipo, leadTipo, conBateria=True, swing=False):
    corchea = 60 / bpm / 2
    total = int(SR * corchea * 8 * compases)
    mus = np.zeros(total + SR)
    def poner(s, tt):
        i = int(tt * SR); mus[i:i+len(s)] += s[:len(mus)-i]
    for c in range(compases):
        raiz = acordes[c % len(acordes)]
        for k in range(8):
            tt = (c*8 + k) * corchea
            nb = raiz - 24 + (12 if k % 2 else 0) + (7 if k in (5,) else 0)
            poner(onda(nota_hz(nb), corchea*0.95, bajoTipo, 0.3) * env(int(SR*corchea*0.95), 0.003, 5) * 0.32, tt)
            if conBateria:
                if k in (0, 3, 4) : poner(barrido(130, 45, 0.2, 'seno', 1.0, 16), tt)
                if k in (2, 6): poner(pb(ruido(0.16), 3500) * env(int(SR*0.16), 0.001, 22) * 0.55, tt)
                poner(ruido(0.03) * env(int(SR*0.03), 0.001, 90) * 0.13, tt + corchea/2 * (1 if k % 2 else 0))
            # arpegio de acorde suave
            arp = [raiz, raiz+3 if c % 2 == 0 else raiz+4, raiz+7, raiz+12][k % 4]
            poner(onda(nota_hz(arp), corchea*0.5, 'triangulo') * env(int(SR*corchea*0.5), 0.003, 12) * 0.10, tt)
            m = melodia[(c*8 + k) % len(melodia)]
            if m: poner(mezcla(onda(nota_hz(m), corchea*0.9, leadTipo, 0.25) * env(int(SR*corchea*0.9), 0.004, 4) * 0.20,
                               onda(nota_hz(m+12), corchea*0.9, 'seno') * env(int(SR*corchea*0.9), 0.004, 6) * 0.05), tt)
    return mus[:total]

# Combate: rápido y heroico (La menor)
acCombate = [57, 53, 55, 52, 57, 53, 50, 52]
melCombate = [69,0,72,74, 76,0,74,72, 77,0,76,74, 72,0,71,72,
              74,0,77,79, 81,0,79,77, 76,74,72,71, 69,0,0,64,
              69,72,76,72, 69,72,76,79, 77,76,74,72, 74,0,72,0,
              71,72,74,76, 77,79,81,83, 84,0,83,81, 79,0,76,0]
guardar('musica_combate', cancion(150, 16, acCombate, melCombate, 'cuadrada', 'cuadrada'), 0.85)
# Menú: más tranquilo (Do mayor)
acMenu = [60, 57, 53, 55]
melMenu = [72,0,76,0, 79,0,76,74, 72,0,69,0, 72,74,76,0, 77,0,76,74, 72,0,74,76, 79,0,0,77, 76,0,74,0]
guardar('musica_menu', cancion(112, 16, acMenu, melMenu, 'triangulo', 'cuadrada', conBateria=True), 0.75)
# Victoria: fanfarria corta
fan = np.zeros(int(SR*3.2))
for i, (m, dd) in enumerate([(72,0.15),(72,0.15),(72,0.15),(76,0.45),(74,0.3),(77,0.3),(79,1.2)]):
    st = sum(x[1] for x in [(72,0.15),(72,0.15),(72,0.15),(76,0.45),(74,0.3),(77,0.3)][:i])
    s = mezcla(onda(nota_hz(m), dd, 'cuadrada', 0.3)*env(int(SR*dd),0.004,2)*0.4, onda(nota_hz(m-12), dd, 'triangulo')*env(int(SR*dd),0.004,2)*0.3)
    fan[int(st*SR):int(st*SR)+len(s)] += s[:len(fan)-int(st*SR)]
guardar('musica_victoria', fan, 0.8)
print(sorted(os.listdir(OUT)))

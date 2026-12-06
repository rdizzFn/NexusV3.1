#!/usr/bin/env python3
"""
Genera TODOS los efectos de sonido y las músicas procedurales de NEXUS.
Todo el audio se sintetiza matemáticamente (numpy), por lo que es 100% original
y no tiene problemas de licencias. Salida: NexusPOO/Assets/Audio/{Sfx,Musica}
Uso:  python Tools/generar_audio.py
"""
import os, wave
import numpy as np

SR = 44100
RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "NexusPOO", "Assets", "Audio")
SFX = os.path.join(RAIZ, "Sfx")
MUS = os.path.join(RAIZ, "Musica")
os.makedirs(SFX, exist_ok=True); os.makedirs(MUS, exist_ok=True)
rng = np.random.default_rng(7)

def t_(d): return np.linspace(0, d, int(SR * d), endpoint=False)
def env(n, a=0.005, d=0.1, s=0.0, r=0.1):
    e = np.ones(n); na, nd, nr = int(a*SR), int(d*SR), int(r*SR)
    na = max(1, min(na, n)); e[:na] = np.linspace(0, 1, na)
    nd = min(nd, n-na)
    if nd > 0: e[na:na+nd] = np.linspace(1, max(s, 0.0001), nd) if s > 0 else np.linspace(1, 0, nd)**2 if False else np.linspace(1, s, nd)
    if na+nd < n: e[na+nd:] = s
    nr = min(nr, n)
    if nr > 0: e[n-nr:] *= np.linspace(1, 0, nr)
    return e
def sine(f, d, ph=0): t = t_(d); return np.sin(2*np.pi*f*t + ph)
def sweep(f0, f1, d, kind="exp"):
    t = t_(d)
    f = f0*(f1/f0)**(t/d) if kind == "exp" else f0 + (f1-f0)*t/d
    return np.sin(2*np.pi*np.cumsum(f)/SR)
def saw(f, d): t = t_(d); return 2*((f*t) % 1.0) - 1
def square(f, d, duty=0.5): t = t_(d); return np.where(((f*t) % 1.0) < duty, 1.0, -1.0)
def noise(d): return rng.uniform(-1, 1, int(SR*d))
def lowpass(x, fc):
    a = np.exp(-2*np.pi*fc/SR); y = np.zeros_like(x); p = 0.0
    for i in range(len(x)): p = (1-a)*x[i] + a*p; y[i] = p
    return y
def lp_fast(x, fc):
    # filtro de un polo vectorizado aproximado mediante media móvil exponencial por bloques
    k = max(1, int(SR/(2*np.pi*fc)))
    ker = np.exp(-np.arange(k*5)/k); ker /= ker.sum()
    return np.convolve(x, ker)[:len(x)]
def hp_fast(x, fc): return x - lp_fast(x, fc)
def echo(x, delay=0.18, fb=0.35, n=3):
    out = np.zeros(len(x) + int(delay*SR*n) + 1); out[:len(x)] += x
    for i in range(1, n+1):
        o = int(delay*SR*i); out[o:o+len(x)] += x * fb**i
    return out
def norm(x, peak=0.8):
    m = np.max(np.abs(x)) or 1.0
    return x / m * peak
def guardar(ruta, x, stereo=False):
    x = np.clip(x, -1, 1); pcm = (x*32767).astype(np.int16)
    if stereo and x.ndim == 1: pcm = np.stack([pcm, pcm], 1)
    with wave.open(ruta, "wb") as w:
        w.setnchannels(2 if pcm.ndim == 2 else 1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())
def sfx(nombre, x, peak=0.8):
    guardar(os.path.join(SFX, nombre + ".wav"), norm(x, peak)); print("sfx", nombre)

def nota(m): return 440.0 * 2 ** ((m-69)/12)
def tono(f, d, tipo="sine", a=0.005, dec=0.2, s=0.0, r=0.1, vol=1.0):
    w = {"sine": sine, "saw": saw, "square": square}[tipo](f, d)
    return w * env(len(w), a, dec, s, r) * vol
def mezclar(partes, total=None):
    n = total or max(o+len(x) for o, x in partes)
    out = np.zeros(int(n))
    for o, x in partes:
        o = int(o); out[o:o+len(x)] += x[:max(0, len(out)-o)]
    return out

# ---------------------------------------------------------------- EFECTOS
sfx("click", tono(1200, 0.06, "square", 0.001, 0.05, 0, 0.01)*0.5 + tono(800, 0.06, "sine", 0.001, 0.05, 0, 0.01), 0.5)
sfx("hover", tono(1800, 0.04, "sine", 0.002, 0.03, 0, 0.01), 0.25)
sfx("abrir", sweep(300, 900, 0.18) * env(int(0.18*SR), 0.01, 0.15, 0, 0.03), 0.5)
sfx("cerrar", sweep(900, 300, 0.16) * env(int(0.16*SR), 0.01, 0.13, 0, 0.03), 0.5)
sfx("error", (square(110, 0.25) + 0.6*square(117, 0.25)) * env(int(0.25*SR), 0.002, 0.2, 0.2, 0.05), 0.5)
sfx("ataque", hp_fast(noise(0.2), 600) * env(int(0.2*SR), 0.01, 0.18, 0, 0.02) * np.linspace(0.4, 1, int(0.2*SR)) + 0.3*sweep(900, 200, 0.2), 0.6)
sfx("golpe", mezclar([(0, sweep(220, 50, 0.22)*env(int(0.22*SR), 0.001, 0.2, 0, 0.02)), (0, lp_fast(noise(0.1), 3000)*env(int(0.1*SR), 0.001, 0.09, 0, 0.01)*0.8)]), 0.85)
sfx("herido", mezclar([(0, sweep(500, 120, 0.3)*env(int(0.3*SR), 0.002, 0.28, 0, 0.02)), (0, lp_fast(noise(0.2), 2000)*env(int(0.2*SR), 0.001, 0.18, 0, 0.02)*0.7)]), 0.8)
sfx("enemigo_muere", mezclar([(0, lp_fast(noise(0.6), 1200)*env(int(0.6*SR), 0.005, 0.55, 0, 0.05)), (0, sweep(300, 40, 0.6)*env(int(0.6*SR), 0.002, 0.55, 0, 0.05))]), 0.85)
sfx("jugador_muere", echo(mezclar([(0, sweep(440, 55, 1.2)*env(int(1.2*SR), 0.01, 1.1, 0, 0.1)), (0, lp_fast(noise(1.0), 800)*env(int(1.0*SR), 0.01, 0.9, 0, 0.1)*0.6)]), 0.25, 0.4, 3), 0.8)
sfx("recoger", mezclar([(0, tono(nota(79), 0.12, "sine", 0.002, 0.1)), (0.07*SR, tono(nota(84), 0.12, "sine", 0.002, 0.1)), (0.14*SR, tono(nota(91), 0.2, "sine", 0.002, 0.18))]), 0.6)
sfx("usar_objeto", echo(sweep(400, 1600, 0.35)*env(int(0.35*SR), 0.02, 0.3, 0, 0.05)*0.7 + 0.3*sine(1600, 0.35)*env(int(0.35*SR), 0.1, 0.2, 0, 0.05), 0.12, 0.3, 2), 0.6)
sfx("escaneo", mezclar([(0, sweep(300, 2400, 0.5)*env(int(0.5*SR), 0.02, 0.4, 0.2, 0.08)*0.6), (0.2*SR, tono(2400, 0.2, "sine", 0.01, 0.15)*0.5)]), 0.55)
sfx("dash", hp_fast(noise(0.25), 400)*np.linspace(1, 0, int(0.25*SR))**1.5 * 0.9 + 0.2*sweep(600, 150, 0.25), 0.6)
sfx("disparo", sweep(1800, 200, 0.22)*env(int(0.22*SR), 0.001, 0.2, 0, 0.02) + 0.3*square(220, 0.22)*env(int(0.22*SR), 0.001, 0.1, 0, 0.1), 0.55)
sfx("pulso", echo(mezclar([(0, sweep(120, 35, 0.9)*env(int(0.9*SR), 0.005, 0.85, 0, 0.05)), (0, lp_fast(noise(0.9), 500)*env(int(0.9*SR), 0.02, 0.8, 0, 0.05)*0.8)]), 0.2, 0.4, 2), 0.9)
sfx("guardar", mezclar([(0, tono(nota(72), 0.1)), (0.1*SR, tono(nota(76), 0.1)), (0.2*SR, tono(nota(79), 0.1)), (0.3*SR, tono(nota(84), 0.35, "sine", 0.005, 0.3))]), 0.55)
sfx("nivel", echo(mezclar([(i*0.09*SR, tono(nota(n), 0.25, "saw", 0.005, 0.2, 0.3, 0.1)*0.4 + tono(nota(n+12), 0.25, "sine", 0.005, 0.2, 0.3, 0.1)*0.4) for i, n in enumerate([60, 64, 67, 72, 76])]), 0.15, 0.3, 2), 0.7)
sfx("mision", echo(mezclar([(0, tono(nota(76), 0.4, "sine", 0.005, 0.35)), (0.15*SR, tono(nota(83), 0.5, "sine", 0.005, 0.45))]), 0.2, 0.35, 3), 0.6)
sfx("logro", echo(mezclar([(i*0.12*SR, tono(nota(n), 0.5, "sine", 0.002, 0.45)) for i, n in enumerate([84, 88, 91, 96])]), 0.15, 0.4, 3), 0.65)
sfx("evento", mezclar([(0, tono(660, 0.12, "square", 0.002, 0.1, 0, 0.02)*0.4), (0.15*SR, tono(880, 0.18, "square", 0.002, 0.15, 0, 0.03)*0.4)]), 0.5)
sfx("alerta", mezclar([(i*0.22*SR, tono(520, 0.2, "saw", 0.005, 0.18, 0, 0.02)*0.5) for i in range(3)]), 0.55)
sfx("checkpoint", echo(mezclar([(0, tono(nota(67), 0.3, "sine")), (0.12*SR, tono(nota(74), 0.5, "sine", 0.005, 0.45))]), 0.18, 0.35, 3), 0.55)
sfx("victoria", echo(mezclar([(i*0.16*SR, tono(nota(n), 0.5 if i < 5 else 1.2, "saw", 0.01, 0.4, 0.35, 0.3)*0.35 + tono(nota(n-12), 0.5 if i < 5 else 1.2, "sine", 0.01, 0.4, 0.4, 0.3)*0.5) for i, n in enumerate([60, 64, 67, 72, 76, 79])]), 0.25, 0.35, 3), 0.7)
sfx("derrota", echo(mezclar([(i*0.4*SR, tono(nota(n), 0.9, "saw", 0.02, 0.6, 0.2, 0.3)*0.4) for i, n in enumerate([64, 60, 57, 52])]), 0.3, 0.4, 3), 0.7)

# ----------------------------------------------------------------- MÚSICA
def pad(freqs, d, vol=0.2):
    x = np.zeros(int(SR*d))
    for f in freqs:
        for det in (0.996, 1.0, 1.004):
            x += np.sin(2*np.pi*f*det*t_(d) + rng.uniform(0, 6.28))
    x = x / (len(freqs)*3) * vol
    n = len(x); return x * env(n, d*0.35, d*0.3, 0.8, d*0.35) if False else x * np.minimum(1, np.minimum(np.linspace(0, 1, n)*6, np.linspace(1, 0, n)*6))

def loop_musica(nombre, bpm, acordes, arp_patron, bajo_tipo, vol_arp, comp=16, percusion=False, brillo=0.5):
    beat = 60.0/bpm; compas = beat*4
    total = compas*len(acordes)*(comp//len(acordes) if comp % len(acordes) == 0 else 1)
    reps = comp//len(acordes)
    partes = []
    n_comp = len(acordes)*reps
    for c in range(n_comp):
        ac = acordes[c % len(acordes)]; o = c*compas
        partes.append((o*SR, pad([nota(m) for m in ac], compas*1.15, 0.5)))
        raiz = nota(ac[0]-12)
        partes.append((o*SR, tono(raiz, compas*0.98, bajo_tipo, 0.05, 0.4, 0.7, 0.2)*0.35))
        for i, paso in enumerate(arp_patron):
            if paso is None: continue
            m = ac[paso % len(ac)] + 12*(paso//len(ac)) + 12
            partes.append(((o + i*beat/2)*SR, tono(nota(m), beat*0.9, "sine", 0.003, 0.25, 0.1, 0.2)*vol_arp + tono(nota(m)*2, beat*0.9, "sine", 0.003, 0.2, 0.0, 0.1)*vol_arp*brillo*0.4))
        if percusion:
            for b in range(4):
                partes.append(((o + b*beat)*SR, sweep(150, 45, 0.18)*env(int(0.18*SR), 0.001, 0.16, 0, 0.02)*(0.55 if b % 2 == 0 else 0.35)))
            for b in range(8):
                partes.append(((o + (b+0.5)*beat/2)*SR, hp_fast(noise(0.05), 6000)*env(int(0.05*SR), 0.001, 0.04, 0, 0.005)*0.12))
    total_n = int(compas*n_comp*SR)
    x = mezclar(partes, total_n + SR*3)
    x = echo(x, beat*0.75, 0.3, 3)[:len(x)]
    # cierra el bucle sumando la cola al principio
    cola = x[total_n:]; x = x[:total_n].copy(); x[:len(cola)] += cola[:len(x)]
    x = norm(x, 0.7)
    guardar(os.path.join(MUS, nombre + ".wav"), x); print("musica", nombre, round(len(x)/SR, 1), "s")

# Exploración: ambiente lento y misterioso (La menor)
loop_musica("MusicaExploracion", 72, [[57, 60, 64], [53, 57, 60], [55, 59, 62], [52, 55, 59]],
            [0, None, 2, None, 1, None, 2, None], "sine", 0.18, comp=16, percusion=False, brillo=0.7)
# Combate: más rápido, tenso, con percusión
loop_musica("MusicaCombate", 132, [[57, 60, 64], [57, 60, 63], [53, 57, 60], [55, 58, 62]],
            [0, 2, 1, 2, 0, 2, 1, 3], "saw", 0.12, comp=16, percusion=True, brillo=0.2)
print("Listo.")

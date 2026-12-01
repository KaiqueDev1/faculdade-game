"""
Gera as músicas (estilo chiptune) e os efeitos sonoros do jogo Faísca: A Última Brasa.
Áudio original, sintetizado por código para este projeto, liberado como CC0.

Uso:  python3 tools/gerar_audio.py   (salva em Assets/Audio/)
"""
import os
import wave
import numpy as np

SR = 22050
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Audio")
rng = np.random.default_rng(7)


def save(sig, *path):
    p = os.path.join(ROOT, *path)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    sig = np.clip(sig, -1, 1)
    data = (sig * 32000).astype(np.int16)
    with wave.open(p, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def t_(dur):
    return np.arange(int(SR * dur)) / SR


def env(n, a=0.005, r=0.05, sustain=1.0):
    e = np.ones(n) * sustain
    na, nr = max(1, int(a * SR)), max(1, int(r * SR))
    e[:na] = np.linspace(0, sustain, na)
    if nr < n:
        e[-nr:] = np.linspace(sustain, 0, nr)
    return e


def square(freq, t, duty=0.5):
    phase = np.cumsum(np.broadcast_to(freq, t.shape)) / SR
    return np.where((phase % 1) < duty, 1.0, -1.0)


def triangle(freq, t):
    phase = np.cumsum(np.broadcast_to(freq, t.shape)) / SR
    return 2 * np.abs(2 * (phase % 1) - 1) - 1


def noise(n):
    return rng.uniform(-1, 1, n)


def lowpass(x, k=8):
    return np.convolve(x, np.ones(k) / k, mode="same")


def note(n):
    """Número MIDI -> Hz."""
    return 440.0 * 2 ** ((n - 69) / 12)


# ---------------------------------------------------------------- efeitos

def sfx():
    out = {}
    t = t_(0.16)
    f = np.linspace(330, 760, t.size)
    out["pulo"] = square(f, t, 0.25) * env(t.size, r=0.08) * 0.35

    n = int(SR * 0.09)
    out["aterrissar"] = lowpass(noise(n), 30) * np.linspace(1, 0, n) ** 2 * 0.8

    t = t_(0.14)
    f = np.where(t < 0.05, note(83), note(88))
    out["brasa"] = square(f, t, 0.5) * env(t.size, r=0.06) * 0.3

    seq = [72, 76, 79, 84, 88]
    parts = []
    for i, m in enumerate(seq):
        tt = t_(0.08 if i < 4 else 0.35)
        parts.append((square(note(m), tt, 0.25) * 0.6 + triangle(note(m + 12), tt) * 0.4) * env(tt.size, r=0.05 if i < 4 else 0.3))
    out["fragmento"] = np.concatenate(parts) * 0.35

    parts = []
    for m in [67, 71, 74, 79, 83, 86]:
        tt = t_(0.07)
        parts.append(square(note(m), tt, 0.5) * env(tt.size, r=0.03))
    out["vida_extra"] = np.concatenate(parts) * 0.3

    t = t_(0.3)
    f = np.linspace(420, 120, t.size)
    out["dano"] = (square(f, t, 0.5) * 0.6 + noise(t.size) * 0.3) * env(t.size, r=0.15) * 0.4

    t = t_(0.18)
    f = np.linspace(180, 60, t.size)
    out["pisao"] = (np.sin(2 * np.pi * np.cumsum(f) / SR) * 0.8 + lowpass(noise(t.size), 6) * 0.4) * env(t.size, r=0.12) * 0.7

    t = t_(0.7)
    whoosh = lowpass(noise(t.size), 12) * np.linspace(0, 1, t.size) * np.exp(-((t - 0.35) ** 2) / 0.03)
    chord = sum(triangle(note(m), t) for m in (64, 67, 71)) / 3 * env(t.size, a=0.2, r=0.3)
    out["checkpoint"] = whoosh * 0.5 + chord * 0.35

    melody = [(72, .12), (76, .12), (79, .12), (84, .3), (79, .12), (84, .6)]
    parts = []
    for m, d in melody:
        tt = t_(d)
        parts.append((square(note(m), tt, 0.5) * 0.5 + triangle(note(m - 12), tt) * 0.5) * env(tt.size, r=0.05))
    out["fase_completa"] = np.concatenate(parts) * 0.4

    melody = [(67, .25), (66, .25), (65, .25), (64, .9)]
    parts = []
    for m, d in melody:
        tt = t_(d)
        vib = note(m) * (1 + 0.01 * np.sin(2 * np.pi * 6 * tt))
        parts.append((square(vib, tt, 0.5) * 0.5 + triangle(note(m - 12), tt) * 0.5) * env(tt.size, r=0.1))
    out["game_over"] = np.concatenate(parts) * 0.4

    t = t_(0.05)
    out["clique"] = square(note(84), t, 0.5) * env(t.size, r=0.03) * 0.25
    return out


# ---------------------------------------------------------------- músicas

def kick(n):
    t = np.arange(n) / SR
    f = 120 * np.exp(-t * 30) + 40
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 18)


def snare(n):
    t = np.arange(n) / SR
    return noise(n) * np.exp(-t * 25) * 0.6


def hat(n):
    t = np.arange(n) / SR
    return (noise(n) - lowpass(noise(n), 3)) * np.exp(-t * 60) * 0.3


def song(bpm, root, progression, scale, bars_per_chord=1, drums=True, lead_duty=0.25, seed=1, density=0.7):
    """Gera um loop de música: baixo (triângulo), arpejo, melodia (quadrada) e bateria."""
    r = np.random.default_rng(seed)
    beat = 60 / bpm
    step = beat / 4  # semicolcheia
    steps_per_bar = 16
    total_steps = len(progression) * bars_per_chord * steps_per_bar
    n_step = int(SR * step)
    total = n_step * total_steps
    mix = np.zeros(total)

    # motivo da melodia que se repete (deixa a música "grudenta")
    motif = [r.choice(scale) if r.random() < density else None for _ in range(steps_per_bar)]
    for i in range(0, steps_per_bar, 4):
        if motif[i] is None:
            motif[i] = r.choice(scale)

    for s in range(total_steps):
        bar = s // steps_per_bar
        chord = progression[(bar // bars_per_chord) % len(progression)]
        pos = s % steps_per_bar
        start = s * n_step
        tt = np.arange(n_step) / SR

        # baixo: semínimas
        if pos % 4 == 0:
            m = root - 12 + chord[0]
            seg = triangle(note(m), tt) * env(n_step, r=0.02) * 0.45
            mix[start:start + n_step] += seg
        # arpejo
        m = root + 12 + chord[pos % 3] + (12 if pos % 6 == 5 else 0)
        mix[start:start + n_step] += square(note(m), tt, 0.125) * env(n_step, r=0.02) * 0.06
        # melodia (2 colcheias por nota)
        if pos % 2 == 0:
            deg = motif[pos]
            if deg is not None:
                var = 0 if (bar % 4) < 2 else (2 if pos > 8 else 0)
                m = root + 12 + deg + var
                n2 = n_step * 2
                if start + n2 <= total:
                    tt2 = np.arange(n2) / SR
                    mix[start:start + n2] += square(note(m), tt2, lead_duty) * env(n2, r=0.06, sustain=0.9) * 0.12
        # bateria
        if drums:
            if pos in (0, 8) or (pos == 10 and bar % 2 == 1):
                mix[start:start + n_step] += kick(n_step) * 0.5
            if pos in (4, 12):
                mix[start:start + n_step] += snare(n_step) * 0.35
            if pos % 2 == 0:
                mix[start:start + n_step] += hat(n_step) * 0.4

    # leve fade nas pontas para o loop não estalar
    f = int(0.01 * SR)
    mix[:f] *= np.linspace(0, 1, f)
    mix[-f:] *= np.linspace(1, 0, f)
    return mix / max(1e-6, np.max(np.abs(mix))) * 0.8


MAJ = [0, 2, 4, 7, 9]          # pentatônica maior
MIN = [0, 3, 5, 7, 10]         # pentatônica menor
I, IV, V, vi = (0, 4, 7), (5, 9, 12), (7, 11, 14), (9, 12, 16)
i_, iv_, VI_, VII_ = (0, 3, 7), (5, 8, 12), (8, 12, 15), (10, 14, 17)


def ab(**kw):
    """Parte A + parte B (mesmos acordes, melodia diferente) para o loop não cansar."""
    a = song(**kw)
    kw["seed"] = kw.get("seed", 1) + 100
    return np.concatenate([a, song(**kw)])


def songs():
    return {
        "musica_menu": ab(bpm=84, root=57, progression=[i_, VI_, iv_, VII_], scale=MIN, bars_per_chord=2, drums=False, seed=3, density=0.5),
        "musica_fase1": ab(bpm=112, root=60, progression=[I, V, vi, IV], scale=MAJ, bars_per_chord=2, seed=11),
        "musica_fase2": ab(bpm=120, root=62, progression=[vi, IV, I, V], scale=MIN, bars_per_chord=2, lead_duty=0.5, seed=21),
        "musica_fase3": ab(bpm=128, root=57, progression=[i_, VII_, VI_, VII_], scale=MIN, bars_per_chord=2, seed=31),
        "musica_fase4": ab(bpm=144, root=55, progression=[i_, iv_, VI_, VII_], scale=MIN, bars_per_chord=2, lead_duty=0.5, seed=41, density=0.85),
    }


def main():
    for name, sig in sfx().items():
        save(sig, "SFX", name + ".wav")
    for name, sig in songs().items():
        save(sig, "Music", name + ".wav")


if __name__ == "__main__":
    main()

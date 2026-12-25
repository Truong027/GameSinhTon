"""
EmberIsle v35b — Studio Multi-Instrument Adaptive Music Synthesizer
Generates 4 seamless-loop 44.1 kHz Stereo PCM 16-bit WAV tracks using numpy DSP:
  - Music_DayExploration.wav   (40.0s, D Dorian coastal sunlit adventure)
  - Music_NightMystery.wav     (36.0s, D Minor nocturnal mist & starlight)
  - Music_CaveDepths.wav       (40.0s, C Phrygian subterranean cavern & crystal echoes)
  - Music_BloodMoonCombat.wav  (32.0s, D Harmonic Minor urgent survival percussion & brass)

Instruments synthesized:
  - Karplus-Strong plucked acoustic guitar / harp with warm body filtering
  - Felt upright piano (detuned harmonic partials + soft hammer thump)
  - Warm detuned bowed string ensemble pad (sawtooth bank + 2-pole LPF)
  - Deep cello / contrabass foundation
  - Breath-articulated wooden flute lead with natural vibrato
  - Shimmering celesta / marimba crystal motif with stereo ping-pong delay
  - Formant-filtered ethereal choir pad ("ah"/"oo" vowels)
  - Taiko war drums, rim clicks & FM brass stabs (Blood Moon combat)
  - Schroeder stereo algorithmic reverb + 2.0s seamless loop crossfade + soft-knee limiter
"""

import os
import wave
import math
import numpy as np

SR = 44100
OUT_DIR = r"e:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Audio\Music"
CROSSFADE_SEC = 2.0

NOTE_NAMES = {
    "C": 0, "C#": 1, "Db": 1, "D": 2, "D#": 3, "Eb": 3, "E": 4,
    "F": 5, "F#": 6, "Gb": 6, "G": 7, "G#": 8, "Ab": 8, "A": 9,
    "A#": 10, "Bb": 10, "B": 11
}


def midi_hz(note):
    if isinstance(note, (int, float)):
        return 440.0 * (2.0 ** ((note - 69.0) / 12.0))
    name = note[:-1]
    octave = int(note[-1])
    midi = (octave + 1) * 12 + NOTE_NAMES[name]
    return 440.0 * (2.0 ** ((midi - 69.0) / 12.0))


def one_pole_lpf(sig, cutoff_hz):
    cutoff = np.clip(cutoff_hz, 40.0, SR * 0.45)
    alpha = 1.0 - math.exp(-2.0 * math.pi * cutoff / SR)
    out = np.empty_like(sig)
    y = 0.0
    # Vectorized via scipy-free exponential decay approximation? Use fast chunked loop on small envelopes or exact filter.
    # For speed in pure numpy on 1.7M samples, use frequency-domain gentle rolloff for static cutoffs.
    n = len(sig)
    fft = np.fft.rfft(sig)
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    resp = 1.0 / np.sqrt(1.0 + (freqs / cutoff) ** 4)
    return np.fft.irfft(fft * resp, n=n).astype(np.float32)


def bandpass_fft(sig, lo_hz, hi_hz, order=2):
    n = len(sig)
    fft = np.fft.rfft(sig)
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    lo = np.maximum(lo_hz, 20.0)
    hi = np.minimum(hi_hz, SR * 0.48)
    hp = 1.0 / np.sqrt(1.0 + (lo / np.maximum(freqs, 1.0)) ** (2 * order))
    lp = 1.0 / np.sqrt(1.0 + (freqs / hi) ** (2 * order))
    return np.fft.irfft(fft * hp * lp, n=n).astype(np.float32)


def add_stereo(buf, start_sec, mono_sig, gain=1.0, pan=0.0):
    total = buf.shape[1]
    n = len(mono_sig)
    if start_sec < 0 or n == 0 or total == 0:
        return
    i0 = int(round(start_sec * SR)) % total
    if n > total:
        mono_sig = mono_sig[:total]
        n = total
    ang = (np.clip(pan, -1.0, 1.0) + 1.0) * (math.pi * 0.25)
    gl = gain * math.cos(ang)
    gr = gain * math.sin(ang)
    if i0 + n <= total:
        buf[0, i0:i0 + n] += mono_sig * gl
        buf[1, i0:i0 + n] += mono_sig * gr
    else:
        part = total - i0
        buf[0, i0:total] += mono_sig[:part] * gl
        buf[1, i0:total] += mono_sig[:part] * gr
        rem = n - part
        buf[0, :rem] += mono_sig[part:] * gl
        buf[1, :rem] += mono_sig[part:] * gr


def synth_karplus(freq, dur, rng, damping=0.9965, brightness=0.65):
    n = int(dur * SR)
    period = max(2, int(round(SR / max(freq, 40.0))))
    # Smooth plucked exciter burst
    burst = rng.uniform(-1.0, 1.0, period).astype(np.float32)
    # Low-pass burst for nylon/harp warmth
    for _ in range(int(1 + (1.0 - brightness) * 4)):
        burst = 0.5 * (burst + np.roll(burst, 1))
    out = np.zeros(n, dtype=np.float32)
    out[:period] = burst
    # Vectorized Karplus-Strong via period-block decay
    blocks = (n + period - 1) // period
    cur = burst.copy()
    for b in range(1, blocks):
        nxt = damping * (0.52 * cur + 0.48 * np.roll(cur, 1))
        s = b * period
        e = min(n, s + period)
        out[s:e] = nxt[:e - s]
        cur = nxt
    env = np.minimum(1.0, np.arange(n, dtype=np.float32) / (0.004 * SR))
    tail = np.linspace(1.0, 0.0, int(min(n, 0.08 * SR)), dtype=np.float32)
    env[-len(tail):] *= tail
    return (out * env * 0.55).astype(np.float32)


def synth_felt_piano(freq, dur, vel=0.7, rng=None):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    sig = np.zeros(n, dtype=np.float32)
    # Detuned warm partials with rapid upper-harmonic decay
    partials = [(1.0, 1.0, 1.15), (1.0018, 0.42, 1.25), (2.001, 0.36, 2.3),
                (3.004, 0.14, 3.8), (4.008, 0.06, 5.4)]
    for ratio, amp, decay_mul in partials:
        if freq * ratio < SR * 0.42:
            env_p = np.exp(-t * decay_mul * (1.2 + freq / 520.0))
            sig += amp * np.sin(2.0 * math.pi * freq * ratio * t) * env_p
    # Soft felt hammer transient
    thump_n = min(n, int(0.025 * SR))
    if rng is None:
        rng = np.random.default_rng(7)
    hammer = rng.normal(0.0, 0.25, thump_n).astype(np.float32) * np.exp(-np.arange(thump_n) / (0.006 * SR))
    sig[:thump_n] += one_pole_lpf(hammer, 900.0) * 0.45
    attack = np.minimum(1.0, t / 0.012)
    release = np.clip((dur - t) / 0.18, 0.0, 1.0)
    return (sig * attack * release * vel * 0.38).astype(np.float32)


def synth_string_pad(chord_freqs, dur, cutoff_hz=1100.0, attack=0.9, release=1.2, gain=0.22):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    sig = np.zeros(n, dtype=np.float32)
    detunes = [-0.0055, 0.0, 0.0058]
    for f in chord_freqs:
        for d in detunes:
            fd = f * (1.0 + d)
            # Band-limited warm string harmonic stack (no aliasing)
            vib = 0.0018 * np.sin(2.0 * math.pi * (4.6 + d * 80.0) * t)
            ph = 2.0 * math.pi * fd * (t + vib / (2.0 * math.pi * max(fd, 1.0)))
            voice = (np.sin(ph) * 0.55 + np.sin(2.0 * ph) * 0.26 +
                     np.sin(3.0 * ph) * 0.14 + np.sin(4.0 * ph) * 0.08 + np.sin(5.0 * ph) * 0.04)
            sig += voice
    sig /= max(1.0, len(chord_freqs) * len(detunes) * 0.65)
    sig = one_pole_lpf(sig, cutoff_hz)
    env = np.minimum(1.0, t / max(0.05, attack)) * np.clip((dur - t) / max(0.05, release), 0.0, 1.0)
    env = env * env * (3.0 - 2.0 * env)  # smoothstep
    return (sig * env * gain).astype(np.float32)


def synth_cello_bass(freq, dur, gain=0.35, cutoff=420.0):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    ph = 2.0 * math.pi * freq * t
    sig = (np.sin(ph) * 0.72 + np.sin(2.0 * ph) * 0.24 + np.sin(3.0 * ph) * 0.11 + np.sin(4.0 * ph) * 0.05)
    sig = one_pole_lpf(sig, cutoff)
    env = np.minimum(1.0, t / 0.12) * np.clip((dur - t) / 0.28, 0.0, 1.0) * np.exp(-t * 0.22)
    return (sig * env * gain).astype(np.float32)


def synth_flute(freq, dur, rng, gain=0.22):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    vib_depth = np.clip((t - 0.18) / 0.35, 0.0, 1.0) * 0.0055
    vib = 1.0 + vib_depth * np.sin(2.0 * math.pi * 5.2 * t)
    ph = np.cumsum(2.0 * math.pi * freq * vib / SR)
    tone = np.sin(ph) * 0.78 + np.sin(2.0 * ph) * 0.18 + np.sin(3.0 * ph) * 0.06
    breath = bandpass_fft(rng.normal(0.0, 0.14, n).astype(np.float32), freq * 0.8, min(freq * 4.5, 6500.0))
    breath_env = np.exp(-t * 6.0) * 0.65 + 0.18
    env = np.minimum(1.0, t / 0.09) * np.clip((dur - t) / 0.14, 0.0, 1.0)
    return ((tone + breath * breath_env) * env * gain).astype(np.float32)


def synth_celesta(freq, dur, gain=0.18):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    sig = (np.sin(2.0 * math.pi * freq * t) * np.exp(-t * 2.1) +
           0.35 * np.sin(2.0 * math.pi * freq * 2.0 * t) * np.exp(-t * 4.0) +
           0.14 * np.sin(2.0 * math.pi * freq * 4.01 * t) * np.exp(-t * 7.2))
    env = np.minimum(1.0, t / 0.006)
    return (sig * env * gain).astype(np.float32)


def synth_choir_pad(chord_freqs, dur, vowel="oo", gain=0.16):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    raw = np.zeros(n, dtype=np.float32)
    for f in chord_freqs:
        for d in (-0.004, 0.004):
            ph = 2.0 * math.pi * f * (1.0 + d) * t
            raw += (np.sin(ph) * 0.45 + np.sin(2 * ph) * 0.28 + np.sin(3 * ph) * 0.18 +
                    np.sin(4 * ph) * 0.11 + np.sin(5 * ph) * 0.07)
    raw /= max(1.0, len(chord_freqs) * 2.0)
    if vowel == "ah":
        f1, f2 = (650.0, 1080.0)
    else:
        f1, f2 = (340.0, 780.0)
    sig = bandpass_fft(raw, f1 * 0.65, f1 * 1.45, 2) * 0.72 + bandpass_fft(raw, f2 * 0.75, f2 * 1.35, 2) * 0.38
    env = np.minimum(1.0, t / 1.4) * np.clip((dur - t) / 1.6, 0.0, 1.0)
    return (sig * env * gain).astype(np.float32)


def synth_taiko(rng, pitch_hz=72.0, dur=0.58, gain=0.52):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    f = pitch_hz * (1.0 + 1.15 * np.exp(-t * 24.0))
    ph = np.cumsum(2.0 * math.pi * f / SR)
    body = np.sin(ph) * np.exp(-t * 5.2)
    skin = bandpass_fft(rng.normal(0.0, 0.6, n).astype(np.float32), 140.0, 950.0) * np.exp(-t * 28.0)
    return ((body * 0.85 + skin * 0.38) * gain).astype(np.float32)


def synth_shaker(rng, dur=0.09, gain=0.14):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    noise = bandpass_fft(rng.normal(0.0, 1.0, n).astype(np.float32), 3600.0, 9800.0)
    env = np.sin(math.pi * np.clip(t / dur, 0.0, 1.0)) ** 1.5
    return (noise * env * gain).astype(np.float32)


def synth_brass_stab(chord_freqs, dur, gain=0.22):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    sig = np.zeros(n, dtype=np.float32)
    mod_env = np.exp(-t * 3.5) * 1.4 + 0.5
    for f in chord_freqs:
        ph = 2.0 * math.pi * f * t
        mod = np.sin(ph) * mod_env
        sig += np.sin(ph + mod) * 0.65 + np.sin(2.0 * ph + mod * 0.5) * 0.25
    sig /= max(1.0, len(chord_freqs))
    sig = one_pole_lpf(sig, 1450.0)
    env = np.minimum(1.0, t / 0.035) * np.clip((dur - t) / 0.16, 0.0, 1.0)
    return (sig * env * gain).astype(np.float32)


def apply_stereo_delay(stereo, delay_sec=0.375, feedback=0.32, wet=0.22):
    d = int(delay_sec * SR)
    total = stereo.shape[1]
    out = stereo.copy()
    dl = np.zeros(total, dtype=np.float32)
    dr = np.zeros(total, dtype=np.float32)
    # 3 ping-pong echoes wrapped circularly for seamless loop
    g = wet
    for k in range(1, 5):
        shift = (d * k) % total
        if k % 2 == 1:
            dl += np.roll(stereo[1], shift) * g
            dr += np.roll(stereo[0], shift) * g
        else:
            dl += np.roll(stereo[0], shift) * g
            dr += np.roll(stereo[1], shift) * g
        g *= feedback
    out[0] += one_pole_lpf(dl, 3400.0)
    out[1] += one_pole_lpf(dr, 3200.0)
    return out


def apply_schroeder_reverb(stereo, wet=0.28, decay=0.52, room_scale=1.0):
    """Fast circular convolution-style algorithmic hall reverb via multi-tap feedback delay network (zero seam)."""
    total = stereo.shape[1]
    mono = 0.5 * (stereo[0] + stereo[1])
    taps_l = [int(0.037 * room_scale * SR), int(0.071 * room_scale * SR),
              int(0.113 * room_scale * SR), int(0.179 * room_scale * SR),
              int(0.241 * room_scale * SR), int(0.317 * room_scale * SR)]
    taps_r = [int(0.043 * room_scale * SR), int(0.079 * room_scale * SR),
              int(0.127 * room_scale * SR), int(0.193 * room_scale * SR),
              int(0.257 * room_scale * SR), int(0.337 * room_scale * SR)]
    rl = np.zeros(total, dtype=np.float32)
    rr = np.zeros(total, dtype=np.float32)
    for idx, (tl, tr) in enumerate(zip(taps_l, taps_r)):
        g = decay ** (idx + 1)
        rl += np.roll(stereo[0], tl) * g * 0.55 + np.roll(mono, tl + 97) * g * 0.35
        rr += np.roll(stereo[1], tr) * g * 0.55 + np.roll(mono, tr + 131) * g * 0.35
    # Second diffuse pass
    rl2 = 0.65 * rl + 0.35 * np.roll(rr, int(0.089 * room_scale * SR))
    rr2 = 0.65 * rr + 0.35 * np.roll(rl, int(0.097 * room_scale * SR))
    rl2 = bandpass_fft(rl2, 160.0, 4600.0, 1)
    rr2 = bandpass_fft(rr2, 160.0, 4600.0, 1)
    out = np.empty_like(stereo)
    out[0] = stereo[0] * (1.0 - wet * 0.25) + rl2 * wet
    out[1] = stereo[1] * (1.0 - wet * 0.25) + rr2 * wet
    return out


def finalize_seamless_loop(stereo, target_sec, target_peak=0.84):
    target_n = int(round(target_sec * SR))
    xfade_n = int(round(CROSSFADE_SEC * SR))
    # Crossfade overflow tail into start for click-free infinite looping
    if stereo.shape[1] >= target_n + xfade_n:
        loop_buf = stereo[:, :target_n].copy()
        tail = stereo[:, target_n:target_n + xfade_n]
        t = np.linspace(0.0, 1.0, xfade_n, dtype=np.float32)
        fade_in = np.sin(t * math.pi * 0.5)
        fade_out = np.cos(t * math.pi * 0.5)
        loop_buf[:, :xfade_n] = loop_buf[:, :xfade_n] * fade_in + tail * fade_out
    else:
        loop_buf = stereo[:, :target_n].copy()
        tail = loop_buf[:, -xfade_n:].copy()
        t = np.linspace(0.0, 1.0, xfade_n, dtype=np.float32)
        loop_buf[:, :xfade_n] = loop_buf[:, :xfade_n] * np.sin(t * math.pi * 0.5) + tail * np.cos(t * math.pi * 0.5)

    # Remove DC offset
    loop_buf[0] -= np.mean(loop_buf[0])
    loop_buf[1] -= np.mean(loop_buf[1])

    # Normalize softly & apply tanh soft-knee limiter
    peak = float(np.max(np.abs(loop_buf)))
    if peak > 1e-5:
        loop_buf *= (1.15 / peak)
    loop_buf = np.tanh(loop_buf * 0.92) / math.tanh(0.92)
    peak2 = float(np.max(np.abs(loop_buf)))
    if peak2 > target_peak:
        loop_buf *= (target_peak / peak2)
    return loop_buf


def save_stereo_wav(path, stereo):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    interleaved = np.empty(stereo.shape[1] * 2, dtype=np.int16)
    clamped = np.clip(stereo, -0.999, 0.999)
    interleaved[0::2] = (clamped[0] * 32767.0).astype(np.int16)
    interleaved[1::2] = (clamped[1] * 32767.0).astype(np.int16)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(interleaved.tobytes())
    rms = float(np.sqrt(np.mean(clamped ** 2)))
    pk = float(np.max(np.abs(clamped)))
    print(f"WROTE {os.path.basename(path)}  dur={stereo.shape[1]/SR:.2f}s  rms={rms:.3f}  peak={pk:.3f}")


def build_day_exploration():
    """40.0s, 96 BPM (16 bars = 40s), D Dorian coastal adventure."""
    rng = np.random.default_rng(101)
    dur = 40.0
    total_n = int((dur + CROSSFADE_SEC) * SR)
    buf = np.zeros((2, total_n), dtype=np.float32)
    beat = 60.0 / 96.0  # 0.625s
    bar = beat * 4.0    # 2.5s

    prog = [
        (["D3", "F3", "A3", "C4"], "D2", ["D4", "A4", "C5", "F4"]),
        (["C3", "E3", "G3", "B3"], "C2", ["C4", "G4", "B4", "E4"]),
        (["G2", "B2", "D3", "F3"], "G2", ["G4", "D5", "F4", "B4"]),
        (["A2", "C3", "E3", "G3"], "A2", ["A4", "E5", "G4", "C4"]),
    ]

    for b in range(17):
        t0 = b * bar
        chord, bass_n, arp = prog[b % 4]
        freqs = [midi_hz(x) for x in chord]
        add_stereo(buf, t0, synth_string_pad(freqs, bar + 0.6, cutoff_hz=1280.0, attack=0.75, release=0.9, gain=0.17), pan=0.0)
        add_stereo(buf, t0, synth_cello_bass(midi_hz(bass_n), bar + 0.2, gain=0.28, cutoff=360.0), pan=-0.1)

        # Acoustic guitar / harp fingerpicking
        for step in range(8):
            note = arp[step % len(arp)]
            pan = -0.35 if step % 2 == 0 else 0.35
            pluck = synth_karplus(midi_hz(note), 1.65, rng, damping=0.9962, brightness=0.7)
            add_stereo(buf, t0 + step * (beat * 0.5), pluck, gain=0.34, pan=pan)

        # Light coastal shaker
        for step in range(4):
            add_stereo(buf, t0 + step * beat + beat * 0.5, synth_shaker(rng, 0.08, 0.10), pan=0.25 if step % 2 == 0 else -0.25)

        # Gentle upright piano accent on bars 4..15
        if 2 <= b <= 15:
            add_stereo(buf, t0, synth_felt_piano(midi_hz(arp[0]) * 0.5, 2.2, 0.55, rng), pan=-0.22)
            if b % 2 == 1:
                add_stereo(buf, t0 + 2.0 * beat, synth_felt_piano(midi_hz(arp[2]), 1.8, 0.45, rng), pan=0.20)

    # Expressive wooden flute melody
    melody = [
        (2.0, "A4", 1.5), (3.5, "C5", 0.5), (4.0, "D5", 1.5), (5.5, "E5", 0.5), (6.0, "C5", 2.0),
        (10.0, "G4", 1.0), (11.0, "A4", 1.0), (12.0, "B4", 1.5), (13.5, "G4", 0.5), (14.0, "A4", 2.0),
        (18.0, "F5", 1.5), (19.5, "E5", 0.5), (20.0, "D5", 1.5), (21.5, "C5", 0.5), (22.0, "E5", 2.0),
        (26.0, "D5", 1.0), (27.0, "C5", 1.0), (28.0, "A4", 1.5), (29.5, "G4", 0.5), (30.0, "A4", 2.2),
        (34.0, "C5", 1.5), (35.5, "D5", 0.5), (36.0, "A4", 2.5),
    ]
    for sec, note, ndur in melody:
        add_stereo(buf, sec, synth_flute(midi_hz(note), ndur, rng, gain=0.22), pan=0.08)

    buf = apply_stereo_delay(buf, delay_sec=beat * 0.75, feedback=0.28, wet=0.18)
    buf = apply_schroeder_reverb(buf, wet=0.30, decay=0.50, room_scale=1.05)
    return finalize_seamless_loop(buf, dur, 0.82)


def build_night_mystery():
    """36.0s, 66.7 BPM (10 bars = 36s), D Minor nocturnal stillness & stars."""
    rng = np.random.default_rng(202)
    dur = 36.0
    total_n = int((dur + CROSSFADE_SEC) * SR)
    buf = np.zeros((2, total_n), dtype=np.float32)
    bar = 3.6

    prog = [
        (["D3", "F3", "A3", "E4"], "D2"),
        (["Bb2", "D3", "F3", "A3"], "Bb1"),
        (["C3", "E3", "G3", "D4"], "C2"),
        (["A2", "C3", "E3", "G3"], "A1"),
    ]
    for b in range(11):
        t0 = b * bar
        chord, bass_n = prog[b % 4]
        freqs = [midi_hz(x) for x in chord]
        add_stereo(buf, t0, synth_string_pad(freqs, bar + 1.0, cutoff_hz=760.0, attack=1.2, release=1.4, gain=0.18), pan=0.0)
        add_stereo(buf, t0, synth_choir_pad(freqs[1:], bar + 1.2, vowel="oo", gain=0.16), pan=0.0)
        add_stereo(buf, t0, synth_cello_bass(midi_hz(bass_n), bar + 0.5, gain=0.24, cutoff=280.0), pan=-0.08)

        # Delicate felt piano raindrops
        add_stereo(buf, t0 + 0.25, synth_felt_piano(midi_hz(chord[2]) * 2.0, 2.8, 0.42, rng), pan=-0.28)
        add_stereo(buf, t0 + 1.95, synth_felt_piano(midi_hz(chord[3]) * 2.0, 2.6, 0.36, rng), pan=0.30)
        if b % 2 == 0:
            add_stereo(buf, t0 + 2.85, synth_celesta(midi_hz(chord[0]) * 4.0, 2.2, 0.13), pan=0.42)

    buf = apply_stereo_delay(buf, delay_sec=0.72, feedback=0.36, wet=0.25)
    buf = apply_schroeder_reverb(buf, wet=0.40, decay=0.56, room_scale=1.35)
    return finalize_seamless_loop(buf, dur, 0.78)


def build_cave_depths():
    """40.0s, C Phrygian subterranean cavern, crystalline echoes & deep resonance."""
    rng = np.random.default_rng(303)
    dur = 40.0
    total_n = int((dur + CROSSFADE_SEC) * SR)
    buf = np.zeros((2, total_n), dtype=np.float32)
    bar = 5.0

    prog = [
        (["C2", "G2", "C3", "Db3"], "C1"),
        (["Ab1", "Eb2", "Ab2", "C3"], "Ab1"),
        (["G1", "D2", "G2", "Bb2"], "G1"),
        (["Db2", "Ab2", "Db3", "F3"], "Db1"),
    ]
    for b in range(9):
        t0 = b * bar
        chord, sub_n = prog[b % 4]
        freqs = [midi_hz(x) for x in chord]
        add_stereo(buf, t0, synth_string_pad(freqs, bar + 1.5, cutoff_hz=480.0, attack=1.6, release=1.8, gain=0.20), pan=0.0)
        add_stereo(buf, t0, synth_choir_pad(freqs[1:], bar + 1.5, vowel="oo", gain=0.14), pan=0.0)
        add_stereo(buf, t0, synth_cello_bass(midi_hz(sub_n), bar + 0.8, gain=0.30, cutoff=210.0), pan=0.0)

    # Crystalline marimba / celesta echoing cavern motifs
    gems = [
        (1.2, "C5", -0.45), (2.7, "Db5", 0.35), (4.6, "G4", -0.15),
        (7.5, "Eb5", 0.50), (9.4, "C5", -0.35), (12.0, "G5", 0.25),
        (15.2, "F5", -0.50), (17.8, "Db5", 0.40), (20.5, "C5", 0.0),
        (24.0, "Ab5", 0.45), (26.5, "G5", -0.40), (29.2, "Eb5", 0.20),
        (32.5, "Db5", -0.30), (35.0, "C5", 0.38), (37.8, "G4", -0.25),
    ]
    for sec, note, pan in gems:
        add_stereo(buf, sec, synth_celesta(midi_hz(note), 3.4, 0.16), pan=pan)
        if sec % 2.0 > 0.9:
            add_stereo(buf, sec + 0.15, synth_felt_piano(midi_hz(note) * 0.5, 3.8, 0.30, rng), pan=-pan * 0.6)

    buf = apply_stereo_delay(buf, delay_sec=0.88, feedback=0.44, wet=0.30)
    buf = apply_schroeder_reverb(buf, wet=0.48, decay=0.62, room_scale=1.65)
    return finalize_seamless_loop(buf, dur, 0.80)


def build_blood_moon_combat():
    """32.0s, 120 BPM (16 bars = 32s), D Harmonic Minor intense survival battle."""
    rng = np.random.default_rng(404)
    dur = 32.0
    total_n = int((dur + CROSSFADE_SEC) * SR)
    buf = np.zeros((2, total_n), dtype=np.float32)
    beat = 0.5
    bar = 2.0

    prog = [
        (["D3", "F3", "A3"], "D2", "D3"),
        (["Bb2", "D3", "F3"], "Bb1", "Bb2"),
        (["G2", "Bb2", "D3"], "G1", "G2"),
        (["A2", "C#3", "E3"], "A1", "A2"),
    ]
    for b in range(17):
        t0 = b * bar
        chord, bass_n, ost = prog[b % 4]
        freqs = [midi_hz(x) for x in chord]
        add_stereo(buf, t0, synth_string_pad(freqs, bar + 0.3, cutoff_hz=1550.0, attack=0.25, release=0.4, gain=0.19), pan=0.0)
        add_stereo(buf, t0, synth_cello_bass(midi_hz(bass_n), bar, gain=0.34, cutoff=480.0), pan=-0.05)

        # Driving Taiko war drums
        for step in range(4):
            pt = t0 + step * beat
            if step == 0:
                add_stereo(buf, pt, synth_taiko(rng, 68.0, 0.55, 0.56), pan=0.0)
            elif step == 2:
                add_stereo(buf, pt, synth_taiko(rng, 82.0, 0.42, 0.42), pan=-0.18)
            else:
                add_stereo(buf, pt, synth_taiko(rng, 108.0, 0.25, 0.28), pan=0.22)
        if b % 2 == 1:
            add_stereo(buf, t0 + 3.5 * beat, synth_taiko(rng, 96.0, 0.24, 0.36), pan=0.12)

        # Urgent plucked string ostinato (8th notes)
        for step in range(8):
            note_f = midi_hz(ost) * (1.5 if step in (3, 7) else 1.0)
            add_stereo(buf, t0 + step * 0.25, synth_karplus(note_f, 0.42, rng, damping=0.985, brightness=0.82),
                       gain=0.32, pan=-0.42 if step % 2 == 0 else 0.42)

        # FM Brass danger stabs every 2 bars
        if b % 2 == 0:
            add_stereo(buf, t0, synth_brass_stab(freqs, 1.15, gain=0.26), pan=0.0)

        # Intense choir hit on bars 8, 12
        if b in (4, 8, 12):
            add_stereo(buf, t0, synth_choir_pad(freqs, bar * 2.0, vowel="ah", gain=0.22), pan=0.0)

    buf = apply_stereo_delay(buf, delay_sec=0.375, feedback=0.26, wet=0.16)
    buf = apply_schroeder_reverb(buf, wet=0.28, decay=0.48, room_scale=1.10)
    return finalize_seamless_loop(buf, dur, 0.86)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    save_stereo_wav(os.path.join(OUT_DIR, "Music_DayExploration.wav"), build_day_exploration())
    save_stereo_wav(os.path.join(OUT_DIR, "Music_NightMystery.wav"), build_night_mystery())
    save_stereo_wav(os.path.join(OUT_DIR, "Music_CaveDepths.wav"), build_cave_depths())
    save_stereo_wav(os.path.join(OUT_DIR, "Music_BloodMoonCombat.wav"), build_blood_moon_combat())
    print("ALL_4_MUSIC_TRACKS_COMPLETE")


if __name__ == "__main__":
    main()

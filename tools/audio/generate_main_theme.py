from pathlib import Path
import wave
import numpy as np

RATE = 44100
BPM = 72
BEAT = 60 / BPM
BARS = 54
DURATION = BARS * 4 * BEAT
N = round(DURATION * RATE)

rng = np.random.default_rng(543)

mix = np.zeros((N, 2), dtype=np.float32)

def frequency(note):
    return 440 * 2 ** ((note - 69) / 12)

def add_sound(sound, start, volume, pan=0):
    indices = (
        np.arange(len(sound)) + round(start * RATE)
    ) % N

    angle = (pan + 1) * np.pi / 4

    mix[indices, 0] += sound * volume * np.cos(angle)
    mix[indices, 1] += sound * volume * np.sin(angle)

def envelope(t, duration, attack, release):
    return (
        np.clip(t / attack, 0, 1)
        * np.clip((duration - t) / release, 0, 1)
    )

# Bamboo flute-inspired sound.
def flute(note, duration):
    t = np.arange(int(duration * RATE)) / RATE
    f = frequency(note)

    phase = (
        2 * np.pi * f * t
        + 0.35 * np.sin(2 * np.pi * 4.5 * t)
    )

    sound = (
        np.sin(phase)
        + 0.18 * np.sin(phase * 2)
        + 0.07 * np.sin(phase * 3)
    )

    breath = rng.normal(0, 0.012, len(t))

    return (
        (sound + breath)
        * envelope(t, duration, 0.15, 0.3)
    )

# Veena-inspired plucked strings.
def veena(note, duration):
    t = np.arange(int(duration * RATE)) / RATE
    f = frequency(note)

    sound = np.zeros_like(t)

    for harmonic in range(1, 7):
        sound += (
            np.sin(2 * np.pi * f * harmonic * t)
            * np.exp(-t * (2.5 + harmonic))
            / harmonic
        )

    return sound * envelope(t, duration, 0.008, 0.2)

# Cinematic string ensemble.
def strings(note, duration):
    t = np.arange(int(duration * RATE)) / RATE
    f = frequency(note)

    sound = np.zeros_like(t)

    for detune in [0.997, 1.0, 1.003]:
        phase = 2 * np.pi * f * detune * t

        sound += (
            np.sin(phase)
            + 0.25 * np.sin(phase * 2)
            + 0.1 * np.sin(phase * 3)
        )

    sound /= 3

    return sound * envelope(
        t, duration, 0.8, 1.0
    )

# Traditional drum-inspired percussion.
def drum(deep=True):
    duration = 0.65
    t = np.arange(int(duration * RATE)) / RATE

    f = 75 if deep else 150

    phase = 2 * np.pi * (
        f * t + 8 * (1 - np.exp(-t * 20))
    )

    sound = (
        np.sin(phase) * np.exp(-t * 9)
        + rng.normal(0, 0.15, len(t))
        * np.exp(-t * 35)
    )

    return sound * envelope(
        t, duration, 0.005, 0.1
    )

# Soft ceremonial bell.
def bell():
    duration = 5
    t = np.arange(int(duration * RATE)) / RATE

    sound = np.zeros_like(t)

    for f, a in [(220, 1), (440, 0.3), (715, 0.15)]:
        sound += (
            a * np.sin(2 * np.pi * f * t)
            * np.exp(-t * 1.4)
        )

    return sound * envelope(
        t, duration, 0.02, 0.5
    )

chords = [
    [50, 57, 62, 65],
    [46, 53, 58, 62],
    [48, 55, 60, 64],
    [50, 57, 62, 65],
    [43, 50, 55, 58],
    [45, 52, 57, 60]
]

melodies = [
    [62, 65, 67, 69],
    [69, 67, 65, 62],
    [60, 64, 67, 69],
    [74, 69, 67, 65],
    [67, 70, 69, 65],
    [64, 65, 69, 62]
]

print("[CEYLON] Composing historical soundtrack...")

for bar in range(BARS):
    start = bar * 4 * BEAT
    chord = chords[bar % len(chords)]

    intensity = (
        0.55
        + 0.45 * np.sin(np.pi * bar / BARS) ** 2
    )

    # Orchestral foundation.
    for index, note in enumerate(chord):
        add_sound(
            strings(note, 4 * BEAT + 0.8),
            start,
            0.035 * intensity,
            [-0.6, -0.2, 0.2, 0.6][index]
        )

    # Veena arpeggios.
    for beat in range(8):
        note = chord[beat % len(chord)] + 12

        add_sound(
            veena(note, 1.2),
            start + beat * BEAT / 2,
            0.065 * intensity,
            -0.35
        )

    # Flute melody.
    if bar >= 4:
        melody = melodies[bar % len(melodies)]

        for index, note in enumerate(melody):
            add_sound(
                flute(note, BEAT * 0.9),
                start + index * BEAT,
                0.11 * intensity,
                0.3
            )

    # Ceremonial percussion.
    if 8 <= bar < 48:
        for beat in [0, 2]:
            add_sound(
                drum(True),
                start + beat * BEAT,
                0.14 * intensity,
                0
            )

        for beat in [1.5, 3.5]:
            add_sound(
                drum(False),
                start + beat * BEAT,
                0.065 * intensity,
                -0.15
            )

    if bar in [0, 18, 36]:
        add_sound(bell(), start, 0.06, 0.4)

    if bar % 9 == 0:
        print(f"[PROGRESS] Bar {bar + 1}/{BARS}")

# Lightweight stereo ambience.
for delay, gain in [(0.13, 0.09), (0.27, 0.05)]:
    samples = int(delay * RATE)

    mix[:, 0] += np.roll(mix[:, 1], samples) * gain
    mix[:, 1] += np.roll(mix[:, 0], samples) * gain

# Prevent clipping.
peak = max(float(np.max(np.abs(mix))), 1e-9)
mix *= 0.8 / peak

pcm = (np.clip(mix, -1, 1) * 32767).astype("<i2")

destination = Path(
    "Assets/_CEYLON/Audio/Music/MainMenu/"
    "Ceylon_MainTheme.wav"
)

destination.parent.mkdir(parents=True, exist_ok=True)

if destination.exists():
    raise SystemExit(
        "[SKIPPED] Main theme already exists."
    )

with wave.open(str(destination), "wb") as output:
    output.setnchannels(2)
    output.setsampwidth(2)
    output.setframerate(RATE)
    output.writeframes(pcm.tobytes())

print()
print(f"[SUCCESS] {destination}")
print(f"Duration: {DURATION:.0f} seconds")
print("[CEYLON] Main theme generated.")

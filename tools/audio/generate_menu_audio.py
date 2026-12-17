from pathlib import Path
import wave
import numpy as np

ROOT = Path("Assets/_CEYLON/Audio")
RATE = 44100
rng = np.random.default_rng(543)

def timeline(seconds):
    return np.arange(int(RATE * seconds)) / RATE

def noise(seconds, low, high):
    n = int(RATE * seconds)
    frequencies = np.fft.rfftfreq(n, 1 / RATE)

    spectrum = (
        rng.normal(size=len(frequencies))
        + 1j * rng.normal(size=len(frequencies))
    )

    band = (
        (frequencies >= low)
        & (frequencies <= high)
    )

    spectrum *= band

    audio = np.fft.irfft(spectrum, n=n)

    return audio / max(np.max(np.abs(audio)), 1e-9)

def save_audio(path, audio, volume=0.7, loop=False):
    destination = ROOT / path
    destination.parent.mkdir(parents=True, exist_ok=True)

    if destination.exists():
        print(f"[SKIPPED] Existing asset: {destination}")
        return

    audio = np.asarray(audio, dtype=np.float64)

    if not loop:
        fade = min(int(RATE * 0.015), len(audio) // 2)
        audio[:fade] *= np.linspace(0, 1, fade)
        audio[-fade:] *= np.linspace(1, 0, fade)

    audio /= max(np.max(np.abs(audio)), 1e-9)
    audio *= volume

    pcm = (np.clip(audio, -1, 1) * 32767).astype("<i2")

    with wave.open(str(destination), "wb") as output:
        output.setnchannels(1)
        output.setsampwidth(2)
        output.setframerate(RATE)
        output.writeframes(pcm.tobytes())

    print(f"[SUCCESS] {destination}")

# 01. Ocean waves
t = timeline(24)

swell = (
    0.45
    + 0.25 * np.sin(2 * np.pi * t / 8)
    + 0.15 * np.sin(2 * np.pi * t / 4)
)

ocean = (
    noise(24, 35, 550) * swell
    + noise(24, 500, 4500) * swell**2 * 0.35
)

save_audio(
    "Ambience/MainMenu/Ocean/Ocean_Waves.wav",
    ocean, 0.65, loop=True
)

# 02. Natural wind
t = timeline(24)

gust = (
    0.55
    + 0.25 * np.sin(2 * np.pi * t / 12)
    + 0.15 * np.sin(2 * np.pi * t / 6)
)

wind = (
    noise(24, 70, 800)
    + noise(24, 800, 2500) * 0.12
) * gust

save_audio(
    "Ambience/MainMenu/Wind/Natural_Wind.wav",
    wind, 0.45, loop=True
)

# 03. Wooden ship creaking
t = timeline(16)

creak = np.zeros_like(t)

for center in [2.5, 6.5, 11.0, 14.0]:
    envelope = np.exp(-((t - center) / 0.55)**2)

    vibration = (
        np.sin(2 * np.pi * 145 * t + 2 * np.sin(t * 8))
        + 0.35 * np.sin(2 * np.pi * 290 * t)
    )

    creak += vibration * envelope * 0.25

creak += noise(16, 90, 600) * 0.035

save_audio(
    "Ambience/MainMenu/Ships/Wooden_Ships.wav",
    creak, 0.4, loop=True
)

# 04. Distant temple bell
t = timeline(8)

bell = np.zeros_like(t)

for frequency, amplitude, decay in [
    (220, 1.0, 0.65),
    (440, 0.45, 0.9),
    (528, 0.30, 1.2),
    (715, 0.22, 1.5),
    (1100, 0.10, 2.0)
]:
    bell += (
        amplitude
        * np.sin(2 * np.pi * frequency * t)
        * np.exp(-t * decay)
    )

bell *= 1 - np.exp(-t * 100)

save_audio(
    "Ambience/MainMenu/Temple/Distant_Temple_Bell.wav",
    bell, 0.6
)

# 05. Royal hover
t = timeline(0.18)

hover = (
    np.sin(2 * np.pi * 660 * t)
    + 0.25 * np.sin(2 * np.pi * 990 * t)
) * np.exp(-t * 28)

save_audio(
    "SFX/UI/Hover/Royal_Hover.wav",
    hover, 0.4
)

# 06. Royal click
t = timeline(0.35)

click = (
    np.sin(2 * np.pi * 330 * t)
    + 0.5 * np.sin(2 * np.pi * 660 * t)
    + 0.15 * np.sin(2 * np.pi * 1320 * t)
) * np.exp(-t * 15)

save_audio(
    "SFX/UI/Click/Royal_Click.wav",
    click, 0.6
)

# 07. Royal transition
t = timeline(1.2)

envelope = np.sin(np.pi * t / 1.2)**2

transition = (
    noise(1.2, 100, 1400) * 0.65
    + np.sin(2 * np.pi * (180 * t + 65 * t**2)) * 0.15
) * envelope

save_audio(
    "SFX/UI/Transition/Royal_Transition.wav",
    transition, 0.5
)

print()
print("[CEYLON AUDIO] Audio asset generation completed.")

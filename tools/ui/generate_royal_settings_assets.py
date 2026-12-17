from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
import math

root = Path("Assets/_CEYLON/UI/Settings/Assets")
root.mkdir(parents=True, exist_ok=True)

rng = np.random.default_rng(543)

# ======================================
# 01 - Ancient Stone Background
# ======================================

width, height = 1024, 768

texture = np.zeros(
    (height, width),
    dtype=np.float32
)

for size, strength in [
    (8, 18),
    (32, 12),
    (128, 7),
    (512, 4)
]:
    noise = rng.integers(
        0, 256,
        (size, size),
        dtype=np.uint8
    )

    layer = Image.fromarray(noise).resize(
        (width, height),
        Image.Resampling.BICUBIC
    )

    texture += (
        np.asarray(layer, dtype=np.float32) / 255 - 0.5
    ) * strength

texture += rng.normal(
    0, 2.5, (height, width)
)

y, x = np.mgrid[0:height, 0:width]

distance = (
    ((x - width / 2) / (width / 2)) ** 2
    + ((y - height / 2) / (height / 2)) ** 2
)

texture -= distance * 5

rgb = np.stack([
    45 + texture,
    38 + texture,
    29 + texture
], axis=-1)

stone = Image.fromarray(
    np.clip(rgb, 0, 255).astype(np.uint8)
)

stone.save(root / "Ceylon_Ancient_Stone.png")

print("[SUCCESS] Ancient stone background created.")


# ======================================
# 02 - Royal Gear Icon
# ======================================

size = 256
center = size / 2

gear = Image.new(
    "RGBA", (size, size), (0, 0, 0, 0)
)

draw = ImageDraw.Draw(gear)

points = []

for i in range(8):
    for fraction, radius in [
        (0.00, 91),
        (0.17, 118),
        (0.58, 118),
        (0.75, 91)
    ]:
        angle = (
            (i + fraction) * math.tau / 8
            - math.pi / 2
        )

        points.append((
            center + math.cos(angle) * radius,
            center + math.sin(angle) * radius
        ))

draw.polygon(
    points,
    fill="#C79A49",
    outline="#402B13",
    width=5
)

draw.ellipse(
    (55, 55, 201, 201),
    fill="#8D642D",
    outline="#FFE6A0",
    width=5
)

draw.ellipse(
    (70, 70, 186, 186),
    fill="#D9AF5C"
)

draw.ellipse(
    (89, 89, 167, 167),
    fill=(0, 0, 0, 0)
)

gear.resize(
    (128, 128),
    Image.Resampling.LANCZOS
).save(root / "Ceylon_Royal_Gear.png")

print("[SUCCESS] Royal gear icon created.")


# ======================================
# 03 - Royal Tick Icon
# ======================================

tick = Image.new(
    "RGBA", (128, 128), (0, 0, 0, 0)
)

draw = ImageDraw.Draw(tick)

draw.line(
    [(25, 65), (51, 92), (105, 33)],
    fill="#F7D480",
    width=19,
    joint="curve"
)

tick.resize(
    (64, 64),
    Image.Resampling.LANCZOS
).save(root / "Ceylon_Royal_Tick.png")

print("[SUCCESS] Royal tick icon created.")
print("[CEYLON] Royal Settings assets completed.")

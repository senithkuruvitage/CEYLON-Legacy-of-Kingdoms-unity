from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import numpy as np

root = Path(
    "Assets/_CEYLON/UI/MainMenu/Assets/Backgrounds"
)

image = Image.open(
    root / "Images/Ceylon_MainMenu_BG.png"
).convert("RGB")

width, height = image.size

destination = root / "Masks/Atmosphere"
destination.mkdir(parents=True, exist_ok=True)

def create_mask(polygons, blur):
    mask = Image.new("L", image.size, 0)
    draw = ImageDraw.Draw(mask)

    for polygon in polygons:
        points = [
            (
                round(x * width / 1648),
                round(y * height / 928)
            )
            for x, y in polygon
        ]

        draw.polygon(points, fill=255)

    return mask.filter(
        ImageFilter.GaussianBlur(blur)
    )

# 01. Clouds — avoid trees and mountains.
clouds = create_mask([
    [(1040,0),(1647,0),(1647,109),
     (1500,114),(1430,76),(1320,61),
     (1170,57),(1050,35)],

    [(660,118),(768,111),(904,100),
     (1020,75),(1060,125),(1020,174),
     (900,190),(765,173),(680,160)]
], 12)

# 02. Mountain fog
fog = create_mask([
    [(557,270),(615,262),(685,278),
     (754,258),(809,267),(775,289),
     (700,306),(625,293),(565,290)],

    [(835,251),(885,237),(954,238),
     (1009,225),(990,249),(929,266),
     (875,273)]
], 9)

# 03. Fortress smoke
smoke = create_mask([
    [(1054,481),(1065,464),(1081,455),
     (1086,440),(1100,427),(1103,449),
     (1090,468),(1077,480)],

    [(1142,359),(1145,343),(1158,329),
     (1173,320),(1182,330),(1175,350),
     (1165,364)],

    [(1131,470),(1145,460),(1161,456),
     (1175,463),(1164,477),(1145,480)]
], 5)

# 04. Royal cape
cape = create_mask([
    [(817,625),(782,641),(744,662),
     (720,696),(699,735),(675,766),
     (640,798),(612,840),(582,884),
     (605,914),(651,927),(687,888),
     (721,855),(751,818),(771,778),
     (788,735),(806,685)]
], 3)

# Keep the cape fixed near the shoulder.
cape_array = np.asarray(
    cape, dtype=np.float32
)

vertical_weight = np.clip(
    (np.arange(height) / height - 0.67) / 0.30,
    0.0,
    1.0
)

cape_array *= vertical_weight[:, None]

cape = Image.fromarray(
    cape_array.astype(np.uint8)
)

masks = {
    "Ceylon_CloudsMask.png": clouds,
    "Ceylon_FogMask.png": fog,
    "Ceylon_SmokeMask.png": smoke,
    "Ceylon_RoyalCapeMask.png": cape
}

for name, mask in masks.items():
    mask.save(destination / name)
    print(f"[SUCCESS] {name}")

# Pack all four effects into a single RGBA texture.
packed = Image.merge(
    "RGBA",
    (clouds, fog, smoke, cape)
)

packed_path = root / "Masks/Ceylon_AtmosphereMask.png"
packed.save(packed_path)

# Generate a color-coded preview.
preview = image.copy()

for mask, color in [
    (clouds, (0, 180, 255)),
    (fog, (180, 100, 255)),
    (smoke, (255, 220, 0)),
    (cape, (255, 50, 100))
]:
    overlay = Image.new("RGB", image.size, color)

    preview = Image.composite(
        overlay,
        preview,
        mask.point(lambda p: int(p * 0.65))
    )

preview_path = (
    Path.home() /
    "Downloads/Ceylon_AtmosphereMasks_Preview.png"
)

preview.save(preview_path)

print(f"[SUCCESS] Packed mask: {packed_path}")
print(f"Resolution: {width} x {height}")
print(f"Preview: {preview_path}")
print("[CEYLON] Atmospheric masks generated.")

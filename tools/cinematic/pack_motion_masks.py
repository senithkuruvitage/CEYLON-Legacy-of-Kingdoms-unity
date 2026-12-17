from pathlib import Path
from PIL import Image, ImageChops

root = Path("Assets/_CEYLON/UI/MainMenu/Assets/Backgrounds/Masks")

ships = Image.open(
    root / "Ships/Ceylon_ShipsMask.png"
).convert("L")

sails = Image.open(
    root / "Sails/Ceylon_SailsMask.png"
).convert("L")

flags = Image.new("L", ships.size, 0)

for path in sorted((root / "Flags").glob("*.png")):
    mask = Image.open(path).convert("L")

    if mask.size != ships.size:
        raise ValueError(f"Invalid mask resolution: {path}")

    # Reduce movement near the flagpole.
    bounds = mask.getbbox()

    if bounds:
        left, top, right, bottom = bounds
        span = max(1, right - left - 1)

        pixels = mask.load()

        for y in range(top, bottom):
            for x in range(left, right):
                weight = (x - left) / span

                if "RoyalFlag" in path.name or "DutchFlag" in path.name:
                    weight = 1.0 - weight

                pixels[x, y] = round(
                    pixels[x, y] * weight
                )

    flags = ImageChops.lighter(flags, mask)

if sails.size != ships.size:
    raise ValueError("Sail mask resolution mismatch")

packed = Image.merge("RGB", (ships, sails, flags))

destination = root / "Ceylon_PackedMotionMask.png"

packed.save(destination)

print(f"[SUCCESS] {destination}")
print(f"Resolution: {packed.size}")
print("R = Ships")
print("G = Sails")
print("B = Flags")

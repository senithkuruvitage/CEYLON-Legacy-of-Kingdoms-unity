from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageChops

root = Path("Assets/_CEYLON/UI/MainMenu/Assets/Backgrounds")
source = root / "Images/Ceylon_MainMenu_BG.png"

image = Image.open(source).convert("RGB")
width, height = image.size

# Coordinates based on the supplied background preview.
reference_width = 1648
reference_height = 928

regions = {
    "Ships/Ceylon_ShipsMask.png": [
        [(439,432),(446,410),(450,399),(456,431),
         (466,406),(479,431),(483,438),(477,448),(443,449)],

        [(519,483),(525,467),(521,394),(555,411),
         (562,342),(647,369),(712,400),(715,469),
         (747,435),(750,444),(736,482),(715,504),
         (650,515),(557,516),(526,505)],

        [(887,507),(897,486),(909,473),(923,485),
         (928,501),(936,508),(930,518),(894,520)]
    ],

    "Sails/Ceylon_SailsMask.png": [
        [(565,348),(641,374),(706,401),
         (709,466),(641,474),(590,479),(580,407)],

        [(524,398),(578,420),(574,469),(531,477)],

        [(897,487),(908,484),(907,503),(894,505)],
        [(914,485),(922,489),(927,503),(914,504)]
    ],

    "Flags/Ceylon_RoyalFlagMask.png": [
        [(649,545),(614,562),(577,575),(558,590),
         (550,621),(544,677),(586,668),(657,649)]
    ],

    "Flags/Ceylon_PortugueseFlagMask.png": [
        [(1102,433),(1116,438),(1133,441),
         (1132,456),(1117,451),(1103,449)]
    ],

    "Flags/Ceylon_DutchFlagMask.png": [
        [(1186,438),(1200,437),(1217,432),
         (1218,451),(1201,455),(1186,456)]
    ],

    "Flags/Ceylon_BritishFlagMask.png": [
        [(1273,493),(1299,487),(1343,475),
         (1346,516),(1310,531),(1273,538)]
    ],

    "Flags/Ceylon_BuddhistFlagMask.png": [
        [(1536,251),(1571,263),(1613,277),
         (1647,285),(1647,379),(1605,366),
         (1565,352),(1542,346)]
    ]
}

combined = Image.new("L", image.size, 0)

for filename, polygons in regions.items():
    mask = Image.new("L", image.size, 0)
    draw = ImageDraw.Draw(mask)

    for polygon in polygons:
        points = [
            (
                round(x * width / reference_width),
                round(y * height / reference_height)
            )
            for x, y in polygon
        ]

        draw.polygon(points, fill=255)

    # Soft boundaries reduce visible distortion.
    mask = mask.filter(ImageFilter.GaussianBlur(1.5))

    destination = root / "Masks" / filename
    destination.parent.mkdir(parents=True, exist_ok=True)

    mask.save(destination)

    combined = ImageChops.lighter(combined, mask)

    print(f"[SUCCESS] {destination}")

# Preview only — not used by the Unity runtime.
highlight = Image.new("RGB", image.size, (0, 255, 100))
alpha = combined.point(lambda p: int(p * 0.45))

preview = Image.composite(highlight, image, alpha)

preview_path = Path.home() / "Downloads/Ceylon_MotionMasks_Preview.png"
preview.save(preview_path)

print(f"\nResolution: {width} x {height}")
print(f"Generated masks: {len(regions)}")
print(f"Preview: {preview_path}")
print("[CEYLON] Motion mask generation completed.")

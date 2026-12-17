from pathlib import Path
from PIL import Image, ImageDraw

root = Path("Assets/_CEYLON/UI/Cursors/Assets/General")
root.mkdir(parents=True, exist_ok=True)

SIZE = 64
SCALE = 4

DARK = "#24170C"
BRONZE = "#956025"
GOLD = "#D7AA50"
LIGHT = "#FFE8A0"
SHADOW = "#69411B"

def points(values):
    return [(int(x*SCALE), int(y*SCALE)) for x,y in values]

def canvas():
    img = Image.new(
        "RGBA",
        (SIZE*SCALE, SIZE*SCALE),
        (0,0,0,0)
    )
    return img, ImageDraw.Draw(img)

def polygon(draw, values, color):
    draw.polygon(points(values), fill=color)

def line(draw, values, color, width=1):
    draw.line(
        points(values),
        fill=color,
        width=width*SCALE,
        joint="curve"
    )

def save(img, filename):
    artwork = img.resize(
        (48, 48),
        Image.Resampling.LANCZOS
    )

    output = Image.new(
        "RGBA", (SIZE, SIZE), (0,0,0,0)
    )

    output.paste(artwork, (0, 0))
    output.save(root / filename)

    print(f"[SUCCESS] {filename}")


# =======================================
# 01 - Royal Default Cursor
# =======================================

img, draw = canvas()

polygon(draw, [
    (5,5), (44,29), (29,32),
    (40,51), (29,57), (19,37),
    (7,48)
], DARK)

polygon(draw, [
    (8,10), (38,28), (25,30),
    (36,50), (30,53), (20,32),
    (10,41)
], BRONZE)

polygon(draw, [
    (9,11), (35,27),
    (22,28), (12,37)
], GOLD)

polygon(draw, [
    (22,31), (33,49),
    (30,51), (21,34)
], GOLD)

line(draw, [
    (9,12), (12,34)
], LIGHT, 2)

line(draw, [
    (10,12), (31,25)
], LIGHT, 1)

polygon(draw, [
    (17,20), (22,24),
    (17,29), (14,25)
], SHADOW)

polygon(draw, [
    (17,22), (20,25),
    (17,27), (15,25)
], LIGHT)

save(img, "Ceylon_Royal_Default.png")


# =======================================
# 02 - Royal Interactive Cursor
# =======================================

img, draw = canvas()

shape = [
    (23,9), (24,6), (28,5), (32,8),
    (32,27), (36,23), (40,25),
    (44,27), (48,32), (48,44),
    (43,56), (23,56), (18,46),
    (11,36), (11,30), (16,28),
    (23,34)
]

polygon(draw, shape, DARK)

polygon(draw, [
    (26,9), (29,8), (29,34),
    (35,27), (39,29), (45,34),
    (44,43), (40,52), (25,52),
    (21,43), (15,34), (15,31),
    (26,40)
], GOLD)

line(draw, [
    (26,11), (26,31)
], LIGHT, 2)

line(draw, [
    (33,31), (33,40)
], BRONZE, 2)

line(draw, [
    (39,32), (39,40)
], BRONZE, 2)

polygon(draw, [
    (24,48), (42,48),
    (40,53), (26,53)
], SHADOW)

line(draw, [
    (26,50), (40,50)
], LIGHT, 1)

save(img, "Ceylon_Royal_Interactive.png")


# =======================================
# 03 - Royal Loading Cursor
# =======================================

img, draw = canvas()

polygon(draw, [
    (19,7), (45,7), (45,16),
    (35,31), (45,47), (45,56),
    (19,56), (19,47), (29,31),
    (19,16)
], DARK)

polygon(draw, [
    (23,11), (41,11),
    (41,15), (32,28),
    (23,15)
], GOLD)

polygon(draw, [
    (32,34), (41,48),
    (41,52), (23,52), (23,48)
], GOLD)

polygon(draw, [
    (27,19), (37,19), (32,27)
], LIGHT)

polygon(draw, [
    (32,39), (38,48), (26,48)
], LIGHT)

line(draw, [(22,10),(42,10)], LIGHT, 2)
line(draw, [(22,53),(42,53)], LIGHT, 2)

save(img, "Ceylon_Royal_Loading.png")

print("\n[CEYLON] Royal Cursor assets generated.")

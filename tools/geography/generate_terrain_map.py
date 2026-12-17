import json
import math
import io
import time

from urllib.error import URLError, HTTPError

from datetime import date
from pathlib import Path
from urllib.request import urlopen

import numpy as np

from PIL import Image, ImageDraw, ImageFilter

root = Path(
    "Assets/_CEYLON/UI/HistoricalAtlas/Assets/Maps"
)

base = Image.open(
    root / "SriLanka_BaseMap.png"
).convert("RGB")

projection = json.loads(
    (root / "SriLanka_MapProjection.json").read_text()
)

geometry = json.loads(
    Path("docs/Geography/SriLanka.geojson").read_text()
)["geometry"]

width, height = base.size

scale = projection["scale"]

correction = projection["longitudeCorrection"]

offset_x = projection["offsetX"]
offset_y = projection["offsetY"]

min_lon = projection["minLongitude"]
max_lat = projection["maxLatitude"]

# Geographic coordinates for every map pixel.

longitude = (
    min_lon +
    (np.arange(width) - offset_x) /
    (scale * correction)
)

latitude = (
    max_lat -
    (np.arange(height) - offset_y) / scale
)

# Mapzen Terrarium tile coordinates.

zoom = 9

world_size = 256 * (2 ** zoom)

mercator_x = (
    (longitude + 180.0) / 360.0
) * world_size - 0.5

lat_rad = np.radians(latitude)

mercator_y = (
    1.0 -
    np.arcsinh(np.tan(lat_rad)) / np.pi
) / 2.0 * world_size - 0.5

tile_x_min = math.floor(mercator_x.min() / 256)
tile_x_max = math.floor((mercator_x.max() + 1) / 256)

tile_y_min = math.floor(mercator_y.min() / 256)
tile_y_max = math.floor((mercator_y.max() + 1) / 256)

mosaic_width = (
    tile_x_max - tile_x_min + 1
) * 256

mosaic_height = (
    tile_y_max - tile_y_min + 1
) * 256

mosaic = np.zeros(
    (mosaic_height, mosaic_width),
    dtype=np.float32
)


# Persistent download cache outside the Git repository.

CACHE = (
    Path.home() /
    ".cache/ceylon/terrain_tiles"
)

CACHE.mkdir(parents=True, exist_ok=True)

def download_tile(zoom, tile_x, tile_y):

    cache_file = CACHE / (
        f"{zoom}_{tile_x}_{tile_y}.png"
    )

    if cache_file.exists():
        try:
            data = cache_file.read_bytes()

            with Image.open(io.BytesIO(data)) as image:
                image.verify()

            print(
                f"[CACHE] {zoom}/{tile_x}/{tile_y}"
            )

            return data

        except (OSError, ValueError, SyntaxError):
            cache_file.unlink(missing_ok=True)

    url = (
        "https://s3.amazonaws.com/"
        "elevation-tiles-prod/terrarium/"
        f"{zoom}/{tile_x}/{tile_y}.png"
    )

    for attempt in range(1, 6):

        try:
            with urlopen(url, timeout=45) as response:
                data = response.read()

            with Image.open(io.BytesIO(data)) as image:
                image.verify()

            temporary = cache_file.with_suffix(".tmp")

            temporary.write_bytes(data)

            temporary.replace(cache_file)

            return data

        except (URLError, TimeoutError, OSError, ValueError) as error:

            if isinstance(error, HTTPError) and error.code in (403, 404):
                raise

            print(
                f"[RETRY {attempt}/5] "
                f"Tile {tile_x}/{tile_y}: {error}"
            )

            if attempt == 5:
                raise RuntimeError(
                    "Terrain download failed. Restart the script "
                    "to continue using cached tiles."
                ) from error

            time.sleep(min(2 ** attempt, 15))


print("[INFO] Downloading geographic elevation tiles...")

tile_count = 0

for tile_y in range(tile_y_min, tile_y_max + 1):

    for tile_x in range(tile_x_min, tile_x_max + 1):

        url = (
            "https://s3.amazonaws.com/"
            "elevation-tiles-prod/terrarium/"
            f"{zoom}/{tile_x}/{tile_y}.png"
        )

        content = download_tile(zoom, tile_x, tile_y)

        tile = np.asarray(
            Image.open(
                io.BytesIO(content)
            ).convert("RGB"),
            dtype=np.float32
        )

        elevation = (
            tile[:, :, 0] * 256.0 +
            tile[:, :, 1] +
            tile[:, :, 2] / 256.0 -
            32768.0
        )

        px = (tile_x - tile_x_min) * 256
        py = (tile_y - tile_y_min) * 256

        mosaic[
            py:py + 256,
            px:px + 256
        ] = elevation

        tile_count += 1

        print(
            f"[SUCCESS] Terrain tile {tile_count}: "
            f"{tile_x}/{tile_y}"
        )

# Remap elevation into our existing map projection.

sx = mercator_x - tile_x_min * 256
sy = mercator_y - tile_y_min * 256

x0 = np.floor(sx).astype(int)
y0 = np.floor(sy).astype(int)

x1 = np.minimum(x0 + 1, mosaic_width - 1)
y1 = np.minimum(y0 + 1, mosaic_height - 1)

fx = sx - x0
fy = sy - y0

top = (
    mosaic[y0[:, None], x0[None, :]] * (1 - fx) +
    mosaic[y0[:, None], x1[None, :]] * fx
)

bottom = (
    mosaic[y1[:, None], x0[None, :]] * (1 - fx) +
    mosaic[y1[:, None], x1[None, :]] * fx
)

elevation = (
    top * (1 - fy[:, None]) +
    bottom * fy[:, None]
)

elevation = np.maximum(elevation, 0)

# Preserve the geographic coastline.

mask = Image.new(
    "L",
    (width, height),
    0
)

draw = ImageDraw.Draw(mask)

polygons = (
    [geometry["coordinates"]]
    if geometry["type"] == "Polygon"
    else geometry["coordinates"]
)

for polygon in polygons:

    for index, ring in enumerate(polygon):

        points = [
            (
                round(
                    offset_x +
                    (lon - min_lon) * correction * scale
                ),
                round(
                    offset_y +
                    (max_lat - lat) * scale
                )
            )
            for lon, lat in ring
        ]

        draw.polygon(
            points,
            fill=255 if index == 0 else 0
        )

# Geographic hillshading.

meters_per_pixel = 111195.0 / scale

dy, dx = np.gradient(
    elevation,
    meters_per_pixel,
    meters_per_pixel
)

# Visual exaggeration for readable map relief.

exaggeration = 7.0

dx *= exaggeration
dy *= exaggeration

normal_length = np.sqrt(
    dx * dx + dy * dy + 1
)

light = np.array(
    [-0.5, -0.5, 0.707],
    dtype=np.float32
)

illumination = (
    -dx * light[0] -
    dy * light[1] +
    light[2]
) / normal_length

shade = (
    0.50 +
    np.clip(illumination, 0, 1) * 0.65
)

# Historical atlas color palette.

levels = [
    0,
    100,
    300,
    700,
    1200,
    1800,
    2600
]

colors = np.array([
    [163, 168, 110],
    [139, 153, 92],
    [122, 139, 77],
    [147, 148, 89],
    [178, 160, 108],
    [200, 178, 130],
    [223, 208, 164]
])

terrain = np.zeros(
    (height, width, 3),
    dtype=np.float32
)

for channel in range(3):

    terrain[:, :, channel] = np.interp(
        elevation,
        levels,
        colors[:, channel]
    ) * shade

terrain = Image.fromarray(
    np.clip(terrain, 0, 255).astype(np.uint8)
)

# Retain the original golden coastline border.

interior = mask.filter(
    ImageFilter.MinFilter(5)
)

interior = interior.filter(
    ImageFilter.GaussianBlur(0.7)
)

result = Image.composite(
    terrain,
    base,
    interior
)

destination = root / "SriLanka_TerrainMap.png"

result.save(destination)

land = np.asarray(mask) > 127

print(f"[SUCCESS] Terrain tiles: {tile_count}")

print(
    "[INFO] Highest sampled land elevation:",
    round(float(elevation[land].max())),
    "meters"
)

Path("docs/Geography/TERRAIN_SOURCE.md").write_text(
    f"""# Terrain Data

Source: Mapzen Terrain Tiles, accessed {date.today()}.

https://registry.opendata.aws/terrain-tiles/

SRTM and GMTED2010 elevation:
U.S. Geological Survey.

Global ETOPO1:
U.S. National Oceanic and Atmospheric Administration.

Attribution and license information:
https://github.com/tilezen/joerd/blob/master/docs/attribution.md

Processing:
- Terrarium elevation decoding.
- Local map reprojection.
- Elevation color mapping.
- Exaggerated artistic hillshading.
- Natural Earth coastline masking.

This is a modern elevation-based artistic map.
It does not represent verified ancient terrain
or historical territorial boundaries.
""",
    encoding="utf-8"
)

print(f"[SUCCESS] Terrain map: {destination}")
print("[CEYLON] Terrain generation completed.")

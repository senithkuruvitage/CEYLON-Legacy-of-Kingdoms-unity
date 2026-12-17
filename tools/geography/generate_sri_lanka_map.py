import json
import math

from pathlib import Path
from urllib.request import urlopen
from PIL import Image, ImageDraw

SOURCE = (
    "https://raw.githubusercontent.com/"
    "datasets/geo-countries/main/data/countries.geojson"
)

atlas = Path(
    "Assets/_CEYLON/UI/HistoricalAtlas/Assets/Maps"
)

docs = Path("docs/Geography")

atlas.mkdir(parents=True, exist_ok=True)
docs.mkdir(parents=True, exist_ok=True)

geo_path = docs / "SriLanka.geojson"

# Download only when the local geographic data is absent.

if not geo_path.exists():

    print("[INFO] Downloading geographic dataset...")

    with urlopen(SOURCE, timeout=120) as response:
        dataset = json.load(response)

    sri_lanka = None

    for feature in dataset["features"]:

        properties = feature.get("properties", {})

        values = {
            str(value).strip().casefold()
            for value in properties.values()
        }

        if "sri lanka" in values or "lka" in values:
            sri_lanka = feature
            break

    if sri_lanka is None:
        raise SystemExit(
            "[ERROR] Sri Lanka geographic data not found."
        )

    geo_path.write_text(
        json.dumps(
            {
                "type": "Feature",
                "properties": {
                    "name": "Sri Lanka",
                    "source": "Natural Earth"
                },
                "geometry": sri_lanka["geometry"]
            },
            indent=2
        ),
        encoding="utf-8"
    )

    print("[SUCCESS] Sri Lanka geographic data extracted.")

geometry = json.loads(
    geo_path.read_text()
)["geometry"]

if geometry["type"] == "Polygon":
    polygons = [geometry["coordinates"]]

elif geometry["type"] == "MultiPolygon":
    polygons = geometry["coordinates"]

else:
    raise SystemExit("[ERROR] Unsupported geometry type.")

points = [
    point
    for polygon in polygons
    for ring in polygon
    for point in ring
]

min_lon = min(point[0] for point in points)
max_lon = max(point[0] for point in points)

min_lat = min(point[1] for point in points)
max_lat = max(point[1] for point in points)

WIDTH = 1024
HEIGHT = 1280
PADDING = 64

center_lat = (min_lat + max_lat) / 2

correction = math.cos(
    math.radians(center_lat)
)

geo_width = (max_lon - min_lon) * correction
geo_height = max_lat - min_lat

scale = min(
    (WIDTH - PADDING * 2) / geo_width,
    (HEIGHT - PADDING * 2) / geo_height
)

offset_x = (WIDTH - geo_width * scale) / 2
offset_y = (HEIGHT - geo_height * scale) / 2

def project(lon, lat):
    x = offset_x + (lon - min_lon) * correction * scale
    y = offset_y + (max_lat - lat) * scale

    return round(x), round(y)

# Supersampling provides smooth coastline edges.

SS = 2

SEA = (20, 57, 61)
LAND = (173, 157, 108)
COAST = (230, 207, 143)

image = Image.new(
    "RGB",
    (WIDTH * SS, HEIGHT * SS),
    SEA
)

draw = ImageDraw.Draw(image)

for polygon in polygons:

    for index, ring in enumerate(polygon):

        ring_points = [
            (x * SS, y * SS)
            for x, y in [
                project(point[0], point[1])
                for point in ring
            ]
        ]

        draw.polygon(
            ring_points,
            fill=LAND if index == 0 else SEA
        )

        draw.line(
            ring_points,
            fill=COAST,
            width=2 * SS
        )

image = image.resize(
    (WIDTH, HEIGHT),
    Image.Resampling.LANCZOS
)

map_path = atlas / "SriLanka_BaseMap.png"

image.save(map_path)

# Preserve the geographic transformation for future markers.

projection = {
    "width": WIDTH,
    "height": HEIGHT,
    "minLongitude": min_lon,
    "maxLongitude": max_lon,
    "minLatitude": min_lat,
    "maxLatitude": max_lat,
    "longitudeCorrection": correction,
    "scale": scale,
    "offsetX": offset_x,
    "offsetY": offset_y,
    "projection": "Local equirectangular"
}

(atlas / "SriLanka_MapProjection.json").write_text(
    json.dumps(projection, indent=2),
    encoding="utf-8"
)

(docs / "MAP_SOURCE.md").write_text(
    """# Geographic Data Source

Made with Natural Earth.

Dataset: Natural Earth Admin 0 Countries, 1:10m.

GeoJSON distribution:
https://github.com/datasets/geo-countries

Terms:
https://www.naturalearthdata.com/about/terms-of-use/

The map is a generalized modern geographic outline.

Historical territories, ancient coastlines, locations,
and political boundaries require separate research.

This dataset does not establish historical sovereignty.
""",
    encoding="utf-8"
)

print(f"[SUCCESS] Map: {map_path}")
print(f"[SUCCESS] Resolution: {WIDTH} x {HEIGHT}")
print(f"[SUCCESS] Geographic polygons: {len(polygons)}")
print("[SUCCESS] Map projection data generated.")
print("[CEYLON] Geographic foundation completed.")

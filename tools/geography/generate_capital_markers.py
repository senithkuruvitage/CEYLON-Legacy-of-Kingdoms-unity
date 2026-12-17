import json
from pathlib import Path

maps = Path(
    "Assets/_CEYLON/UI/HistoricalAtlas/Assets/Maps"
)

projection = json.loads(
    (maps / "SriLanka_MapProjection.json").read_text()
)

capitals = [
    {
        "chapterId": "anuradhapura",
        "latitude": 8.333333,
        "longitude": 80.383333,
        "source": "https://whc.unesco.org/en/list/200/"
    },
    {
        "chapterId": "polonnaruwa",
        "latitude": 7.915833,
        "longitude": 81.000556,
        "source": "https://whc.unesco.org/en/list/201/"
    },
    {
        "chapterId": "kandy",
        "latitude": 7.293611,
        "longitude": 80.640278,
        "source": "https://whc.unesco.org/en/list/450/"
    }
]

for capital in capitals:

    x = (
        projection["offsetX"] +
        (
            capital["longitude"] -
            projection["minLongitude"]
        ) *
        projection["longitudeCorrection"] *
        projection["scale"]
    )

    y = (
        projection["offsetY"] +
        (
            projection["maxLatitude"] -
            capital["latitude"]
        ) *
        projection["scale"]
    )

    capital["normalizedX"] = round(
        x / projection["width"],
        7
    )

    capital["normalizedY"] = round(
        y / projection["height"],
        7
    )

    if not (
        0 <= capital["normalizedX"] <= 1 and
        0 <= capital["normalizedY"] <= 1
    ):
        raise SystemExit(
            f"[ERROR] Marker outside map: {capital['chapterId']}"
        )

    print(
        f"[SUCCESS] {capital['chapterId']}: "
        f"{capital['normalizedX']}, "
        f"{capital['normalizedY']}"
    )

destination = Path(
    "Assets/_CEYLON/Resources/HistoricalAtlas/"
    "CapitalMarkers.json"
)

destination.parent.mkdir(
    parents=True,
    exist_ok=True
)

destination.write_text(
    json.dumps(
        {"capitals": capitals},
        indent=2
    ),
    encoding="utf-8"
)

print(f"[SUCCESS] Marker database: {destination}")

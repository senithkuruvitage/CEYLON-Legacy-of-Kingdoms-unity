#!/usr/bin/env python3
"""Download/cache Terrarium DEM tiles and export Unity-friendly R16 terrain data."""
from argparse import ArgumentParser
from datetime import date
from io import BytesIO
from pathlib import Path
from tempfile import NamedTemporaryFile
from urllib.request import Request, urlopen
import json
import math
import os
import time

import numpy as np
from PIL import Image

ZOOM = 13
TILE = 256
RESOLUTION = 257
# Existing fixed Sri Lanka spawn in RoyalCivilizationPage.
LAT, LON = 8.3114, 80.4037
REGION = "sri_lanka"
SIZES = {"small": 2000, "medium": 4000, "large": 8000}
SOURCE = "https://elevation-tiles-prod.s3.amazonaws.com/terrarium"
RADIUS = 6371008.8

def atomic_write(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    with NamedTemporaryFile(dir=path.parent, prefix=path.name+".", delete=False) as f:
        tmp=Path(f.name)
        f.write(data)
    try:
        os.replace(tmp,path)
    finally:
        tmp.unlink(missing_ok=True)

def decode(data):
    with Image.open(BytesIO(data)) as image:
        if image.size != (TILE,TILE):
            raise ValueError(f"Invalid tile dimensions: {image.size}")
        rgb=np.array(image.convert("RGB"),dtype=np.float32)
    return rgb[:,:,0]*256+rgb[:,:,1]+rgb[:,:,2]/256-32768

def get_tile(cache,x,y,offline):
    path=cache/str(ZOOM)/str(x)/f"{y}.png"
    if path.is_file():
        try:
            result=decode(path.read_bytes())
            print(f"[CACHE] {ZOOM}/{x}/{y}",flush=True)
            return result
        except (OSError,ValueError):
            if offline: raise RuntimeError(f"Invalid cached tile: {path}")
            path.unlink()
    if offline: raise RuntimeError(f"Tile not available offline: {path}")
    url=f"{SOURCE}/{ZOOM}/{x}/{y}.png"
    last=None
    for attempt in range(1,5):
        try:
            request=Request(url,headers={"User-Agent":"CEYLON-GeographicTerrain/0.4"})
            with urlopen(request,timeout=35) as response:
                payload=response.read(2_000_001)
            if len(payload)>2_000_000: raise ValueError("Unexpectedly large tile")
            result=decode(payload)
            atomic_write(path,payload)
            print(f"[DOWNLOAD] {ZOOM}/{x}/{y}",flush=True)
            return result
        except (OSError,ValueError) as e:
            last=e
            print(f"[RETRY {attempt}/4] {ZOOM}/{x}/{y}: {e}",flush=True)
            if attempt<4:time.sleep(2**attempt)
    raise RuntimeError(f"Tile request failed after retries: {url}; {last}")

def sample_coordinates(size):
    # Local metric approximation centered on the fixed spawn.
    half_lat=math.degrees(size/(2*RADIUS))
    half_lon=half_lat/math.cos(math.radians(LAT))
    # Unity height row z=0 is south; increasing z goes north.
    lats=np.linspace(LAT-half_lat,LAT+half_lat,RESOLUTION,dtype=np.float64)
    lons=np.linspace(LON-half_lon,LON+half_lon,RESOLUTION,dtype=np.float64)
    world=TILE*(1<<ZOOM)
    # Global Mercator pixel center convention, not pixel edge.
    px=(lons+180)/360*world-.5
    py=(1-np.arcsinh(np.tan(np.deg2rad(lats)))/np.pi)/2*world-.5
    xx,yy=np.meshgrid(px,py)
    return xx,yy,[float(lons[0]),float(lats[0]),float(lons[-1]),float(lats[-1])]

def tile_bounds(xx,yy):
    return (math.floor(float(xx.min()))//TILE,
            (math.floor(float(xx.max()))+1)//TILE,
            math.floor(float(yy.min()))//TILE,
            (math.floor(float(yy.max()))+1)//TILE)

def mosaic_for(cache,bounds,offline):
    x0,x1,y0,y1=bounds
    result=np.empty(((y1-y0+1)*TILE,(x1-x0+1)*TILE),dtype=np.float32)
    print(f"[INFO] Required unique tiles: {(x1-x0+1)*(y1-y0+1)}",flush=True)
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            dy=(y-y0)*TILE;dx=(x-x0)*TILE
            result[dy:dy+TILE,dx:dx+TILE]=get_tile(cache,x,y,offline)
    return result

def interpolate(mosaic,bounds,xx,yy):
    x0,_,y0,_=bounds
    x=xx-x0*TILE;y=yy-y0*TILE
    ix=np.floor(x).astype(np.int32);iy=np.floor(y).astype(np.int32)
    fx=x-ix;fy=y-iy
    a=mosaic[iy,ix]*(1-fx)+mosaic[iy,ix+1]*fx
    b=mosaic[iy+1,ix]*(1-fx)+mosaic[iy+1,ix+1]*fx
    return (a*(1-fy)+b*fy).astype(np.float32)

def main():
    parser=ArgumentParser(description=__doc__)
    parser.add_argument("--project-root",type=Path,default=Path(__file__).resolve().parents[2])
    parser.add_argument("--cache-dir",type=Path,default=Path.home()/".cache/ceylon/terrarium")
    parser.add_argument("--offline",action="store_true",help="Never download; require cached tiles")
    args=parser.parse_args()
    root=args.project_root.resolve()
    if not (root/"Assets/_CEYLON").is_dir():raise SystemExit("[ERROR] CEYLON project root not found.")
    coordinates={name:sample_coordinates(size) for name,size in SIZES.items()}
    bounds=tile_bounds(*coordinates["large"][:2])
    mosaic=mosaic_for(args.cache_dir,bounds,args.offline)
    elevations={}
    for name,(xx,yy,_) in coordinates.items():
        arr=interpolate(mosaic,bounds,xx,yy)
        if not np.all(np.isfinite(arr)) or arr.min() < -500 or arr.max() > 3000:
            raise SystemExit("[ERROR] Invalid Sri Lanka elevation values. No data exported.")
        elevations[name]=arr
    baseline=math.floor(min(float(a.min()) for a in elevations.values()))
    top=math.ceil(max(float(a.max()) for a in elevations.values()))
    height_range=max(1,top-baseline)
    folder=root/"Assets/_CEYLON/Resources/FreeKingdom/Geography"/REGION
    for name,arr in elevations.items():
        quantized=np.rint((arr-baseline)/height_range*65535).clip(0,65535).astype("<u2")
        raw=quantized.tobytes(order="C")
        assert len(raw)==RESOLUTION*RESOLUTION*2
        metadata={
            "version":1,"civilization":REGION,"spawnId":REGION+"_start_01",
            "mapSize":name,"resolution":RESOLUTION,"sizeMeters":SIZES[name],
            "minElevationMeters":baseline,"heightRangeMeters":height_range,
            "sampleMinMeters":float(arr.min()),"sampleMaxMeters":float(arr.max()),
            "centerLatitude":LAT,"centerLongitude":LON,
            "boundsWestSouthEastNorth":coordinates[name][2],
            "rowOrder":"south-to-north","columnOrder":"west-to-east",
            "encoding":"uint16-little-endian-normalized","sourceZoom":ZOOM,
            "source":"Mapzen Terrain Tiles (Terrarium)",
            "generatedDate":date.today().isoformat()
        }
        atomic_write(folder/f"{name}_height.bytes",raw)
        atomic_write(folder/f"{name}_meta.json",json.dumps(metadata,indent=2).encode())
        print(f"[SUCCESS] {name}: {SIZES[name]}m x {SIZES[name]}m | elevation {arr.min():.1f}–{arr.max():.1f}m | {len(raw)} bytes",flush=True)
    docs=root/"docs/Geography"
    docs.mkdir(parents=True,exist_ok=True)
    atomic_write(docs/"FREE_KINGDOM_ELEVATION.md",f"""# Free Kingdom — Geographic elevation prototype

Terrain Tiles accessed on {date.today().isoformat()} from https://registry.opendata.aws/terrain-tiles.
Data managed by Mapzen. Underlying SRTM and GMTED2010 data: U.S. Geological Survey;
global ETOPO1 data: U.S. National Oceanic and Atmospheric Administration.
Refer to provider-specific attribution and conditions:
https://github.com/tilezen/joerd/blob/master/docs/attribution.md
Data sources: https://github.com/tilezen/joerd/blob/master/docs/data-sources.md

Terrarium Web Mercator tiles decoded in meters; bilinear interpolation onto a local
metric grid centered on {LAT} N, {LON} E. The source zoom is {ZOOM}; grid sampling
does not increase source accuracy. The data is modern terrain elevation, not a
verified reconstruction of ancient terrain, waterways, vegetation or settlements.

R16 raw data is unsigned little-endian, south to north / west to east.
Decode meters as minElevationMeters + sample / 65535 * heightRangeMeters.
Unity terrain height arrays should be indexed [z, x].
All three nested sizes use a shared vertical baseline and range.
The first terrain patch covers a local region only, not all Sri Lanka.
""".encode())
    # Small grayscale diagnostic, north at top. No gameplay texture is derived from it.
    medium=elevations["medium"]
    preview=np.rint((medium-medium.min())/max(1,float(medium.max()-medium.min()))*255).astype(np.uint8)
    with BytesIO() as buffer:
        Image.fromarray(np.flipud(preview)).save(buffer,format="PNG")
        atomic_write(docs/"FreeKingdom_Heightmap_Preview.png",buffer.getvalue())
    print(f"[SUCCESS] Geographic terrain data: {folder.relative_to(root)}",flush=True)
    print("[INFO] Data exported; Unity terrain integration is the next step.",flush=True)

if __name__=="__main__":
    main()

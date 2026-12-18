#!/usr/bin/env python3
"""Read a local window from ESA WorldCover 2021 COG, export game land cover."""
from argparse import ArgumentParser
from datetime import date
from io import BytesIO
from pathlib import Path
from tempfile import NamedTemporaryFile
import json
import math
import os
import time
import numpy as np
from PIL import Image

SOURCE="https://esa-worldcover.s3.eu-central-1.amazonaws.com/v200/2021/map/ESA_WorldCover_10m_2021_v200_N06E078_Map.tif"
SIZES={"small":2000,"medium":4000,"large":8000}
CLASSES={0:"unknown",10:"trees",20:"shrubs",30:"grass",40:"cropland",50:"built_up",
         60:"bare",70:"snow_ice",80:"permanent_water",90:"wetland",95:"mangrove",100:"moss_lichen"}
PALETTE={0:(60,60,60),10:(0,100,0),20:(255,187,34),30:(205,205,72),40:(240,150,255),
         50:(220,30,20),60:(180,180,180),70:(240,245,255),80:(0,100,200),90:(0,150,160),
         95:(0,207,117),100:(250,230,160)}

def atomic(path,data):
    path.parent.mkdir(parents=True,exist_ok=True)
    with NamedTemporaryFile(dir=path.parent,prefix=path.name+".",delete=False) as f:
        tmp=Path(f.name)
        f.write(data)
    try:os.replace(tmp,path)
    finally:tmp.unlink(missing_ok=True)

def read_metadata(folder):
    metas={}
    for name,size in SIZES.items():
        m=json.loads((folder/f"{name}_meta.json").read_text())
        if m.get("sizeMeters")!=size or m.get("civilization")!="sri_lanka" or m.get("spawnId")!="sri_lanka_start_01":
            raise ValueError("Heightmap metadata does not match the geographic scenario.")
        b=m["boundsWestSouthEastNorth"]
        if len(b)!=4 or not (78<=b[0]<b[2]<=81 and 6<=b[1]<b[3]<=9):
            raise ValueError("Heightmap bounds outside the selected WorldCover tile.")
        metas[name]=m
    return metas

def load_cache(path):
    with np.load(path,allow_pickle=False) as f:
        if str(f["source"].item())!=SOURCE:raise ValueError("Wrong cached dataset.")
        data=f["data"]; transform=f["transform"].astype(np.float64)
    if data.ndim!=2 or data.size>4_000_000 or data.dtype!=np.uint8:
        raise ValueError("Invalid cached source window.")
    if len(transform)!=6 or transform[0]<=0 or transform[4]>=0 or transform[1]!=0 or transform[3]!=0:
        raise ValueError("Unsupported raster transform.")
    return data,transform

def sample(data,t,bounds,n):
    west,south,east,north=map(float,bounds)
    # Cell centers, south-to-north, west-to-east. Each exported cell is about 10m.
    lons=west+(np.arange(n)+.5)*(east-west)/n
    lats=south+(np.arange(n)+.5)*(north-south)/n
    a,_,c,_,e,f=t
    cols=np.floor((lons-c)/a).astype(np.int64)
    rows=np.floor((lats-f)/e).astype(np.int64)
    if rows.min()<0 or rows.max()>=data.shape[0] or cols.min()<0 or cols.max()>=data.shape[1]:
        raise ValueError("Cached raster does not cover requested area.")
    return data[np.ix_(rows,cols)]

def fetch_window(bounds,cache):
    try:
        import rasterio
        from rasterio.windows import from_bounds,Window
    except ImportError:
        raise RuntimeError("Install rasterio using the provided binary-only pip command.")
    last=None
    for attempt in range(1,4):
        try:
            print(f"[INFO] Reading remote COG window, attempt {attempt}/3 (not entire tile).",flush=True)
            with rasterio.Env(GDAL_DISABLE_READDIR_ON_OPEN="EMPTY_DIR",
                GDAL_CACHEMAX=32*1024*1024,GDAL_HTTP_TIMEOUT="40",
                GDAL_HTTP_MAX_RETRY="2",GDAL_HTTP_RETRY_DELAY="2",
                CPL_VSIL_CURL_ALLOWED_EXTENSIONS=".tif"):
                with rasterio.open(SOURCE) as ds:
                    if ds.crs is None or ds.crs.to_epsg()!=4326 or ds.count!=1:
                        raise ValueError("Unexpected WorldCover raster format.")
                    win=from_bounds(*bounds,transform=ds.transform)
                    left=max(0,math.floor(win.col_off)-2)
                    top=max(0,math.floor(win.row_off)-2)
                    right=min(ds.width,math.ceil(win.col_off+win.width)+2)
                    bottom=min(ds.height,math.ceil(win.row_off+win.height)+2)
                    if right<=left or bottom<=top or (right-left)*(bottom-top)>4_000_000:
                        raise ValueError("Requested raster window exceeds prototype limits.")
                    window=Window(left,top,right-left,bottom-top)
                    data=ds.read(1,window=window).astype(np.uint8)
                    t=np.array(tuple(ds.window_transform(window))[:6],dtype=np.float64)
            sample(data,t,bounds,800)
            buffer=BytesIO();np.savez_compressed(buffer,data=data,transform=t,source=SOURCE)
            atomic(cache,buffer.getvalue())
            print(f"[SUCCESS] Cached source raster: {data.shape[1]} x {data.shape[0]} pixels.",flush=True)
            return data,t
        except (OSError,ValueError,RuntimeError) as err:
            last=err
            print(f"[RETRY] {err}",flush=True)
            if attempt<3:time.sleep(2**attempt)
    raise RuntimeError(f"Unable to read source window: {last}")

def main():
    parser=ArgumentParser(description=__doc__)
    parser.add_argument("--project-root",type=Path,default=Path(__file__).resolve().parents[2])
    parser.add_argument("--cache-file",type=Path,default=Path.home()/".cache/ceylon/worldcover/sri_lanka_start_01_v200.npz")
    parser.add_argument("--offline",action="store_true")
    args=parser.parse_args();root=args.project_root.resolve()
    folder=root/"Assets/_CEYLON/Resources/FreeKingdom/Geography/sri_lanka"
    metas=read_metadata(folder)
    largest=metas["large"]["boundsWestSouthEastNorth"]
    cached=None
    if args.cache_file.is_file():
        try:
            cached=load_cache(args.cache_file);sample(*cached,largest,800)
            print("[CACHE] WorldCover source window.",flush=True)
        except (ValueError,KeyError,OSError) as err:
            cached=None
            if args.offline:raise RuntimeError("Invalid cached land-cover window.") from err
    if cached is None:
        if args.offline:raise RuntimeError("No usable cached WorldCover window.")
        cached=fetch_window(largest,args.cache_file)
    data,t=cached
    outputs={}
    for name,size in SIZES.items():
        n=size//10
        m=metas[name]
        land=sample(data,t,m["boundsWestSouthEastNorth"],n)
        if not np.isin(land,list(CLASSES)).all():raise ValueError("Unexpected land-cover class codes.")
        water=(land==80).astype(np.uint8)
        counts={CLASSES[k]:int(np.count_nonzero(land==k)) for k in CLASSES}
        meta={"version":1,"civilization":"sri_lanka","spawnId":"sri_lanka_start_01","mapSize":name,
              "sizeMeters":size,"resolution":n,"cellSizeMeters":10,
              "boundsWestSouthEastNorth":m["boundsWestSouthEastNorth"],
              "rowOrder":"south-to-north","columnOrder":"west-to-east",
              "landCoverEncoding":"uint8-esa-class","waterEncoding":"uint8-0-land-1-water",
              "source":"ESA WorldCover 2021 v200","sourceUrl":SOURCE,"sourceYear":2021,
              "sourceLicense":"CC BY 4.0","generatedDate":date.today().isoformat(),
              "waterCells":int(water.sum()),"classCounts":counts}
        outputs[name]=(land,water,meta)
    # All datasets validated before exporting.
    for name,(land,water,meta) in outputs.items():
        atomic(folder/f"{name}_landcover.bytes",land.tobytes(order="C"))
        atomic(folder/f"{name}_water.bytes",water.tobytes(order="C"))
        atomic(folder/f"{name}_landcover_meta.json",json.dumps(meta,indent=2).encode())
        print(f"[SUCCESS] {name}: {meta['resolution']} x {meta['resolution']} | water cells {meta['waterCells']} | trees {meta['classCounts']['trees']} | cropland {meta['classCounts']['cropland']}",flush=True)
    docs=root/"docs/Geography"
    large=outputs["large"][0];table=np.zeros((256,3),dtype=np.uint8)
    for key,color in PALETTE.items():table[key]=color
    buf=BytesIO();Image.fromarray(table[np.flipud(large)]).save(buf,format="PNG")
    atomic(docs/"FreeKingdom_LandCover_Preview.png",buf.getvalue())
    atomic(docs/"FREE_KINGDOM_LANDCOVER_SOURCE.md",f"""# Free Kingdom land cover and water data

Contains modified Copernicus Sentinel data (2021), processed by ESA WorldCover consortium.
ESA WorldCover 2021 v200, CC BY 4.0: https://creativecommons.org/licenses/by/4.0/
Product: https://esa-worldcover.org/en/data-access
DOI: https://doi.org/10.5281/zenodo.7254221
Source tile: {SOURCE}
Access date: {date.today().isoformat()}

Changes: local crop, nearest-neighbor geographic resampling to approximately
10 m gameplay cells, binary extraction of permanent water (class 80).
This is a 2021 satellite land-cover classification, not ancient geography.
Narrow or seasonal waterways can be missing, and no depth or flow is supplied.
All land-cover and water rows are south-to-north, columns are west-to-east.
Add the dataset credit to the game's Credits before distribution.
""".encode())
    print("[SUCCESS] Land-cover and water masks exported. Water rendering integration is next.",flush=True)

if __name__=="__main__":main()

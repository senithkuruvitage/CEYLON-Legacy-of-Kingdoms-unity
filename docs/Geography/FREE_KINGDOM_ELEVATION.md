# Free Kingdom — Geographic elevation prototype

Terrain Tiles accessed on 2026-12-17 from https://registry.opendata.aws/terrain-tiles.
Data managed by Mapzen. Underlying SRTM and GMTED2010 data: U.S. Geological Survey;
global ETOPO1 data: U.S. National Oceanic and Atmospheric Administration.
Refer to provider-specific attribution and conditions:
https://github.com/tilezen/joerd/blob/master/docs/attribution.md
Data sources: https://github.com/tilezen/joerd/blob/master/docs/data-sources.md

Terrarium Web Mercator tiles decoded in meters; bilinear interpolation onto a local
metric grid centered on 8.3114 N, 80.4037 E. The source zoom is 13; grid sampling
does not increase source accuracy. The data is modern terrain elevation, not a
verified reconstruction of ancient terrain, waterways, vegetation or settlements.

R16 raw data is unsigned little-endian, south to north / west to east.
Decode meters as minElevationMeters + sample / 65535 * heightRangeMeters.
Unity terrain height arrays should be indexed [z, x].
All three nested sizes use a shared vertical baseline and range.
The first terrain patch covers a local region only, not all Sri Lanka.

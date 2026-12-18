using System;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Modern land-cover classes guide the art-directed historical sandbox surface,
    // not a reconstruction of ancient vegetation.
    internal sealed class FreeKingdomLandSurface
    {
        private readonly byte[] cover;
        private readonly int cells;
        private FreeKingdomLandSurface(byte[] data, int resolution)
        {
            cover=data; cells=resolution;
        }

        public static FreeKingdomLandSurface Load(FreeKingdomSetup setup, float size)
        {
            string[] names={"small","medium","large"};
            string path="FreeKingdom/Geography/sri_lanka/"+names[setup.mapSize]+"_landcover";
            TextAsset raw=Resources.Load<TextAsset>(path);
            if(raw==null) throw new InvalidOperationException("Missing land-cover: "+path);
            try
            {
                int n=Mathf.RoundToInt(size/10f);
                byte[] bytes=raw.bytes;
                if(n<200||n>800||bytes.Length!=n*n)
                    throw new InvalidOperationException("Land-cover size mismatch: "+path);
                return new FreeKingdomLandSurface(bytes,n);
            }
            finally { Resources.UnloadAsset(raw); }
        }

        private float Earth(int x,int z)
        {
            byte value=cover[Mathf.Clamp(z,0,cells-1)*cells+Mathf.Clamp(x,0,cells-1)];
            switch(value)
            {
                case 10: return .08f; // tree cover
                case 20: return .18f; // shrubland
                case 30: return .12f; // grassland
                case 40: return .38f; // crop areas
                case 50: return .62f; // built-up proxy, no modern buildings placed
                case 60: return .82f; // bare ground
                case 70: return .72f;
                case 80: return .40f; // submerged ground
                case 90: case 95: return .22f;
                case 100: return .45f;
                default: return .28f;
            }
        }

        public float EarthFraction(float u,float v,float detail)
        {
            float x=u*cells-.5f,z=v*cells-.5f;
            int ix=Mathf.FloorToInt(x),iz=Mathf.FloorToInt(z);
            float tx=x-ix,tz=z-iz;
            float a=Mathf.Lerp(Earth(ix,iz),Earth(ix+1,iz),tx);
            float b=Mathf.Lerp(Earth(ix,iz+1),Earth(ix+1,iz+1),tx);
            return Mathf.Clamp01(Mathf.Lerp(a,b,tz)+(detail-.5f)*.14f);
        }
    }
}

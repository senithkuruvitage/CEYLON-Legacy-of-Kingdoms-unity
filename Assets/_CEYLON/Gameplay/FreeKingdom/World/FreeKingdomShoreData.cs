using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Visual distance to the nearest dry pixel. The source water mask remains authoritative.
    internal static class FreeKingdomShoreData
    {
        private const int Limit=24; // 8 cells, chamfer metric 3/4
        public static Texture2D Create(byte[] mask,int n)
        {
            var distance=new int[mask.Length];
            for(int i=0;i<distance.Length;i++)distance[i]=mask[i]==0?0:Limit;
            for(int z=0;z<n;z++)
            for(int x=0;x<n;x++)
            {
                int i=z*n+x;
                if(distance[i]==0)continue;
                int d=distance[i];
                if(x>0)d=Mathf.Min(d,distance[i-1]+3);
                if(z>0)
                {
                    d=Mathf.Min(d,distance[i-n]+3);
                    if(x>0)d=Mathf.Min(d,distance[i-n-1]+4);
                    if(x<n-1)d=Mathf.Min(d,distance[i-n+1]+4);
                }
                distance[i]=d;
            }
            for(int z=n-1;z>=0;z--)
            for(int x=n-1;x>=0;x--)
            {
                int i=z*n+x;
                if(distance[i]==0)continue;
                int d=distance[i];
                if(x<n-1)d=Mathf.Min(d,distance[i+1]+3);
                if(z<n-1)
                {
                    d=Mathf.Min(d,distance[i+n]+3);
                    if(x>0)d=Mathf.Min(d,distance[i+n-1]+4);
                    if(x<n-1)d=Mathf.Min(d,distance[i+n+1]+4);
                }
                distance[i]=d;
            }
            var pixels=new Color32[distance.Length];
            for(int i=0;i<pixels.Length;i++)
            {
                byte value=(byte)Mathf.RoundToInt(distance[i]*255f/Limit);
                pixels[i]=new Color32(value,value,value,255);
            }
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,false,true) {
                name="Geographic shoreline visual field",wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Bilinear,anisoLevel=0
            };
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }
    }
}

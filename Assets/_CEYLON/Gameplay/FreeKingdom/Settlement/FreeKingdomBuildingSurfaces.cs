using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    internal static class FreeKingdomBuildingSurfaces
    {
        public static void Apply(Material material)
        {
            var surface=Resources.Load<Texture2D>("FreeKingdom/Settlement/ArchitecturalSurface");
            if(surface!=null)material.SetTexture("_SurfaceMap",surface);
            string[] properties={"_StoneMap","_WoodMap","_ClayMap","_ThatchMap","_EarthMap","_VatadageBrick","_VatadageGranite"};
            string[] names={"Masonry","Timber","ClayPlaster","Thatch","GroundEarth","VatadageBrick","VatadageGranite"};
            for(int i=0;i<names.Length;i++)
            {
                var tex=Resources.Load<Texture2D>("FreeKingdom/Visuals/"+names[i]);
                if(tex!=null)material.SetTexture(properties[i],tex);
            }
            material.SetFloat("_SurfaceDetail",.9f);
        }
    }
}

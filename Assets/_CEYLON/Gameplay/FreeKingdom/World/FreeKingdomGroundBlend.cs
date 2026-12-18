using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    internal sealed class FreeKingdomGroundBlend : MonoBehaviour
    {
        public Material Material { get; private set; }
        public void Initialize(Terrain terrain)
        {
            var shader=Resources.Load<Shader>("FreeKingdom/Visuals/GroundBlend");
            if(shader==null || !shader.isSupported)return;
            var data=terrain.terrainData;var origin=terrain.transform.position;
            Material=new Material(shader){name="CEYLON continuous ground"};
            Material.SetTexture("_Control",data.alphamapTextures[0]);
            Material.SetVector("_TerrainRect",new Vector4(origin.x,origin.z,1/data.size.x,1/data.size.z));
            for(int i=0;i<3;i++)
            {
                var l=data.terrainLayers[i];Material.SetTexture("_Ground"+i,l.diffuseTexture);
                if(l.normalMapTexture!=null)Material.SetTexture("_Normal"+i,l.normalMapTexture);
                Material.SetVector("_Tile"+i,new Vector4(1/l.tileSize.x,1/l.tileSize.y,l.tileOffset.x/l.tileSize.x,l.tileOffset.y/l.tileSize.y));
            }
        }
        public static void Apply(MeshRenderer renderer,Material fallback)
        {
            var blend=renderer.GetComponentInParent<FreeKingdomGroundBlend>();
            renderer.sharedMaterial=blend!=null && blend.Material!=null?blend.Material:fallback;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        private void OnDestroy(){if(Material!=null)Destroy(Material);}
    }
}

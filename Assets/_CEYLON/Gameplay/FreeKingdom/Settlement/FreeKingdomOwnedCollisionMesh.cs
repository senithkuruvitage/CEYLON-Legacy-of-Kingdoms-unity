using UnityEngine;
namespace Ceylon.Gameplay.FreeKingdom
{
    internal sealed class FreeKingdomOwnedCollisionMesh : MonoBehaviour
    {
        private Mesh mesh;
        internal void Initialize(Mesh value)=>mesh=value;
        private void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }
}

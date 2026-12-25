using UnityEngine;
using Ceylon.Core;
namespace Ceylon.Gameplay.FreeKingdom
{
    internal sealed class FreeKingdomMonasticLife : MonoBehaviour
    {
        private FreeKingdomConstructionSite temple;
        private FreeKingdomUnitMotor motor;
        private FreeKingdomGroundPaths paths;
        private float wait=6f;
        private int direction;
        private bool suspended;
        public void Initialize(FreeKingdomConstructionSite site,FreeKingdomUnitMotor movement,FreeKingdomGroundPaths navigation)
        {temple=site;motor=movement;paths=navigation;motor.Speed=1.25f;direction=GetComponent<FreeKingdomVillager>().UnitId%8;}
        public void Suspend(){suspended=true;}
        private void Update()
        {
            if(suspended||temple==null||motor==null||GameManager.Instance==null||GameManager.Instance.CurrentState!=GameState.Playing||motor.HasRoute)return;
            wait-=Time.deltaTime;if(wait>0)return;wait=8f;
            float a=(direction++%8)*Mathf.PI*.25f;
            Vector3 point=temple.Approach(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),1.8f);
            if(paths.Walkable(point))motor.MoveTo(point);
        }
    }
}

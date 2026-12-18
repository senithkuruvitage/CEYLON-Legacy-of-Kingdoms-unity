using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Camera-local sky; does not replace the global skybox or environment reflection probe.
    internal sealed class FreeKingdomTropicalSky : MonoBehaviour
    {
        private Material skyMaterial;
        public void Initialize(Camera view)
        {
            Shader shader=Resources.Load<Shader>("FreeKingdom/Sky/TropicalDaySky");
            if(shader==null||!shader.isSupported)return;
            skyMaterial=new Material(shader){name="CEYLON Tropical Day Sky"};
            var sky=gameObject.GetComponent<Skybox>();
            if(sky==null)sky=gameObject.AddComponent<Skybox>();
            sky.material=skyMaterial;
            view.clearFlags=CameraClearFlags.Skybox;
        }
        internal void SetCycle(Vector3 sun,Vector3 moon,float daylight,float twilight,float night,float time)
        {
            if(skyMaterial==null)return;
            skyMaterial.SetVector("_SunDirection",new Vector4(sun.x,sun.y,sun.z,0));
            skyMaterial.SetVector("_MoonDirection",new Vector4(moon.x,moon.y,moon.z,0));
            skyMaterial.SetFloat("_Daylight",daylight);skyMaterial.SetFloat("_Twilight",twilight);
            skyMaterial.SetFloat("_Night",night);skyMaterial.SetFloat("_Clock",time);
        }
        private void OnDestroy()
        {
            if(skyMaterial!=null)Destroy(skyMaterial);
        }
    }
}

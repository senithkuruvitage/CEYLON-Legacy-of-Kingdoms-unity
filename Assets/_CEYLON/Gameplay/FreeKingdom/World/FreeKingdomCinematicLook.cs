using Ceylon.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Scene-local post processing; low/medium presets retain the cheaper day-cycle lighting.
    internal sealed class FreeKingdomCinematicLook : MonoBehaviour
    {
        private Camera view;
        private UniversalAdditionalCameraData cameraData;
        private Volume volume;
        private VolumeProfile profile;
        private bool oldHdr,oldPost;
        private LayerMask oldMask;
        private int preset=-1;
        internal void Initialize(Camera camera)
        {
            view=camera;
            cameraData=camera.GetUniversalAdditionalCameraData();
            oldHdr=camera.allowHDR;oldPost=cameraData.renderPostProcessing;oldMask=cameraData.volumeLayerMask;
            volume=gameObject.AddComponent<Volume>();
            volume.isGlobal=true;volume.priority=8;volume.weight=0;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name="CEYLON world color and light";
            var tone=profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.Neutral);
            var color=profile.Add<ColorAdjustments>(true);
            color.contrast.Override(7f);color.saturation.Override(-3f);
            var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.16f);bloom.threshold.Override(1.08f);
            volume.sharedProfile=profile;
            Apply();
            if(SettingsManager.Instance!=null)SettingsManager.Instance.SettingsChanged+=Apply;
        }
        private void Apply()
        {
            if(view==null||cameraData==null)return;
            int quality=SettingsManager.Instance==null?0:(int)SettingsManager.Instance.Settings.graphicsPreset;
            if(quality==preset)return;preset=quality;
            bool enabled=quality>=2;
            volume.weight=enabled?1:0;
            view.allowHDR=enabled||oldHdr;
            cameraData.renderPostProcessing=enabled||oldPost;
            cameraData.volumeLayerMask=enabled?(LayerMask)(oldMask.value|(1<<gameObject.layer)):oldMask;
        }
        private void OnDestroy()
        {
            if(SettingsManager.Instance!=null)SettingsManager.Instance.SettingsChanged-=Apply;
            if(view!=null)view.allowHDR=oldHdr;
            if(cameraData!=null){cameraData.renderPostProcessing=oldPost;cameraData.volumeLayerMask=oldMask;}
            if(volume!=null)volume.sharedProfile=null;
            if(profile!=null)Destroy(profile);
        }
    }
}

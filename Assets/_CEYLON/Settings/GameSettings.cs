using System;

namespace Ceylon.Core
{
    [Serializable]
    public sealed class GameSettings
    {
        public GraphicsPreset graphicsPreset = GraphicsPreset.Low;

        public int targetFrameRate = 30;

        public bool vSync = false;

        public float masterVolume = 1f;
        public float musicVolume = 0.7f;
        public float effectsVolume = 0.8f;
        public float ambienceVolume = 0.7f;

        public string language = "en";

        public bool fullscreen = true;

        public float cameraMoveSpeed = 15f;
        public float cameraZoomSpeed = 10f;
    }
}

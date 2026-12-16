using System;

namespace Ceylon.Core
{
    [Serializable]
    public sealed class SaveData
    {
        public int saveVersion = 1;

        public string saveName = "New Kingdom";
        public string campaignId = "tambapanni";
        public string missionId = "mission_01";
        public string sceneName = "";

        public string savedAtUtc = "";

        public int population = 0;

        public int food = 0;
        public int wood = 0;
        public int stone = 0;
        public int gold = 0;

        public float playTime = 0f;
        public int gameDay = 1;
    }
}

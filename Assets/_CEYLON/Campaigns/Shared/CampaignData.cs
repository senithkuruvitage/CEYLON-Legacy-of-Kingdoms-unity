using UnityEngine;

namespace Ceylon.Core
{
    [CreateAssetMenu(
        fileName = "Campaign",
        menuName = "CEYLON/Campaigns/Campaign Data")]
    public sealed class CampaignData : ScriptableObject
    {
        public string campaignId;

        public int campaignOrder;

        public string titleEnglish;
        public string titleSinhala;
        public string titleTamil;

        [TextArea(3, 10)]
        public string descriptionEnglish;

        [TextArea(3, 10)]
        public string descriptionSinhala;

        [TextArea(3, 10)]
        public string descriptionTamil;

        public string historicalPeriod;

        public string firstScene;

        public Sprite campaignArtwork;

        public bool isUnlocked;

        public bool isPlayable;
    }
}

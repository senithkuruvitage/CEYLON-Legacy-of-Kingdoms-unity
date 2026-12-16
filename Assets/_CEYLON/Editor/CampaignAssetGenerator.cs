using UnityEngine;
using UnityEditor;
using System.IO;
using Ceylon.Core;

namespace Ceylon.EditorTools
{
    public static class CampaignAssetGenerator
    {
        private const string Folder =
            "Assets/_CEYLON/Resources/Campaigns";

        [MenuItem("CEYLON/Campaigns/Generate Historical Campaigns")]
        public static void Generate()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            Create(1, "tambapanni",
                "Tambapanni", "තම්බපණ්ණිය", "தம்பபண்ணி",
                "543 BCE", true);

            Create(2, "upatissagama",
                "Upatissagama", "උපතිස්සග්‍රාමය", "உபதிஸ்ஸகாமம்",
                "505 BCE");

            Create(3, "anuradhapura",
                "Anuradhapura", "අනුරාධපුරය", "அனுராதபுரம்",
                "377 BCE");

            Create(4, "polonnaruwa",
                "Polonnaruwa", "පොළොන්නරුව", "பொலன்னறுவை",
                "1017 CE");

            Create(5, "dambadeniya",
                "Dambadeniya", "දඹදෙණිය", "தம்பதெனிய",
                "1232 CE");

            Create(6, "yapahuwa",
                "Yapahuwa", "යාපහුව", "யாப்பகுவ",
                "1272 CE");

            Create(7, "kurunegala",
                "Kurunegala", "කුරුණෑගල", "குருநாகல்",
                "1293 CE");

            Create(8, "gampola",
                "Gampola", "ගම්පොළ", "கம்பளை",
                "1341 CE");

            Create(9, "kotte",
                "Kotte", "කෝට්ටේ", "கோட்டை",
                "1412 CE");

            Create(10, "sitawaka",
                "Sitawaka", "සීතාවක", "சீதாவாக்கை",
                "1521 CE");

            Create(11, "kandy",
                "Kandy", "මහනුවර", "கண்டி",
                "1590 CE");

            Create(12, "dutch_ceylon",
                "Dutch Ceylon", "ලන්දේසි යුගය",
                "ஒல்லாந்தர் காலம்", "1658 CE");

            Create(13, "british_ceylon",
                "British Ceylon", "බ්‍රිතාන්‍ය යුගය",
                "பிரித்தானியர் காலம்", "1815 CE");

            Create(14, "independence",
                "Independence", "නිදහස් ලංකාව",
                "சுதந்திர இலங்கை", "1948 CE");

            Create(15, "republic",
                "Republic of Sri Lanka", "ශ්‍රී ලංකා ජනරජය",
                "இலங்கைக் குடியரசு", "1972 CE");

            Create(16, "modern_sri_lanka",
                "Modern Sri Lanka", "නූතන ශ්‍රී ලංකාව",
                "நவீன இலங்கை", "2009+");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                "[CEYLON] Historical campaign generation completed."
            );
        }

        private static void Create(
            int order,
            string id,
            string english,
            string sinhala,
            string tamil,
            string period,
            bool unlocked = false)
        {
            string path =
                $"{Folder}/{order:D2}_{id}.asset";

            if (File.Exists(path))
            {
                Debug.Log($"[CEYLON] Already exists: {id}");
                return;
            }

            var campaign =
                ScriptableObject.CreateInstance<CampaignData>();

            campaign.campaignId = id;
            campaign.campaignOrder = order;

            campaign.titleEnglish = english;
            campaign.titleSinhala = sinhala;
            campaign.titleTamil = tamil;

            campaign.historicalPeriod = period;

            campaign.isUnlocked = unlocked;
            campaign.isPlayable = false;

            campaign.firstScene = string.Empty;

            AssetDatabase.CreateAsset(campaign, path);

            Debug.Log($"[CEYLON] Campaign created: {english}");
        }
    }
}

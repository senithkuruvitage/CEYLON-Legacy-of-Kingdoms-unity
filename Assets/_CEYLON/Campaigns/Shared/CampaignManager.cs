using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceylon.Core
{
    [AutoStaticsCleanup]
    public sealed partial class CampaignManager : MonoBehaviour
    {
        public static CampaignManager Instance
        {
            get;
            private set;
        }

        private readonly List<CampaignData> campaigns =
            new List<CampaignData>();

        public IReadOnlyList<CampaignData> Campaigns =>
            campaigns.AsReadOnly();

        public CampaignData SelectedCampaign
        {
            get;
            private set;
        }

        public event Action<CampaignData> CampaignSelected;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            LoadCampaigns();
        }

        private void LoadCampaigns()
        {
            campaigns.Clear();

            var assets =
                Resources.LoadAll<CampaignData>("Campaigns");

            campaigns.AddRange(assets);

            campaigns.Sort(
                (a, b) =>
                a.campaignOrder.CompareTo(b.campaignOrder)
            );

            Debug.Log(
                $"[CEYLON] Campaigns registered: {campaigns.Count}"
            );

            Debug.Log(
                "[CEYLON] Campaign Manager initialized."
            );
        }

        public CampaignData GetCampaign(string campaignId)
        {
            return campaigns.Find(
                campaign => campaign.campaignId == campaignId
            );
        }

        public bool SelectCampaign(string campaignId)
        {
            var campaign = GetCampaign(campaignId);

            if (campaign == null || !campaign.isUnlocked)
                return false;

            SelectedCampaign = campaign;

            CampaignSelected?.Invoke(campaign);

            return true;
        }

        public bool StartSelectedCampaign()
        {
            if (SelectedCampaign == null ||
                !SelectedCampaign.isPlayable)
                return false;

            if (string.IsNullOrWhiteSpace(
                SelectedCampaign.firstScene))
                return false;

            if (!Application.CanStreamedLevelBeLoaded(
                SelectedCampaign.firstScene))
                return false;

            var loader =
                GameManager.Instance?.GetComponent<SceneLoader>();

            if (loader == null || loader.IsLoading)
                return false;

            loader.LoadScene(
                SelectedCampaign.firstScene,
                GameState.Playing
            );

            return true;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}

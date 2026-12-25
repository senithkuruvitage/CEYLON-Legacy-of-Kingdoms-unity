using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceylon.Gameplay.FreeKingdom
{
    [Serializable]
    public sealed class FreeKingdomSlot
    {
        public string name, regionId, relationship, colorHex;
        public int region, team, color;
        public bool human;
    }

    [Serializable]
    public sealed class FreeKingdomSetup
    {
        public int version = 2;
        public string kingdomName, rulerName, civilization, emblem, spawnId;
        public float longitude, latitude;
        public int playerColor, difficulty, mapSize, resources, populationLimit, gameSpeed;
        public int localFriends, localEnemies, worldFriends, worldEnemies;
        public bool customizedTeams, naturalEvents, foreignExpansion, fogOfWar, lockedTeams = true;
        // Older serialized setups omit this field and continue to use the geographic map.
        public bool immersiveLandscape;
        public string foreignAttackUnlockAge = "Kingdom";
        public bool foreignAttackRequiresPlayerWarship = true;
        public bool foreignAttackUnlockPermanent = true;
        public bool foreignSelfDefenseAllowed = true;
        public List<FreeKingdomSlot> kingdoms;

        public const int MaxLocal = 6, MaxWorld = 4;
        private static readonly string[] Regions = {
            "sri_lanka", "china", "india", "north_america", "northern_korea", "southern_korea"
        };
        private static readonly string[] Emblems = {
            "lotus", "sun", "moon", "wheel", "star", "diamond", "mountain",
            "radiant_star", "cross", "compass"
        };
        private static bool ValidIndex(int i, int length) => i >= 0 && i < length;

        public bool TryValidate(out string error)
        {
            error = null;
            if (version != 2 || string.IsNullOrWhiteSpace(kingdomName) ||
                string.IsNullOrWhiteSpace(rulerName))
                error = "Invalid setup version or kingdom identity.";
            else if (Array.IndexOf(Regions, civilization) < 0 ||
                Array.IndexOf(Emblems, emblem) < 0 || spawnId != civilization + "_start_01" ||
                !(longitude >= -180 && longitude <= 180 && latitude >= -90 && latitude <= 90))
                error = "Invalid civilization, emblem or spawn.";
            else if (!ValidIndex(playerColor, 12) || !ValidIndex(difficulty, 3) ||
                !ValidIndex(mapSize, 3) || !ValidIndex(resources, 3) || !ValidIndex(gameSpeed, 3) ||
                (populationLimit != 50 && populationLimit != 100 && populationLimit != 150 && populationLimit != 200))
                error = "Invalid world settings.";
            else if (localFriends < 0 || localEnemies < 0 || worldFriends < 0 || worldEnemies < 0 ||
                localFriends > MaxLocal || localEnemies > MaxLocal || worldFriends > MaxWorld || worldEnemies > MaxWorld ||
                localFriends + localEnemies > MaxLocal || worldFriends + worldEnemies > MaxWorld ||
                (!foreignExpansion && (worldFriends != 0 || worldEnemies != 0)))
                error = "Kingdom limits exceeded.";
            if (error != null) return false;
            if (kingdoms == null || kingdoms.Count != 1 + localFriends + localEnemies + worldFriends + worldEnemies)
            { error = "Invalid kingdom roster size."; return false; }

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var colors = new HashSet<int>();
            var enemyTeams = new HashSet<int>();
            int human = 0, lf = 0, le = 0, wf = 0, we = 0;
            foreach (var slot in kingdoms)
            {
                if (slot == null || string.IsNullOrWhiteSpace(slot.name) || !names.Add(slot.name) ||
                    !ValidIndex(slot.region, Regions.Length) || slot.regionId != Regions[slot.region] ||
                    !ValidIndex(slot.color, 12) || !colors.Add(slot.color) ||
                    !ColorUtility.TryParseHtmlString(slot.colorHex ?? "", out _))
                { error = "Invalid or duplicate kingdom identity."; return false; }
                bool local = slot.regionId == civilization;
                if (slot.human)
                {
                    if (!local || slot.relationship != "player" || slot.team != 1 ||
                        slot.color != playerColor || slot.name != kingdomName)
                    { error = "Invalid player slot."; return false; }
                    human++;
                }
                else if (slot.relationship == "friend" && slot.team == 1)
                { if (local) lf++; else wf++; }
                else if (slot.relationship == "enemy" && slot.team >= 2 && enemyTeams.Add(slot.team))
                { if (local) le++; else we++; }
                else { error = "Invalid kingdom relationship."; return false; }
            }
            if (human != 1 || lf != localFriends || le != localEnemies || wf != worldFriends || we != worldEnemies)
            { error = "Roster totals do not match settings."; return false; }
            return true;
        }
    }
}

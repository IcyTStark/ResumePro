using Nukebox.Games.Playfab.Interface;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.Playfab.Controller
{
    /// <summary>
    /// Player progress data using the generic base
    /// </summary>
    [Serializable]
    public class PlayerProgressData : SyncableDataChunk<ProgressData>
    {
        public override string Key => "player_progress";

        public int Level
        {
            get => Data.level;
            set => ModifyData(d => d.level = value);
        }

        public long Experience
        {
            get => Data.experience;
            set => ModifyData(d => d.experience = value);
        }

        public void AddCompletedLevel(string levelId)
        {
            if (!Data.completedLevels.Contains(levelId))
            {
                ModifyData(d => d.completedLevels.Add(levelId));
            }
        }

        public void UnlockAchievement(string achievementId)
        {
            if (!Data.achievements.ContainsKey(achievementId) || !Data.achievements[achievementId])
            {
                ModifyData(d => d.achievements[achievementId] = true);
            }
        }

        public bool IsLevelCompleted(string levelId) => Data.completedLevels.Contains(levelId);
        public bool IsAchievementUnlocked(string achievementId) =>
            Data.achievements.ContainsKey(achievementId) && Data.achievements[achievementId];

        protected override void OnDataLoaded()
        {
            // Ensure collections are initialized after loading
            Data.completedLevels ??= new List<string>();
            Data.achievements ??= new Dictionary<string, bool>();
        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new PlayerProgressData();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }

    }
}

[Serializable]
public class ProgressData
{
    public int level = 1;
    public long experience = 0;
    public List<string> completedLevels = new();
    public Dictionary<string, bool> achievements = new();
}

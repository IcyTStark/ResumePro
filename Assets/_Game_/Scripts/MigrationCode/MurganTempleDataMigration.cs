using Newtonsoft.Json;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;

namespace Nukebox.Games.MigrationCode
{
    public class MurganTempleDataMigration : IMigrationContent
    {
        #region Variables
        private DivinitySaveDataMappingSO overrideDataSO;
        #endregion

        #region Methods
        public void OverridePreviousData()
        {
            var playerCurrentDivinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;

            var saveFileToFetch = playerCurrentDivinityLevel - 1;

            overrideDataSO = Resources.Load<DivinitySaveDataMappingSO>($"MigrationSaveDataSOs/SaveFileOfLevel_{saveFileToFetch}");

            if (overrideDataSO == null)
            {
                Debug.LogError("[VersionChecker] Karthikeya Migration failure as data SO not loaded");
                return;
            }

            var dataToOverride = overrideDataSO.OverrideMurganSaveData;
            if (string.IsNullOrEmpty(dataToOverride))
            {
                Debug.LogError("[VersionChecker] The murgan save data is null or empty hence not overriding");
                return;
            }
            var saveDataObject = JsonConvert.DeserializeObject<KarthikeyaSaveData>(dataToOverride);
            Debug.LogError($"[VersionChecker] murgan Data to override: {dataToOverride}");

			if (saveDataObject == null) {
				return;
			}

			SaveSystemHelper.KarthikeyaSaveData.Data = saveDataObject;
            SaveSystemHelper.KarthikeyaSaveData.MarkAsDirty();
            SaveSystemHelper.SaveAllData();
            SaveSystemHelper.SaveAllDataLocally();

            Debug.LogError($"[VersionChecker] Karthikeya Migration Done Successfully");
        }
        #endregion
    }
}
using Newtonsoft.Json;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;

namespace Nukebox.Games.MigrationCode
{
    public class DonationBoxDataMigration : IMigrationContent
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
                Debug.LogError("[VersionChecker] Donation Migration failure as data SO not loaded");
                return;
            }

            var dataToOverride = overrideDataSO.OverrideDonationBoxSaveData;
            if (string.IsNullOrEmpty(dataToOverride))
            {
                Debug.LogError("[VersionChecker] The donation save data is null or empty hence not overriding");
                return;
            }
            var saveDataObject = JsonConvert.DeserializeObject<DonationBoxMasterSaveData>(dataToOverride);
            Debug.LogError($"[VersionChecker] Donation Box Data to override: {dataToOverride}");

            if(saveDataObject==null) {
                return;
            }

            SaveSystemHelper.DonationBox.Data = saveDataObject;
            SaveSystemHelper.DonationBox.MarkAsDirty();
            SaveSystemHelper.SaveAllData();
            SaveSystemHelper.SaveAllDataLocally();

            Debug.LogError($"[VersionChecker] Donation Update Data Migration Content");
        }
        #endregion
    }
}

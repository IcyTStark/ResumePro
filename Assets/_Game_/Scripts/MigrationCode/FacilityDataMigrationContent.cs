using Newtonsoft.Json;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;

public class FacilityDataMigrationContent : IMigrationContent
{
    private DivinitySaveDataMappingSO overrideDataSO;

    public void OverridePreviousData()
    {
        var playerCurrentDivinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;

        var saveFileToFetch = playerCurrentDivinityLevel - 1;

        overrideDataSO = Resources.Load<DivinitySaveDataMappingSO>($"MigrationSaveDataSOs/SaveFileOfLevel_{saveFileToFetch}");

        if (overrideDataSO == null)
        {
            Debug.LogError("[VersionChecker] Facility Migration failure as data SO not loaded");
            return;
        }

        var dataToOverride = overrideDataSO.OverrideFacilitySaveData;
        if(string.IsNullOrEmpty(dataToOverride))
        {
            Debug.LogError("[VersionChecker] The facilies save data is null or empty hence not overriding");
            return;
        }
        var saveDataObject = JsonConvert.DeserializeObject<FacilitiesMasterSaveData>(dataToOverride);
        Debug.LogError($"[VersionChecker] Facility Data to override: {dataToOverride}");

		if (saveDataObject == null) {
			return;
		}

		SaveSystemHelper.Facilities.Data = saveDataObject;
        SaveSystemHelper.Facilities.MarkAsDirty();
        SaveSystemHelper.SaveAllData();
        SaveSystemHelper.SaveAllDataLocally();

        Debug.LogError($"[VersionChecker] Facility Update Data Migration Content");
    }
}
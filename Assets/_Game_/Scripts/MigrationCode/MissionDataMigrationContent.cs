using Newtonsoft.Json;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class MissionDataMigrationContent : IMigrationContent
{
    private DivinitySaveDataMappingSO overrideDataSO;

    public void OverridePreviousData()
    {
        var playerCurrentDivinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;

        var saveFileToFetch = playerCurrentDivinityLevel - 1;

        //if (saveFileToFetch >= 1)
        overrideDataSO = Resources.Load<DivinitySaveDataMappingSO>($"MigrationSaveDataSOs/SaveFileOfLevel_{saveFileToFetch}");

        if (overrideDataSO == null)
        {
            Debug.LogError("[VersionChecker] Mission Migration failure as data SO not loaded");
            return;
        }

        var dataToOverride = overrideDataSO.OverrideMissionSaveData;
        if (string.IsNullOrEmpty(dataToOverride))
        {
            Debug.LogError("[VersionChecker] The missions save data is null or empty hence not overriding");
            return;
        }
        var saveDataObject = JsonConvert.DeserializeObject<MissionProgressSaveData>(dataToOverride);
        Debug.LogError($"[VersionChecker] Mission Data to override: {dataToOverride}");

		if (saveDataObject == null) {
			return;
		}

		SaveSystemHelper.MissionProgress.Data = saveDataObject;
        SaveSystemHelper.MissionProgress.MarkAsDirty();
        SaveSystemHelper.SaveAllData();
        SaveSystemHelper.SaveAllDataLocally();

        var signalManager = ServiceLocator.GetService<ISignalManager>();
        signalManager.SendSignal(new LoadDataAfterMigrationSignal());

        Debug.LogError($"[VersionChecker] Sent Signal");

        Debug.LogError($"[VersionChecker] Missio Migration Done Successfully");
    }
}
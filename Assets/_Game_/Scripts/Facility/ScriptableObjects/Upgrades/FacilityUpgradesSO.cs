using System;
using System.Collections.Generic;
using NaughtyAttributes;
using Nukebox.Games.Facilities;
using UnityEngine;
using UnityEngine.Timeline;

[Serializable]
public class UpgradeData<T>
{
    public T value; 
    public long punyaCost; 
}

[CreateAssetMenu(fileName = "FacilityUpgradesSO", menuName = "ScriptableObjects/Facility/FacilityUpgradesSO")]
public class FacilityUpgradesSO : BaseFacilityUpgradesSO
{
    //[Foldout("ServeTime Controller")]
    //[SerializeField] private float defaultServeTime;
    //[Foldout("ServeTime Controller")]
    //[SerializeField] private List<UpgradeData<float>> serveTime;

    //public IReadOnlyList<float> ServeTime => serveTime.ConvertAll(upgrade => upgrade.value);

    //[Foldout("ServeTime Controller")]
    //[SerializeField] private int serveTimeCycles;
    //public int ServeTimeCycles => serveTimeCycles;

    //[Foldout("Volunteers Controller")]
    //[SerializeField] private int defaultVolunteers;
    //[Foldout("Volunteers Controller")]
    //[SerializeField] private List<UpgradeData<int>> volunteers;
    //public IReadOnlyList<int> Volunteers => volunteers.ConvertAll(upgrade => upgrade.value);

    //[Foldout("Special Item Controller")]
    //[SerializeField] private int defaultSpecialItem;
    //[Foldout("Special Item Controller")]
    //[SerializeField] private List<UpgradeData<int>> specialItem;
    //public IReadOnlyList<int> SpecialItem => specialItem.ConvertAll(upgrade => upgrade.value);

    //public List<UpgradeData<float>> GetServeTime()
    //{
    //    return serveTime;
    //}

    //public List<UpgradeData<int>> GetSpecialItem()
    //{
    //    return specialItem;
    //}

    //public List<UpgradeData<int>> GetVolunteers()
    //{
    //    return volunteers;
    //}

    //public IReadOnlyList<int> GetCapacity()
    //{
    //    return Capacity;
    //}

    //public (float serveTimeValue, long upgradeCost) GetServeTimeForLevel(int level)
    //{
    //    int currentLevelIndex = level - 1; // Convert level to zero-based index
    //    int nextLevelIndex = level; // Represents the next level for upgrade cost

    //    float serveTimeValue = IsLevelGreaterThanZero(level) ? defaultServeTime : serveTime[currentLevelIndex].value;
    //    long upgradeCost = (nextLevelIndex < serveTime.Count) ? serveTime[nextLevelIndex].punyaCost : 0;

    //    bool changed = false;

    //    return (serveTimeValue, upgradeCost);
    //}

    //public (int specialItemValue, long upgradeCost) GetSpecialItemForLevel(int level)
    //{
    //    int currentLevelIndex = level - 1; // Convert level to zero-based index
    //    int nextLevelIndex = level; // Represents the next level for upgrade cost

    //    int specialItemValue = IsLevelGreaterThanZero(level) ? defaultSpecialItem : specialItem[currentLevelIndex].value;
    //    long upgradeCost = (nextLevelIndex < specialItem.Count) ? specialItem[nextLevelIndex].punyaCost : 0;

    //    bool changed = false;
    //    UpgradeLevelUtils.SetIfChanged("SpecialItemMaxAtSave", specialItem.Count, ref changed);

    //    return (specialItemValue, upgradeCost);
    //}

    //public (int volunteers, long upgradeCost) GetVolunteerForLevel(int level)
    //{
    //    int currentLevelIndex = level - 1; // Convert level to zero-based index
    //    int nextLevelIndex = level; // Represents the next level for upgrade cost

    //    int volunteersItemValue = IsLevelGreaterThanZero(level) ? defaultVolunteers : volunteers[currentLevelIndex].value;
    //    long upgradeCost = (nextLevelIndex < volunteers.Count) ? volunteers[nextLevelIndex].punyaCost : 0;

    //    bool changed = false;
    //    UpgradeLevelUtils.SetIfChanged("VolunteersMaxAtSave", volunteers.Count, ref changed);

    //    return (volunteersItemValue, upgradeCost);
    //}

    //protected override void OnUpdatedValues()
    //{
    //    base.OnUpdatedValues();
    //    string label = $"[UpgradeRemap:{this.name}]";
    //    Debug.Log($"{label} Serve Time: {serveTime.Count}");
    //    Debug.Log($"{label} Capacity: {Capacity.Count}");
    //    Debug.Log($"{label} Bhakts: {volunteers.Count}");
    //    Debug.Log($"{label} Special Item: {specialItem.Count}");
    //}
    //#region Editor functions
    //[Button(enabledMode: EButtonEnableMode.Editor)]
    //public void LoadServeTime()
    //{
    //    serveTime.Clear(); // Clear existing data

    //    string clipboardData = GUIUtility.systemCopyBuffer;
    //    if (string.IsNullOrWhiteSpace(clipboardData))
    //    {
    //        Debug.LogWarning("Clipboard is empty or contains invalid data.");
    //        return;
    //    }

    //    string[] lines = GUIUtility.systemCopyBuffer.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

    //    foreach (string line in lines)
    //    {
    //        string[] values = line.Split('\t'); // Split by tab character

    //        if (values.Length < 2)
    //        {
    //            Debug.LogWarning($"Invalid data line: {line}");
    //            continue;
    //        }

    //        if (float.TryParse(values[0].Trim(), out float serveTimeValue) &&
    //            int.TryParse(values[1].Replace(",", "").Trim(), out int punyaCost))
    //        {
    //            serveTime.Add(new UpgradeData<float> { value = serveTimeValue, punyaCost = punyaCost });
    //        }
    //        else
    //        {
    //            Debug.LogWarning($"Failed to parse line: {line}");
    //        }
    //    }

    //    Debug.Log($"Loaded {serveTime.Count} serve time entries from clipboard.");
    //}

    //[Button(enabledMode: EButtonEnableMode.Editor)]
    //public void LoadVolunteers()
    //{
    //    volunteers.Clear(); // Clear existing data

    //    string clipboardData = GUIUtility.systemCopyBuffer;
    //    if (string.IsNullOrWhiteSpace(clipboardData))
    //    {
    //        Debug.LogWarning("Clipboard is empty or contains invalid data.");
    //        return;
    //    }

    //    string[] lines = GUIUtility.systemCopyBuffer.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

    //    foreach (string line in lines)
    //    {
    //        string[] values = line.Split('\t'); // Split by tab character

    //        if (values.Length < 2)
    //        {
    //            Debug.LogWarning($"Invalid data line: {line}");
    //            continue;
    //        }

    //        if (int.TryParse(values[0].Trim(), out int volunteerValue) &&
    //            int.TryParse(values[1].Replace(",", "").Trim(), out int punyaCost))
    //        {
    //            volunteers.Add(new UpgradeData<int> { value = volunteerValue, punyaCost = punyaCost });
    //        }
    //        else
    //        {
    //            Debug.LogWarning($"Failed to parse line: {line}");
    //        }
    //    }
    //}

    //[Button(enabledMode: EButtonEnableMode.Editor)]
    //public void LoadSpecialPunya()
    //{
    //    specialItem.Clear(); // Clear existing data

    //    string clipboardData = GUIUtility.systemCopyBuffer;
    //    if (string.IsNullOrWhiteSpace(clipboardData))
    //    {
    //        Debug.LogWarning("Clipboard is empty or contains invalid data.");
    //        return;
    //    }

    //    string[] lines = GUIUtility.systemCopyBuffer.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

    //    foreach (string line in lines)
    //    {
    //        string[] values = line.Split('\t'); // Split by tab character

    //        if (values.Length < 2)
    //        {
    //            Debug.LogWarning($"Invalid data line: {line}");
    //            continue;
    //        }

    //        if (int.TryParse(values[0].Trim(), out int specialItemValue) &&
    //            int.TryParse(values[1].Replace(",", "").Trim(), out int punyaCost))
    //        {
    //            specialItem.Add(new UpgradeData<int> { value = specialItemValue, punyaCost = punyaCost });
    //        }
    //        else
    //        {
    //            Debug.LogWarning($"Failed to parse line: {line}");
    //        }
    //    }
    //}
    //#endregion
}

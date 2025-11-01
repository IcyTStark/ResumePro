using NaughtyAttributes;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;


[CreateAssetMenu(fileName = "DivinitySaveDataMappingSO", menuName = "MigrationSOData")]
public class DivinitySaveDataMappingSO : FirebaseAsset
{
   [SerializeField] private uint divinityLevel;
   [SerializeField] [ResizableTextArea] private string facilitiesDataOverrideString;
   [SerializeField] [ResizableTextArea] private string missionDataOverrideString;
   [SerializeField] [ResizableTextArea] private string murganDataOverrideString;
   [SerializeField] [ResizableTextArea] private string donationBoxOverrideString;

    public uint DivinityLevel => divinityLevel;
    public string OverrideFacilitySaveData => facilitiesDataOverrideString;
    public string OverrideMissionSaveData => missionDataOverrideString;
    public string OverrideMurganSaveData => murganDataOverrideString;
    public string OverrideDonationBoxSaveData => donationBoxOverrideString;
}

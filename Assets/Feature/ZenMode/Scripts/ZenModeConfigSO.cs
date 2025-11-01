using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

[CreateAssetMenu(fileName = "ZenModeConfigSO", menuName = "ScriptableObjects/Parameters/ZenModeConfigSO")]
public class ZenModeConfigSO : FirebaseAsset
{
	[Header("Time Configs: ")]
	[SerializeField] private int minimumZenTime;
	[SerializeField] private int maximumZenTime;

	public int MinimumZenTime => minimumZenTime;
	public int MaximumZenTime => maximumZenTime;
}
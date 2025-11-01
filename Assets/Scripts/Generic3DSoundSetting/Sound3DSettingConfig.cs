using UnityEngine;

[CreateAssetMenu(fileName = "Sound3DSettingConfig", menuName = "Audio/Sound 3D Setting Config")]
public class Sound3DSettingConfig : ScriptableObject
{
    [SerializeField] private float dopplerLevel;
    [SerializeField] private float spread;
    [SerializeField] private float minDistance;
    [SerializeField] private float maxDistance;
    [SerializeField] private AudioRolloffMode rolloffMode;

    public float DopplerLevel => dopplerLevel;
    public float Spread => spread;
    public float MinDistance => minDistance;
    public float MaxDistance => maxDistance;
    public AudioRolloffMode RolloffMode => rolloffMode;
}